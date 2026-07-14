using ImageStorage.API.Domain.Entities;
using ImageStorage.API.Domain.Models;
using ImageStorage.API.Infrastructure.Data;
using ImageStorage.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ImageStorage.API.Services;

/// <summary>
/// Core image service — orchestrates validation, processing, storage, and DB persistence.
/// Reusable: inject IImageService into any feature module.
/// </summary>
public class ImageService : IImageService
{
    private readonly AppDbContext _db;
    private readonly ImageProcessingService _processor;
    private readonly SupabaseStorageService _storage;
    private readonly ILogger<ImageService> _logger;

    public ImageService(
        AppDbContext db,
        ImageProcessingService processor,
        SupabaseStorageService storage,
        ILogger<ImageService> logger)
    {
        _db = db;
        _processor = processor;
        _storage = storage;
        _logger = logger;
    }

    public async Task<ImageResponse> UploadAsync(
        ImageUploadRequest request,
        string uploaderId,
        string? uploaderName = null,
        CancellationToken ct = default)
    {
        var file = request.File;

        // 1 — MIME & size validation
        var (isValid, error) = _processor.ValidateFile(file.ContentType, file.Length);
        if (!isValid)
            throw new InvalidOperationException(error);

        // 2 — Magic bytes check (prevents disguised malicious files; SVG exempt — XML text has no binary signature)
        await using var stream = file.OpenReadStream();
        if (!_processor.ValidateMagicBytes(stream, file.ContentType))
            throw new InvalidOperationException("File content does not match a valid image format.");

        stream.Position = 0;

        // 3 — Compress / convert
        var processed = await _processor.ProcessAsync(stream, file.ContentType, ct);

        // 4 — Generate unique storage path: yyyy/MM/guid.ext
        var uniqueId = Guid.NewGuid().ToString("N");
        var datePath = DateTimeOffset.UtcNow.ToString("yyyy/MM");
        var fileName = $"{uniqueId}{processed.Extension}";
        var storagePath = $"{datePath}/{fileName}";

        // 5 — Upload to Supabase Storage
        await _storage.UploadAsync(processed.Data, storagePath, processed.MimeType, request.IsPublic, ct);

        // 6 — Build public URL (null for private images)
        string? publicUrl = request.IsPublic ? _storage.GetPublicUrl(storagePath) : null;

        // 7 — Persist metadata (if DB save fails, roll back the storage upload)
        var entity = new ImageEntity
        {
            FileName = fileName,
            OriginalName = file.FileName,
            StoragePath = storagePath,
            PublicUrl = publicUrl,
            FileSize = processed.Data.Length,
            MimeType = processed.MimeType,
            Width = processed.Width > 0 ? processed.Width : null,
            Height = processed.Height > 0 ? processed.Height : null,
            IsPublic = request.IsPublic,
            Tags = request.Tags ?? Array.Empty<string>(),
            Description = request.Description,
            UploaderId = uploaderId,
            UploaderName = uploaderName
        };

        try
        {
            _db.Images.Add(entity);
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception dbEx)
        {
            // Compensating delete — remove the orphaned file from storage
            _logger.LogError(dbEx, "DB save failed after upload {Path}. Rolling back storage.", storagePath);
            await _storage.DeleteAsync(storagePath, request.IsPublic, ct);
            throw;
        }

        _logger.LogInformation("Image {Id} uploaded by {Uploader}", entity.Id, uploaderId);

        return MapToResponse(entity);
    }

    public async Task<ImageResponse?> GetByIdAsync(Guid id, string? requesterId = null, CancellationToken ct = default)
    {
        var entity = await _db.Images.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);

        if (entity is null) return null;

        // Access control: private images only accessible by owner
        if (!entity.IsPublic && entity.UploaderId != requesterId)
            return null;

        var response = MapToResponse(entity);

        // Attach signed URL for private images
        if (!entity.IsPublic && entity.UploaderId == requesterId)
            response.SignedUrl = await _storage.CreateSignedUrlAsync(entity.StoragePath, 3600, ct);

