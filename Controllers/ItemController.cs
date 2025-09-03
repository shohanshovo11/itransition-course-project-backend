using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class ItemController : ControllerBase
  {
    private readonly ApplicationDbContext _context;

    public ItemController(ApplicationDbContext context)
    {
      _context = context;
    }

    // GET: api/item
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Item>>> GetItems()
    {
      var x = await _context.Items.ToListAsync();
      foreach (var item in x)
      {
        Console.WriteLine(item.Id + " - " + item.Name);
      }
      return await _context.Items
          .Include(i => i.Inventory)
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFieldValues)
              .ThenInclude(cfv => cfv.CustomField)
          .ToListAsync();
    }

    // GET: api/item/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Item>> GetItem(int id)
    {
      var item = await _context.Items
          .Include(i => i.Inventory)
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFieldValues)
              .ThenInclude(cfv => cfv.CustomField)
          .FirstOrDefaultAsync(i => i.Id == id);

      if (item == null)
      {
        return NotFound();
      }

      return item;
    }

    // GET: api/item/inventory/{inventoryId}
    [HttpGet("inventory/{inventoryId}")]
    public async Task<ActionResult<IEnumerable<Item>>> GetItemsByInventory(int inventoryId)
    {
      return await _context.Items
          .Where(i => i.InventoryId == inventoryId)
          .Include(i => i.Inventory)
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFieldValues)
              .ThenInclude(cfv => cfv.CustomField)
          .ToListAsync();
    }

    // GET: api/item/user/{userId}
    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<Item>>> GetItemsByUser(Guid userId)
    {
      return await _context.Items
          .Where(i => i.CreatedBy == userId)
          .Include(i => i.Inventory)
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFieldValues)
              .ThenInclude(cfv => cfv.CustomField)
          .ToListAsync();
    }

    // GET: api/item/search/{query}
    [HttpGet("search/{query}")]
    public async Task<ActionResult<IEnumerable<Item>>> SearchItems(string query)
    {
      return await _context.Items
          .Where(i => i.Name.Contains(query) ||
                     i.Description != null && i.Description.Contains(query))
          .Include(i => i.Inventory)
          .Include(i => i.CreatedByUser)
          .Include(i => i.Tags)
          .Include(i => i.CustomFieldValues)
              .ThenInclude(cfv => cfv.CustomField)
          .ToListAsync();
    }

    // POST: api/item
    [HttpPost]
    public async Task<ActionResult<Item>> CreateItem(CreateItemRequest request)
    {
      // Verify inventory exists
      var inventory = await _context.Inventories
          .Include(inv => inv.CustomFields)
          .FirstOrDefaultAsync(inv => inv.Id == request.Item.InventoryId);

      if (inventory == null)
      {
        return BadRequest("Inventory not found.");
      }

      var item = new Item
      {
        Name = request.Item.Name,
        Description = request.Item.Description,
        InventoryId = request.Item.InventoryId,
        CreatedBy = request.Item.CreatedBy,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
      };

      _context.Items.Add(item);
      await _context.SaveChangesAsync();

      // Add custom field values if provided
      if (request.CustomFieldValues != null)
      {
        foreach (var cfvRequest in request.CustomFieldValues)
        {
          // Verify the custom field belongs to the inventory
          if (inventory.CustomFields.Any(cf => cf.Id == cfvRequest.CustomFieldId))
          {
            var customFieldValue = new CustomFieldValue
            {
              ItemId = item.Id,
              CustomFieldId = cfvRequest.CustomFieldId,
              StringValue = cfvRequest.StringValue,
              NumericValue = cfvRequest.NumericValue,
              BooleanValue = cfvRequest.BooleanValue,
              DateValue = cfvRequest.DateValue
            };

            _context.CustomFieldValues.Add(customFieldValue);
          }
        }
        await _context.SaveChangesAsync();
      }

      return CreatedAtAction(nameof(GetItem), new { id = item.Id }, item);
    }

    // PUT: api/item/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateItem(int id, UpdateItemRequest request)
    {
      Console.WriteLine($"UpdateItem called with id={id}");
      Console.WriteLine($"Request.Item.Id={request.Item.Id}");
      Console.WriteLine($"Request.Item.Name={request.Item.Name}");
      Console.WriteLine($"Request.Item.CreatedBy={request.Item.CreatedBy}");

      if (id != request.Item.Id)
      {
        Console.WriteLine($"ID mismatch: URL id={id}, Item.Id={request.Item.Id}");
        return BadRequest($"ID mismatch: URL id={id}, Item.Id={request.Item.Id}");
      }

      var existingItem = await _context.Items
          .Include(i => i.CustomFieldValues)
          .FirstOrDefaultAsync(i => i.Id == id);

      if (existingItem == null)
      {
        return NotFound();
      }

      // Update basic properties
      existingItem.Name = request.Item.Name;
      existingItem.Description = request.Item.Description;
      existingItem.UpdatedAt = DateTime.UtcNow;

      // Update custom field values
      if (request.CustomFieldValues != null)
      {
        // Remove existing values
        _context.CustomFieldValues.RemoveRange(existingItem.CustomFieldValues);

        // Add new values
        foreach (var cfvRequest in request.CustomFieldValues)
        {
          var customFieldValue = new CustomFieldValue
          {
            ItemId = existingItem.Id,
            CustomFieldId = cfvRequest.CustomFieldId,
            StringValue = cfvRequest.StringValue,
            NumericValue = cfvRequest.NumericValue,
            BooleanValue = cfvRequest.BooleanValue,
            DateValue = cfvRequest.DateValue
          };

          _context.CustomFieldValues.Add(customFieldValue);
        }
      }

      try
      {
        await _context.SaveChangesAsync();
        Console.WriteLine("Item update successful");
      }
      catch (DbUpdateConcurrencyException ex)
      {
        Console.WriteLine($"DbUpdateConcurrencyException: {ex.Message}");
        if (!ItemExists(id))
        {
          return NotFound();
        }
        else
        {
          throw;
        }
      }
      catch (Exception ex)
      {
        Console.WriteLine($"General exception during update: {ex.Message}");
        throw;
      }

      return NoContent();
    }

    // DELETE: api/item/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteItem(int id)
    {
      var item = await _context.Items.FindAsync(id);
      if (item == null)
      {
        return NotFound();
      }

      _context.Items.Remove(item);
      await _context.SaveChangesAsync();

      return NoContent();
    }

    // POST: api/item/{id}/tags/{tagId}
    [HttpPost("{id}/tags/{tagId}")]
    public async Task<IActionResult> AddTagToItem(int id, int tagId)
    {
      var item = await _context.Items
          .Include(i => i.Tags)
          .FirstOrDefaultAsync(i => i.Id == id);

      var tag = await _context.Tags.FindAsync(tagId);

      if (item == null || tag == null)
      {
        return NotFound();
      }

      if (!item.Tags.Contains(tag))
      {
        item.Tags.Add(tag);
        await _context.SaveChangesAsync();
      }

      return Ok();
    }

    // DELETE: api/item/{id}/tags/{tagId}
    [HttpDelete("{id}/tags/{tagId}")]
    public async Task<IActionResult> RemoveTagFromItem(int id, int tagId)
    {
      var item = await _context.Items
          .Include(i => i.Tags)
          .FirstOrDefaultAsync(i => i.Id == id);

      var tag = await _context.Tags.FindAsync(tagId);

      if (item == null || tag == null)
      {
        return NotFound();
      }

      item.Tags.Remove(tag);
      await _context.SaveChangesAsync();

      return Ok();
    }

    private bool ItemExists(int id)
    {
      return _context.Items.Any(e => e.Id == id);
    }
  }

  // DTOs for request/response
  public class CreateItemRequest
  {
    public Item Item { get; set; } = null!;
    public List<CustomFieldValueRequest>? CustomFieldValues { get; set; }
  }

  public class UpdateItemRequest
  {
    public Item Item { get; set; } = null!;
    public List<CustomFieldValueRequest>? CustomFieldValues { get; set; }
  }

  public class CustomFieldValueRequest
  {
    public int CustomFieldId { get; set; }
    public string? StringValue { get; set; }
    public decimal? NumericValue { get; set; }
    public bool? BooleanValue { get; set; }
    public DateTime? DateValue { get; set; }
  }
}
