using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.Models
{
    public class Distribution
    {
        public int Id { get; set; }

        public int SubmissionId { get; set; }
        public Submission? Submission { get; set; }

        [Required]
        [MaxLength(200)]
        public string RecipientName { get; set; } = string.Empty;

        public int DistributedByUserId { get; set; }
        public User? DistributedByUser { get; set; }

        public DateTime DistributedAtUtc { get; set; } = DateTime.UtcNow;

        public string Status { get; set; } = "Completed";
    }
}