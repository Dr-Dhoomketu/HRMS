using System.Data;
using HRMS2.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Services
{
    public class NumberSeriesCodeGeneratorService
    {
        private readonly HRMSDbContext _context;

        public NumberSeriesCodeGeneratorService(HRMSDbContext context)
        {
            _context = context;
        }

        // ---- SP #1 (READ ONLY - DO NOT UPDATE) ----
        public async Task<(bool Success, string Code, int NumberSeriesId, string Error)> GetNextCodeReadOnlyAsync(int companyId, int locationId, string fieldName, DateTime documentDate)
        {
            try
            {
                var fy = GetFinancialYear(documentDate);

                var pCompany = new SqlParameter("@CompanyId", companyId);
                var pLocation = new SqlParameter("@LocationId", locationId);
                var pField = new SqlParameter("@FieldName", fieldName);
                var pFy = new SqlParameter("@FinancialYear", fy);

                var pOut = new SqlParameter("@NextCode", SqlDbType.NVarChar, 200)
                { Direction = ParameterDirection.Output };

                var pId = new SqlParameter("@NumberSeriesId", SqlDbType.Int)
                { Direction = ParameterDirection.Output };

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC dbo.usp_GetNextCode_ReadOnly @CompanyId, @LocationId, @FieldName, @FinancialYear, @NextCode OUTPUT, @NumberSeriesId OUTPUT",
                    pCompany, pLocation, pField, pFy, pOut, pId
                );

                return (true, pOut.Value?.ToString() ?? "", pId.Value != DBNull.Value ? (int)pId.Value : 0, "");
            }
            catch (Exception ex)
            {
                // Return SQL error message
                return (false, "", 0, ex.Message);
            }
        }


        // ---- SP #2 (UPDATE ONLY) ----
        public async Task<(bool Success, string Error)> UpdateNumberSeriesSequenceAsync(int numberSeriesId, string? generatedCode)
        {
            try
            {
                if (numberSeriesId <= 0)
                {
                    return (false, "Invalid NumberSeriesId");
                }
                var pId = new SqlParameter("@NumberSeriesId", numberSeriesId);
                var pGeneratedCode = new SqlParameter("@GeneratedCode", generatedCode ?? (object)DBNull.Value);

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC dbo.usp_UpdateNextSeqNo @NumberSeriesId, @GeneratedCode",
                    pId, pGeneratedCode
                );

                return (true, "");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        private static int GetFinancialYear(DateTime date)
        {
            return date.Month >= 4 ? date.Year : date.Year - 1;
        }
    }
}
