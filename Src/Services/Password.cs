using MySqlConnector;

using XuanTiepApi.Src.Models;


namespace XuanTiepApi.Src.Services;

public static class Password
{
    private static string _connectionString = "";
    private static readonly string _dummyHash = BCrypt.Net.BCrypt.HashPassword("dummy");
    public static void SetConn(string conn) { _connectionString = conn; }
    public static bool Compare(LoginRequest lgr, out Guid? id, out string? role)
    {
        using var connection = new MySqlConnection(_connectionString);
        connection.Open();
        var command = new MySqlCommand("Select password, id, role from users where username = @username and is_active = 1", connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar).Value = lgr.Username.ToLower();
        using MySqlDataReader reader = command.ExecuteReader();
        if (reader.Read())
        {
            string storedHash = reader.GetString("password");

            bool isValid = BCrypt.Net.BCrypt.Verify(lgr.Password, storedHash);
            id = reader.GetGuid("id");
            role = reader.GetString("role");
            return isValid;

        }
        BCrypt.Net.BCrypt.Verify(lgr.Password, _dummyHash);
        id = null;
        role = null;
        return false;
    }
}
