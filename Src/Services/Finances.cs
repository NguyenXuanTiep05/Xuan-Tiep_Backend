


using MySqlConnector;
using XuanTiepApi.Src.Models.Finances;

namespace XuanTiepApi.Src.Services;



public static class Finances
{

    public async static Task<FinanceSummaryResponseDto?> FinanceSummaryAsync(string connectionStr, Guid userId, DateOnly dateFrom, DateOnly dateTo)
    {
        using var connection = new MySqlConnection(connectionStr);
        await connection.OpenAsync();

        using var command = new MySqlCommand("""
			    SELECT
			        user_id,
			        currency,
			        SUM(income) AS total_income,
			        SUM(expense) AS total_expenses,
			        SUM(income) + SUM(expense) AS net
			    FROM (
			        SELECT user_id, currency, value AS income, 0 AS expense
			        FROM finance_income
			        WHERE user_id = @id
			          AND date_ >= @dateFrom
			          AND date_ < @dateTo + INTERVAL 1 DAY
			        UNION ALL
			        SELECT user_id, currency, 0, value
			        FROM finance_expenses
			        WHERE user_id = @id
			          AND date_ >= @dateFrom
			          AND date_ < @dateTo + INTERVAL 1 DAY
			    ) records
			    GROUP BY user_id, currency
			    """, connection);
		command.Parameters.AddWithValue("@id", userId);
        command.Parameters.AddWithValue("@dateFrom", dateFrom);
        command.Parameters.AddWithValue("@dateTo", dateTo);
        var results = new List<FinanceSummaryResponseDto>();

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new FinanceSummaryResponseDto
            {
                UserId = reader.GetGuid("user_id"),
                Currency = reader.GetString("currency"),
                TotalIncome = reader.GetDouble("total_income"),
				TotalExpenses = reader.GetDouble("total_expenses"),
				Net = reader.GetDouble("net")
			});
		}

		if (results.Count < 1) return null;

		return results[0];
	}

    public async static Task<List<FinanceRecordResponseDto>?> FinanceIncomeAsync(string connectionStr, Guid userId, DateOnly dateFrom, DateOnly dateTo)
    {
        using var connection = new MySqlConnection(connectionStr);
        await connection.OpenAsync();

        using var command = new MySqlCommand("""
				SELECT id, value, currency, description, date_ FROM finance_income
				WHERE date_ >= @dateFrom  AND date_ < @dateTo + INTERVAL 1 DAY
				AND user_id = @userId
				ORDER BY date_ DESC;
		""", connection);

		command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@dateFrom", dateFrom);
        command.Parameters.AddWithValue("@dateTo", dateTo);

        using var reader = await command.ExecuteReaderAsync();
        var results = new List<FinanceRecordResponseDto>();

        while (await reader.ReadAsync())
        {
            results.Add(new FinanceRecordResponseDto
            {
				RecordId = reader.GetGuid("id"),
				Value = reader.GetDecimal("value"),
				Currency = reader.GetString("currency"),
				Description = reader.GetString("description"),
				Date = reader.GetDateTime("date_"),
				Type = "income"
			});
		}

		if (results.Count < 1) return null;

		return results;

	}
    public async static Task<List<FinanceRecordResponseDto>?> FinanceExpensesAsync(string connectionStr, Guid userId, DateOnly dateFrom, DateOnly dateTo)
    {
        using var connection = new MySqlConnection(connectionStr);
        await connection.OpenAsync();

        using var command = new MySqlCommand("""
				SELECT id, value, currency, description, date_ FROM finance_expenses
				WHERE date_ >= @dateFrom  AND date_ < @dateTo + INTERVAL 1 DAY
				AND user_id = @userId
				ORDER BY date_ DESC;
		""", connection);

		command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@dateFrom", dateFrom);
        command.Parameters.AddWithValue("@dateTo", dateTo);

        using var reader = await command.ExecuteReaderAsync();
        var results = new List<FinanceRecordResponseDto>();

        while (await reader.ReadAsync())
        {
            results.Add(new FinanceRecordResponseDto
            {
				RecordId = reader.GetGuid("id"),
				Value = reader.GetDecimal("value"),
				Currency = reader.GetString("currency"),
				Description = reader.GetString("description"),
				Date = reader.GetDateTime("date_"),
				Type = "expense"
			});
		}

		if (results.Count < 1) return null;

		return results;

	}


    public static async Task<FinanceOverviewResponseDto?> FinanceOverviewAsync(string connection, Guid userId, DateOnly dateFrom, DateOnly dateTo)
    {
        var income = await FinanceIncomeAsync(connection, userId, dateFrom, dateTo);
        var expenses = await FinanceExpensesAsync(connection, userId, dateFrom, dateTo);
        var summary = await FinanceSummaryAsync(connection, userId, dateFrom, dateTo);
        if (summary == null) return null;

        var results = new FinanceOverviewResponseDto
        {
            Income = income,
            Expenses = expenses,
            Summary = summary
        };

        return results;
    }



    public static async Task<Guid> CreateFinanceIncome(string connectionStr, Guid userId, CreateFinanceRecordDto incomeRequest)
    {
        using var connection = new MySqlConnection(connectionStr);
        await connection.OpenAsync();
        using var command = new MySqlCommand("""
					INSERT INTO finance_income (value, currency, description, date_, user_id)
					VALUES (@value, "CZK", @description, NOW(), @user_id)
					RETURNING id;
					""", connection);
		command.Parameters.AddWithValue("@value", incomeRequest.Value);
		command.Parameters.AddWithValue("@description", incomeRequest.Description);
		command.Parameters.AddWithValue("@user_id", userId);

		return Guid.Parse((await command.ExecuteScalarAsync())!.ToString()!);
	}
	public static async Task<Guid> CreateFinanceExpense(string connectionStr, Guid userId, CreateFinanceRecordDto incomeRequest)
    {
        using var connection = new MySqlConnection(connectionStr);
        await connection.OpenAsync();
        using var command = new MySqlCommand("""
                    INSERT INTO finance_expenses (value, currency, description, date_, user_id)
                    VALUES (@value, "CZK", @description, NOW(), @user_id)
                    RETURNING id;
                    """, connection);
        command.Parameters.AddWithValue("@value", incomeRequest.Value);
        command.Parameters.AddWithValue("@description", incomeRequest.Description);
        command.Parameters.AddWithValue("@user_id", userId);

        return Guid.Parse((await command.ExecuteScalarAsync())!.ToString()!);
    }


	public static async Task DeleteFinanceRecord(string connectionStr, Guid userId, DeleteFinanceRecordDto deleteRequest)
	{
		using var connection = new MySqlConnection(connectionStr);
		await connection.OpenAsync();
	    string table = deleteRequest.Type switch
	    {
	        "income" => "finance_income",
	        "expense" => "finance_expenses",
	        _ => throw new ArgumentException("This is not a valid record type.")
	    };
		using var command = new MySqlCommand($"""
					Delete FROM {table} where id = @record AND user_id = @user_id;
					""", connection);
		command.Parameters.AddWithValue("@user_id", userId);
		command.Parameters.AddWithValue("@record", deleteRequest.Id);


		await command.ExecuteNonQueryAsync();
	}



}



