namespace HRMS2.ViewModels
{
    
        public class HalfMusterRollVM
        {
            public int Month { get; set; }
            public int Year { get; set; }
            public int DaysInMonth { get; set; }

            public List<HalfMusterRollRowVM> Rows { get; set; } = new();
        }

        public class HalfMusterRollRowVM
        {
            public string EmpCode { get; set; }
            public string EmpName { get; set; }

            public Dictionary<int, string> DayStatus { get; set; } = new();

            public HalfMusterRollRowVM()
            {
                for (int i = 1; i <= 31; i++)
                    DayStatus[i] = "";
            }
        }
    }

