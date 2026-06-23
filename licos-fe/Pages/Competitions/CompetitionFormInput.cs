using System.ComponentModel.DataAnnotations;
using licos_fe.Competitions.Models;
using licos_fe.Utilities;

namespace licos_fe.Pages.Competitions;

public sealed class CompetitionFormInput : IValidatableObject
{
    [Display(Name = "Mã cuộc thi")]
    [Required(ErrorMessage = "Vui lòng nhập mã cuộc thi.")]
    [MaxLength(40, ErrorMessage = "Mã cuộc thi không được vượt quá 40 ký tự.")]
    public string CompetitionCode { get; set; } = string.Empty;

    public string? VersionToken { get; set; }

    [Display(Name = "Múi giờ")]
    public string TimeZoneId { get; set; } = "UTC";

    [Display(Name = "Tiêu đề")]
    [Required(ErrorMessage = "Vui lòng nhập tiêu đề cuộc thi.")]
    [MaxLength(200, ErrorMessage = "Tiêu đề không được vượt quá 200 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Tóm tắt")]
    [MaxLength(1000, ErrorMessage = "Tóm tắt không được vượt quá 1000 ký tự.")]
    public string? Summary { get; set; }

    [Display(Name = "Mô tả chi tiết")]
    public string? Description { get; set; }

    [Display(Name = "Thể lệ")]
    public string? RulesText { get; set; }

    [Display(Name = "Đường dẫn Drive nộp bài")]
    public string SubmissionDriveUrl { get; set; } = "https://drive.google.com/";

    [Display(Name = "Ảnh bìa")]
    public Guid? BannerId { get; set; }

    [Display(Name = "Giám khảo ban tổ chức")]
    public List<Guid> OrganizerJudgeUserIds { get; set; } = [];

    [Display(Name = "Hình thức tham gia")]
    [Required(ErrorMessage = "Vui lòng chọn hình thức tham gia.")]
    public string ParticipationModeCode { get; set; } = "INDIVIDUAL";

    [Display(Name = "Cấu hình đánh giá")]
    [Required(ErrorMessage = "Vui lòng chọn hình thức đánh giá.")]
    public string EvaluationModeCode { get; set; } = "ORGANIZER_ONLY";

    [Display(Name = "Nguồn kinh phí")]
    [Required(ErrorMessage = "Vui lòng chọn nguồn kinh phí.")]
    public string FundingSourceCode { get; set; } = "LAB";

    [Display(Name = "Tổng kinh phí (VNĐ)")]
    [Range(0, double.MaxValue, ErrorMessage = "Tổng kinh phí phải lớn hơn hoặc bằng 0.")]
    public decimal TotalBudgetVnd { get; set; }

    [Display(Name = "Trọng số BTC (%)")]
    [Range(0, 100, ErrorMessage = "Trọng số ban tổ chức phải trong khoảng 0-100.")]
    public decimal OrganizerWeightPct { get; set; } = 100m;

    [Display(Name = "Trọng số Bình chọn (%)")]
    [Range(0, 100, ErrorMessage = "Trọng số bình chọn phải trong khoảng 0-100.")]
    public decimal LikeWeightPct { get; set; } = 0m;

    [Display(Name = "Thành viên tối thiểu")]
    [Range(1, byte.MaxValue, ErrorMessage = "Số thành viên tối thiểu phải từ 1 trở lên.")]
    public byte? MinTeamMembers { get; set; }

    [Display(Name = "Thành viên tối đa")]
    [Range(1, byte.MaxValue, ErrorMessage = "Số thành viên tối đa phải từ 1 trở lên.")]
    public byte? MaxTeamMembers { get; set; }

