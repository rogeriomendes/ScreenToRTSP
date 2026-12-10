namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Backward-compatible entry point for existing stream orchestration.
    /// Provider selection and command generation live in CaptureManager.
    /// </summary>
    public static class ScreenCaptureCommandBuilder
    {
        private static readonly CaptureManager Manager = new CaptureManager();

        public static ScreenCapturePlan Build(StreamConfig config, bool forceGdigrab, int monitorCount)
            => Manager.CreatePlan(config, forceGdigrab, monitorCount);
    }
}
