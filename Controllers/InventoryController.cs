using backend.Data;
using backend.Models;
using backend.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace backend.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class InventoryController : ControllerBase
  {
    private readonly ApplicationDbContext _context;
    private readonly IInventoryService _inventoryService;

    public InventoryController(ApplicationDbContext context, IInventoryService inventoryService)
    {
      _context = context;
      _inventoryService = inventoryService;
    }

    // GET: api/inventory
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Inventory>>> GetInventories()
    {
      Console.WriteLine("Fetching all inventories");
      return await _context.Inventories
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFields)
          .Include(i => i.Items)
          .ToListAsync();
    }

    // GET: api/inventory/public
    [HttpGet("public")]
    public async Task<ActionResult<IEnumerable<Inventory>>> GetPublicInventories()
    {
      return await _context.Inventories
          .Where(i => i.IsPublic)
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFields)
          .Include(i => i.Items)
          .ToListAsync();
    }

    // GET: api/inventory/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Inventory>> GetInventory(int id)
    {
      var inventory = await _context.Inventories
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFields)
          .Include(i => i.Items)
          .FirstOrDefaultAsync(i => i.Id == id);

      if (inventory == null)
      {
        return NotFound();
      }

      return inventory;
    }

    // GET: api/inventory/user/{userId}
    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<Inventory>>> GetInventoriesByUser(Guid userId)
    {
      return await _context.Inventories
          .Where(i => i.CreatedBy == userId)
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFields)
          .Include(i => i.Items)
          .ToListAsync();
    }

    // GET: api/inventory/owned
    [Authorize]
    [HttpGet("owned")]
    public async Task<ActionResult<IEnumerable<Inventory>>> GetOwnedInventories([FromQuery] string? search = null)
    {
      // Get user ID from JWT token
      var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
      if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
      {
        return Unauthorized("User not authenticated");
      }

      var baseQuery = _context.Inventories
          .Where(i => i.CreatedBy == userId);

      if (!string.IsNullOrEmpty(search))
      {
        baseQuery = baseQuery.Where(i => i.Title.Contains(search) ||
                           (i.Description != null && i.Description.Contains(search)));
      }

      return await baseQuery
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFields)
          .Include(i => i.Items)
          .OrderByDescending(i => i.CreatedAt)
          .ToListAsync();
    }

    // GET: api/inventory/access
    [Authorize]
    [HttpGet("access")]
    public async Task<ActionResult<IEnumerable<Inventory>>> GetAccessibleInventories([FromQuery] string? search = null)
    {
      // For now, return empty list as we haven't implemented user access control yet
      // In the future, this would return inventories where the user has write access
      var baseQuery = _context.Inventories.Where(i => false); // Return empty for now

      if (!string.IsNullOrEmpty(search))
      {
        baseQuery = baseQuery.Where(i => i.Title.Contains(search) ||
                           (i.Description != null && i.Description.Contains(search)));
      }

      return await baseQuery
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFields)
          .Include(i => i.Items)
          .ToListAsync();
    }

    // POST: api/inventory
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<Inventory>> CreateInventory(CreateInventoryDto inventoryDto)
    {
      // Get user ID from JWT token
      var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
      if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
      {
        return Unauthorized("User not authenticated");
      }

      // Create a new inventory object from the DTO
      var newInventory = new Inventory
      {
        Title = inventoryDto.Title,
        Description = inventoryDto.Description,
        Category = inventoryDto.Category,
        Image = inventoryDto.Image,
        IsPublic = inventoryDto.IsPublic,
        CreatedBy = userId,
        CreatedAt = DateTime.UtcNow
      };

      // Generate unique CustomId
      string customId;
      do
      {
        customId = _inventoryService.GenerateCustomId();
      }
      while (await _context.Inventories.AnyAsync(i => i.CustomId == customId));

      newInventory.CustomId = customId;

      _context.Inventories.Add(newInventory);
      await _context.SaveChangesAsync();

      return CreatedAtAction(nameof(GetInventory), new { id = newInventory.Id }, newInventory);
    }

    // PUT: api/inventory/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateInventory(int id, Inventory inventory)
    {
      if (id != inventory.Id)
      {
        return BadRequest();
      }

      var existingInventory = await _context.Inventories.FindAsync(id);
      if (existingInventory == null)
      {
        return NotFound();
      }

      // Update properties
      existingInventory.Title = inventory.Title;
      existingInventory.Description = inventory.Description;
      existingInventory.Category = inventory.Category;
      existingInventory.Image = inventory.Image;
      existingInventory.IsPublic = inventory.IsPublic;

      try
      {
        await _context.SaveChangesAsync();
      }
      catch (DbUpdateConcurrencyException)
      {
        if (!InventoryExists(id))
        {
          return NotFound();
        }
        else
        {
          throw;
        }
      }

      return NoContent();
    }

    // DELETE: api/inventory/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteInventory(int id)
    {
      // Start a transaction to ensure all deletions succeed or fail together
      using var transaction = await _context.Database.BeginTransactionAsync();

      try
      {
        // First, find and delete all custom field values for items in this inventory
        var itemCustomFieldValues = await _context.CustomFieldValues
            .Where(cfv => cfv.Item.InventoryId == id)
            .ToListAsync();

        if (itemCustomFieldValues.Any())
        {
          _context.CustomFieldValues.RemoveRange(itemCustomFieldValues);
        }

        // Clear all item-tag relationships for items in this inventory
        var itemTagRelationships = await _context.Database
            .ExecuteSqlRawAsync("DELETE FROM ItemTags WHERE ItemsId IN (SELECT Id FROM Items WHERE InventoryId = {0})", id);

        // Delete all items in the inventory
        var items = await _context.Items
            .Where(i => i.InventoryId == id)
            .ToListAsync();

        if (items.Any())
        {
          _context.Items.RemoveRange(items);
        }

        // Delete custom field values for custom fields belonging to this inventory
        var customFieldValues = await _context.CustomFieldValues
            .Where(cfv => cfv.CustomField.InventoryId == id)
            .ToListAsync();

        if (customFieldValues.Any())
        {
          _context.CustomFieldValues.RemoveRange(customFieldValues);
        }

        // Delete custom fields
        var customFields = await _context.CustomFields
            .Where(cf => cf.InventoryId == id)
            .ToListAsync();

        if (customFields.Any())
        {
          _context.CustomFields.RemoveRange(customFields);
        }

        // Clear inventory-tag relationships
        await _context.Database
            .ExecuteSqlRawAsync("DELETE FROM InventoryTags WHERE InventoriesId = {0}", id);

        // Finally, delete the inventory itself
        var inventory = await _context.Inventories.FindAsync(id);
        if (inventory == null)
        {
          await transaction.RollbackAsync();
          return NotFound();
        }

        _context.Inventories.Remove(inventory);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
      }
      catch (Exception ex)
      {
        await transaction.RollbackAsync();
        throw new Exception($"Error deleting inventory: {ex.Message}", ex);
      }
    }

    // POST: api/inventory/{id}/tags/{tagId}
    [HttpPost("{id}/tags/{tagId}")]
    public async Task<IActionResult> AddTagToInventory(int id, int tagId)
    {
      var inventory = await _context.Inventories
          .Include(i => i.Tags)
          .FirstOrDefaultAsync(i => i.Id == id);

      var tag = await _context.Tags.FindAsync(tagId);

      if (inventory == null || tag == null)
      {
        return NotFound();
      }

      if (!inventory.Tags.Contains(tag))
      {
        inventory.Tags.Add(tag);
        await _context.SaveChangesAsync();
      }

      return Ok();
    }

    // DELETE: api/inventory/{id}/tags/{tagId}
    [HttpDelete("{id}/tags/{tagId}")]
    public async Task<IActionResult> RemoveTagFromInventory(int id, int tagId)
    {
      var inventory = await _context.Inventories
          .Include(i => i.Tags)
          .FirstOrDefaultAsync(i => i.Id == id);

      var tag = await _context.Tags.FindAsync(tagId);

      if (inventory == null || tag == null)
      {
        return NotFound();
      }

      inventory.Tags.Remove(tag);
      await _context.SaveChangesAsync();

      return Ok();
    }

    // DELETE: api/inventory/bulk
    [Authorize]
    [HttpDelete("bulk")]
    public async Task<ActionResult> BulkDeleteInventories([FromBody] List<int> inventoryIds)
    {
      // Get user ID from JWT token
      var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
      if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
      {
        return Unauthorized("User not authenticated");
      }

      // Find inventories that belong to the user
      var inventories = await _context.Inventories
          .Where(i => inventoryIds.Contains(i.Id) && i.CreatedBy == userId)
          .ToListAsync();

      if (!inventories.Any())
      {
        return NotFound("No inventories found or you don't have permission to delete them");
      }

      _context.Inventories.RemoveRange(inventories);
      await _context.SaveChangesAsync();

      return Ok(new { deletedCount = inventories.Count, message = $"Successfully deleted {inventories.Count} inventories" });
    }

    // PUT: api/inventory/bulk/visibility
    [Authorize]
    [HttpPut("bulk/visibility")]
    public async Task<ActionResult> BulkUpdateVisibility([FromBody] BulkVisibilityUpdateRequest request)
    {
      // Get user ID from JWT token
      var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
      if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
      {
        return Unauthorized("User not authenticated");
      }

      // Find inventories that belong to the user
      var inventories = await _context.Inventories
          .Where(i => request.InventoryIds.Contains(i.Id) && i.CreatedBy == userId)
          .ToListAsync();

      if (!inventories.Any())
      {
        return NotFound("No inventories found or you don't have permission to update them");
      }

      // Update visibility
      foreach (var inventory in inventories)
      {
        inventory.IsPublic = request.IsPublic;
      }

      await _context.SaveChangesAsync();

      return Ok(new { updatedCount = inventories.Count, message = $"Successfully updated {inventories.Count} inventories" });
    }

    // PUT: api/inventory/bulk/category
    [Authorize]
    [HttpPut("bulk/category")]
    public async Task<ActionResult> BulkUpdateCategory([FromBody] BulkCategoryUpdateRequest request)
    {
      // Get user ID from JWT token
      var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
      if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
      {
        return Unauthorized("User not authenticated");
      }

      // Validate category
      if (!Enum.IsDefined(typeof(Category), request.Category))
      {
        return BadRequest("Invalid category");
      }

      // Find inventories that belong to the user
      var inventories = await _context.Inventories
          .Where(i => request.InventoryIds.Contains(i.Id) && i.CreatedBy == userId)
          .ToListAsync();

      if (!inventories.Any())
      {
        return NotFound("No inventories found or you don't have permission to update them");
      }

      // Update category
      foreach (var inventory in inventories)
      {
        inventory.Category = request.Category;
      }

      await _context.SaveChangesAsync();

      return Ok(new { updatedCount = inventories.Count, message = $"Successfully updated {inventories.Count} inventories" });
    }

    public class BulkVisibilityUpdateRequest
    {
      public List<int> InventoryIds { get; set; } = new();
      public bool IsPublic { get; set; }
    }

    public class BulkCategoryUpdateRequest
    {
      public List<int> InventoryIds { get; set; } = new();
      public Category Category { get; set; }
    }

    private bool InventoryExists(int id)
    {
      return _context.Inventories.Any(e => e.Id == id);
    }
  }
}
