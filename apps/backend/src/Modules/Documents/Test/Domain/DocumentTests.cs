using System.Text;
using Kcetas.Documents.Contracts;
using Kcetas.Documents.Domain;

namespace Kcetas.Documents.Tests.Domain;

public class DocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private static NewDocument Input(byte[] content, string name = "photo.jpg", string contentType = "image/jpeg") =>
        new(DocumentOwnerType.WorkOrder, Guid.NewGuid(), DocumentKind.MeterPhoto, name, contentType, content, Guid.NewGuid());

    [Fact]
    public void Content_type_comes_from_the_bytes_not_the_client()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 };

        var document = Document.Create(Input(png, contentType: "image/jpeg"), Now);

        Assert.Equal("image/png", document.ContentType);
        Assert.Equal(64, document.Sha256.Length);
    }

    [Fact]
    public void Executables_and_html_like_binaries_are_rejected()
    {
        var exe = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03 };   // "MZ..."
        Assert.Throws<ArgumentException>(() => Document.Create(Input(exe, "x.exe"), Now));
    }

    [Fact]
    public void Plain_text_is_accepted()
    {
        Assert.Equal("text/plain", Document.Create(Input(Encoding.UTF8.GetBytes("Tutanak: sayaç mühürlü.\n"), "t.txt", "text/plain"), Now).ContentType);
    }

    [Fact]
    public void File_names_lose_paths_and_quotes()
    {
        var document = Document.Create(Input([0xFF, 0xD8, 0xFF, 0xE0], "../../etc/\"evil\".jpg"), Now);
        Assert.Equal("evil.jpg", document.FileName);
    }

    [Fact]
    public void Empty_and_oversized_files_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => Document.Create(Input([]), Now));

        var big = new byte[Document.MaxSizeBytes + 1];
        big[0] = 0xFF; big[1] = 0xD8; big[2] = 0xFF;
        Assert.Throws<ArgumentException>(() => Document.Create(Input(big), Now));
    }

    [Fact]
    public void Contracts_and_identity_documents_are_personal()
    {
        var input = Input(Encoding.UTF8.GetBytes("x")) with { Kind = DocumentKind.IdentityDocument };
        Assert.True(Document.Create(input, Now).ContainsPersonalData);
        Assert.False(Document.Create(Input([0xFF, 0xD8, 0xFF, 0xE0]), Now).ContainsPersonalData);
    }
}
