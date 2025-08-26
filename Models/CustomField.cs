using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
  public class CustomField
  {
    public int Id { get; set; }

    [Required]
    public int InventoryId { get; set; }

    [Required]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    public CustomFieldType Type { get; set; }

    public bool ShowInTable { get; set; } = false;

    public int Order { get; set; } = 0;

    // Navigation property
    public Inventory? Inventory { get; set; }
    public ICollection<CustomFieldValue> CustomFieldValues { get; set; } = new List<CustomFieldValue>();
  }
}
