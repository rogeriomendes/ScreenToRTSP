using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Describes the FFmpeg input selected for desktop capture.
    /// This class deliberately builds only the capture input portion of the command;
    /// encoding, filtering and RTSP output remain owned by MediaServer.
    /// </summary>
    public sealed class ScreenCapturePlan
    {
        public bool UseDdaGrab { get; init; }
        public int OutputIndex { get; init; }
        public string DdaGrabFilter { get; init; }
        public string InputArguments { get; init; }
    }

    public static class ScreenCaptureCommandBuilder
    {
        public static ScreenCapturePlan Build(StreamConfig config, bool forceGdigrab, int monitorCount)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            // "All monitors" uses gdigrab's virtual desktop when more than one
            // display is present. A selected monitor can use Desktop Duplication.
            bool useDdaGrab = !forceGdigrab && (config.MonitorIndex > 0 || monitorCount <= 1);
            string drawMouse = config.ShowCursor ? "1" : "0";
            int outputIndex = Math.Max(0, config.MonitorIndex - 1);
            string filter = $"ddagrab=output_idx={outputIndex}:framerate={config.Fps}:draw_mouse={drawMouse}";

            if (useDdaGrab)
            {
                return new ScreenCapturePlan
                {
                    UseDdaGrab = true,
                    OutputIndex = outputIndex,
                    DdaGrabFilter = filter,
                    InputArguments = $"-f lavfi -i \"{filter},hwdownload,format=bgra\""
                };
            }

            string monitorArgs = $"-draw_mouse {drawMouse} -i desktop";
            if (config.MonitorIndex > 0)
            {
                monitorArgs = $"-offset_x {config.MonitorBounds.X} -offset_y {config.MonitorBounds.Y} -video_size {config.MonitorBounds.Width}x{config.MonitorBounds.Height} " + monitorArgs;
            }

            return new ScreenCapturePlan
            {
                UseDdaGrab = false,
                OutputIndex = outputIndex,
                DdaGrabFilter = filter,
                InputArguments = $"-f gdigrab -framerate {config.Fps} {monitorArgs}"
            };
        }
    }
}
