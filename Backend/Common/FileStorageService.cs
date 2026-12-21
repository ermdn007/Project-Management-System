using Microsoft.AspNetCore.Http;

namespace Backend.Common;

public class FileStorageService
{
    private const long MaxFileSizeBytes = 20 * 1024 * 1024;

    private readonly string _uploadsDirectory;

    public FileStorageService(IWebHostEnvironment env)
    {
        _uploadsDirectory = Path.Combine(env.ContentRootPath, "Uploads");
        Directory.CreateDirectory(_uploadsDirectory);
    }

    public async Task<(string StoredFileName, long SizeBytes)> SaveAsync(IFormFile file)
    {
        if (file.Length == 0)
        {
            throw new ValidationException("Boş dosya yüklenemez.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new ValidationException("Dosya boyutu 20MB'ı aşamaz.");
        }

        var storedFileName = $"{Guid.NewGuid()}{SafeExtension(file.FileName)}";
        var path = Path.Combine(_uploadsDirectory, storedFileName);

        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);

        return (storedFileName, file.Length);
    }

    // B-12: uzantı istemciden gelir; çok uzun ya da garip karakterli olursa geçersiz dosya adı üretip 500
    // fırlatıyordu. Yalnızca kısa, harf/rakam uzantı korunur; aksi halde dosya uzantısız saklanır
    // (indirirken kullanılan ad ve tür veritabanında ayrıca tutulur, diskteki ad yalnızca GUID'dir).
    private static string SafeExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return extension.Length is > 1 and <= 11 && extension.Skip(1).All(char.IsAsciiLetterOrDigit) ? extension : string.Empty;
    }

    public string GetPhysicalPath(string storedFileName) => Path.Combine(_uploadsDirectory, storedFileName);

    public void Delete(string storedFileName)
    {
        var path = GetPhysicalPath(storedFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
