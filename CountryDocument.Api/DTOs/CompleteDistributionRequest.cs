
using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.DTOs;

public class CompleteDistributionRequest
{
    [Required]
    [MaxLength(200)]
    public string RecipientName { get; set; } = string.Empty;
}
