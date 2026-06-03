//using Hangfire;
//using HRMS2.BackgroundServices;
//using HRMS2.Data;
//using HRMS2.Helpers;
//using HRMS2.Jobs;
//using HRMS2.Services;
//using HRMS2.ViewComponents;
//using Microsoft.AspNetCore.Authentication.Cookies;
//using Microsoft.EntityFrameworkCore;
//using Rotativa.AspNetCore;
//var builder = WebApplication.CreateBuilder(args);
//builder.Services.AddSession(options =>
//{
//    options.IdleTimeout = TimeSpan.FromMinutes(60);
//    options.Cookie.HttpOnly = true;
//    options.Cookie.IsEssential = true;
//});
//builder.Services.AddControllersWithViews()
//    .AddSessionStateTempDataProvider();

//builder.Services.AddDbContext<HRMSDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("HRMSConnection")));

//builder.Services.AddDbContext<ClientDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("ClientServerConnection")));

//builder.Services.AddMemoryCache();
//builder.Services.AddHostedService<AttendanceSyncBackgroundService>();
//builder.Services.AddScoped<AttendanceIntegrationService>();


//builder.Services.AddScoped<AttendanceStatusService>();
//builder.Services.AddScoped<IEmployeeShiftService, EmployeeShiftService>();
//builder.Services.AddScoped<EmployeeShiftJob>();
//builder.Services.AddHttpContextAccessor();
//builder.Services.AddScoped<UserAccessHelpers>();
//builder.Services.AddScoped<IShiftSyncService, ShiftSyncService>();

//builder.Services.AddScoped<IFormulaEvaluator, FormulaEvaluator>();
//builder.Services.AddScoped<UserAccessHelper>();
//builder.Services.AddScoped<IDropdownService, DropDownService>();
//builder.Services.AddScoped<IGraceService, GraceService>();

//builder.Services.AddDistributedMemoryCache();

//builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
//    .AddCookie(options =>
//    {
//        options.LoginPath = "/Login/Login";
//        options.AccessDeniedPath = "/Login/AccessDenied";
//    });

//builder.Services.AddScoped<PermissionHelper>();
//builder.Services.AddScoped<AttendanceIntegrationService>();
//builder.Services.AddScoped<AttendancePolicyService>();
//builder.Services.AddScoped<NumberSeriesCodeGeneratorService>();
////builder.Services.AddHostedService<AttendanceBackgroundService>();

//// 🔥 Hangfire Register BEFORE builder.Build()
//builder.Services.AddHangfire(x =>
//    x.UseSqlServerStorage(builder.Configuration.GetConnectionString("HRMSConnection")));
//builder.Services.AddHangfireServer();

//// 🔥 Register LeaveCreditService before Build()
//builder.Services.AddScoped<LeaveCreditService>();
////builder.Services.AddScoped<VacationCreditService>();
//builder.Services.AddScoped<CommonExpiryService>();
//builder.Services.AddScoped<ExpiryBackgroundJob>();


//var app = builder.Build();

//// Hangfire Dashboard + Server
//app.UseHangfireDashboard();

////Schedule auto job (after build)
//RecurringJob.AddOrUpdate<LeaveCreditService>(
//    "leave-auto-credit",
//    x => x.AutoCreditLeaves(),
//    Cron.Daily(2, 00)
//);

////RecurringJob.AddOrUpdate<VacationCreditService>(
////    "vacation-auto-credit",
////    x => x.RunForAllEmployees(),
////    Cron.Daily(1, 00)   // 1:00 AM daily
////);

//RecurringJob.AddOrUpdate<EmployeeShiftJob>(
//    "employee-shift-monthly-sync",
//    job => job.RunMonthlySync(),
//    Cron.Daily(1, 30)
//);


//RecurringJob.AddOrUpdate<ExpiryBackgroundJob>(
//    "auto-expiry-job",
//    job => job.RunExpiry(),
//    Cron.Daily()
//);

//RecurringJob.AddOrUpdate<IGraceService>(
//    "grace-master-job",
//    x => x.RunAllPolicies(),
//    Cron.Daily(1, 0)
//);

//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Home/Error");
//    app.UseHsts();
//}

//app.UseHttpsRedirection();
//app.UseStaticFiles();

//app.UseRouting();

//RotativaConfiguration.Setup(
//    app.Environment.WebRootPath,
//    "wkhtmltopdf"
//);
//app.MapControllers();
//app.UseAuthentication();
//app.UseAuthorization();
//app.UseSession();

