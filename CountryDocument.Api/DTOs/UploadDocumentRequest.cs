
using System.ComponentModel.DataAnnotations;

namespace CountryDocument.Api.DTOs;

public class UploadDocumentRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;
}
