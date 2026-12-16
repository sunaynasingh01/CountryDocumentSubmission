using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.Models
{
    public class DocumentSnapShot
    {
        public int Id { get; set; }

        public int SubmissionId { get; set; }

        public Submission? Submission { get; set; }

        public int VersionNumber { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        public string StorageKey { get; set; } = string.Empty;

        [MaxLength(100)]
        public string ContentType { get; set; } = string.Empty;

        public long FileSizeBytes { get; set; }

        public int UploadedByUserId { get; set; }
        public User? UploadedByUser { get; set; }

        public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;

        [MaxLength(64)]
        public string? FileHash { get; set; }
    }
}
