using HRMS2.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace HRMS2.Data
{
    public class ClientDbContext : DbContext
    {
        public ClientDbContext(DbContextOptions<ClientDbContext> options)
            : base(options) { }

        // VIEW
        public DbSet<AEmployeeAttendanceAgro> A_EmployeeAttendance_AGRO { get; set; }
        public DbSet<EmployeeShiftSync> EmployeeShiftSync { get; set; }
        public DbSet<Attendancerowpunch> Attendancerowpunch { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder
                .Entity<AEmployeeAttendanceAgro>()
                .HasNoKey() // IMPORTANT: because this is a VIEW
                .ToView("A_EmployeeAttendance_AGRO", "dbo");
        }
    }
}
