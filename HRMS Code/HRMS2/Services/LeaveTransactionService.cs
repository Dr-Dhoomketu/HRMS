using HRMS2.Data;
using HRMS2.Models;

namespace HRMS2.Services
{
    public class LeaveTransactionService
    {
        private readonly HRMSDbContext _db;

        public LeaveTransactionService(HRMSDbContext db)
        {
            _db = db;
        }

        public async Task AddTransaction(
            int employeeId,
            int leaveDetailId,
            decimal previousBalance,
            decimal creditAmount,
            decimal debitAmount,
            decimal newBalance,
            string transactionType,
            string remarks
            )
        {
            var transaction = new LeaveBalanceTransaction
            {
                EmployeeId = employeeId,
                LeaveDetailId = leaveDetailId,
                PreviousBalance = previousBalance,
                CreditAmount = creditAmount,
                DeditAmount = debitAmount,
                NewBalance = newBalance,
                CreditDate = DateTime.Now,
                CreditType = transactionType,
                Remarks = remarks
               
            };

            _db.LeaveBalanceTransactions.Add(transaction);

            await _db.SaveChangesAsync();
        }
    }
}