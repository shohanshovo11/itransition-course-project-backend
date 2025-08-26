using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class TagController : ControllerBase
  {
    private readonly ApplicationDbContext _context;

    public TagController(ApplicationDbContext context)
    {
      _context = context;
    }

    // GET: api/tag
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Tag>>> GetTags()
    {
      return await _context.Tags
          .Include(t => t.Inventories)
          .Include(t => t.Items)
          .ToListAsync();
    }

    // GET: api/tag/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Tag>> GetTag(int id)
    {
      var tag = await _context.Tags
          .Include(t => t.Inventories)
          .Include(t => t.Items)
          .FirstOrDefaultAsync(t => t.Id == id);

      if (tag == null)
      {
        return NotFound();
      }

      return tag;
    }

    // GET: api/tag/search/{name}
    [HttpGet("search/{name}")]
    public async Task<ActionResult<IEnumerable<Tag>>> SearchTags(string name)
    {
      return await _context.Tags
          .Where(t => t.Name.Contains(name))
          .Include(t => t.Inventories)
          .Include(t => t.Items)
          .ToListAsync();
    }

    // POST: api/tag
    [HttpPost]
    public async Task<ActionResult<Tag>> CreateTag(Tag tag)
    {
      // Check if tag with same name already exists
      if (await _context.Tags.AnyAsync(t => t.Name == tag.Name))
      {
        return Conflict("Tag with this name already exists.");
      }

      _context.Tags.Add(tag);
      await _context.SaveChangesAsync();

      return CreatedAtAction(nameof(GetTag), new { id = tag.Id }, tag);
    }

    // PUT: api/tag/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTag(int id, Tag tag)
    {
      if (id != tag.Id)
      {
        return BadRequest();
      }

      var existingTag = await _context.Tags.FindAsync(id);
      if (existingTag == null)
      {
        return NotFound();
      }

      // Check if another tag with the same name exists
      if (await _context.Tags.AnyAsync(t => t.Name == tag.Name && t.Id != id))
      {
        return Conflict("Tag with this name already exists.");
      }

      existingTag.Name = tag.Name;

      try
      {
        await _context.SaveChangesAsync();
      }
      catch (DbUpdateConcurrencyException)
      {
        if (!TagExists(id))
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

    // DELETE: api/tag/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTag(int id)
    {
      var tag = await _context.Tags.FindAsync(id);
      if (tag == null)
      {
        return NotFound();
      }

      _context.Tags.Remove(tag);
      await _context.SaveChangesAsync();

      return NoContent();
    }

    // GET: api/tag/popular
    [HttpGet("popular")]
    public async Task<ActionResult<IEnumerable<object>>> GetPopularTags()
    {
      var popularTags = await _context.Tags
          .Select(t => new
          {
            t.Id,
            t.Name,
            InventoryCount = t.Inventories.Count,
            ItemCount = t.Items.Count,
            TotalUsage = t.Inventories.Count + t.Items.Count
          })
          .OrderByDescending(t => t.TotalUsage)
          .Take(20)
          .ToListAsync();

      return Ok(popularTags);
    }

    private bool TagExists(int id)
    {
      return _context.Tags.Any(e => e.Id == id);
    }
  }
}
