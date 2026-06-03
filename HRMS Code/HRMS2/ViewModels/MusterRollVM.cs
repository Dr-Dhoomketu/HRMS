namespace HRMS2.ViewModels
{
  
        public class MusterRollVM
        {
            public int Month { get; set; }
            public int Year { get; set; }

            public int DaysInMonth { get; set; }

            public List<MusterRollRowVM> Rows { get; set; } = new();
        }
        public class MusterRollRowVM
        {
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public string Department { get; set; }

            public Dictionary<int, string> DayStatus { get; set; } = new();

            public decimal TotalPayDays { get; set; }
        }
    }


