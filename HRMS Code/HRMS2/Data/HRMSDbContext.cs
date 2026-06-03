using HRMS2.Models;

using Microsoft.EntityFrameworkCore;

namespace HRMS2.Data
{
    public class HRMSDbContext : DbContext
    {
        public HRMSDbContext(DbContextOptions<HRMSDbContext> options) : base(options)
        {
        }
        public DbSet<MISApprovalHistory> MISApprovalHistory { get; set; }
        public DbSet<EmployeeFaceData> EmployeeFaceData { get; set; }
        public DbSet<LoanEMISkipRequest> LoanEMISkipRequests { get; set; }
        public DbSet<LoanEMIRoster> LoanEMIRosters { get; set; }

        public DbSet<LoanApprovalHistory> LoanApprovalHistories { get; set; }
        public DbSet<EmployeeLoanApplication> EmployeeLoanApplications { get; set; }
        public DbSet<LoanPolicySetup> LoanPolicySetup { get; set; }
        public DbSet<TravelPolicyHeader> TravelPolicyHeader { get; set; }
        public DbSet<TravelPolicyDetail> TravelPolicyDetail { get; set; }

        public DbSet<IDP> IDP { get; set; }

        public DbSet<BehavioralRating> BehavioralRating { get; set; }
        public DbSet<KRAHeader> KRAHeaders { get; set; }
        public DbSet<KRAApprovalHistory> KRAApprovalHistory { get; set; }
        public DbSet<KRAEntry> KRAEntries { get; set; }
        public DbSet<SelfDevelopmentModel> SelfDevelopment { get; set; }
        public DbSet<BehavioralTemplate> BehavioralTemplate { get; set; }
        public DbSet<KRAPeriod> KRAPeriod { get; set; }
        public DbSet<TravelReimbursementApprovalHistory> TravelReimbursementApprovalHistory { get; set; }
        public DbSet<TravelReimbursement> TravelReimbursement { get; set; }

        public DbSet<ExpenseAdvanceApprovalHistory> ExpenseAdvanceApprovalHistory { get; set; }
        public DbSet<ExpenseAdvance> ExpenseAdvance { get; set; }
        public DbSet<TravelPolicy> TravelPolicy { get; set; }
        public DbSet<PayrollMonthlyDetails_Agro> PayrollMonthlyDetails_Agro { get; set; }
        public DbSet<PayrollMonthly_Agro> PayrollMonthly_Agro { get; set; }
        public DbSet<TempAttendanceCalculation> TempAttendanceCalculation { get; set; }
        public DbSet<IntegrationOverTime> IntegrationOverTime { get; set; }
        public DbSet<AttendanceRule> AttendanceRule { get; set; }
        public DbSet<PayrollEmployeeDeduction> PayrollEmployeeDeductions { get; set; }
        public DbSet<PayrollSalaryDetail> PayrollSalaryDetails { get; set; }

        public DbSet<PayrollMonthly> PayrollMonthly { get; set; }

        public DbSet<Notification> Notifications { get; set; }
        public DbSet<LoggedInUserVM> LoggedInUserVM { get; set; }

        public DbSet<EmployeeShift> EmployeeShifts { get; set; }

        public DbSet<SettlementApprovalHistory> SettlementApprovalHistory { get; set; }

        public DbSet<VacationSettlementModel> VacationSettlementModel { get; set; }
        public DbSet<VacationRejoinHistory> VacationRejoinHistory { get; set; }

        public DbSet<VacationRejoin> VacationRejoin { get; set; }
        public DbSet<LeaveBalanceDetail> LeaveBalanceDetails { get; set; }
        public DbSet<PolicyCondition> PolicyConditions { get; set; }
        public DbSet<Attendance> Attendance { get; set; }

