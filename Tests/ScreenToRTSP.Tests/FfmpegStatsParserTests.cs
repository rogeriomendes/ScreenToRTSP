using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public class FfmpegStatsParserTests
    {
        [Fact]
        public void ParsesStandardFfmpegProgressLine()
        {
            const string line = "frame=  123 fps=29.97 q=23.0 size=    512kB time=00:00:04.10 bitrate=1024.0kbits/s speed=0.99x";
            var parsed = FfmpegStatsParser.TryParse(line, out var metrics);

            Assert.True(parsed);
            Assert.Equal("123", metrics.Frame);
            Assert.Equal("29.97", metrics.Fps);
            Assert.Equal("1024.0kbits/s", metrics.Bitrate);
            Assert.Equal("0.99x", metrics.Speed);
        }

        [Theory]
        [InlineData("")]
        [InlineData("Input #0, gdigrab, from 'desktop':")]
        [InlineData("Error while opening encoder")]
        public void RejectsNonProgressLines(string line)
        {
            Assert.False(FfmpegStatsParser.TryParse(line, out var metrics));
            Assert.Null(metrics);
        }
    }
}
