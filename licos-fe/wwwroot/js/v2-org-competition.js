(function () {
  const form = document.querySelector("form[data-org-v2-form='true']");
  if (!form) {
    return;
  }

  const participationMode = form.querySelector("[name='Input.ParticipationModeCode']");
  const evaluationMode = form.querySelector("[name='Input.EvaluationModeCode']");
  const organizerWeight = form.querySelector("[name='Input.OrganizerWeightPct']");
  const likeWeight = form.querySelector("[name='Input.LikeWeightPct']");
  const minTeamMembers = form.querySelector("[name='Input.MinTeamMembers']");
  const maxTeamMembers = form.querySelector("[name='Input.MaxTeamMembers']");
  const maxTeams = form.querySelector("[name='Input.MaxTeams']");
  const votingOpen = form.querySelector("[name='Input.VotingOpenAt']");
  const votingClose = form.querySelector("[name='Input.VotingCloseAt']");

  const criteriaSection = form.querySelector("[data-org-criteria-section]");
  const criteriaLikeOnlyNote = form.querySelector("[data-org-criteria-like-only-note]");
  const criteriaEditor = form.querySelector("[data-org-criteria-editor]");
  const rowsContainer = form.querySelector("[data-org-criteria-rows]");
  const addCriterionButton = form.querySelector("[data-org-add-criterion]");
  const organizerJudgeSection = form.querySelector("[data-org-organizer-judge-section]");
  const criterionTemplate = document.getElementById("org-v2-criterion-template");
  const isCreatePage = form.dataset.orgCreatePage === "true";
  const bannerInput = form.querySelector("[data-org-banner-input]");
  const bannerError = form.querySelector("[data-org-banner-error]");
  const bannerFileName = form.querySelector("[data-org-banner-file-name]");
  const bannerPreviewImage = form.querySelector("[data-org-banner-preview-image]");
  const bannerPreviewEmpty = form.querySelector("[data-org-banner-preview-empty]");
  const bannerIdInput = form.querySelector("[name='Input.BannerId']");
  const submitActionButtons = form.querySelectorAll("button[type='submit'][data-org-submit-action]");
  const maxBannerBytes = 2 * 1024 * 1024;
  const allowedBannerTypes = new Set(["image/png", "image/jpeg", "image/jpg"]);
  const allowedBannerExtensions = new Set([".png", ".jpg", ".jpeg"]);
  const serverBannerSrc =
    bannerPreviewImage instanceof HTMLImageElement
      ? bannerPreviewImage.dataset.orgBannerServerSrc || bannerPreviewImage.getAttribute("src") || ""
      : "";
  let submitAction = "save-draft";
  let localBannerPreviewUrl = "";

  const setReadOnly = (field, readOnly) => {
    if (!(field instanceof HTMLInputElement)) {
      return;
    }

    field.readOnly = readOnly;
    field.classList.toggle("bg-light", readOnly);
  };

  const setDisabled = (field, disabled) => {
    if (!(field instanceof HTMLInputElement)) {
      return;
    }

    field.disabled = disabled;
    field.classList.toggle("bg-light", disabled);
  };

  const setElementDisabled = (element, disabled) => {
    if (
      !(element instanceof HTMLInputElement) &&
      !(element instanceof HTMLButtonElement) &&
      !(element instanceof HTMLSelectElement) &&
      !(element instanceof HTMLTextAreaElement)
    ) {
      return;
    }

    element.disabled = disabled;
    if (element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement) {
      element.classList.toggle("bg-light", disabled);
    }
  };

  const applyParticipationMode = () => {
    if (!(participationMode instanceof HTMLSelectElement)) {
      return;
    }

    const isTeam = participationMode.value.trim().toUpperCase() === "TEAM";
    setDisabled(minTeamMembers, !isTeam);
    setDisabled(maxTeamMembers, !isTeam);
    setDisabled(maxTeams, !isTeam);

    if (minTeamMembers instanceof HTMLInputElement) {
      minTeamMembers.required = isTeam;
      if (!isTeam) {
        minTeamMembers.value = "";
      }
    }

    if (maxTeamMembers instanceof HTMLInputElement) {
      maxTeamMembers.required = isTeam;
      if (!isTeam) {
        maxTeamMembers.value = "";
      }
    }

    if (maxTeams instanceof HTMLInputElement) {
      maxTeams.required = false;
      if (!isTeam) {
        maxTeams.value = "";
      }
    }
  };

  const applyEvaluationMode = () => {
    if (!(evaluationMode instanceof HTMLSelectElement)) {
      return;
    }

    const mode = evaluationMode.value.trim().toUpperCase();
    const isLikeOnlyMode = mode === "LIKE_ONLY";
    const requiresOrganizerJudges = mode === "ORGANIZER_ONLY" || mode === "WEIGHTED";

    if (criteriaSection instanceof HTMLElement) {
      criteriaSection.classList.toggle("v2-org-criteria-like-only", isLikeOnlyMode);
    }
    if (criteriaLikeOnlyNote instanceof HTMLElement) {
      criteriaLikeOnlyNote.classList.toggle("d-none", !isLikeOnlyMode);
    }

    if (addCriterionButton instanceof HTMLButtonElement) {
      setElementDisabled(addCriterionButton, isLikeOnlyMode);
      addCriterionButton.classList.toggle("d-none", isLikeOnlyMode);
    }

    if (criteriaEditor instanceof HTMLElement) {
      criteriaEditor.classList.toggle("d-none", isLikeOnlyMode);
    }

    if (rowsContainer instanceof HTMLElement) {
      const criteriaControls = rowsContainer.querySelectorAll("input, button, select, textarea");
      criteriaControls.forEach((control) => setElementDisabled(control, isLikeOnlyMode));

      if (!isLikeOnlyMode && rowsContainer.querySelectorAll("[data-org-criterion-row]").length === 0) {
        appendRow();
      }
    }

    if (organizerJudgeSection instanceof HTMLElement) {
      organizerJudgeSection.classList.toggle("d-none", !requiresOrganizerJudges);
      const judgeInputs = organizerJudgeSection.querySelectorAll("input[type='checkbox']");
      judgeInputs.forEach((input) => setElementDisabled(input, !requiresOrganizerJudges));
    }

    if (mode === "ORGANIZER_ONLY") {
      if (organizerWeight instanceof HTMLInputElement) {
        organizerWeight.value = "100";
      }
      if (likeWeight instanceof HTMLInputElement) {
        likeWeight.value = "0";
      }

      setReadOnly(organizerWeight, true);
      setReadOnly(likeWeight, true);

      if (votingOpen instanceof HTMLInputElement) {
        votingOpen.value = "";
        votingOpen.required = false;
        setReadOnly(votingOpen, true);
      }

      if (votingClose instanceof HTMLInputElement) {
        votingClose.value = "";
        votingClose.required = false;
        setReadOnly(votingClose, true);
      }

      return;
    }

    if (mode === "LIKE_ONLY") {
      if (organizerWeight instanceof HTMLInputElement) {
        organizerWeight.value = "0";
      }
      if (likeWeight instanceof HTMLInputElement) {
        likeWeight.value = "100";
      }

      setReadOnly(organizerWeight, true);
      setReadOnly(likeWeight, true);

      if (votingOpen instanceof HTMLInputElement) {
        votingOpen.required = true;
        setReadOnly(votingOpen, false);
      }

      if (votingClose instanceof HTMLInputElement) {
        votingClose.required = true;
        setReadOnly(votingClose, false);
      }

      return;
    }

    setReadOnly(organizerWeight, false);
    setReadOnly(likeWeight, false);

    if (votingOpen instanceof HTMLInputElement) {
      votingOpen.required = true;
      setReadOnly(votingOpen, false);
    }

    if (votingClose instanceof HTMLInputElement) {
      votingClose.required = true;
      setReadOnly(votingClose, false);
    }
  };

  const reindexRows = () => {
    if (!(rowsContainer instanceof HTMLElement)) {
      return;
    }

    const rows = Array.from(rowsContainer.querySelectorAll("[data-org-criterion-row]"));
    rows.forEach((row, rowIndex) => {
      const inputs = row.querySelectorAll("input");
      inputs.forEach((input) => {
        const name = input.getAttribute("name");
        if (!name) {
          return;
        }

        input.setAttribute(
          "name",
          name.replace(/Input\.ScoringCriteria\[\d+\]/, `Input.ScoringCriteria[${rowIndex}]`)
        );
      });

      const orderInput = row.querySelector("input[name$='.SortOrder']");
      if (orderInput instanceof HTMLInputElement && !orderInput.value) {
        orderInput.value = String(rowIndex + 1);
      }
    });
  };

  const clearBannerError = () => {
    if (bannerError instanceof HTMLElement) {
      bannerError.textContent = "";
    }
  };

  const setBannerError = (message) => {
    if (!(bannerError instanceof HTMLElement)) {
      return;
    }

    bannerError.textContent = message;
  };

  const getFileExtension = (fileName) => {
    const index = fileName.lastIndexOf(".");
    if (index < 0) {
      return "";
    }

    return fileName.slice(index).toLowerCase();
  };

  const validateSelectedBanner = () => {
    if (!(bannerInput instanceof HTMLInputElement)) {
      return true;
    }

    const file = bannerInput.files?.[0];
    if (!file) {
      clearBannerError();
      return true;
    }

    if (file.size > maxBannerBytes) {
      setBannerError("Kích thước banner vượt quá 2MB.");
      return false;
    }

    const extension = getFileExtension(file.name);
    const hasAllowedType = !file.type || allowedBannerTypes.has(file.type.toLowerCase());
    const hasAllowedExtension = allowedBannerExtensions.has(extension);
    if (!hasAllowedType && !hasAllowedExtension) {
      setBannerError("Banner chỉ hỗ trợ định dạng PNG hoặc JPEG.");
      return false;
    }

    clearBannerError();
    return true;
  };

  const updateBannerSelectionText = () => {
    if (!(bannerInput instanceof HTMLInputElement) || !(bannerFileName instanceof HTMLElement)) {
      return;
    }

    const file = bannerInput.files?.[0];
    bannerFileName.textContent = file
      ? `Đã chọn: ${file.name} (${Math.round(file.size / 1024)} KB)`
      : serverBannerSrc
        ? "Đang dùng banner hiện tại."
        : "Chưa chọn tệp banner.";
  };

  const releaseLocalBannerPreview = () => {
    if (localBannerPreviewUrl) {
      URL.revokeObjectURL(localBannerPreviewUrl);
      localBannerPreviewUrl = "";
    }
  };

  const setBannerPreview = (source) => {
    if (!(bannerPreviewImage instanceof HTMLImageElement)) {
      return;
    }

    if (source) {
      bannerPreviewImage.src = source;
      bannerPreviewImage.classList.remove("d-none");
      if (bannerPreviewEmpty instanceof HTMLElement) {
        bannerPreviewEmpty.classList.add("d-none");
      }
      return;
    }

    bannerPreviewImage.removeAttribute("src");
    bannerPreviewImage.classList.add("d-none");
    if (bannerPreviewEmpty instanceof HTMLElement) {
      bannerPreviewEmpty.classList.remove("d-none");
    }
  };

  const validateSubmitReviewBannerRequirement = () => {
    if (!isCreatePage || submitAction !== "submit-review") {
      return true;
    }

    const hasBannerId = bannerIdInput instanceof HTMLInputElement && bannerIdInput.value.trim().length > 0;
    const hasUploadedFile = bannerInput instanceof HTMLInputElement && (bannerInput.files?.length ?? 0) > 0;
    if (!hasBannerId && !hasUploadedFile) {
      setBannerError("Để gửi mentor review, bạn phải tải lên banner PNG/JPEG hợp lệ.");
      return false;
    }

    return true;
  };

  const appendRow = () => {
    if (!(rowsContainer instanceof HTMLElement) || !(criterionTemplate instanceof HTMLTemplateElement)) {
      return;
    }

    const index = rowsContainer.querySelectorAll("[data-org-criterion-row]").length;
    const html = criterionTemplate.innerHTML
      .replaceAll("__INDEX__", String(index))
      .replaceAll("__ORDER__", String(index + 1));

    const wrapper = document.createElement("div");
    wrapper.innerHTML = html.trim();
    const row = wrapper.firstElementChild;
    if (row) {
      rowsContainer.appendChild(row);
      reindexRows();
    }
  };

  if (addCriterionButton) {
    addCriterionButton.addEventListener("click", appendRow);
  }

  if (rowsContainer) {
    rowsContainer.addEventListener("click", (event) => {
      const target = event.target;
      if (!(target instanceof HTMLElement)) {
        return;
      }

      const removeBtn = target.closest("[data-org-remove-criterion]");
      if (!removeBtn) {
        return;
      }

      const allRows = rowsContainer.querySelectorAll("[data-org-criterion-row]");
      if (allRows.length <= 1) {
        return;
      }

      const row = removeBtn.closest("[data-org-criterion-row]");
      if (row) {
        row.remove();
        reindexRows();
      }
    });
  }

  participationMode?.addEventListener("change", applyParticipationMode);
  evaluationMode?.addEventListener("change", applyEvaluationMode);
  submitActionButtons.forEach((button) => {
    button.addEventListener("click", () => {
      submitAction = button.dataset.orgSubmitAction || "save-draft";
    });
  });

  if (bannerInput instanceof HTMLInputElement) {
    bannerInput.addEventListener("change", () => {
      releaseLocalBannerPreview();

      const selectedFile = bannerInput.files?.[0];
      if (selectedFile) {
        localBannerPreviewUrl = URL.createObjectURL(selectedFile);
        setBannerPreview(localBannerPreviewUrl);
      } else {
        setBannerPreview(serverBannerSrc);
      }

      updateBannerSelectionText();
      validateSelectedBanner();
    });
  }

  form.addEventListener("submit", (event) => {
    const isBannerValid = validateSelectedBanner();
    const hasSubmitRequirement = validateSubmitReviewBannerRequirement();
    if (!isBannerValid || !hasSubmitRequirement) {
      event.preventDefault();
      event.stopPropagation();
    }
  });

  applyParticipationMode();
  applyEvaluationMode();
  updateBannerSelectionText();
  setBannerPreview(serverBannerSrc);
  window.addEventListener("beforeunload", releaseLocalBannerPreview);
})();
