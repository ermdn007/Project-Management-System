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
            throw new ValidationException("file.empty", "An empty file cannot be uploaded.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            var maxMb = MaxFileSizeBytes / (1024 * 1024);
            throw new ValidationException("file.tooLarge", $"File size cannot exceed {maxMb}MB.", new { maxMb });
        }

        // B-07 / B-12: yalnızca izin listesindeki uzantılar; uzantı küçük harfe çevrilir, diskteki ad GUID + güvenli uzantıdır.
        if (FileTypePolicy.ContentTypeFor(file.FileName) is null)
        {
            throw new ValidationException(
                "file.typeNotAllowed",
                $"This file type is not allowed. Allowed types: {FileTypePolicy.AllowedExtensionsText}.",
                new { allowed = FileTypePolicy.AllowedExtensionsText });
        }

        // İçeriğin ilk baytları uzantıyla uyumlu olmalı (ör. .png adıyla gelen bir .exe reddedilir).
        var header = new byte[512];
        int read;
        await using (var probe = file.OpenReadStream())
        {
            read = await probe.ReadAsync(header);
        }

        if (!FileTypePolicy.HeaderMatches(file.FileName, header.AsSpan(0, read).ToArray()))
        {
            throw new ValidationException("file.contentMismatch", "File content does not match its extension.");
        }

        var storedFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var path = Path.Combine(_uploadsDirectory, storedFileName);

        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);

        return (storedFileName, file.Length);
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
