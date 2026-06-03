using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace HRMS2.ViewModels
{
    public class AttendanceViewModel
    {

        public string LoggedInUserName { get; set; }

        public string AttendanceType { get; set; }

        public DateTime SelectedDate { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }

        public List<SelectListItem> FilteredEmployeeList { get; set; }

        public List<EmployeeAttendanceRow> Rows { get; set; }
        public List<string> ActiveStatuses { get; set; } = new();

        public Dictionary<string, Dictionary<string, string>> StatusValues { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalEmployees { get; set; }
        public bool IsGenerated { get; set; }


    }

    public class EmployeeAttendanceRow
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmpName { get; set; }
        public Dictionary<string, AttendanceDayVM1> StatusPerDay { get; set; }

    }
    public class AttendanceDayVM1
    {
        public string Status { get; set; }
        public TimeOnly? InTime { get; set; }
        public TimeOnly? OutTime { get; set; }
    }
}
