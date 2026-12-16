using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.DTOs;

public class CreateSubmissionRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public int CountryId { get; set; }
}