using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
  public class Tag
  {
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    // Navigation property for many-to-many relationship
    public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
    public ICollection<Item> Items { get; set; } = new List<Item>();
  }
}
