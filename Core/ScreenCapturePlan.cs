namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Describes the FFmpeg input selected for desktop capture.
    /// Encoding, filtering and RTSP output remain owned by MediaServer.
    /// </summary>
    public sealed class ScreenCapturePlan
    {
        public bool UseDdaGrab { get; init; }
        public int OutputIndex { get; init; }
        public string DdaGrabFilter { get; init; }
        public string InputArguments { get; init; }
    }
}