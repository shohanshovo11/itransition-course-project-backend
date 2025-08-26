using backend.Data;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
          // .Include(i => i.CreatedByUser)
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
          // .Include(i => i.CreatedByUser)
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
          // .Include(i => i.CreatedByUser)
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
          // .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFields)
          .Include(i => i.Items)
          .ToListAsync();
    }

    // POST: api/inventory
    [HttpPost]
    public async Task<ActionResult<Inventory>> CreateInventory(Inventory inventory)
    {
      // Generate unique CustomId
      string customId;
      do
      {
        customId = _inventoryService.GenerateCustomId();
      }
      while (await _context.Inventories.AnyAsync(i => i.CustomId == customId));

      inventory.CustomId = customId;
      inventory.CreatedAt = DateTime.UtcNow;

      // Handle custom fields
      if (inventory.CustomFields != null)
      {
        foreach (var field in inventory.CustomFields)
        {
          field.InventoryId = 0; // Reset any provided InventoryId
          field.Inventory = null; // Reset navigation property
        }
      }

      _context.Inventories.Add(inventory);
      await _context.SaveChangesAsync();

      // Now that we have the inventory ID, set it for each custom field
      if (inventory.CustomFields != null)
      {
        foreach (var field in inventory.CustomFields)
        {
          field.InventoryId = inventory.Id;
        }
        await _context.SaveChangesAsync();
      }

      return CreatedAtAction(nameof(GetInventory), new { id = inventory.Id }, inventory);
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
      var inventory = await _context.Inventories.FindAsync(id);
      if (inventory == null)
      {
        return NotFound();
      }

      _context.Inventories.Remove(inventory);
      await _context.SaveChangesAsync();

      return NoContent();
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

    private bool InventoryExists(int id)
    {
      return _context.Inventories.Any(e => e.Id == id);
    }
  }
}
