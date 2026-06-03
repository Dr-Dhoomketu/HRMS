using System.ComponentModel.DataAnnotations;

namespace HRMS2.Data
{
    public class Attendancerowpunch
    {   
        [Key]
       
        public int DeviceLogId { get; set; }
        public DateTime DownloadDate { get; set; }
        public int DeviceId { get; set; }
        public string UserId { get; set; }
        public DateTime LogDate { get; set; }
        public string Direction { get; set; }
        public string StatusCode { get; set; }
        public DateTime? LogTime { get; set; }
    }
}