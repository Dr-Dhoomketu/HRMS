using System.ComponentModel.DataAnnotations;

public class OfferLetterTemplate
{
    public int Id { get; set; }

    [Required]
    public string TemplateName { get; set; }

    public string TemplateHtml { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.Now;
}