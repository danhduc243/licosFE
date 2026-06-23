namespace licos_fe.Competitions.Models;

public sealed class PrizeRewardDto
{
    public Guid PrizeRewardId { get; init; }
    public string RewardName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public Guid? ImageId { get; init; }
    public string? ImageUrl { get; init; }
    public decimal Value { get; init; }
}

public sealed class PrizeDto
{
    public Guid PrizeId { get; init; }
    public Guid CompetitionId { get; init; }
    public string PrizeName { get; init; } = string.Empty;
    public string? PrizeDescription { get; init; }
    public decimal? MonetaryValue { get; init; }
    public Guid? CertificateTemplateId { get; init; }
    public string? CertificateTemplateImageUrl { get; init; }
    public int? RankFrom { get; init; }
    public int? RankTo { get; init; }
    public List<PrizeRewardDto> Rewards { get; init; } = [];
}

public sealed class CreatePrizeRewardDto
{
    public string RewardName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public Guid? ImageId { get; init; }
    public decimal Value { get; init; }
}

public sealed class CreatePrizeDto
{
    public Guid CompetitionId { get; init; }
    public string PrizeName { get; init; } = string.Empty;
    public string? PrizeDescription { get; init; }
    public decimal? MonetaryValue { get; init; }
    public Guid? CertificateTemplateId { get; init; }
    public int? RankFrom { get; init; }
    public int? RankTo { get; init; }
    public List<CreatePrizeRewardDto> Rewards { get; init; } = [];
}

public sealed class UpdatePrizeDto
{
    public string PrizeName { get; init; } = string.Empty;
    public string? PrizeDescription { get; init; }
    public decimal? MonetaryValue { get; init; }
    public Guid? CertificateTemplateId { get; init; }
    public int? RankFrom { get; init; }
    public int? RankTo { get; init; }
    public List<CreatePrizeRewardDto> Rewards { get; init; } = [];
}

public class BaseResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}
