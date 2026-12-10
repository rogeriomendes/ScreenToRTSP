namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Produces the FFmpeg input arguments for one desktop capture backend.
    /// Capturing remains delegated to FFmpeg; providers do not own processes or frames.
    /// </summary>
    public interface IDesktopCaptureProvider
    {
        string Name { get; }
        ScreenCapturePlan CreatePlan(StreamConfig config);
    }
}
