using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("Countries")]
    public class Country
    {
        [Key]
        public int Id { get; set; }        
        public string? Name { get; set; }
        public string? CountryCode { get; set; }
        public string? PhoneCode { get; set; }
        public string? Capital { get; set; }
        public string? Nationality { get; set; }
    }
    [Table("States")]
    public class State
    {
        [Key]
        public int Id { get; set; }
        public string? Name { get; set; }

        public int CountryId { get; set; }
        public Country? Country { get; set; }
    }
    [Table("Cities")]
    public class City
    {
        [Key]
        public int Id { get; set; }
        public string? Name { get; set; }
        public int StateId { get; set; }
        public State? State { get; set; }
    }
}
