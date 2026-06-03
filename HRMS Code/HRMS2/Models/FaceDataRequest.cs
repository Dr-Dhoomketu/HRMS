namespace HRMS2.Models
{
    public class FaceDataRequest
    {
        public int EmployeeId { get; set; }

        public List<float> FaceData { get; set; }
    }
}