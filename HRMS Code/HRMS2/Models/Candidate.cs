namespace HRMS2.Models
{
    public class Candidate
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string JobTitle { get; set; }

        public decimal Salary { get; set; }

        public DateTime JoiningDate { get; set; }

        public string Location { get; set; }
    }
}
