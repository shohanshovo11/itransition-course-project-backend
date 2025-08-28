using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
  [Route("api/categories")]
  [ApiController]
  public class CategoryController : ControllerBase
  {
    // GET: api/categories
    [HttpGet]
    public ActionResult<IEnumerable<object>> GetCategories()
    {
      var categories = Enum.GetValues<Category>()
        .Select(c => new
        {
          Id = (int)c,
          Name = c.ToString()
        })
        .ToList();

      return Ok(categories);
    }

    // GET: api/categories/{id}
    [HttpGet("{id}")]
    public ActionResult<object> GetCategory(int id)
    {
      if (!Enum.IsDefined(typeof(Category), id))
      {
        return NotFound();
      }

      var category = (Category)id;
      return Ok(new
      {
        Id = id,
        Name = category.ToString()
      });
    }
  }
}
