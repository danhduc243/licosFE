using System.ComponentModel.DataAnnotations;
using licos_fe.Competitions.Models;
using licos_fe.Utilities;

namespace licos_fe.Pages.V2.Competitions;

public sealed class CompetitionOrgV2FormInput : IValidatableObject
{
    [Display(Name = "Mã cuộc thi")]
    [Required(ErrorMessage = "Vui lòng nhập mã cuộc thi.")]
    [MaxLength(40, ErrorMessage = "Mã cuộc thi không được vượt quá 40 ký tự.")]
    public string CompetitionCode { get; set; } = string.Empty;

    public string? VersionToken { get; set; }

    [Display(Name = "Múi giờ")]
    public string TimeZoneId { get; set; } = "UTC";

    [Display(Name = "Tên cuộc thi")]
    [Required(ErrorMessage = "Vui lòng nhập tên cuộc thi.")]
    [MaxLength(200, ErrorMessage = "Tên cuộc thi không được vượt quá 200 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Mô tả ngắn")]
    [MaxLength(1000, ErrorMessage = "Mô tả ngắn không được vượt quá 1000 ký tự.")]
    public string? Summary { get; set; }

    [Display(Name = "Mô tả chi tiết")]
    public string? Description { get; set; }

    [Display(Name = "Quy định bổ sung")]
    public string? RulesText { get; set; }

    [Display(Name = "Liên kết nộp bài")]
    [Required(ErrorMessage = "Vui lòng nhập liên kết nộp bài.")]
    [MaxLength(1000, ErrorMessage = "Liên kết nộp bài không được vượt quá 1000 ký tự.")]
    public string SubmissionDriveUrl { get; set; } = string.Empty;

    [Display(Name = "Banner")]
    public Guid? BannerId { get; set; }

    [Display(Name = "Ban giám khảo tổ chức")]
    public List<Guid> OrganizerJudgeUserIds { get; set; } = [];

    [Display(Name = "Hình thức tham gia")]
    [Required(ErrorMessage = "Vui lòng chọn hình thức tham gia.")]
    public string ParticipationModeCode { get; set; } = "INDIVIDUAL";

    [Display(Name = "Chế độ chấm điểm")]
    [Required(ErrorMessage = "Vui lòng chọn chế độ chấm điểm.")]
    public string EvaluationModeCode { get; set; } = "ORGANIZER_ONLY";

    [Display(Name = "Nguồn tài trợ")]
    [Required(ErrorMessage = "Vui lòng chọn nguồn tài trợ.")]
    public string FundingSourceCode { get; set; } = "LAB";

    [Display(Name = "Tổng ngân sách (VND)")]
    [Range(0, double.MaxValue, ErrorMessage = "Tổng ngân sách phải lớn hơn hoặc bằng 0.")]
    public decimal TotalBudgetVnd { get; set; }

    [Display(Name = "Trọng số Organizer (%)")]
    [Range(0, 100, ErrorMessage = "Trọng số Organizer phải nằm trong khoảng 0-100.")]
    public decimal OrganizerWeightPct { get; set; } = 100m;

    [Display(Name = "Trọng số Like (%)")]
    [Range(0, 100, ErrorMessage = "Trọng số Like phải nằm trong khoảng 0-100.")]
    public decimal LikeWeightPct { get; set; } = 0m;

    [Display(Name = "Số thành viên tối thiểu mỗi đội")]
    [Range(1, byte.MaxValue, ErrorMessage = "Số thành viên tối thiểu/team phải lớn hơn hoặc bằng 1.")]
    public byte? MinTeamMembers { get; set; }

    [Display(Name = "Số thành viên tối đa mỗi đội")]
    [Range(1, byte.MaxValue, ErrorMessage = "Số thành viên tối đa/team phải lớn hơn hoặc bằng 1.")]
    public byte? MaxTeamMembers { get; set; }

    [Display(Name = "Số đội tối đa")]
    [Range(1, int.MaxValue, ErrorMessage = "Số đội tối đa phải lớn hơn hoặc bằng 1.")]
    public int? MaxTeams { get; set; }

