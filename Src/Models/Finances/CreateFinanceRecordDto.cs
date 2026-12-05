namespace XuanTiepApi.Src.Models.Finances;


public record CreateFinanceRecordDto
{
	public decimal Value { get; set; }
	public string Description { get; set; } = "None";
	public required string Category { get; set; }
}