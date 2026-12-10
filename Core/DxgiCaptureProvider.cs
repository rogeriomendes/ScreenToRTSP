using System;

namespace ScreenToRTSP.Core
{
    public sealed class DxgiCaptureProvider : IDesktopCaptureProvider
    {
        public string Name => "DXGI";

        public ScreenCapturePlan CreatePlan(StreamConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            int outputIndex = Math.Max(0, config.MonitorIndex - 1);
            string drawMouse = config.ShowCursor ? "1" : "0";
            string filter = $"ddagrab=output_idx={outputIndex}:framerate={config.Fps}:draw_mouse={drawMouse}";

            return new ScreenCapturePlan
            {
                UseDdaGrab = true,
                OutputIndex = outputIndex,
                DdaGrabFilter = filter,
                InputArguments = $"-f lavfi -i \"{filter},hwdownload,format=bgra\""
            };
        }
    }
}
