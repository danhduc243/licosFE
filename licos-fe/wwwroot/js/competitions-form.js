(function () {
  const rowsContainer = document.getElementById("scoring-criteria-rows");
  const template = document.getElementById("scoring-criterion-template");
  const addButton = document.getElementById("add-scoring-criterion");
  const saveForm =
    document.getElementById("competition-form")
    || document.querySelector("form[data-competition-settings-form='true']");
  const submitReviewForm = document.querySelector("form[data-submit-review-form='true']");

  const getField = (suffix) => {
    if (!saveForm) {
      return null;
    }

    return saveForm.querySelector(`[name='${suffix}']`)
      || saveForm.querySelector(`[name$='.${suffix}']`);
  };

  const participationMode = getField("ParticipationModeCode");
  const evaluationMode = getField("EvaluationModeCode");
  const organizerWeight = getField("OrganizerWeightPct");
  const likeWeight = getField("LikeWeightPct");
  const minTeamMembers = getField("MinTeamMembers");
  const maxTeamMembers = getField("MaxTeamMembers");
  const fundingSource = getField("FundingSourceCode");
  const selfRaisedReviewNote = document.getElementById("self-raised-review-note");

  const competitionCode = getField("CompetitionCode");
  const title = getField("Title");
  const summary = getField("Summary");
  const description = getField("Description");
  const rulesText = getField("RulesText");
  const totalBudget = getField("TotalBudgetVnd");

  const registrationOpen = getField("RegistrationOpenAt");
  const registrationClose = getField("RegistrationCloseAt");
  const submissionOpen = getField("SubmissionOpenAt");
  const submissionClose = getField("SubmissionCloseAt");
  const votingOpen = getField("VotingOpenAt");
  const votingClose = getField("VotingCloseAt");

  let isSaveSubmitting = false;

  const parseBoolOrDefault = (value, fallback) => {
    if (typeof value !== "string") {
      return fallback;
    }

    return value.trim().toLowerCase() === "true";
  };

  const parseNumber = (value) => {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : null;
  };

  const parseOptionalNumber = (value) => {
    if (value === null || value === undefined) {
      return null;
    }

    if (typeof value === "string" && value.trim() === "") {
      return null;
    }

    return parseNumber(value);
  };

  const formatWholeNumber = (value) => {
    const parsed = Number(value);
    if (!Number.isFinite(parsed)) {
      return "0";
    }

    return parsed.toLocaleString(undefined, { maximumFractionDigits: 0 });
  };

  const parseIntegerList = (value) => {
    if (typeof value !== "string" || value.trim() === "") {
      return [];
    }

    return value
      .split(",")
      .map((item) => Number(item.trim()))
      .filter((item) => Number.isInteger(item) && item >= 0);
  };

  const parseDate = (value) => {
    if (!value) {
      return null;
    }

    const parsed = new Date(value);
    return Number.isNaN(parsed.getTime()) ? null : parsed;
  };

  const modeEquals = (field, expected) => {
    if (!field || !field.value) {
      return false;
    }

    return field.value.trim().toUpperCase() === expected;
  };

  const isFormControl = (element) => {
    return element instanceof HTMLInputElement
      || element instanceof HTMLSelectElement
      || element instanceof HTMLTextAreaElement;
  };

  const originalFieldValues = new WeakMap();

  const getFieldSnapshot = (field) => {
    if (field instanceof HTMLInputElement && field.type === "checkbox") {
      return field.checked ? "true" : "false";
    }

    return field.value || "";
  };

  const setFieldSnapshot = (field, snapshot) => {
    if (field instanceof HTMLInputElement && field.type === "checkbox") {
      field.checked = snapshot === "true";
      return;
    }

    field.value = snapshot;
  };

  const rememberOriginalValue = (field) => {
    if (!isFormControl(field) || originalFieldValues.has(field)) {
      return;
    }

    originalFieldValues.set(field, getFieldSnapshot(field));
  };

  const isPolicyLocked = (field) => {
    return !!field && field.dataset.policyLocked === "true";
  };

  const lockFieldByPolicy = (field, locked) => {
    if (!isFormControl(field)) {
      return;
    }

    rememberOriginalValue(field);

    if (locked) {
      field.dataset.policyLocked = "true";
      if (field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement) {
        field.readOnly = true;
      }
      field.setAttribute("aria-readonly", "true");
      return;
    }

    field.dataset.policyLocked = "false";
    field.setAttribute("aria-readonly", "false");

    if (field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement) {
      const evalLocked = field.dataset.evalLocked === "true";
      field.readOnly = evalLocked;
    }
  };

  const setEvalReadOnly = (field, readOnly) => {
    if (!(field instanceof HTMLInputElement) && !(field instanceof HTMLTextAreaElement)) {
      return;
    }

    field.dataset.evalLocked = readOnly ? "true" : "false";
    field.readOnly = readOnly || isPolicyLocked(field);
  };

  const restoreLockedFieldValue = (field) => {
    if (!isFormControl(field)) {
      return;
    }

    const snapshot = originalFieldValues.get(field);
    if (typeof snapshot !== "string") {
      return;
    }

    setFieldSnapshot(field, snapshot);
  };

  const setFieldError = (field, message) => {
    if (!field) {
      return;
    }

    field.setCustomValidity(message || "");
  };

  const buildDefaultFormPolicy = () => ({
    isConfigured: false,
    editPolicy: "",
    effectiveStatusCode: "",
    canSave: true,
    canEditCompetitionCode: true,
    canEditTitle: true,
    canEditSummary: true,
    canEditDescription: true,
    canEditRulesText: true,
    canEditParticipationModeCode: true,
    canEditEvaluationModeCode: true,
    canEditOrganizerWeightPct: true,
    canEditLikeWeightPct: true,
    canEditFundingSourceCode: true,
    canEditTotalBudgetVnd: true,
    canEditMinTeamMembers: true,
    canEditMaxTeamMembers: true,
    canEditScoringCriteria: true,
    canEditRegistrationOpenAt: true,
    canEditRegistrationCloseAt: true,
    canEditSubmissionOpenAt: true,
    canEditSubmissionCloseAt: true,
    canEditVotingOpenAt: true,
    canEditVotingCloseAt: true,
    enforceMonotonicTimeline: false,
    committedPrizeMonetaryTotal: 0,
    originalRegistrationCloseAt: null,
    originalSubmissionOpenAt: null,
    originalSubmissionCloseAt: null,
    originalVotingOpenAt: null,
    originalVotingCloseAt: null,
    originalMinTeamMembers: null,
    originalMaxTeamMembers: null,
    baselineActiveTeamMemberCounts: [],
  });

  const parseFormPolicy = () => {
    const policy = buildDefaultFormPolicy();
    if (!saveForm) {
      return policy;
    }

    const ds = saveForm.dataset;
    if (!ds.editPolicy) {
      return policy;
    }

    return {
      ...policy,
      isConfigured: true,
      editPolicy: ds.editPolicy,
      effectiveStatusCode: (ds.effectiveStatusCode || "").trim().toUpperCase(),
      canSave: parseBoolOrDefault(ds.canSave, policy.canSave),
      canEditCompetitionCode: parseBoolOrDefault(ds.canEditCompetitionCode, policy.canEditCompetitionCode),
      canEditTitle: parseBoolOrDefault(ds.canEditTitle, policy.canEditTitle),
      canEditSummary: parseBoolOrDefault(ds.canEditSummary, policy.canEditSummary),
      canEditDescription: parseBoolOrDefault(ds.canEditDescription, policy.canEditDescription),
      canEditRulesText: parseBoolOrDefault(ds.canEditRulesText, policy.canEditRulesText),
      canEditParticipationModeCode: parseBoolOrDefault(ds.canEditParticipationModeCode, policy.canEditParticipationModeCode),
      canEditEvaluationModeCode: parseBoolOrDefault(ds.canEditEvaluationModeCode, policy.canEditEvaluationModeCode),
      canEditOrganizerWeightPct: parseBoolOrDefault(ds.canEditOrganizerWeightPct, policy.canEditOrganizerWeightPct),
      canEditLikeWeightPct: parseBoolOrDefault(ds.canEditLikeWeightPct, policy.canEditLikeWeightPct),
      canEditFundingSourceCode: parseBoolOrDefault(ds.canEditFundingSourceCode, policy.canEditFundingSourceCode),
      canEditTotalBudgetVnd: parseBoolOrDefault(ds.canEditTotalBudgetVnd, policy.canEditTotalBudgetVnd),
      canEditMinTeamMembers: parseBoolOrDefault(ds.canEditMinTeamMembers, policy.canEditMinTeamMembers),
      canEditMaxTeamMembers: parseBoolOrDefault(ds.canEditMaxTeamMembers, policy.canEditMaxTeamMembers),
      canEditScoringCriteria: parseBoolOrDefault(ds.canEditScoringCriteria, policy.canEditScoringCriteria),
      canEditRegistrationOpenAt: parseBoolOrDefault(ds.canEditRegistrationOpenAt, policy.canEditRegistrationOpenAt),
      canEditRegistrationCloseAt: parseBoolOrDefault(ds.canEditRegistrationCloseAt, policy.canEditRegistrationCloseAt),
      canEditSubmissionOpenAt: parseBoolOrDefault(ds.canEditSubmissionOpenAt, policy.canEditSubmissionOpenAt),
      canEditSubmissionCloseAt: parseBoolOrDefault(ds.canEditSubmissionCloseAt, policy.canEditSubmissionCloseAt),
      canEditVotingOpenAt: parseBoolOrDefault(ds.canEditVotingOpenAt, policy.canEditVotingOpenAt),
      canEditVotingCloseAt: parseBoolOrDefault(ds.canEditVotingCloseAt, policy.canEditVotingCloseAt),
      enforceMonotonicTimeline: parseBoolOrDefault(ds.enforceMonotonicTimeline, policy.enforceMonotonicTimeline),
      committedPrizeMonetaryTotal: parseNumber(ds.committedPrizeMonetaryTotal) ?? 0,
      originalRegistrationCloseAt: parseDate(ds.originalRegistrationCloseAt),
      originalSubmissionOpenAt: parseDate(ds.originalSubmissionOpenAt),
      originalSubmissionCloseAt: parseDate(ds.originalSubmissionCloseAt),
      originalVotingOpenAt: parseDate(ds.originalVotingOpenAt),
      originalVotingCloseAt: parseDate(ds.originalVotingCloseAt),
      originalMinTeamMembers: parseOptionalNumber(ds.originalMinTeamMembers),
      originalMaxTeamMembers: parseOptionalNumber(ds.originalMaxTeamMembers),
      baselineActiveTeamMemberCounts: parseIntegerList(ds.baselineActiveTeamMemberCounts),
    };
  };

  const formPolicy = parseFormPolicy();

  const allCoreFields = [
    competitionCode,
    title,
    summary,
    description,
    rulesText,
    participationMode,
    evaluationMode,
    organizerWeight,
    likeWeight,
    fundingSource,
    totalBudget,
    minTeamMembers,
    maxTeamMembers,
    registrationOpen,
    registrationClose,
    submissionOpen,
    submissionClose,
    votingOpen,
    votingClose,
  ];

  allCoreFields.forEach((field) => {
    if (isFormControl(field)) {
      rememberOriginalValue(field);
    }
  });

  const applyParticipationMode = () => {
    if (!participationMode) {
      return;
    }

    if (isPolicyLocked(participationMode)) {
      restoreLockedFieldValue(participationMode);
      return;
    }

    const isTeam = modeEquals(participationMode, "TEAM");

    [minTeamMembers, maxTeamMembers].forEach((field) => {
      if (!field) {
        return;
      }

      field.required = isTeam;

      if (!isTeam && !isPolicyLocked(field)) {
        field.value = "";
      }

      field.disabled = !isTeam && !isPolicyLocked(field);
    });
  };

  const applyEvaluationMode = () => {
    if (!evaluationMode || !organizerWeight || !likeWeight) {
      return;
    }

    if (isPolicyLocked(evaluationMode)) {
      restoreLockedFieldValue(evaluationMode);
      return;
    }

    const mode = evaluationMode.value.trim().toUpperCase();
    if (mode === "ORGANIZER_ONLY") {
      organizerWeight.value = "100";
      likeWeight.value = "0";
      setEvalReadOnly(organizerWeight, true);
      setEvalReadOnly(likeWeight, true);

      if (votingOpen && !isPolicyLocked(votingOpen)) {
        votingOpen.value = "";
      }
      if (votingClose && !isPolicyLocked(votingClose)) {
        votingClose.value = "";
      }

      setEvalReadOnly(votingOpen, true);
      setEvalReadOnly(votingClose, true);
      return;
    }

    if (mode === "LIKE_ONLY") {
      organizerWeight.value = "0";
      likeWeight.value = "100";
      setEvalReadOnly(organizerWeight, true);
      setEvalReadOnly(likeWeight, true);
      setEvalReadOnly(votingOpen, false);
      setEvalReadOnly(votingClose, false);
      return;
    }

    setEvalReadOnly(organizerWeight, false);
    setEvalReadOnly(likeWeight, false);
    setEvalReadOnly(votingOpen, false);
    setEvalReadOnly(votingClose, false);
  };

  const applyFundingSource = () => {
    if (!fundingSource || !selfRaisedReviewNote) {
      return;
    }

    if (isPolicyLocked(fundingSource)) {
      restoreLockedFieldValue(fundingSource);
      return;
    }

    const isSelfRaised = fundingSource.value.trim().toUpperCase() === "SELF_RAISED";
    selfRaisedReviewNote.classList.toggle("d-none", !isSelfRaised);
  };

  const applyStatusEditPolicy = () => {
    if (!saveForm) {
      return;
    }

    lockFieldByPolicy(competitionCode, !formPolicy.canEditCompetitionCode);
    lockFieldByPolicy(title, !formPolicy.canEditTitle);
    lockFieldByPolicy(summary, !formPolicy.canEditSummary);
    lockFieldByPolicy(description, !formPolicy.canEditDescription);
    lockFieldByPolicy(rulesText, !formPolicy.canEditRulesText);
    lockFieldByPolicy(participationMode, !formPolicy.canEditParticipationModeCode);
    lockFieldByPolicy(evaluationMode, !formPolicy.canEditEvaluationModeCode);
    lockFieldByPolicy(organizerWeight, !formPolicy.canEditOrganizerWeightPct);
    lockFieldByPolicy(likeWeight, !formPolicy.canEditLikeWeightPct);
    lockFieldByPolicy(fundingSource, !formPolicy.canEditFundingSourceCode);
    lockFieldByPolicy(totalBudget, !formPolicy.canEditTotalBudgetVnd);
    lockFieldByPolicy(minTeamMembers, !formPolicy.canEditMinTeamMembers);
    lockFieldByPolicy(maxTeamMembers, !formPolicy.canEditMaxTeamMembers);

    lockFieldByPolicy(registrationOpen, !formPolicy.canEditRegistrationOpenAt);
    lockFieldByPolicy(registrationClose, !formPolicy.canEditRegistrationCloseAt);
    lockFieldByPolicy(submissionOpen, !formPolicy.canEditSubmissionOpenAt);
    lockFieldByPolicy(submissionClose, !formPolicy.canEditSubmissionCloseAt);
    lockFieldByPolicy(votingOpen, !formPolicy.canEditVotingOpenAt);
    lockFieldByPolicy(votingClose, !formPolicy.canEditVotingCloseAt);
  };

  const applyScoringCriteriaPolicy = () => {
    const canEdit = formPolicy.canEditScoringCriteria;

    if (addButton instanceof HTMLButtonElement) {
      addButton.disabled = !canEdit;
    }

    if (!rowsContainer) {
      return;
    }

    const controls = rowsContainer.querySelectorAll("input, select, textarea, button.remove-scoring-criterion");
    controls.forEach((control) => {
      if (control instanceof HTMLButtonElement) {
        control.disabled = !canEdit;
        return;
      }

      lockFieldByPolicy(control, !canEdit);
    });
  };

  const validateMovedLaterOrEqual = (field, currentValue, baselineValue, fieldName) => {
    if (!field || !baselineValue) {
      return;
    }

    if (!currentValue) {
      setFieldError(field, `${fieldName} cannot be cleared for current effective status.`);
      return;
    }

    if (currentValue < baselineValue) {
      setFieldError(field, `${fieldName} can only be moved later or kept the same for current effective status.`);
    }
  };

  const validateMonotonicTimelineByPolicy = () => {
    if (!formPolicy.isConfigured || !formPolicy.enforceMonotonicTimeline) {
      return;
    }

    const regCloseDate = parseDate(registrationClose?.value);
    const subOpenDate = parseDate(submissionOpen?.value);
    const subCloseDate = parseDate(submissionClose?.value);
    const voteOpenDate = parseDate(votingOpen?.value);
    const voteCloseDate = parseDate(votingClose?.value);

    if (formPolicy.effectiveStatusCode === "REGISTRATION_OPEN") {
      validateMovedLaterOrEqual(registrationClose, regCloseDate, formPolicy.originalRegistrationCloseAt, "RegistrationCloseAt");
      validateMovedLaterOrEqual(submissionOpen, subOpenDate, formPolicy.originalSubmissionOpenAt, "SubmissionOpenAt");
      validateMovedLaterOrEqual(submissionClose, subCloseDate, formPolicy.originalSubmissionCloseAt, "SubmissionCloseAt");
      validateMovedLaterOrEqual(votingOpen, voteOpenDate, formPolicy.originalVotingOpenAt, "VotingOpenAt");
      validateMovedLaterOrEqual(votingClose, voteCloseDate, formPolicy.originalVotingCloseAt, "VotingCloseAt");
    }

    if (formPolicy.effectiveStatusCode === "SUBMISSION_OPEN") {
      validateMovedLaterOrEqual(submissionClose, subCloseDate, formPolicy.originalSubmissionCloseAt, "SubmissionCloseAt");
      validateMovedLaterOrEqual(votingOpen, voteOpenDate, formPolicy.originalVotingOpenAt, "VotingOpenAt");
      validateMovedLaterOrEqual(votingClose, voteCloseDate, formPolicy.originalVotingCloseAt, "VotingCloseAt");
    }
  };

  const isTeamSizeTightening = (requestedMin, requestedMax) => {
    const isMinTightening = requestedMin !== null
      && (formPolicy.originalMinTeamMembers === null || requestedMin > formPolicy.originalMinTeamMembers);
    const isMaxTightening = requestedMax !== null
      && (formPolicy.originalMaxTeamMembers === null || requestedMax < formPolicy.originalMaxTeamMembers);

    return isMinTightening || isMaxTightening;
  };

  const countTeamSizeViolationsFromBaseline = (requestedMin, requestedMax) => {
    if (!Array.isArray(formPolicy.baselineActiveTeamMemberCounts) || formPolicy.baselineActiveTeamMemberCounts.length === 0) {
      return 0;
    }

    return formPolicy.baselineActiveTeamMemberCounts.filter((count) => {
      const belowMin = requestedMin !== null && count < requestedMin;
      const aboveMax = requestedMax !== null && count > requestedMax;
      return belowMin || aboveMax;
    }).length;
  };

  const validateTeamSizeTighteningByPolicy = () => {
    if (!modeEquals(participationMode, "TEAM")) {
      return;
    }

    const requestedMin = parseNumber(minTeamMembers?.value);
    const requestedMax = parseNumber(maxTeamMembers?.value);
    if (requestedMin === null || requestedMax === null || requestedMax < requestedMin) {
      return;
    }

    if (!isTeamSizeTightening(requestedMin, requestedMax)) {
      return;
    }

    const violatingTeamCount = countTeamSizeViolationsFromBaseline(requestedMin, requestedMax);
    if (violatingTeamCount <= 0) {
      return;
    }

    const message = `TEAM_SIZE_RULE_TIGHTENING_CONFLICT: Requested MinTeamMembers/MaxTeamMembers tightening violates ${violatingTeamCount} participating team(s).`;
    setFieldError(minTeamMembers, message);
    setFieldError(maxTeamMembers, message);
  };

  const validateCoreRules = () => {
    if (!saveForm) {
      return true;
    }

    if (formPolicy.isConfigured && !formPolicy.canSave) {
      window.alert("Competition configuration is locked for current status.");
      return false;
    }

    setFieldError(minTeamMembers, "");
    setFieldError(maxTeamMembers, "");
    setFieldError(registrationOpen, "");
    setFieldError(registrationClose, "");
    setFieldError(submissionOpen, "");
    setFieldError(submissionClose, "");
    setFieldError(votingOpen, "");
    setFieldError(votingClose, "");
    setFieldError(organizerWeight, "");
    setFieldError(likeWeight, "");
    setFieldError(totalBudget, "");

    if (modeEquals(participationMode, "TEAM")) {
      const min = parseNumber(minTeamMembers?.value);
      const max = parseNumber(maxTeamMembers?.value);
      if (min === null || max === null || max < min) {
        setFieldError(maxTeamMembers, "TEAM mode requires MaxTeamMembers >= MinTeamMembers.");
      }
    }

    validateTeamSizeTighteningByPolicy();

    const regOpen = parseDate(registrationOpen?.value);
    const regClose = parseDate(registrationClose?.value);
    if (regOpen && regClose && regOpen >= regClose) {
      setFieldError(registrationClose, "RegistrationCloseAt must be later than RegistrationOpenAt.");
    }

    const subOpen = parseDate(submissionOpen?.value);
    const subClose = parseDate(submissionClose?.value);
    if (subOpen && subClose && subOpen >= subClose) {
      setFieldError(submissionClose, "SubmissionCloseAt must be later than SubmissionOpenAt.");
    }
    if (subOpen && regOpen && subOpen < regOpen) {
      setFieldError(submissionOpen, "SubmissionOpenAt must be on or after RegistrationOpenAt.");
    }

    const hasVotingOpen = !!(votingOpen && votingOpen.value);
    const hasVotingClose = !!(votingClose && votingClose.value);
    if (hasVotingOpen !== hasVotingClose) {
      setFieldError(votingOpen, "VotingOpenAt and VotingCloseAt must both be filled or both empty.");
      setFieldError(votingClose, "VotingOpenAt and VotingCloseAt must both be filled or both empty.");
    }

    const voteOpenDate = parseDate(votingOpen?.value);
    const voteCloseDate = parseDate(votingClose?.value);
    if (voteOpenDate && voteCloseDate && voteOpenDate > voteCloseDate) {
      setFieldError(votingClose, "VotingCloseAt must be later than or equal to VotingOpenAt.");
    }

    if (voteOpenDate && subClose && voteOpenDate < subClose) {
      setFieldError(votingOpen, "VotingOpenAt must be on or after SubmissionCloseAt.");
    }

    const isOrganizerOnly = modeEquals(evaluationMode, "ORGANIZER_ONLY");
    const isLikeOnly = modeEquals(evaluationMode, "LIKE_ONLY");
    const isWeighted = modeEquals(evaluationMode, "WEIGHTED");

    if (isOrganizerOnly && (hasVotingOpen || hasVotingClose)) {
      setFieldError(votingOpen, "VotingOpenAt and VotingCloseAt must be empty for ORGANIZER_ONLY.");
      setFieldError(votingClose, "VotingOpenAt and VotingCloseAt must be empty for ORGANIZER_ONLY.");
    }

    if ((isLikeOnly || isWeighted) && (!hasVotingOpen || !hasVotingClose)) {
      setFieldError(votingOpen, "VotingOpenAt and VotingCloseAt are required for LIKE_ONLY/WEIGHTED.");
      setFieldError(votingClose, "VotingOpenAt and VotingCloseAt are required for LIKE_ONLY/WEIGHTED.");
    }

    const organizer = parseNumber(organizerWeight?.value) ?? 0;
    const like = parseNumber(likeWeight?.value) ?? 0;
    if (isOrganizerOnly && (organizer !== 100 || like !== 0)) {
      setFieldError(organizerWeight, "ORGANIZER_ONLY requires 100/0 weights.");
      setFieldError(likeWeight, "ORGANIZER_ONLY requires 100/0 weights.");
    }
    if (isLikeOnly && (organizer !== 0 || like !== 100)) {
      setFieldError(organizerWeight, "LIKE_ONLY requires 0/100 weights.");
      setFieldError(likeWeight, "LIKE_ONLY requires 0/100 weights.");
    }
    if (isWeighted) {
      if (organizer <= 0 || like <= 0 || Math.abs(organizer + like - 100) > 0.0001) {
        setFieldError(organizerWeight, "WEIGHTED mode requires both weights > 0 and total = 100.");
        setFieldError(likeWeight, "WEIGHTED mode requires both weights > 0 and total = 100.");
      }
    }

    const requestedBudget = parseNumber(totalBudget?.value);
    if (requestedBudget !== null && requestedBudget < formPolicy.committedPrizeMonetaryTotal) {
      setFieldError(
        totalBudget,
        `TotalBudgetVnd cannot be lower than committed prize total (${formatWholeNumber(formPolicy.committedPrizeMonetaryTotal)}).`,
      );
    }

    validateMonotonicTimelineByPolicy();

    return saveForm.reportValidity();
  };

  const validateCriteriaForReviewSubmit = () => {
    if (!rowsContainer || modeEquals(evaluationMode, "LIKE_ONLY")) {
      return true;
    }

    const rows = Array.from(rowsContainer.querySelectorAll(".criterion-row"));
    let activeCount = 0;
    let totalWeight = 0;

    rows.forEach((row) => {
      const isActiveInput = row.querySelector("[name$='.IsActive']");
      const weightInput = row.querySelector("[name$='.WeightPct']");
      const codeInput = row.querySelector("[name$='.CriterionCode']");
      const nameInput = row.querySelector("[name$='.CriterionName']");

      const isActive = isActiveInput instanceof HTMLInputElement ? isActiveInput.checked : false;
      const hasCode = codeInput instanceof HTMLInputElement && !!codeInput.value.trim();
      const hasName = nameInput instanceof HTMLInputElement && !!nameInput.value.trim();
      const weight = weightInput instanceof HTMLInputElement ? (parseNumber(weightInput.value) ?? 0) : 0;

      if (isActive && hasCode && hasName) {
        activeCount += 1;
        totalWeight += weight;
      }
    });

    if (activeCount === 0) {
      window.alert("At least one active scoring criterion is required before submit review.");
      return false;
    }

    if (Math.abs(totalWeight - 100) > 0.0001) {
      window.alert("Active scoring criteria weights must sum to exactly 100 before submit review.");
      return false;
    }

    return true;
  };

  const getNextIndex = () => {
    if (!rowsContainer) {
      return 0;
    }

    const indexes = Array.from(rowsContainer.querySelectorAll(".criterion-row"))
      .map((node) => Number(node.getAttribute("data-row-index")))
      .filter((value) => Number.isFinite(value));

    if (indexes.length === 0) {
      return 0;
    }

    return Math.max(...indexes) + 1;
  };

  const reindexCriteriaRows = () => {
    if (!rowsContainer) {
      return;
    }

    const rows = Array.from(rowsContainer.querySelectorAll(".criterion-row"));
    rows.forEach((row, index) => {
      row.setAttribute("data-row-index", String(index));

      const fields = row.querySelectorAll("[name]");
      fields.forEach((field) => {
        const name = field.getAttribute("name");
        if (!name) {
          return;
        }

        const updated = name.replace(
          /Input\.ScoringCriteria\[\d+\]/,
          `Input.ScoringCriteria[${index}]`,
        );

        if (updated !== name) {
          field.setAttribute("name", updated);
        }
      });
    });

    applyScoringCriteriaPolicy();
  };

  const addRow = () => {
    if (!rowsContainer || !template || !formPolicy.canEditScoringCriteria) {
      return;
    }

    const nextIndex = getNextIndex();
    const html = template.innerHTML
      .replaceAll("__INDEX__", String(nextIndex))
      .replaceAll("__ORDER__", String(nextIndex + 1));

    rowsContainer.insertAdjacentHTML("beforeend", html);
    reindexCriteriaRows();
  };

  const canRemoveRow = () => {
    if (!rowsContainer) {
      return false;
    }

    return rowsContainer.querySelectorAll(".criterion-row").length > 1;
  };

  saveForm?.addEventListener("input", (event) => {
    const target = event.target;
    if (!isFormControl(target) || target.dataset.policyLocked !== "true") {
      return;
    }

    restoreLockedFieldValue(target);
  });

  saveForm?.addEventListener("change", (event) => {
    const target = event.target;
    if (!isFormControl(target) || target.dataset.policyLocked !== "true") {
      return;
    }

    restoreLockedFieldValue(target);
  });

  participationMode?.addEventListener("change", applyParticipationMode);
  evaluationMode?.addEventListener("change", applyEvaluationMode);
  fundingSource?.addEventListener("change", applyFundingSource);

  if (saveForm) {
    saveForm.addEventListener("submit", (event) => {
      if (isSaveSubmitting) {
        event.preventDefault();
        return;
      }

      reindexCriteriaRows();
      if (!validateCoreRules()) {
        event.preventDefault();
        return;
      }

      isSaveSubmitting = true;
      const submitter = event.submitter;
      if (submitter instanceof HTMLButtonElement) {
        submitter.disabled = true;
      } else {
        const saveButton = saveForm.querySelector("button[type='submit']");
        if (saveButton instanceof HTMLButtonElement) {
          saveButton.disabled = true;
        }
      }
    });
  }

  if (submitReviewForm) {
    submitReviewForm.addEventListener("submit", (event) => {
      reindexCriteriaRows();
      if (!validateCoreRules() || !validateCriteriaForReviewSubmit()) {
        event.preventDefault();
      }
    });
  }

  if (addButton) {
    addButton.addEventListener("click", addRow);
  }

  if (rowsContainer) {
    rowsContainer.addEventListener("click", (event) => {
      if (!formPolicy.canEditScoringCriteria) {
        return;
      }

      const target = event.target;
      if (!(target instanceof Element)) {
        return;
      }

      if (!target.classList.contains("remove-scoring-criterion")) {
        return;
      }

      if (!canRemoveRow()) {
        return;
      }

      const row = target.closest(".criterion-row");
      if (row) {
        row.remove();
        reindexCriteriaRows();
      }
    });
  }

  applyStatusEditPolicy();
  reindexCriteriaRows();
  applyParticipationMode();
  applyEvaluationMode();
  applyFundingSource();
})();
