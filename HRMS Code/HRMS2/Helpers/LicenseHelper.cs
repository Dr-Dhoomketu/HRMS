using HRMS2.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Data;
using System.Threading.Tasks;

namespace HRMS2.Helpers
{
    public class LicenseStatus
    {
        public string Status { get; set; }
        public string Message { get; set; }
    }

    public static class LicenseHelper
    {
        public static async Task<LicenseStatus> CheckLicenseStatusAsync(this HRMSDbContext context, int corpId, int compId)
        {
            using (var connection = context.Database.GetDbConnection())
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "CheckLicenseBeforeUserCreate";
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.Add(new SqlParameter("@Corp_ID", corpId));
                    command.Parameters.Add(new SqlParameter("@Comp_ID", compId));

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new LicenseStatus
                            {
                                Status = reader["Status"].ToString(),
                                Message = reader["Message"].ToString()
                            };
                        }
                    }
                }
            }

            return new LicenseStatus { Status = "NO_LICENSE", Message = "License not found." };
        }
    }
}
