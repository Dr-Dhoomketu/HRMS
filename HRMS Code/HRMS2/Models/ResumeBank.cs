using System.ComponentModel.DataAnnotations;

public class ResumeBank
{
    public int Id { get; set; }
    public string? Seq_No { get; set; }

    [Required]
    public string? CandidateName { get; set; }

    public string? Gender { get; set; }

    public decimal? TotalExperience { get; set; }

    public decimal? RelevantExperience { get; set; }

    public string? Skills { get; set; } // comma separated

    public string? ExpIn { get; set; }

    public decimal? CurrentCTC { get; set; }
    public decimal? ExpectedCTC { get; set; }

    public string? Proficiency { get; set; }
    public int? CompanyId { get; set; }
    public int? LocationId { get; set; }

    public string? ResumePath { get; set; }

    public DateTime? CreatedDate { get; set; } = DateTime.Now;
}