//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=login}/{action=login}/{id?}");

//app.Run();



using Hangfire;
using HRMS2.BackgroundServices;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Jobs;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Rotativa.AspNetCore;

var builder = WebApplication.CreateBuilder(args);


// ====================== SESSION ======================
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});


// ====================== MVC + API ======================
builder.Services.AddControllersWithViews()
    .AddSessionStateTempDataProvider();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;

        options.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddEndpointsApiExplorer();


// ====================== SWAGGER ======================
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "HRMS API",
        Version = "v1"
    });

    // Fix duplicate class name issue
    c.CustomSchemaIds(type => type.FullName);
});


// ====================== CORS ======================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy => policy.AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader());
});

// ====================== HTTP CLIENT (for Gemini AI) ======================
builder.Services.AddHttpClient();


// ====================== DATABASE ======================
builder.Services.AddDbContext<HRMSDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("HRMSConnection")));

builder.Services.AddDbContext<ClientDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ClientServerConnection")));


// ====================== SERVICES ======================
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<LeaveTransactionService>();

builder.Services.AddScoped<VTSAttendanceIntegrationService>();

builder.Services.AddHostedService<AttendanceSyncBackgroundService>();

builder.Services.AddScoped<AttendanceStatusService>();
builder.Services.AddScoped<IEmployeeShiftService, EmployeeShiftService>();
builder.Services.AddScoped<EmployeeShiftJob>();
builder.Services.AddScoped<UserAccessHelpers>();
builder.Services.AddScoped<IShiftSyncService, ShiftSyncService>();
builder.Services.AddScoped<IFormulaEvaluator, FormulaEvaluator>();
builder.Services.AddScoped<UserAccessHelper>();
builder.Services.AddScoped<IDropdownService, DropDownService>();
builder.Services.AddScoped<IGraceService, GraceService>();
builder.Services.AddScoped<PermissionHelper>();
builder.Services.AddScoped<AttendanceIntegrationService>();
builder.Services.AddScoped<AttendancePolicyService>();
builder.Services.AddScoped<NumberSeriesCodeGeneratorService>();
builder.Services.AddScoped<LeaveCreditService>();
builder.Services.AddScoped<CommonExpiryService>();
builder.Services.AddScoped<ApprovalAccessService>();

builder.Services.AddScoped<NotificationEngine>();
builder.Services.AddScoped<NotificationJob>();
builder.Services.AddHostedService<NotificationHostedService>();

// ====================== AUTH ======================
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login/Login";
        options.AccessDeniedPath = "/Login/AccessDenied";
    });

builder.Services.AddDistributedMemoryCache();


// ====================== HANGFIRE ======================
builder.Services.AddHangfire(x =>
    x.UseSqlServerStorage(builder.Configuration.GetConnectionString("HRMSConnection")));

builder.Services.AddHangfireServer();


// ====================== BUILD APP ======================
var app = builder.Build();


// ====================== HANGFIRE DASHBOARD ======================
app.UseHangfireDashboard();


// ====================== BACKGROUND JOBS ======================
RecurringJob.AddOrUpdate<LeaveCreditService>(
    "leave-auto-credit",
    x => x.AutoCreditLeaves(),
    Cron.Daily(2, 0)
);

RecurringJob.AddOrUpdate<EmployeeShiftJob>(
    "employee-shift-monthly-sync",
    job => job.RunMonthlySync(),
    Cron.Daily(1, 30)
);

RecurringJob.AddOrUpdate<ExpiryBackgroundJob>(
    "auto-expiry-job",
    job => job.RunExpiry(),
    Cron.Daily()
);

RecurringJob.AddOrUpdate<IGraceService>(
    "grace-master-job",
    x => x.RunAllPolicies(),
    Cron.Daily(1, 0)
);


// ====================== ERROR HANDLING ======================
app.UseExceptionHandler("/Home/Error");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");


// ====================== MIDDLEWARE PIPELINE ======================
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseCors("AllowAll");


// ====================== SWAGGER ======================
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "HRMS API V1");
});


// ====================== ROTATIVA ======================
RotativaConfiguration.Setup(
    app.Environment.WebRootPath,
    "wkhtmltopdf"
);


// ====================== AUTH ======================

app.UseAuthentication();
app.UseAuthorization();

app.UseSession();


// ====================== ROUTING ======================
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Login}/{id?}");


// ====================== RUN ======================
app.Run();