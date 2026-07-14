namespace ImageStorage.API.Domain.Models;

public class UpdateImageMetadataRequest
{
    public string? Description { get; set; }
    public string[]? Tags { get; set; }
    public bool? IsPublic { get; set; }
}
