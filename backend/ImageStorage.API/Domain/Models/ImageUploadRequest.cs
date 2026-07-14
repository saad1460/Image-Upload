namespace ImageStorage.API.Domain.Models;

public class ImageUploadRequest
{
    public IFormFile File { get; set; } = null!;
    public string? Description { get; set; }
    public string[]? Tags { get; set; }
    public bool IsPublic { get; set; } = true;

    /// <summary>
    /// Optional display name for the uploader.
    /// Used as the uploader identity since there is no auth.
    /// Defaults to "anonymous" if not provided.
    /// </summary>
    public string? UploaderName { get; set; }
}
