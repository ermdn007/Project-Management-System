using Xunit;

namespace Backend.Tests;

// B-12 (docs/guvenlik/BULGULAR.md): 300 karakterlik dosya uzantısı diskte geçersiz dosya adı üretip
// işlenmemiş istisna (500) fırlatıyordu. Saklama adı artık güvenli bir uzantı ya da hiç uzantı içerir.
public class FileStorageServiceTests
{
    [Fact]
    public async Task SaveAsync_VeryLongExtension_DoesNotThrow_AndDropsTheExtension()
    {
        using var uploads = new TempUploads();

        var (storedName, _) = await uploads.Storage.SaveAsync(TempUploads.File("a." + new string('x', 300)));

        Assert.DoesNotContain('.', storedName);
        Assert.Equal(1, uploads.FileCount);
    }

    [Theory]
    [InlineData("rapor.pdf", ".pdf")]
    [InlineData("foto.JPEG", ".JPEG")]
    [InlineData("arsiv.tar.gz", ".gz")]
    public async Task SaveAsync_NormalExtension_IsKept(string name, string expectedExtension)
    {
        using var uploads = new TempUploads();

        var (storedName, _) = await uploads.Storage.SaveAsync(TempUploads.File(name));

        Assert.EndsWith(expectedExtension, storedName);
    }

    [Theory]
    [InlineData("a.b<c")]
    [InlineData("a.exe ")]
    [InlineData("a.ht ml")]
    [InlineData("a.")]
    [InlineData("noextension")]
    public async Task SaveAsync_UnsafeOrMissingExtension_IsDropped(string name)
    {
        using var uploads = new TempUploads();

        var (storedName, _) = await uploads.Storage.SaveAsync(TempUploads.File(name));

        Assert.DoesNotContain('.', storedName);
    }

    [Theory]
    [InlineData("..\\..\\..\\evil.html")]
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
