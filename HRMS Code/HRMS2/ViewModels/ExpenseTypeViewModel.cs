using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace HRMS2.ViewModels
{
    public class ExpenseTypeViewModel
    {
        public int ExpenseId { get; set; }
        
        public int CompanyId { get; set; }
        
        public int LocationId { get; set; }

        public string ExpenseCode { get; set; }
        public string ExpenseName { get; set; }
        public string? Description { get; set; }

        public bool IsReimbursable { get; set; }
        public bool IsActive { get; set; }

        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        [ValidateNever]
        public List<SelectListItem> Companies { get; set; }

        [ValidateNever]
        public List<SelectListItem> Locations { get; set; }
    }
}
