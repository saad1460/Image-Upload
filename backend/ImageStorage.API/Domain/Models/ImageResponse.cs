namespace ImageStorage.API.Domain.Models;

public class ImageResponse
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string? PublicUrl { get; set; }
    public long FileSize { get; set; }
    public string MimeType { get; set; } = string.Empty;
    public int? Width { get; set; }
    public int? Height { get; set; }
    public bool IsPublic { get; set; }
    public string[] Tags { get; set; } = Array.Empty<string>();
    public string? Description { get; set; }
    public string UploaderId { get; set; } = string.Empty;
    public string? UploaderName { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Signed URL for private images, valid for a limited time</summary>
    public string? SignedUrl { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public long TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

public class ImageSearchQuery
{
    public string? Search { get; set; }
    public string? MimeType { get; set; }
    public string[]? Tags { get; set; }
    public bool? IsPublic { get; set; }
    public string? UploaderId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "created_at";
    public string SortDirection { get; set; } = "desc";
}
