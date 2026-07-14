using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ImageStorage.API.Domain.Entities;

/// <summary>
/// Stores image metadata only — no binary data is persisted here.
/// Actual bytes live in Supabase Storage.
/// </summary>
[Table("images")]
public class ImageEntity
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Generated unique filename stored in Supabase (e.g. "uuid.webp")</summary>
    [Required]
    [Column("file_name")]
    public string FileName { get; set; } = string.Empty;

    /// <summary>Original filename as uploaded by the user</summary>
    [Required]
    [Column("original_name")]
    public string OriginalName { get; set; } = string.Empty;

    /// <summary>Full path inside the storage bucket (e.g. "2024/01/uuid.webp")</summary>
    [Required]
    [Column("storage_path")]
    public string StoragePath { get; set; } = string.Empty;

    /// <summary>Public CDN URL (null for private images)</summary>
    [Column("public_url")]
    public string? PublicUrl { get; set; }

    /// <summary>File size in bytes after compression</summary>
    [Column("file_size")]
    public long FileSize { get; set; }

    [Required]
    [Column("mime_type")]
    public string MimeType { get; set; } = string.Empty;

    [Column("width")]
    public int? Width { get; set; }

    [Column("height")]
    public int? Height { get; set; }

    /// <summary>Whether the image is publicly accessible via CDN</summary>
    [Column("is_public")]
    public bool IsPublic { get; set; } = true;

    [Column("tags", TypeName = "text[]")]
    public string[] Tags { get; set; } = Array.Empty<string>();

    [Column("description")]
    public string? Description { get; set; }

    /// <summary>User ID from Supabase Auth (sub claim)</summary>
    [Required]
    [Column("uploader_id")]
    public string UploaderId { get; set; } = string.Empty;

    [Column("uploader_name")]
    public string? UploaderName { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Column("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Soft delete timestamp — null means active</summary>
    [Column("deleted_at")]
    public DateTimeOffset? DeletedAt { get; set; }

    public bool IsDeleted => DeletedAt.HasValue;
}
