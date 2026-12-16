
using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.DTOs;

public class ReviewSubmissionRequest
{
    [Required]
    public bool IsApproved { get; set; }

    [MaxLength(1000)]
    public string? ReviewComment { get; set; }
}
