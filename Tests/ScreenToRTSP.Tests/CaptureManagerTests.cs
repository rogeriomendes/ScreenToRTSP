using System.Drawing;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public class CaptureManagerTests
    {
        private static StreamConfig Config(int monitorIndex = 0) => new StreamConfig
        {
            MonitorIndex = monitorIndex,
            ShowCursor = false,
            Fps = "10",
            MonitorBounds = new Rectangle(1280, 0, 1280, 720)
        };

        [Fact]
        public void Manager_SelectsDxgiForSingleMonitor()
        {
            var plan = new CaptureManager().CreatePlan(Config(), false, 1);

            Assert.True(plan.UseDdaGrab);
            Assert.StartsWith("-f lavfi", plan.InputArguments);
        }

        [Fact]
        public void Manager_SelectsGdiForAllMonitorsWhenMultipleDisplaysExist()
        {
            var plan = new CaptureManager().CreatePlan(Config(), false, 2);

            Assert.False(plan.UseDdaGrab);
            Assert.StartsWith("-f gdigrab", plan.InputArguments);
        }

        [Fact]
        public void Manager_ForcedFallbackSelectsGdiForSelectedMonitor()
        {
            var plan = new CaptureManager().CreatePlan(Config(2), true, 2);

            Assert.False(plan.UseDdaGrab);
            Assert.Contains("-offset_x 1280 -offset_y 0 -video_size 1280x720", plan.InputArguments);
        }

        [Fact]
        public void Manager_RejectsNullProviders()
        {
            Assert.Throws<System.ArgumentNullException>(() =>
                new CaptureManager(null, new GdiCaptureProvider()));
            Assert.Throws<System.ArgumentNullException>(() =>
                new CaptureManager(new DxgiCaptureProvider(), null));
        }
    }
}
