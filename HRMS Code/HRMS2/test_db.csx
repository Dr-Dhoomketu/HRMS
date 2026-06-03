using System;
using System.Data.SqlClient;

string connStr = "Server=localhost,1433;Database=HRMS_DB;User Id=sa;Password=Your_password123;TrustServerCertificate=True;";
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using (var cmd = new SqlCommand("SELECT PageName, PageURL FROM Pages WHERE PageName LIKE '%Expense%' OR PageName LIKE '%Countr%' OR PageName LIKE '%Contact%'", conn))
    {
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                Console.WriteLine($"{reader["PageName"]} -> {reader["PageURL"]}");
            }
        }
    }
}
