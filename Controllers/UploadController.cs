using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
  [Route("api/upload")]
  [ApiController]
  public class UploadController : ControllerBase
  {
    private readonly Cloudinary _cloudinary;
    private readonly ILogger<UploadController> _logger;

    public UploadController(Cloudinary cloudinary, ILogger<UploadController> logger)
    {
      _cloudinary = cloudinary;
      _logger = logger;
    }

    // POST: api/upload/image
    [HttpPost("image")]
    public async Task<ActionResult<object>> UploadImage(IFormFile file)
    {
      try
      {
        if (file == null || file.Length == 0)
        {
          return BadRequest(new { error = "No file provided" });
        }

        // Validate file type
        var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
        if (!allowedTypes.Contains(file.ContentType.ToLower()))
        {
          return BadRequest(new { error = "Invalid file type. Only JPEG, PNG, GIF, and WebP are allowed." });
        }

        // Validate file size (max 10MB)
        if (file.Length > 10 * 1024 * 1024)
        {
          return BadRequest(new { error = "File size too large. Maximum size is 10MB." });
        }

        using var stream = file.OpenReadStream();

        var uploadParams = new ImageUploadParams()
        {
          File = new FileDescription(file.FileName, stream),
          UseFilename = true,
          UniqueFilename = true,
          Overwrite = false,
          Folder = "inventory_images", // Optional: organize images in folders
          Transformation = new Transformation()
            .Width(800).Height(600).Crop("limit") // Limit size while maintaining aspect ratio
            .Quality("auto") // Optimize quality automatically
            .FetchFormat("auto") // Use best format for browser
        };

        var uploadResult = await _cloudinary.UploadAsync(uploadParams);

        if (uploadResult.Error != null)
        {
          _logger.LogError("Cloudinary upload error: {Error}", uploadResult.Error.Message);
          return StatusCode(500, new { error = "Upload failed", details = uploadResult.Error.Message });
        }

        return Ok(new
        {
          url = uploadResult.SecureUrl.ToString(),
          publicId = uploadResult.PublicId,
          width = uploadResult.Width,
          height = uploadResult.Height,
          format = uploadResult.Format,
          bytes = uploadResult.Bytes
        });
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Error uploading image");
        return StatusCode(500, new { error = "Internal server error during upload" });
      }
    }

    // GET: api/upload/image/{publicId}
    [HttpGet("image/{publicId}")]
    public ActionResult<object> GetImageUrl(string publicId)
    {
      try
      {
        if (string.IsNullOrEmpty(publicId))
        {
          return BadRequest(new { error = "Public ID is required" });
        }

        // Generate different sized URLs
        var originalUrl = _cloudinary.Api.UrlImgUp.Transform(new Transformation()).BuildUrl(publicId);
        var thumbnailUrl = _cloudinary.Api.UrlImgUp.Transform(new Transformation().Width(150).Height(150).Crop("fill")).BuildUrl(publicId);
        var mediumUrl = _cloudinary.Api.UrlImgUp.Transform(new Transformation().Width(400).Height(400).Crop("limit")).BuildUrl(publicId);

        return Ok(new
        {
          publicId = publicId,
          originalUrl = originalUrl,
          thumbnailUrl = thumbnailUrl,
          mediumUrl = mediumUrl
        });
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Error getting image URL for publicId: {PublicId}", publicId);
        return StatusCode(500, new { error = "Internal server error" });
      }
    }

    // DELETE: api/upload/image/{publicId}
    [HttpDelete("image/{publicId}")]
    public async Task<ActionResult> DeleteImage(string publicId)
    {
      try
      {
        if (string.IsNullOrEmpty(publicId))
        {
          return BadRequest(new { error = "Public ID is required" });
        }

        var deletionParams = new DeletionParams(publicId)
        {
          ResourceType = ResourceType.Image
        };

        var deletionResult = await _cloudinary.DestroyAsync(deletionParams);

        if (deletionResult.Result == "ok")
        {
          return Ok(new { message = "Image deleted successfully", publicId = publicId });
        }
        else
        {
          _logger.LogWarning("Failed to delete image with publicId: {PublicId}. Result: {Result}", publicId, deletionResult.Result);
          return NotFound(new { error = "Image not found or already deleted" });
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Error deleting image with publicId: {PublicId}", publicId);
        return StatusCode(500, new { error = "Internal server error during deletion" });
      }
    }

    // GET: api/upload/images
    [HttpGet("images")]
    public async Task<ActionResult<object>> GetImages([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
      try
      {
        var listParams = new ListResourcesParams()
        {
          ResourceType = ResourceType.Image,
          MaxResults = pageSize,
          NextCursor = page > 1 ? $"page_{page}" : null // This is simplified; real pagination would use actual cursor
        };

        var listResult = await _cloudinary.ListResourcesAsync(listParams);

        var images = listResult.Resources.Select(resource => new
        {
          publicId = resource.PublicId,
          url = resource.SecureUrl,
          createdAt = resource.CreatedAt,
          format = resource.Format,
          width = resource.Width,
          height = resource.Height,
          bytes = resource.Bytes
        });

        return Ok(new
        {
          images = images,
          hasMore = !string.IsNullOrEmpty(listResult.NextCursor)
        });
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Error listing images");
        return StatusCode(500, new { error = "Internal server error while listing images" });
      }
    }
  }
}
