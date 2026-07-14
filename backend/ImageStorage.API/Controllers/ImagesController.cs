using ImageStorage.API.Domain.Models;
using ImageStorage.API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImageStorage.API.Controllers;

/// <summary>
/// Image upload, retrieval, search, and deletion endpoints.
/// No authentication required — uploader is tracked by a caller-supplied name or defaults to "anonymous".
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ImagesController : ControllerBase
{
    private readonly IImageService _imageService;

    public ImagesController(IImageService imageService)
    {
        _imageService = imageService;
    }

    // ─── Upload ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Upload a new image.
    /// Validates file type and size, compresses/converts the image,
    /// generates a unique filename, stores it in Supabase Storage,
    /// and saves all metadata to the database.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ImageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(
        [FromForm] ImageUploadRequest request,
        CancellationToken ct)
    {
        if (request.File is null || request.File.Length == 0)
            return BadRequest(new { error = "No file provided." });

        try
        {
            // Use supplied uploader name or fall back to "anonymous"
            var uploaderId = string.IsNullOrWhiteSpace(request.UploaderName)
                ? "anonymous"
                : request.UploaderName.Trim().ToLowerInvariant().Replace(" ", "_");

            var result = await _imageService.UploadAsync(request, uploaderId, request.UploaderName, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ─── Get by ID ───────────────────────────────────────────────────────────

    /// <summary>
    /// Retrieve a single image record by ID.
    /// Public images are accessible by everyone.
    /// Private images return a time-limited signed URL.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ImageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        [FromQuery] string? uploaderId = null,
        CancellationToken ct = default)
    {
        var result = await _imageService.GetByIdAsync(id, uploaderId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    // ─── Search / List ────────────────────────────────────────────────────────

    /// <summary>
    /// Search and list images with pagination.
    /// Supports filtering by name, MIME type, visibility, tags, and uploader.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ImageResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] ImageSearchQuery query,
        CancellationToken ct)
    {
        var result = await _imageService.SearchAsync(query, null, ct);
        return Ok(result);
    }

    // ─── Signed URL ───────────────────────────────────────────────────────────

    /// <summary>
    /// Generate a time-limited signed URL for a private image.
    /// Caller must supply the uploaderId that owns the image.
    /// </summary>
    [HttpGet("{id:guid}/signed-url")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSignedUrl(
        Guid id,
        [FromQuery] string uploaderId,
        [FromQuery] int expiresInSeconds = 3600,
        CancellationToken ct = default)
    {
        var url = await _imageService.GetSignedUrlAsync(id, uploaderId, expiresInSeconds, ct);
        return url is null ? NotFound() : Ok(new { signedUrl = url, expiresInSeconds });
    }

    // ─── Update Metadata ──────────────────────────────────────────────────────

    /// <summary>
    /// Update description, tags, or public/private visibility.
    /// Caller must supply the uploaderId that owns the image.
    /// </summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(ImageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateMetadata(
        Guid id,
        [FromBody] UpdateImageMetadataRequest request,
        [FromQuery] string uploaderId,
        CancellationToken ct)
    {
        try
        {
            var result = await _imageService.UpdateMetadataAsync(id, request, uploaderId, ct);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // ─── Delete ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Delete an image — removes the file from Supabase Storage
    /// and soft-deletes the metadata record from the database.
    /// Caller must supply the uploaderId that owns the image.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromQuery] string uploaderId,
        CancellationToken ct)
    {
        try
        {
            var deleted = await _imageService.DeleteAsync(id, uploaderId, ct);
            return deleted ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
