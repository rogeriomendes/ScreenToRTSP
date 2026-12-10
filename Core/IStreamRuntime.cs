namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Process lifecycle operations required by the stream orchestrator.
    /// </summary>
    public interface IStreamRuntime : IDisposable
    {
        void GenerateMediaMtxConfig(StreamConfig config);
        void LaunchMediaMtx(StreamConfig config);
        void LaunchFFmpeg(StreamConfig config);
        void StopProcesses();
    }
}
