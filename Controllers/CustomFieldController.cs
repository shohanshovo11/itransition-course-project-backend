using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class CustomFieldController : ControllerBase
  {
    private readonly ApplicationDbContext _context;

    public CustomFieldController(ApplicationDbContext context)
    {
      _context = context;
    }

    // GET: api/customfield/inventory/{inventoryId}
    [HttpGet("inventory/{inventoryId}")]
    public async Task<ActionResult<IEnumerable<CustomField>>> GetCustomFieldsByInventory(int inventoryId)
    {
      return await _context.CustomFields
          .Where(cf => cf.InventoryId == inventoryId)
          .OrderBy(cf => cf.Order)
          .Include(cf => cf.CustomFieldValues)
          .ToListAsync();
    }

    // GET: api/customfield/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<CustomField>> GetCustomField(int id)
    {
      var customField = await _context.CustomFields
          .Include(cf => cf.Inventory)
          .Include(cf => cf.CustomFieldValues)
          .FirstOrDefaultAsync(cf => cf.Id == id);

      if (customField == null)
      {
        return NotFound();
      }

      return customField;
    }

    // POST: api/customfield
    [HttpPost]
    public async Task<ActionResult<CustomField>> CreateCustomField(CustomField customField)
    {
      // Verify inventory exists
      var inventory = await _context.Inventories.FindAsync(customField.InventoryId);
      if (inventory == null)
      {
        return BadRequest("Inventory not found.");
      }

      // Check field limits per type
      var existingFieldsOfType = await _context.CustomFields
          .Where(cf => cf.InventoryId == customField.InventoryId && cf.Type == customField.Type)
          .CountAsync();

      if (existingFieldsOfType >= 3)
      {
        return BadRequest($"Maximum of 3 {customField.Type} fields allowed per inventory.");
      }

      // Set order if not provided
      if (customField.Order == 0)
      {
        var maxOrder = await _context.CustomFields
            .Where(cf => cf.InventoryId == customField.InventoryId)
            .MaxAsync(cf => (int?)cf.Order) ?? 0;
        customField.Order = maxOrder + 1;
      }

      _context.CustomFields.Add(customField);
      await _context.SaveChangesAsync();

      return CreatedAtAction(nameof(GetCustomField), new { id = customField.Id }, customField);
    }

    // PUT: api/customfield/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCustomField(int id, CustomField customField)
    {
      if (id != customField.Id)
      {
        return BadRequest();
      }

      var existingField = await _context.CustomFields.FindAsync(id);
      if (existingField == null)
      {
        return NotFound();
      }

      // Update properties
      existingField.Title = customField.Title;
      existingField.Description = customField.Description;
      existingField.ShowInTable = customField.ShowInTable;
      existingField.Order = customField.Order;

      try
      {
        await _context.SaveChangesAsync();
      }
      catch (DbUpdateConcurrencyException)
      {
        if (!CustomFieldExists(id))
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

    // PUT: api/customfield/reorder
    [HttpPut("reorder")]
    public async Task<IActionResult> ReorderCustomFields(ReorderFieldsRequest request)
    {
      var fields = await _context.CustomFields
          .Where(cf => request.FieldOrders.Select(fo => fo.Id).Contains(cf.Id))
          .ToListAsync();

      foreach (var fieldOrder in request.FieldOrders)
      {
        var field = fields.FirstOrDefault(f => f.Id == fieldOrder.Id);
        if (field != null)
        {
          field.Order = fieldOrder.Order;
        }
      }

      await _context.SaveChangesAsync();
      return Ok();
    }

    // DELETE: api/customfield/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCustomField(int id)
    {
      var customField = await _context.CustomFields
          .Include(cf => cf.CustomFieldValues)
          .FirstOrDefaultAsync(cf => cf.Id == id);

      if (customField == null)
      {
        return NotFound();
      }

      // Remove all related custom field values first
      _context.CustomFieldValues.RemoveRange(customField.CustomFieldValues);
      _context.CustomFields.Remove(customField);
      await _context.SaveChangesAsync();

      return NoContent();
    }

    private bool CustomFieldExists(int id)
    {
      return _context.CustomFields.Any(e => e.Id == id);
    }
  }

  // DTOs for requests
  public class ReorderFieldsRequest
  {
    public List<FieldOrder> FieldOrders { get; set; } = new List<FieldOrder>();
  }

  public class FieldOrder
  {
    public int Id { get; set; }
    public int Order { get; set; }
  }
}
