using System.Drawing;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public class ScreenCaptureCommandBuilderTests
    {
        private static StreamConfig CreateConfig(int monitorIndex = 0, bool showCursor = true)
        {
            return new StreamConfig
            {
                MonitorIndex = monitorIndex,
                ShowCursor = showCursor,
                Fps = "15",
                MonitorBounds = new Rectangle(1920, 0, 1920, 1080)
            };
        }

        [Fact]
        public void SingleMonitor_UsesDdaGrabForPrimaryDisplay()
        {
            var plan = ScreenCaptureCommandBuilder.Build(CreateConfig(), false, 1);

            Assert.True(plan.UseDdaGrab);
            Assert.Equal(0, plan.OutputIndex);
            Assert.Contains("ddagrab=output_idx=0:framerate=15:draw_mouse=1", plan.DdaGrabFilter);
            Assert.Contains("hwdownload,format=bgra", plan.InputArguments);
        }

        [Fact]
        public void AllMonitors_WithMultipleDisplays_UsesGdiVirtualDesktop()
        {
            var plan = ScreenCaptureCommandBuilder.Build(CreateConfig(), false, 2);

            Assert.False(plan.UseDdaGrab);
            Assert.Equal("-f gdigrab -framerate 15 -draw_mouse 1 -i desktop", plan.InputArguments);
        }

        [Fact]
        public void SelectedMonitor_UsesDdaGrabOutputIndex()
        {
            var plan = ScreenCaptureCommandBuilder.Build(CreateConfig(monitorIndex: 2), false, 2);

            Assert.True(plan.UseDdaGrab);
            Assert.Equal(1, plan.OutputIndex);
            Assert.Contains("output_idx=1", plan.InputArguments);
        }

        [Fact]
        public void ForcedFallback_UsesGdiWithSelectedMonitorBounds()
        {
            var plan = ScreenCaptureCommandBuilder.Build(CreateConfig(monitorIndex: 2), true, 2);

            Assert.False(plan.UseDdaGrab);
            Assert.Contains("-offset_x 1920 -offset_y 0 -video_size 1920x1080", plan.InputArguments);
            Assert.Contains("-draw_mouse 1 -i desktop", plan.InputArguments);
        }

        [Fact]
        public void CursorSetting_IsAppliedToBothCaptureBackends()
        {
            var dda = ScreenCaptureCommandBuilder.Build(CreateConfig(showCursor: false), false, 1);
            var gdi = ScreenCaptureCommandBuilder.Build(CreateConfig(showCursor: false), false, 2);

            Assert.Contains("draw_mouse=0", dda.DdaGrabFilter);
            Assert.Contains("-draw_mouse 0", gdi.InputArguments);
        }

        [Fact]
        public void NullConfig_ThrowsArgumentNullException()
        {
            Assert.Throws<System.ArgumentNullException>(() =>
                ScreenCaptureCommandBuilder.Build(null, false, 1));
        }
    }
}