        public DbSet<LeaveApprovalHistory> LeaveApprovalHistory { get; set; }
        public DbSet<LeaveApply> LeaveApply { get; set; }
        public DbSet<ApprovalConfiguration> ApprovalConfigurations { get; set; }
        public DbSet<ApprovalRoleDetail> ApprovalRoleDetails { get; set; }
        public DbSet<LeaveBalance> LeaveBalances { get; set; }
        public DbSet<LeaveBalanceTransaction> LeaveBalanceTransactions { get; set; }
        public DbSet<CorporateMaster> CorporateMasters { get; set; }
        public DbSet<CompanyMaster> CompanyMasters { get; set; }
        public DbSet<ArrearTypeMaster> ArrearMastes { get; set; }
        public DbSet<Asset> Assets { get; set; }
        public DbSet<CategoryMaster> CategoryMasters { get; set; }
        public DbSet<ContractorMaster> ContractorMasters { get; set; }
        public DbSet<CurrencyMaster> CurrencyMasters { get; set; }
        public DbSet<DepartmentMaster> DepartmentMasters { get; set; }
        public DbSet<DesignationMaster> DesignationMasters { get; set; }
        public DbSet<DocumentMaster> DocumentMasters { get; set; }
        public DbSet<ExpenseTypeMaster> ExpenseTypeMasters { get; set; }
        public DbSet<FinancialYearMaster> FinancialYearMasters { get; set; }
        public DbSet<GradeMaster> GradeMasters { get; set; }
        public DbSet<HolidayMaster> HolidayMasters { get; set; }
        public DbSet<LeaveMaster> LeaveMasters { get; set; }
        public DbSet<LocationMaster> LocationMasters { get; set; }
        public DbSet<PayrollHead> PayrollHeadMasters { get; set; }
        public DbSet<PayrollConfiguration> PayrollConfigurations { get; set; }
        public DbSet<PayrollCondition> PayrollConditions { get; set; }
        public DbSet<PayrollConditionSet> PayrollConditionSets { get; set; }
        public DbSet<PayrollHeadCategoryBind> PayrollHeadCategoryBinds { get; set; }
        public DbSet<EmployeeSalaryBreakup> EmployeeSalaryBreakups { get; set; }
        public DbSet<PayrollVariableHead> PayrollVariableHeadMasters { get; set; }
        public DbSet<PayrollVariableHeadCategoryBind> PayrollVariableHeadCategoryBinds { get; set; }
        public DbSet<PolicyMaster> PolicyMasters { get; set; }
        public DbSet<ShiftMaster> ShiftMasters { get; set; }
        public DbSet<SkillMaster> SkillMasters { get; set; }
        public DbSet<Module> Modules { get; set; }
        public DbSet<SubModule> SubModules { get; set; }
        public DbSet<Page> Pages { get; set; }
        public DbSet<RolePagePermission> RolePagePermissions { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<ApplicationLicense> ApplicationLicenses { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<State> States { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<ModulePermission> ModulePermissions { get; set; }
        public DbSet<SubModulePermission> SubModulePermissions { get; set; }
        public DbSet<PagePermission> PagePermissions { get; set; }
        public DbSet<Lookup> Lookups { get; set; }
        public DbSet<LookupDetail> LookupDetails { get; set; }

        #region Employee DbSets
        public DbSet<Employee> Employees { get; set; }
        public DbSet<EmploymentDetails> EmploymentDetails { get; set; }
        public DbSet<EmployeeEmergencyContactDetails> EmployeeEmergencyContactDetails { get; set; }
        public DbSet<EmployeeQualifications> EmployeeQualifications { get; set; }
        public DbSet<EmployeeExperiences> EmployeeExperiences { get; set; }
        public DbSet<EmployeeRelatives> EmployeeRelatives { get; set; }
        public DbSet<EmployeeBankDetails> EmployeeBankDetails { get; set; }
        public DbSet<EmployeeDocuments> EmployeeDocuments { get; set; }
        public DbSet<EmployeeVaccinations> EmployeeVaccinations { get; set; }
        public DbSet<GracePeriod> GracePeriods { get; set; }
        public DbSet<LateComingPolicy> LateComingPolicies { get; set; }
        public DbSet<LateComingPolicyLeavePriority> LateComingPolicyLeavePriorities { get; set; }
        public DbSet<LateComingPolicyCategoryBind> LateComingPolicyCategoryBinds { get; set; }
        #endregion

        #region Recruitment
        public DbSet<Job> Jobs { get; set; }
        public DbSet<SkillJobBind> SkillJobBinds { get; set; }
        #endregion

        public DbSet<Emp_Project> Projects { get; set; }
        public DbSet<WeekOff> WeekOff { get; set; }
        public DbSet<Deputation> Deputations { get; set; }
        public DbSet<ProjectMaster> ProjectMasters { get; set; }
        public DbSet<ProjectAssign> ProjectAssign { get; set; }
        public DbSet<OnDuty> OnDuties { get; set; }
        public DbSet<OverTime> OverTime { get; set; }
        public DbSet<Compensatory> Compensatory { get; set; }
        public DbSet<NumberSeries> NumberSeries { get; set; }
        public DbSet<NumberSeriesMaster> NumberSeriesMasters { get; set; }
        public DbSet<ServerAttendanceData> Server_AttendanceData { get; set; }
        public DbSet<LocalAttendanceData> Local_AttendanceData { get; set; }
        public DbSet<RolePermission> RolePermission { get; set; }
        public DbSet<EmployeeLicenseResult> EmployeeLicenseResults { get; set; }
        public DbSet<MISAttendanceRegularization> MISAttendanceRegularizations { get; set; }
        public DbSet<GatePass> GatePass { get; set; }
        public DbSet<Penalty> Penalties { get; set; }
        public DbSet<GatePassApprovalHistory> GatePassApprovalHistory { get; set; }
        public DbSet<CompensatoryApprovalHistory> CompensatoryApprovalHistory { get; set; }
        public DbSet<OnDutyApprovalHistory> OnDutyApprovalHistory { get; set; }
        public DbSet<OverTimeApprovalHistory> OverTimeApprovalHistory { get; set; }

        public DbSet<JobVacancyRequest> JobVacancyRequests { get; set; }
        public DbSet<RecruitmentPlan> RecruitmentPlans { get; set; }
        public DbSet<CandidateInterviewTracker> CandidateInterviewTrackers { get; set; }
        public DbSet<InterviewEvaluation> InterviewEvaluations { get; set; }
        public DbSet<OfferVisaProcessingTracker> OfferVisaProcessingTrackers { get; set; }
        public DbSet<RecruitmentCostAnalysis> RecruitmentCostAnalyses { get; set; }
        public DbSet<VisaStageMaster> VisaStageMasters { get; set; }
        public DbSet<CandidateInfo> CandidateInfos { get; set; }
        public DbSet<CandidateVisaStage> CandidateVisaStages { get; set; }
        public DbSet<OnboardingStageMaster> OnboardingStageMasters { get; set; }

        public DbSet<ResumeBank> ResumeBanks { get; set; }
        public DbSet<CandidateShortlist> CandidateShortlists { get; set; }
        public DbSet<InterviewRound> InterviewRounds { get; set; }
        public DbSet<OfferLetterTemplate> OfferLetterTemplates { get; set; }
        public DbSet<Candidate> Candidates { get; set; }
        public DbSet<LetterTemplate> LetterTemplates { get; set; }
        public DbSet<AssetAllocation> AssetAllocations { get; set; }
        public DbSet<NotificationRule> NotificationRules { get; set; }
        public DbSet<NotificationQueue> NotificationQueue { get; set; }
        public DbSet<CandidateOnboarding> CandidateOnboardings { get; set; }
        public DbSet<CandidateOnboardingStage> CandidateOnboardingStages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);



            modelBuilder.Entity<Employee>()
                .OwnsOne(e => e.CurrentAddress, a =>
                {
                    a.Property(p => p.AddressLine).HasColumnName("Current_AddressLine");
                    a.Property(p => p.City).HasColumnName("Current_City");
                    a.Property(p => p.State).HasColumnName("Current_State");
                    a.Property(p => p.Country).HasColumnName("Current_Country");
                    a.Property(p => p.PinCode).HasColumnName("Current_PinCode");
                });

            modelBuilder.Entity<Employee>()
                .OwnsOne(e => e.PermanentAddress, a =>
                {
                    a.Property(p => p.AddressLine).HasColumnName("Permanent_AddressLine");
                    a.Property(p => p.City).HasColumnName("Permanent_City");
                    a.Property(p => p.State).HasColumnName("Permanent_State");
                    a.Property(p => p.Country).HasColumnName("Permanent_Country");
                    a.Property(p => p.PinCode).HasColumnName("Permanent_PinCode");
                });
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.EmploymentDetails)
                .WithOne(ed => ed.Employee)
                .HasForeignKey<EmploymentDetails>(ed => ed.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LateComingPolicyCategoryBind>()
                .HasKey(p => new { p.LateComingPolicyId, p.CategoryId });


            modelBuilder.Entity<EmployeeLicenseResult>().HasNoKey();

            modelBuilder.Entity<EmployeeLicenseResult>().ToView(null);

            modelBuilder.Entity<DocumentMaster>()
               .HasOne(d => d.Company)
               .WithMany()
               .HasForeignKey(d => d.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);

            // Location Primary Key
            modelBuilder.Entity<LocationMaster>()
                .HasKey(l => l.LocationId);

            // Department
            modelBuilder.Entity<DepartmentMaster>()
                .HasKey(d => d.DepartmentId);

            modelBuilder.Entity<DepartmentMaster>()
                .HasOne(d => d.Location)
                .WithMany() // or .WithMany(l => l.Departments) if you define it
                .HasForeignKey(d => d.Ref_LocationId)
                .OnDelete(DeleteBehavior.NoAction);

            // Designation
            modelBuilder.Entity<DesignationMaster>()
                .HasKey(d => d.DesigId);

            modelBuilder.Entity<DesignationMaster>()
                .HasOne<CompanyMaster>() // no navigation property needed if not declared
                .WithMany()
                .HasForeignKey(d => d.Ref_CompanyId)
                .OnDelete(DeleteBehavior.Restrict); // ⛔ Prevent cascade

            // Location -> Designation
            modelBuilder.Entity<DesignationMaster>()
                .HasOne<LocationMaster>() // no navigation property needed if not declared
                .WithMany()
                .HasForeignKey(d => d.Ref_LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DesignationMaster>()
                .HasOne(d => d.Company)
                .WithMany()
                .HasForeignKey(d => d.Ref_CompanyId);

            modelBuilder.Entity<DesignationMaster>()
                .HasOne(d => d.Location)
                .WithMany()
                .HasForeignKey(d => d.Ref_LocationId);

            modelBuilder.Entity<ProjectAssign>()
               .HasOne(p => p.Project)
               .WithMany()
               .HasForeignKey(p => p.ProjectId)
               .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ProjectAssign>()
                .HasOne(p => p.Company)
                .WithMany()
                .HasForeignKey(p => p.Ref_CompanyId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ProjectAssign>()
                .HasOne(p => p.Location)
                .WithMany()
                .HasForeignKey(p => p.Ref_LocationId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ProjectAssign>()
                .HasOne(p => p.Employee)
                .WithMany()
                .HasForeignKey(p => p.Id)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<PayrollHeadCategoryBind>()
                .HasKey(p => new { p.PayrollHeadId, p.CategoryId });// Composite Primary Key

            modelBuilder.Entity<PayrollVariableHeadCategoryBind>()
                .HasKey(p => new { p.Id, p.CategoryId });// Composite Primary Key

            modelBuilder.Entity<EmployeeSalaryBreakup>()
                .HasKey(p => new { p.EmployeeId, p.Name, p.BreakupFromDate });

            modelBuilder.Entity<NumberSeriesMaster>()
                .Property(p => p.Ref_LocationId)
                .HasDefaultValue(0);

            modelBuilder.Entity<CompanyMaster>()
                .HasOne(c => c.City)
                .WithMany()
                .HasForeignKey(c => c.CityId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CompanyMaster>()
                .HasOne(c => c.State)
                .WithMany()
                .HasForeignKey(c => c.StateId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CompanyMaster>()
                .HasOne(c => c.Country)
                .WithMany()
                .HasForeignKey(c => c.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinancialYearMaster>()
                .HasOne(f => f.Company)
                .WithMany()
                .HasForeignKey(f => f.Ref_CompanyId)
                .OnDelete(DeleteBehavior.Restrict); // 👈 IMPORTANT

            modelBuilder.Entity<FinancialYearMaster>()
                .HasOne(f => f.Country)
                .WithMany()
                .HasForeignKey(f => f.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinancialYearMaster>()
                .HasOne(f => f.Location)
                .WithMany()
                .HasForeignKey(f => f.Ref_LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<GatePass>()
                .HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.Ref_CompanyId)
                .HasPrincipalKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<GatePass>()
                .HasOne(x => x.Location)
                .WithMany()
                .HasForeignKey(x => x.Ref_LocationId)
                .HasPrincipalKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<GatePass>()
                .HasOne(x => x.Department)
                .WithMany()
                .HasForeignKey(x => x.Ref_DepartmentId)
                .HasPrincipalKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SkillJobBind>()
                .HasKey(p => new { p.SkillId, p.JobId });



        }
    }
}
