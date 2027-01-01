using System.Text;
using Xunit;

namespace SlinkyNotes.Tests
{
    /// <summary>
    /// Additional Windows-1252 fallback cases for bytes that are not valid UTF-8.
    /// The decoder must never throw in these cases: it must fall back to Windows-1252
    /// (decoder with replacement fallback) and return valid text.
    /// </summary>
    public sealed class TextFileCodecAdditionalTests
    {
        [Theory]
        [InlineData(new byte[] { 0x80 })]                       // euro sign
        [InlineData(new byte[] { 0xA3 })]                       // pound sign
        [InlineData(new byte[] { 0xE7 })]                       // c cedilla
        [InlineData(new byte[] { 0xC3, 0x20 })]                 // incomplete UTF-8 sequence then space
        [InlineData(new byte[] { 0xF5, 0x80, 0x80, 0x80 })]     // invalid UTF-8 lead byte (> 0xF4)
        [InlineData(new byte[] { 0x20, 0x80, 0x20 })]           // continuation byte without lead
        public void Decode_InvalidUtf8Bytes_FallBackToWindows1252(byte[] bytes)
        {
            // None of these arrays are valid UTF-8, so the decoder falls back to
            // Windows-1252 and never throws (replacement fallback in decoder).
            var result = TextFileCodec.Decode(bytes);

            Assert.NotNull(result.Text);
            Assert.Equal(TextEncodingKind.Windows1252, result.Encoding);
            Assert.False(result.HasBom);
        }
    }
}
