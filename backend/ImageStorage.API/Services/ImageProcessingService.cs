using ImageStorage.API.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace ImageStorage.API.Services;

public class ProcessedImage
{
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public string MimeType { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
}

/// <summary>
/// Validates, resizes, and compresses images using SkiaSharp (MIT/free).
/// Fully decoupled — reuse this service anywhere in the application.
/// </summary>
public class ImageProcessingService
{
    private readonly ImageUploadOptions _options;
    private readonly ILogger<ImageProcessingService> _logger;

    // Magic-byte signatures for supported raster formats
    // SVG is XML text so has no binary magic bytes — handled separately
    private static readonly string[] AllowedMagicSignatures =
    [
        "FFD8FF",   // JPEG
        "89504E47", // PNG
        "47494638", // GIF
        "52494646", // WEBP (RIFF header)
    ];

    public ImageProcessingService(
        IOptions<ImageUploadOptions> options,
        ILogger<ImageProcessingService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Reads the first 8 bytes and compares against known image headers.
    /// SVGs are XML text — validated by MIME type only, not magic bytes.
    /// Resets the stream position afterwards.
    /// </summary>
    public bool ValidateMagicBytes(Stream stream, string mimeType)
    {
        // SVGs are XML/text — no binary signature to check
        if (mimeType.Equals("image/svg+xml", StringComparison.OrdinalIgnoreCase))
            return true;

        var header = new byte[8];
        var pos = stream.Position;
        _ = stream.Read(header, 0, header.Length);
        stream.Position = pos;

        var hex = BitConverter.ToString(header).Replace("-", "");
        return AllowedMagicSignatures.Any(sig =>
            hex.StartsWith(sig, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Checks MIME type allowlist and file-size limit from configuration.
    /// </summary>
    public (bool IsValid, string? Error) ValidateFile(string mimeType, long fileSize)
    {
        if (!_options.AllowedMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase))
            return (false, $"'{mimeType}' is not allowed. Allowed: {string.Join(", ", _options.AllowedMimeTypes)}");

        if (fileSize > _options.MaxFileSizeBytes)
            return (false, $"File exceeds the {_options.MaxFileSizeBytes / 1024 / 1024} MB size limit.");

        return (true, null);
    }

    /// <summary>
    /// Loads the image, resizes if needed, and encodes to JPEG/WebP.
    /// SVGs are passed through unchanged.
    /// GIFs are passed through (SkiaSharp does not support animated GIF encoding).
    /// </summary>
    public async Task<ProcessedImage> ProcessAsync(
        Stream inputStream,
        string originalMimeType,
        CancellationToken ct = default)
    {
        // SVG — pass through without raster processing
        if (originalMimeType.Equals("image/svg+xml", StringComparison.OrdinalIgnoreCase))
        {
            var svgBytes = new MemoryStream();
            await inputStream.CopyToAsync(svgBytes, ct);
            return new ProcessedImage
            {
                Data = svgBytes.ToArray(),
                MimeType = "image/svg+xml",
                Extension = ".svg"
            };
        }

        // GIF — pass through (animated GIF support would need extra lib)
        if (originalMimeType.Equals("image/gif", StringComparison.OrdinalIgnoreCase))
        {
            var gifBytes = new MemoryStream();
            await inputStream.CopyToAsync(gifBytes, ct);
            return new ProcessedImage
            {
                Data = gifBytes.ToArray(),
                MimeType = "image/gif",
                Extension = ".gif"
            };
        }

        // Read all bytes (SkiaSharp works with byte arrays / memory)
        byte[] rawBytes;
        using (var ms = new MemoryStream())
        {
            await inputStream.CopyToAsync(ms, ct);
            rawBytes = ms.ToArray();
        }

        // Decode with SkiaSharp
        using var skBitmap = SKBitmap.Decode(rawBytes)
            ?? throw new InvalidOperationException("Could not decode image data.");

        _logger.LogDebug("Decoded image: {W}x{H}", skBitmap.Width, skBitmap.Height);

        // Resize if dimensions exceed maximums (maintain aspect ratio)
        SKBitmap workBitmap = skBitmap;
        bool needsDispose = false;

        if (skBitmap.Width > _options.MaxWidthPx || skBitmap.Height > _options.MaxHeightPx)
        {
            var (newW, newH) = CalculateSize(skBitmap.Width, skBitmap.Height,
                _options.MaxWidthPx, _options.MaxHeightPx);

            workBitmap = skBitmap.Resize(
                             new SKImageInfo(newW, newH),
                             new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                         ?? throw new InvalidOperationException("Image resize failed.");
            needsDispose = true;
            _logger.LogDebug("Resized to {W}x{H}", newW, newH);
        }

        try
        {
            using var skImage = SKImage.FromBitmap(workBitmap);

            // Encode: WebP if configured, otherwise JPEG
            SKEncodedImageFormat targetFormat;
            string mimeType;
            string extension;

            if (_options.GenerateWebP)
            {
                targetFormat = SKEncodedImageFormat.Webp;
                mimeType = "image/webp";
                extension = ".webp";
            }
            else
            {
                targetFormat = SKEncodedImageFormat.Jpeg;
                mimeType = "image/jpeg";
                extension = ".jpg";
            }

            using var encoded = skImage.Encode(targetFormat, _options.CompressionQuality)
                ?? throw new InvalidOperationException("Image encoding failed.");

            return new ProcessedImage
            {
                Data = encoded.ToArray(),
                MimeType = mimeType,
                Extension = extension,
                Width = workBitmap.Width,
                Height = workBitmap.Height
            };
        }
        finally
        {
            if (needsDispose) workBitmap.Dispose();
        }
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static (int width, int height) CalculateSize(
        int origW, int origH, int maxW, int maxH)
    {
        var ratioW = (double)maxW / origW;
        var ratioH = (double)maxH / origH;
        var ratio = Math.Min(ratioW, ratioH);
        return ((int)(origW * ratio), (int)(origH * ratio));
    }
}
