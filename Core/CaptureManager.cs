using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Selects a capture provider while preserving the existing DXGI/GDI policy.
    /// The manager is intentionally stateless; each stream start gets a fresh plan.
    /// </summary>
    public sealed class CaptureManager
    {
        private readonly IDesktopCaptureProvider dxgi;
        private readonly IDesktopCaptureProvider gdi;

        public CaptureManager()
            : this(new DxgiCaptureProvider(), new GdiCaptureProvider())
        {
        }

        public CaptureManager(IDesktopCaptureProvider dxgi, IDesktopCaptureProvider gdi)
        {
            this.dxgi = dxgi ?? throw new ArgumentNullException(nameof(dxgi));
            this.gdi = gdi ?? throw new ArgumentNullException(nameof(gdi));
        }

        public ScreenCapturePlan CreatePlan(StreamConfig config, bool forceGdigrab, int monitorCount)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            bool useDxgi = !forceGdigrab && (config.MonitorIndex > 0 || monitorCount <= 1);
            return (useDxgi ? dxgi : gdi).CreatePlan(config);
        }
    }
}
