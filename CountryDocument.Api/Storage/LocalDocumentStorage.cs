using System.Security.Cryptography;
namespace CountryDocument.Api.Storage;
public sealed class LocalDocumentStorage
{
 private readonly string _storagePath;
 public const long MaxFileSizeBytes = 10 * 1024 * 1024;
 private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".docx" };
 public LocalDocumentStorage(IWebHostEnvironment env) { _storagePath=Path.Combine(env.ContentRootPath,"UploadedDocuments"); Directory.CreateDirectory(_storagePath); }
 public async Task<(string StorageKey,string FileHash)> SaveAsync(IFormFile file,CancellationToken cancellationToken=default)
 {
  if(file.Length<=0) throw new InvalidDataException("The uploaded file is empty.");
  if(file.Length>MaxFileSizeBytes) throw new InvalidDataException($"Maximum file size is {MaxFileSizeBytes/1024/1024} MB.");
  var extension=Path.GetExtension(Path.GetFileName(file.FileName));
  if(!AllowedExtensions.Contains(extension)) throw new InvalidDataException("Only PDF and DOCX files are allowed.");
  await using var input=file.OpenReadStream();
  var signature = new byte[4];
  var read = await input.ReadAsync(signature.AsMemory(0, 4), cancellationToken);
  input.Position = 0;
  if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase) && (read < 4 || signature[0] != 0x25 || signature[1] != 0x50 || signature[2] != 0x44 || signature[3] != 0x46)) throw new InvalidDataException("The file content does not look like a PDF.");
  if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase) && (read < 2 || signature[0] != 0x50 || signature[1] != 0x4B)) throw new InvalidDataException("The file content does not look like a DOCX file.");
  var key=Guid.NewGuid().ToString("N"); var path=GetPath(key);
  using var sha=SHA256.Create();
  await using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,FileOptions.Asynchronous);
  using var hashStream=new CryptoStream(output,sha,CryptoStreamMode.Write,leaveOpen:true);
  await input.CopyToAsync(hashStream,cancellationToken); await hashStream.FlushFinalBlockAsync(cancellationToken);
  return (key,Convert.ToHexString(sha.Hash!));
 }
 public Stream? OpenRead(string storageKey) { var path=GetPath(storageKey); return File.Exists(path)?new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read):null; }
 public void Delete(string storageKey) { var path=GetPath(storageKey); if(File.Exists(path)) File.Delete(path); }
 private string GetPath(string key) { if(string.IsNullOrWhiteSpace(key) || key.Any(c=>!char.IsAsciiLetterOrDigit(c))) throw new ArgumentException("Invalid storage key.",nameof(key)); return Path.Combine(_storagePath,key); }
}
