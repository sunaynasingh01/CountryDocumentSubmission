using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.Models
{
    public class Submission
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public int CountryId { get; set; }

        public Country? Country { get; set; }

        // Editor who created the submission
        public int CreatedByUserId { get; set; }

        public User? CreatedByUser { get; set; }

        // Reviewer assigned to this submission
        public int? AssignedReviewerId { get; set; }

        public User? AssignedReviewer { get; set; }

        public SubmissionStatus Status { get; set; }
            = SubmissionStatus.Draft;

        public int CurrentVersionNumber { get; set; } = 0;

        public DateTime CreatedAtUtc { get; set; }
            = DateTime.UtcNow;

        public DateTime? SubmittedAtUtc { get; set; }

        public DateTime? ReviewedAtUtc { get; set; }

        public string? ReviewComment { get; set; }
        public int? ApprovedVersionNumber { get; set; }

        // Complete document version history
        public ICollection<DocumentSnapShot> DocumentSnapshots
        { get; set; } = new List<DocumentSnapShot>();
    }
}
