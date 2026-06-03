using HRMS2.Models;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class AssetAllocation
    {
        [Key]
        public int AllocationId { get; set; }

        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        public int? Ref_DepartmentId { get; set; }
        public int? Ref_DesignationId { get; set; }

        public int EmployeeId { get; set; }

        public int AssetId { get; set; }

        [ForeignKey("Id")]
        public Asset? Asset { get; set; }

        // ✅ ADD THESE
        [ForeignKey("Ref_CompanyId")]
        public CompanyMaster? Company { get; set; }

        [ForeignKey("Ref_LocationId")]
        public LocationMaster? Location { get; set; }

        [ForeignKey("Ref_DepartmentId")]
        public DepartmentMaster? Department { get; set; }

        [ForeignKey("Ref_DesignationId")]
        public DesignationMaster? Designation { get; set; }

        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }

        public DateTime AllottedOn { get; set; }
        public bool IsReturnable { get; set; }
        public bool IsReturned { get; set; }
        public DateTime? ReturnDate { get; set; }

        public bool Damaged { get; set; }

        [StringLength(250)]
        public string? Remarks { get; set; }

        public bool Replace { get; set; }

        public int? ParentAllocationId { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

}