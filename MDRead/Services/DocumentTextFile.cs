using System.IO;
using System.Text;

namespace MDRead.Services;

/// <summary>
/// Reads and writes Markdown documents while preserving their encoding and byte-order mark.
/// </summary>
internal static class DocumentTextFile
{
    /// <summary>Gets the default UTF-8 format without a byte-order mark.</summary>
    public static Encoding DefaultEncoding { get; } = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: false);

    /// <summary>
    /// Reads a document and detects its encoding from the byte-order mark or its content.
    /// </summary>
    /// <param name="path">The document path.</param>
    /// <returns>The decoded text and the encoding that must be reused when saving.</returns>
    public static (string Text, Encoding Encoding) Read(string path)
    {
        var bytes = File.ReadAllBytes(path);

        if (TryDetectByteOrderMark(bytes, out var bomEncoding, out var offset))
        {
            return (bomEncoding.GetString(bytes, offset, bytes.Length - offset), bomEncoding);
        }

        if (TryDecodeUtf8(bytes, out var utf8Text))
        {
            return (utf8Text, DefaultEncoding);
        }

        // Legacy single-byte files are preserved byte-for-byte with Latin-1.
        return (Encoding.Latin1.GetString(bytes), Encoding.Latin1);
    }

    /// <summary>
    /// Writes a document using the supplied encoding and its byte-order mark policy.
    /// </summary>
    /// <param name="path">The destination path.</param>
    /// <param name="text">The document text.</param>
    /// <param name="encoding">The encoding previously detected for the document.</param>
    public static void Write(string path, string text, Encoding encoding) =>
        File.WriteAllText(path, text, encoding);

    private static bool TryDetectByteOrderMark(
        byte[] bytes,
        out Encoding encoding,
        out int offset)
    {
        if (HasPrefix(bytes, 0xEF, 0xBB, 0xBF))
        {
            encoding = new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: true,
                throwOnInvalidBytes: false);
            offset = 3;
            return true;
        }

        if (HasPrefix(bytes, 0xFF, 0xFE, 0x00, 0x00))
        {
            encoding = new UTF32Encoding(
                bigEndian: false,
                byteOrderMark: true,
                throwOnInvalidCharacters: false);
            offset = 4;
            return true;
        }

        if (HasPrefix(bytes, 0x00, 0x00, 0xFE, 0xFF))
        {
            encoding = new UTF32Encoding(
                bigEndian: true,
                byteOrderMark: true,
                throwOnInvalidCharacters: false);
            offset = 4;
            return true;
        }

        if (HasPrefix(bytes, 0xFF, 0xFE))
        {
            encoding = new UnicodeEncoding(
                bigEndian: false,
                byteOrderMark: true,
                throwOnInvalidBytes: false);
            offset = 2;
            return true;
        }

        if (HasPrefix(bytes, 0xFE, 0xFF))
        {
            encoding = new UnicodeEncoding(
                bigEndian: true,
                byteOrderMark: true,
                throwOnInvalidBytes: false);
            offset = 2;
            return true;
        }

        encoding = DefaultEncoding;
        offset = 0;
        return false;
    }

    private static bool TryDecodeUtf8(byte[] bytes, out string text)
    {
        try
        {
            text = new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false,
                throwOnInvalidBytes: true).GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            text = string.Empty;
            return false;
        }
    }

    private static bool HasPrefix(byte[] bytes, params byte[] prefix)
    {
        if (bytes.Length < prefix.Length)
        {
            return false;
        }

        for (var index = 0; index < prefix.Length; index++)
        {
            if (bytes[index] != prefix[index])
            {
                return false;
            }
        }

        return true;
    }
}
