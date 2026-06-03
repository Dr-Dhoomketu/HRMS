
//using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
//using System;
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace HRMS2.Models
//{
//        [Table("LookupTable")]
//        public class Lookup

//        {

//        [Key]
//        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
//        public int id { get; set; }


//            public string LookupCode { get; set; }

//            [Column("LOOKUP_NAME")]
//            [StringLength(255)]
//            public string LookupName { get; set; }

//            [Column("STATUS")]

//            public bool Status { get; set; }

//            [Column("ENTRY_BY")]
//            [StringLength(50)]
//             [ValidateNever]
//            public string? EntryBy { get; set; }

//            [Column("ENTRY_DATE")]
//            public DateTime? EntryDate { get; set; }


//            [Column("REF_CMP")]
//            public int? RefCmp { get; set; }

//            [Column("SORT_ORDER")]
//            public string SortOrder { get; set; }


//        public int? RefLocation { get; set; }
//        [Column("MODIFIED_BY")]
//        [StringLength(50)]
//        [ValidateNever]
//        public string? ModifiedBy { get; set; }

//        [Column("MODIFIED_DATE")]
//        public DateTime? ModifiedDate { get; set; }

//        [ForeignKey("RefCmp")]
//        [ValidateNever]
//        public virtual CompanyMaster Company { get; set; }

//        [ForeignKey("RefLocation")]
//        [ValidateNever]
//        public virtual LocationMaster Location { get; set; }

//    }
//}


//using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using System;
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace HRMS2.Models
//{
//        [Table("LookupTable")]
//        public class Lookup

//        {

//        [Key]
//        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
//        public int id { get; set; }

//        public int? CountryId { get; set; }

//        public string LookupCode { get; set; }

//            [Column("LOOKUP_NAME")]
//            [StringLength(255)]
//            public string LookupName { get; set; }

//            [Column("STATUS")]

//            public bool Status { get; set; }

//            [Column("ENTRY_BY")]
//            [StringLength(50)]
//             [ValidateNever]
//            public string? EntryBy { get; set; }

//            [Column("ENTRY_DATE")]
//            public DateTime? EntryDate { get; set; }


//            [Column("REF_CMP")]
//            public int? RefCmp { get; set; }

//            [Column("SORT_ORDER")]
//            public string SortOrder { get; set; }


//        public int? RefLocation { get; set; }
//        [Column("MODIFIED_BY")]
//        [StringLength(50)]
//        [ValidateNever]
//        public string? ModifiedBy { get; set; }

//        [Column("MODIFIED_DATE")]
//        public DateTime? ModifiedDate { get; set; }

//        [ForeignKey("RefCmp")]
//        [ValidateNever]
//        public virtual CompanyMaster Company { get; set; }

//        [ForeignKey("RefLocation")]
//        [ValidateNever]
//        public virtual LocationMaster Location { get; set; }

//        [ForeignKey("RefCountry")]
//        [ValidateNever]
//        public virtual Country Country { get; set; }


//    }
//}


//using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using System;
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace HRMS2.Models
//{
//        [Table("LookupTable")]
//        public class Lookup

//        {

//        [Key]
//        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
//        public int id { get; set; }

//        public int? CountryId { get; set; }

//        public string LookupCode { get; set; }

//            [Column("LOOKUP_NAME")]
//            [StringLength(255)]
//            public string LookupName { get; set; }

//            [Column("STATUS")]

//            public bool Status { get; set; }

//            [Column("ENTRY_BY")]
//            [StringLength(50)]
//             [ValidateNever]
//            public string? EntryBy { get; set; }

//            [Column("ENTRY_DATE")]
//            public DateTime? EntryDate { get; set; }


//            [Column("REF_CMP")]
//            public int? RefCmp { get; set; }

//            [Column("SORT_ORDER")]
//            public string SortOrder { get; set; }


//        public int? RefLocation { get; set; }
//        [Column("MODIFIED_BY")]
//        [StringLength(50)]
//        [ValidateNever]
//        public string? ModifiedBy { get; set; }

//        [Column("MODIFIED_DATE")]
//        public DateTime? ModifiedDate { get; set; }

//        [ForeignKey("RefCmp")]
//        [ValidateNever]
//        public virtual CompanyMaster Company { get; set; }

//        [ForeignKey("RefLocation")]
//        [ValidateNever]
//        public virtual LocationMaster Location { get; set; }

//        [ForeignKey("RefCountry")]
//        [ValidateNever]
//        public virtual Country Country { get; set; }


//    }
//}

using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("LookupTable")]
    public class Lookup
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }

        [Column("CountryId")]
        public int? CountryId { get; set; } 

        public string LookupCode { get; set; }

        [Column("LOOKUP_NAME")]
        [StringLength(255)]
        public string LookupName { get; set; }

        [Column("STATUS")]
        public bool Status { get; set; }

        [Column("ENTRY_BY")]
        [StringLength(50)]
        [ValidateNever]
        public string? EntryBy { get; set; }

        [Column("ENTRY_DATE")]
        public DateTime? EntryDate { get; set; }

        [Column("REF_CMP")]
        public int? RefCmp { get; set; }

        [Column("SORT_ORDER")]
        public string SortOrder { get; set; }

        public int? RefLocation { get; set; }

        [Column("MODIFIED_BY")]
        [StringLength(50)]
        [ValidateNever]
        public string? ModifiedBy { get; set; }

        [Column("MODIFIED_DATE")]
        public DateTime? ModifiedDate { get; set; }

        [ForeignKey("RefCmp")]
        [ValidateNever]
        public virtual CompanyMaster Company { get; set; }

        [ForeignKey("RefLocation")]
        [ValidateNever]
        public virtual LocationMaster Location { get; set; }


        [ForeignKey("CountryId")]
        [ValidateNever]
        public virtual Country Country { get; set; }

        public ICollection<LookupDetail>? LookupDetails { get; set; }

    }

}
