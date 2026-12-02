namespace XuanTiepApi.Src.Models.Finances;


public class FinanceRequest
{
    public DateOnly DateFrom { get; set; } = MonthStart();
    public DateOnly DateTo { get; set; } = MonthStart().AddMonths(1).AddDays(-1);

    private static DateOnly MonthStart()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return new DateOnly(today.Year, today.Month, 1);
    }
}