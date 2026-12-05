namespace XuanTiepApi.Src.Models.Finances;

public record FinanceCategoryResponseDto
{
	public required string Category { get; set; }
	public required string Type { get; set; }
}
