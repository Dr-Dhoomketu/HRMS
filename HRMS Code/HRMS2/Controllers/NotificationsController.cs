using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

[Authorize]
public class NotificationsController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly UserAccessHelpers _userAccess;

    public NotificationsController(HRMSDbContext context, UserAccessHelpers userAccess)
    {
        _context = context;
        _userAccess = userAccess;
    }

    // Dropdown notifications
    public IActionResult GetLatest()
    {
        var user = _userAccess.GetLoggedInUser();
        var query = _context.Notifications.AsQueryable();

        // ADMIN / SUPER ADMIN
        if (user.RoleId == 2 || user.RoleId == 9)
        {
            // see all
        }
        // COMPANY / LOCATION USERS
        else if (user.RoleId == 10 || user.RoleId == 18 || user.RoleId == 19)
        {
            query = query.Where(n => n.CompanyId == user.CompanyId);

            if (user.LocationId != null)
                query = query.Where(n => n.LocationId == user.LocationId);
        }
        else
        {
            var employee = _context.Employees.FirstOrDefault(e => e.EmployeeCode == user.UserName);
            if (employee != null)
            {
                query = query.Where(n => n.EmployeeId == employee.Id.ToString());
            }
            else
            {
                return Json(new List<object>());
            }
        }

        var data = query
            .OrderByDescending(n => n.CreatedOn)
            .Select(n => new
            {
                notificationId = n.NotificationId,
                title = n.Title,
                message = n.Message,
                employeeName = n.EmployeeName,
                changedByUserName = n.ChangedByUserName, // ✅ ADD THIS
                date = n.CreatedOn,
                actionType = n.ActionType
            })
            .ToList();

        return Json(data);
    }


    public IActionResult Count()
    {
        var user = _userAccess.GetLoggedInUser();
        var query = _context.Notifications.Where(n => !n.IsRead);

        if (user.RoleId != 2 && user.RoleId != 9)
        {
            if (user.RoleId == 10 || user.RoleId == 18 || user.RoleId == 19)
            {
                query = query.Where(n => n.CompanyId == user.CompanyId);
            }
            else
            {
                var employee = _context.Employees.FirstOrDefault(e => e.EmployeeCode == user.UserName);
                if (employee != null)
                {
                    query = query.Where(n => n.EmployeeId == employee.Id.ToString());
                }
                else
                {
                    return Json(0);
                }
            }
        }

        return Json(query.Count());
    }



    public IActionResult All()
    {
        return View();
    }

    public JsonResult GetPopupNotifications()
    {
        var now = DateTime.Now;

        // logged in user id
        int userId = Convert.ToInt32(
            HttpContext.Session.GetString("UserId")
        );

        var data = (
            from q in _context.NotificationQueue
            join r in _context.NotificationRules
                on q.RuleId equals r.RuleId

            where

                // ONLY CURRENT USER
                q.RecipientId == userId

                &&

                (
                    // ONE TIME
                    (
                        r.FrequencyType == "One-time"
                        && q.IsPopupShown == false
                    )

                    ||

                    // DAILY / REPEATING
                    (
                        r.FrequencyType == "Daily"

                        &&

                        (
                            q.SentDate == null ||

                            EF.Functions.DateDiffHour(
                                q.SentDate.Value,
                                now
                            ) >= r.IntervalValue
                        )
                    )
                )

            orderby q.CreatedDate descending

            select new
            {
                id = q.Id,
                title = r.RuleName,
                message = q.Message
            }

        ).ToList();

        return Json(data);
    }



    public JsonResult GetAllNotifications()
    {
        // OLD notifications table
        var oldNotifications = _context.Notifications
            .Select(n => new
            {
                id = n.NotificationId,
                title = n.Title,
                message = n.Message,
                createdDate = n.CreatedOn
            });

        // NEW queue notifications
        var queueNotifications =
            from q in _context.NotificationQueue
            join r in _context.NotificationRules
                on q.RuleId equals r.RuleId

            select new
            {
                id = q.Id,
                title = r.RuleName,
                message = q.Message,
                createdDate = q.CreatedDate
            };

        // COMBINE BOTH
        var data = oldNotifications
            .Union(queueNotifications)
            .OrderByDescending(x => x.createdDate)
            .ToList()
            .Select(x => new
            {
                x.id,
                x.title,
                x.message,
                createdOnText = x.createdDate
                    .ToString("dd MMM yyyy hh:mm tt")
            });

        return Json(data);
    }

    [HttpPost]
    public IActionResult MarkPopupShown(int id)
    {
        // CORRECT USER ID
        int userId = Convert.ToInt32(
            HttpContext.Session.GetString("UserId")
        );

        var notif = _context.NotificationQueue
            .FirstOrDefault(x =>
                x.Id == id &&
                x.RecipientId == userId &&
                x.IsPopupShown == false);

        if (notif != null)
        {
            notif.IsPopupShown = true;

            notif.SentDate = DateTime.Now;

            _context.SaveChanges();
        }

        return Ok();
    }

    //[HttpPost]
    //public IActionResult MarkPopupShown(int id)
    //{
    //    // Logged in RoleId
    //    int roleId = Convert.ToInt32(
    //        HttpContext.Session.GetString("RoleId")
    //    );

    //    var notif = _context.NotificationQueue
    //        .FirstOrDefault(x =>
    //            x.Id == id &&
    //            x.RecipientId == roleId &&
    //            x.IsPopupShown == false);

    //    if (notif != null)
    //    {
    //        // Popup closed
    //        notif.IsPopupShown = true;

    //        notif.SentDate = DateTime.Now;

    //        _context.SaveChanges();
    //    }

    //    return Ok();
    //}


    [HttpPost]
    public IActionResult MarkAsRead(int id)
    {
        var notif = _context.NotificationQueue.FirstOrDefault(x => x.Id == id);

        if (notif != null)
        {
            notif.Status = "Done"; // or Read
            _context.SaveChanges();
        }

        return Ok();
    }

}













