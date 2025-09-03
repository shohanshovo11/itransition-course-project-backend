using System.ComponentModel.DataAnnotations;
using backend.Models;

namespace backend.DTOs
{
  public class CreateInventoryDto
  {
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
  }
}
