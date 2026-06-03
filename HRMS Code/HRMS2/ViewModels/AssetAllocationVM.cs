namespace HRMS2.ViewModels
{
    public class AssetAllocationVM
    {
        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }
        public int? Ref_DepartmentId { get; set; }
        public int? Ref_DesignationId { get; set; }

        public int EmployeeId { get; set; }

        public List<AssetAllocationRow> Rows { get; set; } = new();
    }

    public class AssetAllocationRow
    {
        public int? AllocationId { get; set; }

        public int AssetId { get; set; }

        public DateTime AllottedOn { get; set; }

        public bool IsReturnable { get; set; }

        public bool IsReturned { get; set; }

        public DateTime? ReturnDate { get; set; }

        public bool Damaged { get; set; }

        public string? Remarks { get; set; }

        public bool Replace { get; set; }

        public int? ParentAllocationId { get; set; }
    }
}