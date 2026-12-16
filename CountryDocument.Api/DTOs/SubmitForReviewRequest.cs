
using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.DTOs;

public class SubmitForReviewRequest
{
    [Required]
    public int ReviewerId { get; set; }
}
