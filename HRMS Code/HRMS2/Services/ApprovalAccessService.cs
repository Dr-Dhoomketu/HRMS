using HRMS2.Data;
using HRMS2.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

public class ApprovalAccessService
{
    private readonly HRMSDbContext _context;

    public ApprovalAccessService(
        HRMSDbContext context)
    {
        _context = context;
    }


    public async Task<bool>
    CanViewEmployee(
        int approvalTypeId,
        int loggedUserId,
        int loggedRoleId,
        int employeeId)
    {

        var user =
        await _context.Users
        .FirstOrDefaultAsync
        (
            x => x.UserID
            == loggedUserId
        );

        var loggedEmployee =
        await _context.Employees
        .Include(x => x.EmploymentDetails)
        .FirstOrDefaultAsync
        (
            x => x.EmployeeCode
            == user.Username
        );


        var emp =
        await _context.Employees
        .Include(x => x.EmploymentDetails)
        .FirstOrDefaultAsync
        (
            x => x.Id
            == employeeId
        );

        if (emp == null)
            return false;



        var config =
        await _context
        .ApprovalConfigurations
        .FirstOrDefaultAsync
        (
            x =>

            x.CompanyId
            == emp.EmploymentDetails.CompanyId

            &&

            x.EmployeeCategoryT1
            ==
            emp.EmploymentDetails
            .EmployeeCategoryId

            &&

            x.ApprovalTypeId
            ==
            approvalTypeId

            &&

            x.IsActive
        );


        if (config == null)
            return false;



        var approvers =
        JsonSerializer.Deserialize
        <
            List<ApproverRoleAccess>
        >
        (
            config.ApproverT1Json
        );


        var myRole =
        approvers?
        .FirstOrDefault
        (
            x =>
            x.RoleID
            ==
            loggedRoleId
        );


        if (myRole == null)
            return false;



        switch (myRole.Access)
        {

            case "Self":

                return
                employeeId
                ==
                loggedEmployee.Id;



            case "Reporting":

                return

                emp.EmploymentDetails
                .ReportingManagerId

                ==

                loggedEmployee.Id;



            case "HOD":

                return

                emp.EmploymentDetails
                .HODId

                ==

                loggedEmployee.Id;



            case "Location":

                return

                emp.EmploymentDetails
                .LocationId

                ==

                user.Locationid;



            case "All":

                return true;
        }


        return false;
    }



    public async Task<bool>
    CanApprove(
    int approvalTypeId,
    int recordId,
    int loggedRoleId,
    int employeeId)
    {

        var emp =
        await _context.Employees

        .Include(x => x.EmploymentDetails)

        .FirstOrDefaultAsync(
        x => x.Id == employeeId);


        var config =
        await _context
        .ApprovalConfigurations

        .FirstOrDefaultAsync(
        x =>

        x.CompanyId ==
        emp.EmploymentDetails.CompanyId

        &&

        x.EmployeeCategoryT1 ==
        emp.EmploymentDetails.EmployeeCategoryId

        &&

        x.ApprovalTypeId ==
        approvalTypeId

        &&

        x.IsActive);


        if (config == null)
            return false;



        // OVERRIDE ALREADY APPROVED

        bool overrideApproved =

        await _context
        .ExpenseAdvanceApprovalHistory

        .AnyAsync(x =>

        x.ExpenseAdvanceId
        ==
        recordId

        &&

        x.ApproverRoleId
        ==
        config
        .ApproverT1OverrideRoleId

        &&

        x.Action
        ==
        "Approved");


        if (overrideApproved)
            return false;



        bool approved =

        await _context
        .ExpenseAdvanceApprovalHistory

        .AnyAsync(x =>

        x.ExpenseAdvanceId
        ==
        recordId

        &&

        x.ApproverRoleId
        ==
        loggedRoleId);


        return !approved;

    }
}
    public class ApproverRoleAccess
{
    public int RoleID { get; set; }

    public int Level { get; set; }

    public string Access { get; set; }
}