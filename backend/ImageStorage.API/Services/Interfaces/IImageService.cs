using ImageStorage.API.Domain.Models;

namespace ImageStorage.API.Services.Interfaces;

/// <summary>
/// Core image service interface — implement this to plug image uploads
/// into any module in the application.
/// </summary>
public interface IImageService
{
    /// <summary>Upload, compress, and persist a new image.</summary>
    Task<ImageResponse> UploadAsync(ImageUploadRequest request, string uploaderId, string? uploaderName = null, CancellationToken ct = default);

    /// <summary>Get a single image by ID. Returns signed URL for private images.</summary>
    Task<ImageResponse?> GetByIdAsync(Guid id, string? requesterId = null, CancellationToken ct = default);

    /// <summary>Paginated, searchable list of images.</summary>
    Task<PagedResult<ImageResponse>> SearchAsync(ImageSearchQuery query, string? requesterId = null, CancellationToken ct = default);

    /// <summary>Soft-delete metadata + remove file from Supabase Storage.</summary>
    Task<bool> DeleteAsync(Guid id, string requesterId, CancellationToken ct = default);

    /// <summary>Generate a short-lived signed URL for a private image.</summary>
    Task<string?> GetSignedUrlAsync(Guid id, string requesterId, int expiresInSeconds = 3600, CancellationToken ct = default);

    /// <summary>Update image metadata (tags, description, visibility).</summary>
    Task<ImageResponse?> UpdateMetadataAsync(Guid id, UpdateImageMetadataRequest request, string requesterId, CancellationToken ct = default);
}
