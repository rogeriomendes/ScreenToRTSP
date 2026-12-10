using System;

namespace ScreenToRTSP.Core
{
    public sealed class GdiCaptureProvider : IDesktopCaptureProvider
    {
        public string Name => "GDI";

        public ScreenCapturePlan CreatePlan(StreamConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            string drawMouse = config.ShowCursor ? "1" : "0";
            string monitorArgs = $"-draw_mouse {drawMouse} -i desktop";
            if (config.MonitorIndex > 0)
            {
                monitorArgs = $"-offset_x {config.MonitorBounds.X} -offset_y {config.MonitorBounds.Y} -video_size {config.MonitorBounds.Width}x{config.MonitorBounds.Height} " + monitorArgs;
            }

            return new ScreenCapturePlan
            {
                UseDdaGrab = false,
                OutputIndex = Math.Max(0, config.MonitorIndex - 1),
                DdaGrabFilter = string.Empty,
                InputArguments = $"-f gdigrab -framerate {config.Fps} {monitorArgs}"
            };
        }
    }
}
