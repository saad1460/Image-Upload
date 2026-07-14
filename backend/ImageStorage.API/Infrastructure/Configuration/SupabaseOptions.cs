namespace ImageStorage.API.Infrastructure.Configuration;

public class SupabaseOptions
{
    public const string SectionName = "Supabase";

    public string Url { get; set; } = string.Empty;
    public string AnonKey { get; set; } = string.Empty;
    public string ServiceRoleKey { get; set; } = string.Empty;
    public string JwtSecret { get; set; } = string.Empty;
    public string PublicBucket { get; set; } = "images-public";
    public string PrivateBucket { get; set; } = "images-private";
}

public class ImageUploadOptions
{
    public const string SectionName = "ImageUpload";

    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024; // 10 MB
    public string[] AllowedMimeTypes { get; set; } =
    [
        "image/jpeg",
        "image/png",
        "image/webp",
        "image/gif",
        "image/svg+xml"
    ];
    public int MaxWidthPx { get; set; } = 4096;
    public int MaxHeightPx { get; set; } = 4096;
    public int CompressionQuality { get; set; } = 85;
    public bool GenerateWebP { get; set; } = true;
}