    [Display(Name = "Mở đăng ký")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian mở đăng ký.")]
    public DateTime RegistrationOpenAt { get; set; }

    [Display(Name = "Đóng đăng ký")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian đóng đăng ký.")]
    public DateTime RegistrationCloseAt { get; set; }

    [Display(Name = "Mở nộp bài")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian mở nộp bài.")]
    public DateTime SubmissionOpenAt { get; set; }

    [Display(Name = "Đóng nộp bài")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian đóng nộp bài.")]
    public DateTime SubmissionCloseAt { get; set; }

    [Display(Name = "Mở bình chọn")]
    public DateTime? VotingOpenAt { get; set; }

    [Display(Name = "Đóng bình chọn")]
    public DateTime? VotingCloseAt { get; set; }

    [Display(Name = "Thời gian dự kiến công bố kết quả")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian dự kiến công bố kết quả.")]
    public DateTime ExpectedResultsPublishedAt { get; set; }

    [Display(Name = "Số ngày tiếp nhận khiếu nại")]
    [Required(ErrorMessage = "Vui lòng nhập số ngày tiếp nhận khiếu nại.")]
    [Range(1, int.MaxValue, ErrorMessage = "Số ngày tiếp nhận khiếu nại phải là số dương.")]
    public int? AppealReceptionDays { get; set; }

    public List<ScoringCriterionV2Input> ScoringCriteria { get; set; } =
    [
        ScoringCriterionV2Input.CreateDefault(sortOrder: 1)
    ];

    public void InitializeDefaults(string? userTimeZoneId)
    {
        TimeZoneId = string.IsNullOrWhiteSpace(userTimeZoneId) ? "UTC" : userTimeZoneId.Trim();
        var hasAnyCoreTimelineValue = RegistrationOpenAt != default
            || RegistrationCloseAt != default
            || SubmissionOpenAt != default
            || SubmissionCloseAt != default;

        if (!hasAnyCoreTimelineValue)
        {
            var nowInUserTimeZone = TimeZoneDateTimeHelper.ToUserTime(DateTime.UtcNow, TimeZoneId);
            RegistrationOpenAt = nowInUserTimeZone.AddDays(1);
            RegistrationCloseAt = nowInUserTimeZone.AddDays(7);
            SubmissionOpenAt = nowInUserTimeZone.AddDays(8);
            SubmissionCloseAt = nowInUserTimeZone.AddDays(14);
        }

        if (ExpectedResultsPublishedAt == default && SubmissionCloseAt != default)
        {
            ExpectedResultsPublishedAt = SubmissionCloseAt.AddDays(1);
        }
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var participationModeCode = ParticipationModeCode.Trim().ToUpperInvariant();
        var evaluationModeCode = EvaluationModeCode.Trim().ToUpperInvariant();
        var fundingSourceCode = FundingSourceCode.Trim().ToUpperInvariant();

        if (participationModeCode != "INDIVIDUAL" && participationModeCode != "TEAM")
        {
            yield return new ValidationResult(
                "Hình thức tham gia chỉ chấp nhận giá trị INDIVIDUAL hoặc TEAM.",
                [nameof(ParticipationModeCode)]);
        }

        if (evaluationModeCode != "ORGANIZER_ONLY" && evaluationModeCode != "LIKE_ONLY" && evaluationModeCode != "WEIGHTED")
        {
            yield return new ValidationResult(
                "Chế độ chấm điểm chỉ chấp nhận ORGANIZER_ONLY, LIKE_ONLY hoặc WEIGHTED.",
                [nameof(EvaluationModeCode)]);
        }

        if (fundingSourceCode != "LAB" && fundingSourceCode != "SELF_RAISED")
        {
            yield return new ValidationResult(
                "Nguồn tài trợ chỉ chấp nhận LAB hoặc SELF_RAISED.",
                [nameof(FundingSourceCode)]);
        }

        if (!Uri.TryCreate(SubmissionDriveUrl?.Trim(), UriKind.Absolute, out var driveUri)
            || !string.Equals(driveUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "Liên kết nộp bài phải là URL HTTPS hợp lệ.",
                [nameof(SubmissionDriveUrl)]);
        }

        if (participationModeCode == "INDIVIDUAL")
        {
            if (MinTeamMembers.HasValue || MaxTeamMembers.HasValue || MaxTeams.HasValue)
            {
                yield return new ValidationResult(
                    "Khi hình thức tham gia là cá nhân (INDIVIDUAL), các trường số lượng theo đội phải để trống.",
                    [nameof(MinTeamMembers), nameof(MaxTeamMembers), nameof(MaxTeams)]);
            }
        }
        else if (participationModeCode == "TEAM")
        {
            if (!MinTeamMembers.HasValue || !MaxTeamMembers.HasValue)
            {
                yield return new ValidationResult(
                    "Khi hình thức tham gia là đội nhóm (TEAM), bắt buộc nhập số thành viên tối thiểu và tối đa mỗi đội.",
                    [nameof(MinTeamMembers), nameof(MaxTeamMembers)]);
            }
            else if (MaxTeamMembers.Value < MinTeamMembers.Value)
            {
                yield return new ValidationResult(
                    "Số thành viên tối đa mỗi đội phải lớn hơn hoặc bằng số thành viên tối thiểu mỗi đội.",
                    [nameof(MinTeamMembers), nameof(MaxTeamMembers)]);
            }

            if (MaxTeams.HasValue && MaxTeams.Value <= 0)
            {
                yield return new ValidationResult(
                    "Số đội tối đa phải lớn hơn 0 nếu được nhập.",
                    [nameof(MaxTeams)]);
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
                "Thời gian mở nộp bài phải lớn hơn hoặc bằng thời gian mở đăng ký.",
                [nameof(SubmissionOpenAt), nameof(RegistrationOpenAt)]);
        }

        if (VotingOpenAt.HasValue != VotingCloseAt.HasValue)
        {
            yield return new ValidationResult(
                "Thời gian mở và đóng bình chọn phải cùng có giá trị hoặc cùng để trống.",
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
                "Thời gian mở bình chọn phải lớn hơn hoặc bằng thời gian đóng nộp bài.",
                [nameof(VotingOpenAt), nameof(SubmissionCloseAt)]);
        }

        if (ExpectedResultsPublishedAt < SubmissionCloseAt)
        {
            yield return new ValidationResult(
                "Thời gian dự kiến công bố kết quả phải lớn hơn hoặc bằng thời gian đóng nộp bài.",
                [nameof(ExpectedResultsPublishedAt), nameof(SubmissionCloseAt)]);
        }

        if (VotingCloseAt.HasValue && VotingCloseAt.Value > ExpectedResultsPublishedAt)
        {
            yield return new ValidationResult(
                "Thời gian đóng bình chọn phải nhỏ hơn hoặc bằng thời gian dự kiến công bố kết quả.",
                [nameof(VotingCloseAt), nameof(ExpectedResultsPublishedAt)]);
        }

        if (evaluationModeCode == "ORGANIZER_ONLY")
        {
            if (VotingOpenAt.HasValue || VotingCloseAt.HasValue)
            {
                yield return new ValidationResult(
                    "Khi chế độ chấm điểm là ORGANIZER_ONLY, các trường bình chọn phải để trống.",
                    [nameof(VotingOpenAt), nameof(VotingCloseAt)]);
            }

            if (OrganizerWeightPct != 100m || LikeWeightPct != 0m)
            {
                yield return new ValidationResult(
                    "Với ORGANIZER_ONLY, trọng số ban tổ chức phải bằng 100 và trọng số bình chọn phải bằng 0.",
                    [nameof(OrganizerWeightPct), nameof(LikeWeightPct)]);
            }
        }
        else if (evaluationModeCode == "LIKE_ONLY")
        {
            if (!VotingOpenAt.HasValue || !VotingCloseAt.HasValue)
            {
                yield return new ValidationResult(
                    "Khi chế độ chấm điểm là LIKE_ONLY, bắt buộc nhập thời gian mở và đóng bình chọn.",
                    [nameof(VotingOpenAt), nameof(VotingCloseAt)]);
            }

            if (OrganizerWeightPct != 0m || LikeWeightPct != 100m)
            {
                yield return new ValidationResult(
                    "Với LIKE_ONLY, trọng số ban tổ chức phải bằng 0 và trọng số bình chọn phải bằng 100.",
                    [nameof(OrganizerWeightPct), nameof(LikeWeightPct)]);
            }
        }
        else
        {
            if (!VotingOpenAt.HasValue || !VotingCloseAt.HasValue)
            {
                yield return new ValidationResult(
                    "Khi chế độ chấm điểm là WEIGHTED, bắt buộc nhập thời gian mở và đóng bình chọn.",
                    [nameof(VotingOpenAt), nameof(VotingCloseAt)]);
            }

            if (OrganizerWeightPct <= 0m || LikeWeightPct <= 0m || OrganizerWeightPct + LikeWeightPct != 100m)
            {
                yield return new ValidationResult(
                    "Với WEIGHTED, cả hai trọng số phải lớn hơn 0 và tổng bằng đúng 100.",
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
            SubmissionDriveUrl = SubmissionDriveUrl.Trim(),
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
            MaxTeams = MaxTeams,
            RegistrationOpenAt = TimeZoneDateTimeHelper.ToUtc(RegistrationOpenAt, normalizedTimeZoneId),
            RegistrationCloseAt = TimeZoneDateTimeHelper.ToUtc(RegistrationCloseAt, normalizedTimeZoneId),
            SubmissionOpenAt = TimeZoneDateTimeHelper.ToUtc(SubmissionOpenAt, normalizedTimeZoneId),
            SubmissionCloseAt = TimeZoneDateTimeHelper.ToUtc(SubmissionCloseAt, normalizedTimeZoneId),
            VotingOpenAt = VotingOpenAt.HasValue ? TimeZoneDateTimeHelper.ToUtc(VotingOpenAt.Value, normalizedTimeZoneId) : null,
            VotingCloseAt = VotingCloseAt.HasValue ? TimeZoneDateTimeHelper.ToUtc(VotingCloseAt.Value, normalizedTimeZoneId) : null,
            ExpectedResultsPublishedAt = TimeZoneDateTimeHelper.ToUtc(ExpectedResultsPublishedAt, normalizedTimeZoneId),
            AppealReceptionDays = AppealReceptionDays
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

    public ScoringCriteriaReplaceRequestDto ToScoringCriteriaRequest()
    {
        var evaluationModeCode = NullIfWhiteSpace(EvaluationModeCode)?.ToUpperInvariant() ?? "ORGANIZER_ONLY";
        if (string.Equals(evaluationModeCode, "LIKE_ONLY", StringComparison.OrdinalIgnoreCase))
        {
            return new ScoringCriteriaReplaceRequestDto
            {
                Criteria = []
            };
        }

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

    public static CompetitionOrgV2FormInput FromCompetition(
        CompetitionResponseDto dto,
        IReadOnlyCollection<ScoringCriterionResponseDto>? criteria,
        string? userTimeZoneId)
    {
        var normalizedTimeZoneId = string.IsNullOrWhiteSpace(userTimeZoneId) ? "UTC" : userTimeZoneId.Trim();
        var scoringCriteria = criteria?
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CriterionCode)
            .Select(x => new ScoringCriterionV2Input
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

        var normalizedEvaluationMode = NullIfWhiteSpace(dto.EvaluationModeCode)?.ToUpperInvariant() ?? "ORGANIZER_ONLY";
        if (scoringCriteria.Count == 0 && !string.Equals(normalizedEvaluationMode, "LIKE_ONLY", StringComparison.OrdinalIgnoreCase))
        {
            scoringCriteria.Add(ScoringCriterionV2Input.CreateDefault(sortOrder: 1));
        }

        return new CompetitionOrgV2FormInput
        {
            CompetitionCode = dto.CompetitionCode,
            VersionToken = dto.VersionToken,
            Title = dto.Title,
            Summary = dto.Summary,
            Description = dto.Description,
            RulesText = dto.RulesText,
            SubmissionDriveUrl = dto.SubmissionDriveUrl,
            BannerId = dto.BannerId,
            OrganizerJudgeUserIds = dto.OrganizerJudgeUserIds.Distinct().ToList(),
            ParticipationModeCode = dto.ParticipationModeCode,
            EvaluationModeCode = dto.EvaluationModeCode,
            FundingSourceCode = dto.FundingSourceCode,
            TotalBudgetVnd = dto.TotalBudgetVnd,
            TimeZoneId = normalizedTimeZoneId,
            OrganizerWeightPct = dto.OrganizerWeightPct,
            LikeWeightPct = dto.LikeWeightPct,
            MinTeamMembers = dto.MinTeamMembers,
            MaxTeamMembers = dto.MaxTeamMembers,
            MaxTeams = dto.MaxTeams,
            RegistrationOpenAt = TimeZoneDateTimeHelper.ToUserTime(dto.RegistrationOpenAt, normalizedTimeZoneId),
            RegistrationCloseAt = TimeZoneDateTimeHelper.ToUserTime(dto.RegistrationCloseAt, normalizedTimeZoneId),
            SubmissionOpenAt = TimeZoneDateTimeHelper.ToUserTime(dto.SubmissionOpenAt, normalizedTimeZoneId),
            SubmissionCloseAt = TimeZoneDateTimeHelper.ToUserTime(dto.SubmissionCloseAt, normalizedTimeZoneId),
            VotingOpenAt = dto.VotingOpenAt.HasValue ? TimeZoneDateTimeHelper.ToUserTime(dto.VotingOpenAt.Value, normalizedTimeZoneId) : null,
            VotingCloseAt = dto.VotingCloseAt.HasValue ? TimeZoneDateTimeHelper.ToUserTime(dto.VotingCloseAt.Value, normalizedTimeZoneId) : null,
            ExpectedResultsPublishedAt = TimeZoneDateTimeHelper.ToUserTime(dto.ExpectedResultsPublishedAt, normalizedTimeZoneId),
            AppealReceptionDays = dto.AppealReceptionDays,
            ScoringCriteria = scoringCriteria
        };
    }

    private static bool IsEmptyCriterionRow(ScoringCriterionV2Input row)
    {
        return string.IsNullOrWhiteSpace(row.CriterionCode)
            && string.IsNullOrWhiteSpace(row.CriterionName)
            && string.IsNullOrWhiteSpace(row.Description)
            && row.MaxScore <= 0
            && row.WeightPct <= 0;
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

public sealed class ScoringCriterionV2Input
{
    public string CriterionCode { get; set; } = string.Empty;

    public string CriterionName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal MaxScore { get; set; }

    public decimal WeightPct { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public static ScoringCriterionV2Input CreateDefault(int sortOrder)
    {
        return new ScoringCriterionV2Input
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
