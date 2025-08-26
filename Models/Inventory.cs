using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
  public class Inventory
  {
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required]
    public Category Category { get; set; }

    [StringLength(500)]
    public string? Image { get; set; }

    public bool IsPublic { get; set; } = true;

    // [Required]
    // [StringLength(6, MinimumLength = 6)]
    public string CustomId { get; set; } = string.Empty;

    [Required]
    public Guid CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    // public User CreatedByUser { get; set; } = null!;
    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
    public ICollection<CustomField> CustomFields { get; set; } = new List<CustomField>();
    public ICollection<Item> Items { get; set; } = new List<Item>();
  }
}
