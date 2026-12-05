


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
				SELECT i.id, i.value, i.currency, i.description, i.date_, c.category
				FROM finance_income i
				LEFT JOIN finance_categories c ON c.id = i.category_id
				WHERE i.date_ >= @dateFrom  AND i.date_ < @dateTo + INTERVAL 1 DAY
				AND i.user_id = @userId
				ORDER BY i.date_ DESC;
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
				Type = "income",
				Category = reader["category"] as string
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
				SELECT e.id, e.value, e.currency, e.description, e.date_, c.category
				FROM finance_expenses e
				LEFT JOIN finance_categories c ON c.id = e.category_id
				WHERE e.date_ >= @dateFrom  AND e.date_ < @dateTo + INTERVAL 1 DAY
				AND e.user_id = @userId
				ORDER BY e.date_ DESC;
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
				Type = "expense",
				Category = reader["category"] as string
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
					INSERT INTO finance_income (value, currency, description, date_, user_id, category_id)
					SELECT @value, "CZK", @description, NOW(), @user_id, id
					FROM finance_categories
					WHERE category = @category AND type = 'income'
					LIMIT 1
					RETURNING id;
					""", connection);
		command.Parameters.AddWithValue("@value", incomeRequest.Value);
		command.Parameters.AddWithValue("@description", incomeRequest.Description);
		command.Parameters.AddWithValue("@user_id", userId);
		command.Parameters.AddWithValue("@category", incomeRequest.Category);

		var newId = await command.ExecuteScalarAsync();
		if (newId == null)
		{
			throw new ArgumentException("This is not a valid category.");
		}
		return Guid.Parse(newId.ToString()!);
	}
	public static async Task<Guid> CreateFinanceExpense(string connectionStr, Guid userId, CreateFinanceRecordDto incomeRequest)
    {
        using var connection = new MySqlConnection(connectionStr);
        await connection.OpenAsync();
        using var command = new MySqlCommand("""
                    INSERT INTO finance_expenses (value, currency, description, date_, user_id, category_id)
                    SELECT @value, "CZK", @description, NOW(), @user_id, id
                    FROM finance_categories
                    WHERE category = @category AND type = 'expense'
                    LIMIT 1
                    RETURNING id;
                    """, connection);
        command.Parameters.AddWithValue("@value", incomeRequest.Value);
        command.Parameters.AddWithValue("@description", incomeRequest.Description);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@category", incomeRequest.Category);

        var newId = await command.ExecuteScalarAsync();
        if (newId == null)
        {
            throw new ArgumentException("This is not a valid category.");
        }
        return Guid.Parse(newId.ToString()!);
    }

    public static async Task<List<FinanceCategoryResponseDto>> FinanceCategoriesAsync(string connectionStr)
    {
        using var connection = new MySqlConnection(connectionStr);
        await connection.OpenAsync();
        using var command = new MySqlCommand("""
            SELECT category, type
            FROM finance_categories
            ORDER BY type, category;
            """, connection);

        using var reader = await command.ExecuteReaderAsync();
        var results = new List<FinanceCategoryResponseDto>();

        while (await reader.ReadAsync())
        {
            results.Add(new FinanceCategoryResponseDto
            {
                Category = reader.GetString("category"),
                Type = reader.GetString("type")
            });
        }

        return results;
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