    [Display(Name = "Ngày mở đăng ký")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian mở đăng ký.")]
    public DateTime RegistrationOpenAt { get; set; }

    [Display(Name = "Ngày đóng đăng ký")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian đóng đăng ký.")]
    public DateTime RegistrationCloseAt { get; set; }

    [Display(Name = "Ngày mở nộp bài")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian mở nộp bài.")]
    public DateTime SubmissionOpenAt { get; set; }

    [Display(Name = "Ngày đóng nộp bài")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian đóng nộp bài.")]
    public DateTime SubmissionCloseAt { get; set; }

    [Display(Name = "Ngày mở bình chọn")]
    public DateTime? VotingOpenAt { get; set; }

    [Display(Name = "Ngày đóng bình chọn")]
    public DateTime? VotingCloseAt { get; set; }

    [Display(Name = "Thang điểm & Tiêu chí")]
    public List<ScoringCriterionInput> ScoringCriteria { get; set; } =
    [
        ScoringCriterionInput.CreateDefault(sortOrder: 1)
    ];

    public void InitializeDefaults(string? userTimeZoneId)
    {
        TimeZoneId = string.IsNullOrWhiteSpace(userTimeZoneId) ? "UTC" : userTimeZoneId.Trim();
        if (RegistrationOpenAt != default
            || RegistrationCloseAt != default
            || SubmissionOpenAt != default
            || SubmissionCloseAt != default)
        {
            return;
        }

        var nowInUserTimeZone = TimeZoneDateTimeHelper.ToUserTime(DateTime.UtcNow, TimeZoneId);
        RegistrationOpenAt = nowInUserTimeZone.AddDays(1);
        RegistrationCloseAt = nowInUserTimeZone.AddDays(7);
        SubmissionOpenAt = nowInUserTimeZone.AddDays(8);
        SubmissionCloseAt = nowInUserTimeZone.AddDays(14);
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var participationModeCode = ParticipationModeCode.Trim().ToUpperInvariant();
        var evaluationModeCode = EvaluationModeCode.Trim().ToUpperInvariant();
        var fundingSourceCode = FundingSourceCode.Trim().ToUpperInvariant();

        if (participationModeCode != "INDIVIDUAL" && participationModeCode != "TEAM")
        {
            yield return new ValidationResult(
                "Hình thức tham gia chỉ hợp lệ khi là INDIVIDUAL hoặc TEAM.",
                [nameof(ParticipationModeCode)]);
        }

        if (evaluationModeCode != "ORGANIZER_ONLY" && evaluationModeCode != "LIKE_ONLY" && evaluationModeCode != "WEIGHTED")
        {
            yield return new ValidationResult(
                "Hình thức đánh giá chỉ hợp lệ khi là ORGANIZER_ONLY, LIKE_ONLY hoặc WEIGHTED.",
                [nameof(EvaluationModeCode)]);
        }

        if (fundingSourceCode != "LAB" && fundingSourceCode != "SELF_RAISED")
        {
            yield return new ValidationResult(
                "Nguồn kinh phí chỉ hợp lệ khi là LAB hoặc SELF_RAISED.",
                [nameof(FundingSourceCode)]);
        }

        if (TotalBudgetVnd < 0m)
        {
            yield return new ValidationResult(
                "Tổng kinh phí phải lớn hơn hoặc bằng 0.",
                [nameof(TotalBudgetVnd)]);
        }

        if (participationModeCode == "INDIVIDUAL")
        {
            if (MinTeamMembers.HasValue || MaxTeamMembers.HasValue)
            {
                yield return new ValidationResult(
                    "Khi thi cá nhân, không được nhập số lượng thành viên đội.",
                    [nameof(MinTeamMembers), nameof(MaxTeamMembers)]);
            }
        }
        else if (participationModeCode == "TEAM")
        {
            if (!MinTeamMembers.HasValue || !MaxTeamMembers.HasValue)
            {
                yield return new ValidationResult(
                    "Khi thi theo đội, bắt buộc nhập số thành viên tối thiểu và tối đa.",
                    [nameof(MinTeamMembers), nameof(MaxTeamMembers)]);
            }
            else if (MaxTeamMembers.Value < MinTeamMembers.Value)
            {
                yield return new ValidationResult(
                    "Số thành viên tối đa phải lớn hơn hoặc bằng số thành viên tối thiểu.",
                    [nameof(MinTeamMembers), nameof(MaxTeamMembers)]);
            }
        }

        if (RegistrationOpenAt >= RegistrationCloseAt)
        {
            yield return new ValidationResult(
                "Thời gian mở đăng ký phải sớm hơn thời gian đóng đăng ký.",
                [nameof(RegistrationOpenAt), nameof(RegistrationCloseAt)]);
        }

        if (SubmissionOpenAt >= SubmissionCloseAt)
        {
            yield return new ValidationResult(
                "Thời gian mở nộp bài phải sớm hơn thời gian đóng nộp bài.",
                [nameof(SubmissionOpenAt), nameof(SubmissionCloseAt)]);
        }

        if (SubmissionOpenAt < RegistrationOpenAt)
        {
            yield return new ValidationResult(
                "Thời gian mở nộp bài phải cùng hoặc sau thời gian mở đăng ký.",
                [nameof(SubmissionOpenAt), nameof(RegistrationOpenAt)]);
        }

        if (VotingOpenAt.HasValue != VotingCloseAt.HasValue)
        {
            yield return new ValidationResult(
                "Cần nhập đồng thời cả thời gian mở và đóng bình chọn, hoặc để trống cả hai.",
                [nameof(VotingOpenAt), nameof(VotingCloseAt)]);
        }
        else if (VotingOpenAt.HasValue && VotingCloseAt.HasValue && VotingOpenAt.Value > VotingCloseAt.Value)
        {
            yield return new ValidationResult(
                "Thời gian mở bình chọn phải sớm hơn hoặc bằng thời gian đóng bình chọn.",
                [nameof(VotingOpenAt), nameof(VotingCloseAt)]);
        }

        if (VotingOpenAt.HasValue && VotingOpenAt.Value < SubmissionCloseAt)
        {
            yield return new ValidationResult(
                "Thời gian mở bình chọn phải cùng hoặc sau thời gian đóng nộp bài.",
                [nameof(VotingOpenAt), nameof(SubmissionCloseAt)]);
        }

        if (evaluationModeCode == "ORGANIZER_ONLY")
        {
            if (VotingOpenAt.HasValue || VotingCloseAt.HasValue)
            {
                yield return new ValidationResult(
                    "Với ORGANIZER_ONLY, thời gian bình chọn phải để trống.",
                    [nameof(VotingOpenAt), nameof(VotingCloseAt)]);
            }
        }
        else if (evaluationModeCode == "LIKE_ONLY" || evaluationModeCode == "WEIGHTED")
        {
            if (!VotingOpenAt.HasValue || !VotingCloseAt.HasValue)
            {
                yield return new ValidationResult(
                    "Với LIKE_ONLY/WEIGHTED, bắt buộc nhập đủ thời gian mở và đóng bình chọn.",
                    [nameof(VotingOpenAt), nameof(VotingCloseAt)]);
            }
        }

        if (evaluationModeCode == "ORGANIZER_ONLY")
        {
            if (OrganizerWeightPct != 100m || LikeWeightPct != 0m)
            {
                yield return new ValidationResult(
                    "Với ORGANIZER_ONLY, trọng số ban tổ chức phải là 100 và bình chọn phải là 0.",
                    [nameof(OrganizerWeightPct), nameof(LikeWeightPct)]);
            }
        }
        else if (evaluationModeCode == "LIKE_ONLY")
        {
            if (OrganizerWeightPct != 0m || LikeWeightPct != 100m)
            {
                yield return new ValidationResult(
                    "Với LIKE_ONLY, trọng số ban tổ chức phải là 0 và bình chọn phải là 100.",
                    [nameof(OrganizerWeightPct), nameof(LikeWeightPct)]);
            }
        }
        else if (evaluationModeCode == "WEIGHTED")
        {
            if (OrganizerWeightPct <= 0m || LikeWeightPct <= 0m || OrganizerWeightPct + LikeWeightPct != 100m)
            {
                yield return new ValidationResult(
                    "Với WEIGHTED, cả hai trọng số phải lớn hơn 0 và tổng phải bằng 100.",
                    [nameof(OrganizerWeightPct), nameof(LikeWeightPct)]);
            }
        }
    }

    public CompetitionUpsertRequestDto ToRequest()
    {
        var normalizedTimeZoneId = string.IsNullOrWhiteSpace(TimeZoneId) ? "UTC" : TimeZoneId.Trim();

        return new CompetitionUpsertRequestDto
        {
            CompetitionCode = CompetitionCode.Trim(),
            Title = Title.Trim(),
            Summary = TrimToNull(Summary),
            Description = TrimToNull(Description),
            RulesText = TrimToNull(RulesText),
            SubmissionDriveUrl = string.IsNullOrWhiteSpace(SubmissionDriveUrl)
                ? "https://drive.google.com/"
                : SubmissionDriveUrl.Trim(),
            BannerId = BannerId,
            OrganizerJudgeUserIds = (OrganizerJudgeUserIds ?? []).Distinct().ToList(),
            ParticipationModeCode = ParticipationModeCode.Trim().ToUpperInvariant(),
            EvaluationModeCode = EvaluationModeCode.Trim().ToUpperInvariant(),
            FundingSourceCode = FundingSourceCode.Trim().ToUpperInvariant(),
            TotalBudgetVnd = TotalBudgetVnd,
            OrganizerWeightPct = OrganizerWeightPct,
            LikeWeightPct = LikeWeightPct,
            MinTeamMembers = MinTeamMembers,
            MaxTeamMembers = MaxTeamMembers,
            RegistrationOpenAt = TimeZoneDateTimeHelper.ToUtc(RegistrationOpenAt, normalizedTimeZoneId),
            RegistrationCloseAt = TimeZoneDateTimeHelper.ToUtc(RegistrationCloseAt, normalizedTimeZoneId),
            SubmissionOpenAt = TimeZoneDateTimeHelper.ToUtc(SubmissionOpenAt, normalizedTimeZoneId),
            SubmissionCloseAt = TimeZoneDateTimeHelper.ToUtc(SubmissionCloseAt, normalizedTimeZoneId),
            VotingOpenAt = VotingOpenAt.HasValue ? TimeZoneDateTimeHelper.ToUtc(VotingOpenAt.Value, normalizedTimeZoneId) : null,
            VotingCloseAt = VotingCloseAt.HasValue ? TimeZoneDateTimeHelper.ToUtc(VotingCloseAt.Value, normalizedTimeZoneId) : null,
            ExpectedResultsPublishedAt = TimeZoneDateTimeHelper.ToUtc(SubmissionCloseAt, normalizedTimeZoneId),
            AppealReceptionDays = null
        };
    }

    public CompetitionConfigurationUpdateRequestDto ToConfigurationUpdateRequest()
    {
        return new CompetitionConfigurationUpdateRequestDto
        {
            Settings = ToRequest(),
            Criteria = ToScoringCriteriaRequest().Criteria,
            ExpectedVersionToken = VersionToken?.Trim() ?? string.Empty
        };
    }

    public static CompetitionFormInput FromCompetition(CompetitionResponseDto dto, string? userTimeZoneId)
    {
        return FromCompetition(dto, null, userTimeZoneId);
    }

    public static CompetitionFormInput FromCompetition(
        CompetitionResponseDto dto,
        IReadOnlyCollection<ScoringCriterionResponseDto>? criteria,
        string? userTimeZoneId)
    {
        var normalizedTimeZoneId = string.IsNullOrWhiteSpace(userTimeZoneId) ? "UTC" : userTimeZoneId.Trim();
        var scoringCriteria = criteria?
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CriterionCode)
            .Select(x => new ScoringCriterionInput
            {
                CriterionCode = x.CriterionCode,
                CriterionName = x.CriterionName,
                Description = x.Description,
                MaxScore = x.MaxScore,
                WeightPct = x.WeightPct,
                SortOrder = x.SortOrder,
                IsActive = x.IsActive
            })
            .ToList() ?? [];

        if (scoringCriteria.Count == 0)
        {
            scoringCriteria.Add(ScoringCriterionInput.CreateDefault(sortOrder: 1));
        }

        return new CompetitionFormInput
        {
            CompetitionCode = dto.CompetitionCode,
            VersionToken = dto.VersionToken,
            Title = dto.Title,
            Summary = dto.Summary,
            Description = dto.Description,
            RulesText = dto.RulesText,
            SubmissionDriveUrl = dto.SubmissionDriveUrl,
            BannerId = dto.BannerId,
            OrganizerJudgeUserIds = dto.OrganizerJudgeUserIds.ToList(),
            ParticipationModeCode = dto.ParticipationModeCode,
            EvaluationModeCode = dto.EvaluationModeCode,
            FundingSourceCode = dto.FundingSourceCode,
            TotalBudgetVnd = dto.TotalBudgetVnd,
            TimeZoneId = normalizedTimeZoneId,
            OrganizerWeightPct = dto.OrganizerWeightPct,
            LikeWeightPct = dto.LikeWeightPct,
            MinTeamMembers = dto.MinTeamMembers,
            MaxTeamMembers = dto.MaxTeamMembers,
            RegistrationOpenAt = TimeZoneDateTimeHelper.ToUserTime(dto.RegistrationOpenAt, normalizedTimeZoneId),
            RegistrationCloseAt = TimeZoneDateTimeHelper.ToUserTime(dto.RegistrationCloseAt, normalizedTimeZoneId),
            SubmissionOpenAt = TimeZoneDateTimeHelper.ToUserTime(dto.SubmissionOpenAt, normalizedTimeZoneId),
            SubmissionCloseAt = TimeZoneDateTimeHelper.ToUserTime(dto.SubmissionCloseAt, normalizedTimeZoneId),
            VotingOpenAt = dto.VotingOpenAt.HasValue ? TimeZoneDateTimeHelper.ToUserTime(dto.VotingOpenAt.Value, normalizedTimeZoneId) : null,
            VotingCloseAt = dto.VotingCloseAt.HasValue ? TimeZoneDateTimeHelper.ToUserTime(dto.VotingCloseAt.Value, normalizedTimeZoneId) : null,
            ScoringCriteria = scoringCriteria
        };
    }

    public ScoringCriteriaReplaceRequestDto ToScoringCriteriaRequest()
    {
        var payload = ScoringCriteria
            .Select((item, index) => new { Item = item, Index = index })
            .Where(x => !IsEmptyCriterionRow(x.Item))
            .Select(x => new ScoringCriterionUpsertRequestDto
            {
                CriterionCode = x.Item.CriterionCode.Trim(),
                CriterionName = x.Item.CriterionName.Trim(),
                Description = TrimToNull(x.Item.Description),
                MaxScore = x.Item.MaxScore,
                WeightPct = x.Item.WeightPct,
                SortOrder = x.Item.SortOrder > 0 ? x.Item.SortOrder : x.Index + 1,
                IsActive = x.Item.IsActive
            })
            .ToList();

        return new ScoringCriteriaReplaceRequestDto
        {
            Criteria = payload
        };
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool IsEmptyCriterionRow(ScoringCriterionInput row)
    {
        return string.IsNullOrWhiteSpace(row.CriterionCode)
            && string.IsNullOrWhiteSpace(row.CriterionName)
            && string.IsNullOrWhiteSpace(row.Description)
            && row.MaxScore <= 0
            && row.WeightPct <= 0;
    }
}

public sealed class ScoringCriterionInput
{
    [Display(Name = "Mã tiêu chí")]
    public string CriterionCode { get; set; } = string.Empty;

    [Display(Name = "Tên tiêu chí")]
    public string CriterionName { get; set; } = string.Empty;

    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Điểm tối đa")]
    public decimal MaxScore { get; set; }

    [Display(Name = "Trọng số (%)")]
    public decimal WeightPct { get; set; }

    [Display(Name = "Thứ tự")]
    public int SortOrder { get; set; }

    [Display(Name = "Kích hoạt")]
    public bool IsActive { get; set; } = true;

    public static ScoringCriterionInput CreateDefault(int sortOrder)
    {
        return new ScoringCriterionInput
        {
            CriterionCode = $"CRITERION_{sortOrder}",
            CriterionName = $"Tiêu chí {sortOrder}",
            Description = null,
            MaxScore = 100m,
            WeightPct = sortOrder == 1 ? 100m : 0m,
            SortOrder = sortOrder,
            IsActive = true
        };
    }
}
