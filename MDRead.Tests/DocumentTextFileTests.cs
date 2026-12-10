using MDRead.Services;
using System.Text;

namespace MDRead.Tests;

/// <summary>
/// Verifies document encoding detection and preservation across round trips.
/// </summary>
public sealed class DocumentTextFileTests
{
    private const string Content = "Résumé - naïve café";

    [Fact]
    public void ReadAndWrite_DefaultUtf8WithoutByteOrderMark()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var path = temporaryDirectory.GetPath("utf8.md");
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(Content));

        var (text, encoding) = DocumentTextFile.Read(path);
        DocumentTextFile.Write(path, text + "!", encoding);

        Assert.Equal(Content, text);
        Assert.Equal(DocumentTextFile.DefaultEncoding, encoding);
        var bytes = File.ReadAllBytes(path);
        Assert.False(HasPrefix(bytes, 0xEF, 0xBB, 0xBF));
        Assert.Equal(Content + "!", new UTF8Encoding(false).GetString(bytes));
    }

    [Fact]
    public void ReadAndWrite_PreserveUtf8ByteOrderMark()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var path = temporaryDirectory.GetPath("utf8-bom.md");
        var utf8 = new UTF8Encoding(true);
        File.WriteAllBytes(
            path,
            [.. utf8.GetPreamble(), .. utf8.GetBytes(Content)]);

        var (text, encoding) = DocumentTextFile.Read(path);
        DocumentTextFile.Write(path, text, encoding);

        Assert.Equal(Content, text);
        Assert.True(HasPrefix(File.ReadAllBytes(path), 0xEF, 0xBB, 0xBF));
    }

    [Fact]
    public void ReadAndWrite_PreserveUtf16LittleEndian()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var path = temporaryDirectory.GetPath("utf16.md");
        var utf16 = new UnicodeEncoding(
            bigEndian: false,
            byteOrderMark: true,
            throwOnInvalidBytes: false);
        File.WriteAllBytes(
            path,
            [.. utf16.GetPreamble(), .. utf16.GetBytes(Content)]);

        var (text, encoding) = DocumentTextFile.Read(path);
        DocumentTextFile.Write(path, text, encoding);

        Assert.Equal(Content, text);
        Assert.True(HasPrefix(File.ReadAllBytes(path), 0xFF, 0xFE));
    }

    [Fact]
    public void ReadAndWrite_PreserveUtf32LittleEndian()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var path = temporaryDirectory.GetPath("utf32.md");
        var utf32 = new UTF32Encoding(
            bigEndian: false,
            byteOrderMark: true,
            throwOnInvalidCharacters: false);
        File.WriteAllBytes(
            path,
            [.. utf32.GetPreamble(), .. utf32.GetBytes(Content)]);

        var (text, encoding) = DocumentTextFile.Read(path);
        DocumentTextFile.Write(path, text, encoding);

        Assert.Equal(Content, text);
        Assert.True(HasPrefix(File.ReadAllBytes(path), 0xFF, 0xFE, 0x00, 0x00));
    }

    [Fact]
    public void ReadAndWrite_PreserveLegacySingleByteEncoding()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var path = temporaryDirectory.GetPath("latin1.md");
        File.WriteAllBytes(path, Encoding.Latin1.GetBytes(Content));

        var (text, encoding) = DocumentTextFile.Read(path);
        DocumentTextFile.Write(path, text, encoding);

        Assert.Equal(Content, text);
        Assert.Equal(Encoding.Latin1, encoding);
        Assert.Equal(Content, Encoding.Latin1.GetString(File.ReadAllBytes(path)));
    }

    [Fact]
    public void Read_InvalidUtf8FallsBackToLatin1()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var path = temporaryDirectory.GetPath("invalid.md");
        File.WriteAllBytes(path, [0xFF, 0x41]);

        var (text, encoding) = DocumentTextFile.Read(path);

        Assert.Equal("\u00FFA", text);
        Assert.Equal(Encoding.Latin1, encoding);
    }

    private static bool HasPrefix(byte[] bytes, params byte[] prefix) =>
        bytes.Length >= prefix.Length
        && bytes.AsSpan(0, prefix.Length).SequenceEqual(prefix);
}
