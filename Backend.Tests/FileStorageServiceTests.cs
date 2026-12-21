using Backend.Common;
using Xunit;

namespace Backend.Tests;

// B-07 (docs/guvenlik/BULGULAR.md): her türlü dosya (.html, .exe) kabul ediliyor ve içerik türü istemcinin
// söylediği gibi saklanıyordu. B-12: 300 karakterlik uzantı 500 veriyordu. Artık yalnızca izin verilen
// uzantılar, içeriği uzantısıyla uyumluysa kabul edilir ve içerik türünü sunucu belirler.
public class FileStorageServiceTests
{
    [Theory]
    [InlineData("kotu.exe")]
    [InlineData("sayfa.html")]
    [InlineData("resim.svg")]
    [InlineData("betik.js")]
    [InlineData("toplu.bat")]
    [InlineData("uzantisiz")]
    [InlineData("nokta.")]
    [InlineData("a.ht ml")]
    public async Task SaveAsync_DisallowedOrMissingExtension_IsRejected(string name)
    {
        using var uploads = new TempUploads();

        await Assert.ThrowsAsync<ValidationException>(() => uploads.Storage.SaveAsync(TempUploads.File(name)));
        Assert.Equal(0, uploads.FileCount);
    }

    [Fact]
    public async Task SaveAsync_VeryLongExtension_IsRejectedNotA500()
    {
        using var uploads = new TempUploads();

        await Assert.ThrowsAsync<ValidationException>(() => uploads.Storage.SaveAsync(TempUploads.File("a." + new string('x', 300))));
        Assert.Equal(0, uploads.FileCount);
    }

    [Theory]
    [InlineData("rapor.pdf", ".pdf")]
    [InlineData("FOTO.PNG", ".png")]
    [InlineData("foto.jpeg", ".jpeg")]
    [InlineData("arsiv.tar.zip", ".zip")]
    [InlineData("tablo.xlsx", ".xlsx")]
    [InlineData("not.txt", ".txt")]
    public async Task SaveAsync_AllowedTypes_AreKept_WithLowercaseExtension(string name, string expectedExtension)
    {
        using var uploads = new TempUploads();

        var (storedName, _) = await uploads.Storage.SaveAsync(TempUploads.File(name));

        Assert.EndsWith(expectedExtension, storedName);
        Assert.Equal(1, uploads.FileCount);
    }

    [Theory]
    [InlineData("sahte.png")]   // .exe içeriği PNG adıyla
    [InlineData("sahte.pdf")]
    [InlineData("sahte.docx")]
    [InlineData("sahte.jpg")]
    public async Task SaveAsync_ContentDoesNotMatchExtension_IsRejected(string name)
    {
        using var uploads = new TempUploads();
        var exe = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00, 0x00, 0x00, 0xFF, 0xFF };

        await Assert.ThrowsAsync<ValidationException>(() => uploads.Storage.SaveAsync(TempUploads.FileWithContent(name, exe)));
        Assert.Equal(0, uploads.FileCount);
    }

    [Fact]
    public async Task SaveAsync_TextFileWithBinaryContent_IsRejected()
    {
        using var uploads = new TempUploads();

        await Assert.ThrowsAsync<ValidationException>(() =>
            uploads.Storage.SaveAsync(TempUploads.FileWithContent("not.txt", new byte[] { 0x68, 0x00, 0x69, 0x00, 0x00 })));
    }

    [Theory]
    [InlineData("a.png", "image/png")]
    [InlineData("A.JPG", "image/jpeg")]
    [InlineData("a.pdf", "application/pdf")]
    [InlineData("a.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("a.txt", "text/plain")]
    [InlineData("a.exe", null)]
    public void ContentTypeFor_IsDecidedByTheServer_NotTheClient(string name, string? expected)
    {
        Assert.Equal(expected, FileTypePolicy.ContentTypeFor(name));
    }

    [Theory]
    [InlineData("..\\..\\..\\evil.txt")]
    [InlineData("../../etc/passwd.txt")]
    public async Task SaveAsync_PathLikeNames_StayInsideUploadsFolder(string name)
    {
        using var uploads = new TempUploads();

        var (storedName, _) = await uploads.Storage.SaveAsync(TempUploads.File(name));

        var full = Path.GetFullPath(uploads.Storage.GetPhysicalPath(storedName));
        Assert.StartsWith(Path.GetFullPath(uploads.UploadsDir), full);
        Assert.Equal(1, uploads.FileCount);
    }
}
