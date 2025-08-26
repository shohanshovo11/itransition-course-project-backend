using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
  public class CustomFieldValue
  {
    public int Id { get; set; }

    [Required]
    public int ItemId { get; set; }

    [Required]
    public int CustomFieldId { get; set; }

    // Store different types of values
    public string? StringValue { get; set; }
    public decimal? NumericValue { get; set; }
    public bool? BooleanValue { get; set; }
    public DateTime? DateValue { get; set; }

    // Navigation properties
    public Item Item { get; set; } = null!;
    public CustomField CustomField { get; set; } = null!;
  }
}
