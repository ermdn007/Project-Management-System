namespace Backend.Common;

// B-07: yüklenebilecek dosya türleri bir İZİN LİSTESİDİR (engel listesi değil: bilinmeyen her şey reddedilir).
// İçerik türünü istemci değil sunucu belirler; ayrıca dosyanın ilk baytları uzantısıyla uyumlu olmalıdır
// ("sahte.png" adlı bir .exe geçemez). SVG ve HTML bilerek yok: içlerine betik gömülebilir.
public static class FileTypePolicy
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Gif = "GIF8"u8.ToArray();
    private static readonly byte[] Pdf = "%PDF-"u8.ToArray();
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04];
    private static readonly byte[] OleCompound = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
    private static readonly byte[] Webm = [0x1A, 0x45, 0xDF, 0xA3];

    private static bool StartsWith(byte[] header, byte[] prefix) =>
        header.Length >= prefix.Length && header.AsSpan(0, prefix.Length).SequenceEqual(prefix);

    private static bool IsText(byte[] header) => !header.Contains((byte)0);

    private static readonly Dictionary<string, (string ContentType, Func<byte[], bool> HeaderMatches)> Allowed = new()
    {
        [".png"] = ("image/png", h => StartsWith(h, Png)),
        [".jpg"] = ("image/jpeg", h => StartsWith(h, Jpeg)),
        [".jpeg"] = ("image/jpeg", h => StartsWith(h, Jpeg)),
        [".gif"] = ("image/gif", h => StartsWith(h, Gif)),
        [".webp"] = ("image/webp", h => h.Length >= 12 && StartsWith(h, "RIFF"u8.ToArray()) && h.AsSpan(8, 4).SequenceEqual("WEBP"u8)),
        [".mp4"] = ("video/mp4", h => h.Length >= 8 && h.AsSpan(4, 4).SequenceEqual("ftyp"u8)),
        [".webm"] = ("video/webm", h => StartsWith(h, Webm)),
        [".pdf"] = ("application/pdf", h => StartsWith(h, Pdf)),
        [".doc"] = ("application/msword", h => StartsWith(h, OleCompound)),
        [".xls"] = ("application/vnd.ms-excel", h => StartsWith(h, OleCompound)),
        [".ppt"] = ("application/vnd.ms-powerpoint", h => StartsWith(h, OleCompound)),
        [".docx"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", h => StartsWith(h, Zip)),
        [".xlsx"] = ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", h => StartsWith(h, Zip)),
        [".pptx"] = ("application/vnd.openxmlformats-officedocument.presentationml.presentation", h => StartsWith(h, Zip)),
        [".zip"] = ("application/zip", h => StartsWith(h, Zip)),
        [".txt"] = ("text/plain", IsText),
        [".csv"] = ("text/csv", IsText),
    };

    // <input accept="..."> ve hata mesajı için.
    public static string AllowedExtensionsText => string.Join(", ", Allowed.Keys);

    // Sunucunun belirlediği içerik türü; izin verilmeyen uzantı için null.
    public static string? ContentTypeFor(string fileName) =>
        Allowed.TryGetValue(Path.GetExtension(fileName).ToLowerInvariant(), out var entry) ? entry.ContentType : null;

    public static bool HeaderMatches(string fileName, byte[] header) =>
        Allowed.TryGetValue(Path.GetExtension(fileName).ToLowerInvariant(), out var entry) && entry.HeaderMatches(header);
}
