using ImageStorage.API.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace ImageStorage.API.Services;

/// <summary>
/// Wraps all Supabase Storage bucket operations.
/// Swap this class out to change storage providers without touching business logic.
/// </summary>
public class SupabaseStorageService
{
    private readonly Supabase.Client _supabase;
    private readonly SupabaseOptions _options;
    private readonly ILogger<SupabaseStorageService> _logger;

    public SupabaseStorageService(
        Supabase.Client supabase,
        IOptions<SupabaseOptions> options,
        ILogger<SupabaseStorageService> logger)
    {
        _supabase = supabase;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Uploads raw bytes to the appropriate bucket and returns the storage path.
    /// </summary>
    public async Task<string> UploadAsync(
        byte[] data,
        string storagePath,
        string mimeType,
        bool isPublic,
        CancellationToken ct = default)
    {
        var bucketId = isPublic ? _options.PublicBucket : _options.PrivateBucket;

        try
        {
            var bucket = _supabase.Storage.From(bucketId);
            await bucket.Upload(data, storagePath, new Supabase.Storage.FileOptions
            {
                ContentType = mimeType,
                Upsert = false
            });

            _logger.LogInformation("Uploaded {Path} → bucket '{Bucket}'", storagePath, bucketId);
            return storagePath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Storage upload failed: {Path} → bucket '{Bucket}'", storagePath, bucketId);
            throw;
        }
    }

    /// <summary>
    /// Returns the public CDN URL for an object in the public bucket.
    /// </summary>
    public string GetPublicUrl(string storagePath)
    {
        return _supabase.Storage
            .From(_options.PublicBucket)
            .GetPublicUrl(storagePath);
    }

    /// <summary>
    /// Creates a time-limited signed URL for an object in the private bucket.
    /// </summary>
    public async Task<string> CreateSignedUrlAsync(
        string storagePath,
        int expiresInSeconds = 3600,
        CancellationToken ct = default)
    {
        var url = await _supabase.Storage
            .From(_options.PrivateBucket)
            .CreateSignedUrl(storagePath, expiresInSeconds);

        return url ?? throw new InvalidOperationException($"Could not generate signed URL for {storagePath}");
    }

    /// <summary>
    /// Downloads raw bytes from a bucket. Used when moving a file between public/private buckets.
    /// </summary>
    public async Task<byte[]> DownloadAsync(string storagePath, bool isPublic, CancellationToken ct = default)
    {
        var bucketId = isPublic ? _options.PublicBucket : _options.PrivateBucket;
        var bytes = await _supabase.Storage.From(bucketId).Download(storagePath, null);
        return bytes ?? throw new InvalidOperationException($"Could not download {storagePath} from bucket '{bucketId}'");
    }

    /// <summary>
    /// Removes a file from storage. Logs a warning but does not throw if removal fails,
    /// so the caller can still clean up the database record.
    /// </summary>
    public async Task DeleteAsync(string storagePath, bool isPublic, CancellationToken ct = default)
    {
        var bucketId = isPublic ? _options.PublicBucket : _options.PrivateBucket;

        try
        {
            await _supabase.Storage
                .From(bucketId)
                .Remove(new List<string> { storagePath });

            _logger.LogInformation("Deleted {Path} from bucket '{Bucket}'", storagePath, bucketId);
        }
        catch (Exception ex)
        {
            // Non-fatal: log but allow the caller to continue with DB soft-delete
            _logger.LogWarning(ex, "Storage delete failed (non-fatal): {Path} from bucket '{Bucket}'", storagePath, bucketId);
        }
    }
}