        return response;
    }

    public async Task<PagedResult<ImageResponse>> SearchAsync(
        ImageSearchQuery query,
        string? requesterId = null,
        CancellationToken ct = default)
    {
        var q = _db.Images.AsNoTracking();

        // Access control filter
        if (requesterId is not null)
            q = q.Where(i => i.IsPublic || i.UploaderId == requesterId);
        else
            q = q.Where(i => i.IsPublic);

        // Filters
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.ToLower();
            q = q.Where(i =>
                i.OriginalName.ToLower().Contains(search) ||
                (i.Description != null && i.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.MimeType))
            q = q.Where(i => i.MimeType == query.MimeType);

        if (query.IsPublic.HasValue)
            q = q.Where(i => i.IsPublic == query.IsPublic.Value);

        if (!string.IsNullOrWhiteSpace(query.UploaderId))
            q = q.Where(i => i.UploaderId == query.UploaderId);

        if (query.Tags is { Length: > 0 })
            q = q.Where(i => i.Tags.Any(t => query.Tags.Contains(t)));

        // Sorting
        q = (query.SortBy.ToLower(), query.SortDirection.ToLower()) switch
        {
            ("file_size", "asc")    => q.OrderBy(i => i.FileSize),
            ("file_size", _)        => q.OrderByDescending(i => i.FileSize),
            ("original_name", "asc") => q.OrderBy(i => i.OriginalName),
            ("original_name", _)    => q.OrderByDescending(i => i.OriginalName),
            ("created_at", "asc")   => q.OrderBy(i => i.CreatedAt),
            _                       => q.OrderByDescending(i => i.CreatedAt)
        };

        var totalCount = await q.LongCountAsync(ct);

        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var page = Math.Max(query.Page, 1);
        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<ImageResponse>
        {
            Items = items.Select(MapToResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<bool> DeleteAsync(Guid id, string requesterId, CancellationToken ct = default)
    {
        var entity = await _db.Images.FirstOrDefaultAsync(i => i.Id == id, ct);

        if (entity is null) return false;

        // Only the owner can delete
        if (entity.UploaderId != requesterId)
            throw new UnauthorizedAccessException("You do not have permission to delete this image.");

        // Remove from Supabase Storage
        await _storage.DeleteAsync(entity.StoragePath, entity.IsPublic, ct);

        // Soft delete — preserves audit trail
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Image {Id} soft-deleted by {Requester}", id, requesterId);
        return true;
    }

    public async Task<string?> GetSignedUrlAsync(Guid id, string requesterId, int expiresInSeconds = 3600, CancellationToken ct = default)
    {
        var entity = await _db.Images.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);

        if (entity is null || entity.UploaderId != requesterId) return null;
        if (entity.IsPublic) return entity.PublicUrl;

        return await _storage.CreateSignedUrlAsync(entity.StoragePath, expiresInSeconds, ct);
    }

    public async Task<ImageResponse?> UpdateMetadataAsync(
        Guid id,
        UpdateImageMetadataRequest request,
        string requesterId,
        CancellationToken ct = default)
    {
        var entity = await _db.Images.FirstOrDefaultAsync(i => i.Id == id, ct);

        if (entity is null) return null;
        if (entity.UploaderId != requesterId)
            throw new UnauthorizedAccessException("You do not have permission to update this image.");

        if (request.Description is not null) entity.Description = request.Description;
        if (request.Tags is not null) entity.Tags = request.Tags;

        if (request.IsPublic.HasValue && request.IsPublic.Value != entity.IsPublic)
        {
            // Visibility changed — move the file to the correct bucket
            var newIsPublic = request.IsPublic.Value;
            var fileBytes = await _storage.DownloadAsync(entity.StoragePath, entity.IsPublic, ct);
            await _storage.UploadAsync(fileBytes, entity.StoragePath, entity.MimeType, newIsPublic, ct);
            await _storage.DeleteAsync(entity.StoragePath, entity.IsPublic, ct);

            entity.IsPublic = newIsPublic;
            entity.PublicUrl = newIsPublic ? _storage.GetPublicUrl(entity.StoragePath) : null;
        }

        entity.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        return MapToResponse(entity);
    }

    // ─── Mapping ────────────────────────────────────────────────────────────

    private static ImageResponse MapToResponse(ImageEntity entity) => new()
    {
        Id = entity.Id,
        FileName = entity.FileName,
        OriginalName = entity.OriginalName,
        StoragePath = entity.StoragePath,
        PublicUrl = entity.PublicUrl,
        FileSize = entity.FileSize,
        MimeType = entity.MimeType,
        Width = entity.Width,
        Height = entity.Height,
        IsPublic = entity.IsPublic,
        Tags = entity.Tags,
        Description = entity.Description,
        UploaderId = entity.UploaderId,
        UploaderName = entity.UploaderName,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };
}