///////////////////////Before Adding otification SetUp the below code is orinal and correctly runn/////////////////////
//using HRMS2.Data;
//using HRMS2.Helpers;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;

//[Authorize]
//public class NotificationsController : Controller
//{
//    private readonly HRMSDbContext _context;
//    private readonly UserAccessHelpers _userAccess;

//    public NotificationsController(HRMSDbContext context, UserAccessHelpers userAccess)
//    {
//        _context = context;
//        _userAccess = userAccess;
//    }

//    // Dropdown notifications
//    public IActionResult GetLatest()
//    {
//        var user = _userAccess.GetLoggedInUser();
//        var query = _context.Notifications.AsQueryable();

//        // ADMIN / SUPER ADMIN
//        if (user.RoleId == 2 || user.RoleId == 9)
//        {
//            // see all
//        }
//        // COMPANY / LOCATION USERS
//        else if (user.RoleId == 10 || user.RoleId == 18 || user.RoleId == 19)
//        {
//            query = query.Where(n => n.CompanyId == user.CompanyId);

//            if (user.LocationId != null)
//                query = query.Where(n => n.LocationId == user.LocationId);
//        }
//        else
//        {
//            return Json(new List<object>());
//        }

//        var data = query
//            .OrderByDescending(n => n.CreatedOn)
//            .Select(n => new
//            {
//                notificationId = n.NotificationId,
//                title = n.Title,
//                message = n.Message,
//                employeeName = n.EmployeeName,
//                changedByUserName = n.ChangedByUserName, // ✅ ADD THIS
//                date = n.CreatedOn
//            })
//            .ToList();





//        return Json(data);
//    }


//    public IActionResult Count()
//    {
//        var user = _userAccess.GetLoggedInUser();
//        var query = _context.Notifications.Where(n => !n.IsRead);

//        if (user.RoleId != 2 && user.RoleId != 9)
//            query = query.Where(n => n.CompanyId == user.CompanyId);

//        return Json(query.Count());
//    }



//    public IActionResult All()
//    {
//        return View();
//    }
//}

////////////////////////////Runnning Code end before adding NotifiCATION //////////////////////////////