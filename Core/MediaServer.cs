using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace ScreenToRTSP.Core
{
    public class MediaServer : IStreamRuntime
    {
        private Process ffmpegProcess;
        private Process mediamtxProcess;
        private StreamConfig currentConfig;
        private readonly JobObject jobObject = new JobObject();
        private readonly object lifecycleSync = new object();
        private bool disposed;
        private readonly StreamHealthTracker healthTracker = new StreamHealthTracker();
        private readonly RtspHealthMonitor rtspHealthMonitor = new RtspHealthMonitor();
        private readonly ProcessResourceMonitor processResourceMonitor = new ProcessResourceMonitor();
        public RtspHealthSnapshot RtspHealth { get; private set; }
        private int? controlApiPort;

        private int EnsureControlApiPort()
        {
            if (controlApiPort.HasValue) return controlApiPort.Value;
            // Let the OS select an unused loopback port for this MediaMTX instance.
            using (var listener = new TcpListener(IPAddress.Loopback, 0))
            {
                listener.Start();
                controlApiPort = ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            return controlApiPort.Value;
        }
        private readonly HashSet<Process> expectedExits = new HashSet<Process>();

        public StreamProcessHealth FfmpegHealth => healthTracker.GetSnapshot(StreamProcessKind.Ffmpeg);
        public StreamProcessHealth MediaMtxHealth => healthTracker.GetSnapshot(StreamProcessKind.MediaMtx);
        public string ActiveCaptureBackend { get; private set; } = "—";
        public string CaptureFallbackReason { get; private set; }
        private string _cachedLocalIp;
        private long _cachedIpTick;

        public bool IsFfmpegRunning => ffmpegProcess != null && !ffmpegProcess.HasExited;
        public bool IsMediaMtxRunning => mediamtxProcess != null && !mediamtxProcess.HasExited;

        public MediaServer()
        {
        }

        public string GetLocalIPAddress()
        {
            long now = Environment.TickCount64;
            if (_cachedLocalIp != null && (now - _cachedIpTick) < 30000)
            {
                return _cachedLocalIp;
            }

            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
                {
                    socket.Connect("8.8.8.8", 65530);
                    if (socket.LocalEndPoint is IPEndPoint endPoint)
                    {
                        _cachedLocalIp = endPoint.Address.ToString();
                        _cachedIpTick = now;
                        return _cachedLocalIp;
                    }
                }
            }
            catch { }

            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        _cachedLocalIp = ip.ToString();
                        _cachedIpTick = now;
                        return _cachedLocalIp;
                    }
                }
            }
            catch { }
            return "127.0.0.1";
        }

        public void GenerateMediaMtxConfig(StreamConfig config)
        {
            currentConfig = config;
            string configPath = Path.Combine(config.AppDataPath, "mediamtx.yml");
            string yaml = $"logLevel: warn\nrtspAddress: :{config.Port}\napi: yes\napiAddress: 127.0.0.1:{EnsureControlApiPort()}\nwebrtc: yes\nwebrtcAddress: :8880\nrtmp: no\nhls: no\nsrt: no\npaths:\n  all:\n";
            if (config.UseAuth && !string.IsNullOrEmpty(config.Username) && !string.IsNullOrEmpty(config.Password))
            {
                yaml += $"    publishUser: {config.Username}\n    publishPass: {config.Password}\n    readUser: {config.Username}\n    readPass: {config.Password}\n";
            }
            File.WriteAllText(configPath, yaml);
        }

        private string GetFfmpegPath()
        {
            string local = Path.Combine(MonitorHelper.AppDir, "ffmpeg.exe");
            return File.Exists(local) ? local : Path.Combine(currentConfig.AppDataPath, "ffmpeg.exe");
        }

        private string GetMediamtxPath()
        {
            string local = Path.Combine(MonitorHelper.AppDir, "mediamtx.exe");
            return File.Exists(local) ? local : Path.Combine(currentConfig.AppDataPath, "mediamtx.exe");
        }

        public void LaunchMediaMtx(StreamConfig config)
        {
            currentConfig = config;
            string mediamtxExe = GetMediamtxPath();
            if (mediamtxProcess == null || mediamtxProcess.HasExited)
            {
                mediamtxProcess = new Process();
                mediamtxProcess.StartInfo = new ProcessStartInfo
                {
                    FileName = mediamtxExe,
                    WorkingDirectory = config.AppDataPath,
                    Arguments = "mediamtx.yml",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                };
                mediamtxProcess.EnableRaisingEvents = true;
                var startedMediaMtx = mediamtxProcess;
                startedMediaMtx.Exited += (s, e) => HandleProcessExit(startedMediaMtx, StreamProcessKind.MediaMtx);
                mediamtxProcess.OutputDataReceived += (s, e) => { if (e.Data != null) Console.WriteLine("[MediaMTX] " + e.Data); };
                mediamtxProcess.ErrorDataReceived += (s, e) => HandleProcessDiagnostic(StreamProcessKind.MediaMtx, e.Data, "MediaMTX");
                mediamtxProcess.Start();
                healthTracker.MarkStarted(StreamProcessKind.MediaMtx, DateTimeOffset.Now);
                jobObject.AddProcess(mediamtxProcess);
                mediamtxProcess.BeginOutputReadLine();
                mediamtxProcess.BeginErrorReadLine();
            }
        }

        public async System.Threading.Tasks.Task<RtspHealthSnapshot> CheckRtspHealthAsync(StreamConfig config, bool transmitting, System.Threading.CancellationToken cancellationToken = default)
        {
            string apiUrl = $"http://127.0.0.1:{EnsureControlApiPort()}";
            RtspHealth = await rtspHealthMonitor.CheckAsync(apiUrl, config?.StreamName, config?.DualStream == true, transmitting, cancellationToken).ConfigureAwait(false);
            return RtspHealth;
        }

        public ProcessResourceSnapshot GetProcessResourceUsage()
        {
            return new ProcessResourceSnapshot
            {
                Ffmpeg = processResourceMonitor.Sample(ffmpegProcess, isFfmpeg: true),
                MediaMtx = processResourceMonitor.Sample(mediamtxProcess, isFfmpeg: false)
            };
        }

        public bool forceGdigrab = false;

        public void ResetCaptureFallback()
        {
            forceGdigrab = false;
            CaptureFallbackReason = null;
            ActiveCaptureBackend = "—";
        }

        public void ActivateGdiFallback(string reason)
        {
            forceGdigrab = true;
            CaptureFallbackReason = string.IsNullOrWhiteSpace(reason)
                ? "Fallback para GDI solicitado pelo mecanismo de recuperação."
                : reason;
        }

        public void LaunchFFmpeg(StreamConfig config)
        {
            currentConfig = config;
            string ffmpegExe = GetFfmpegPath();
            if (ffmpegProcess != null && !ffmpegProcess.HasExited) return;

            string auth = "";
            if (config.UseAuth && !string.IsNullOrEmpty(config.Username) && !string.IsNullOrEmpty(config.Password))
                auth = $"{config.Username}:{config.Password}@";

            string streamName = string.IsNullOrWhiteSpace(config.StreamName) ? "camera1" : config.StreamName.Trim().Trim('/');
            string rtspUrl = $"rtsp://{auth}127.0.0.1:{config.Port}/{streamName}";
            string rtspUrlLow = $"rtsp://{auth}127.0.0.1:{config.Port}/{streamName}_low";

            string bitrate = config.QualityIndex == 0 ? "1M" : (config.QualityIndex == 2 ? "6M" : "3M");
            string encoderArgs = $"-c:v libx264 -preset ultrafast -tune zerolatency -threads 2 -g {config.Fps}";
            if (config.EncoderIndex == 1) encoderArgs = $"-c:v h264_nvenc -preset p1 -tune ull -g {config.Fps}";
            else if (config.EncoderIndex == 2) encoderArgs = $"-c:v h264_qsv -preset veryfast -g {config.Fps}";

            // Capture selection is isolated so DXGI/GDI decisions can be tested independently.
            var capturePlan = ScreenCaptureCommandBuilder.Build(config, forceGdigrab, MonitorHelper.GetMonitors().Count);
            bool useDdaGrab = capturePlan.UseDdaGrab;
            ActiveCaptureBackend = useDdaGrab ? "DXGI" : "GDI";
            if (!forceGdigrab)
                CaptureFallbackReason = null;
            else if (string.IsNullOrWhiteSpace(CaptureFallbackReason))
                CaptureFallbackReason = "Fallback para GDI solicitado pelo mecanismo de recuperação.";
            Console.WriteLine($"[CAPTURE] Backend selecionado: {ActiveCaptureBackend}" +
                (CaptureFallbackReason == null ? string.Empty : $" ({CaptureFallbackReason})"));
            string drawMouse = config.ShowCursor ? "1" : "0";
            string ffmpegArgs;

            if (useDdaGrab && config.EncoderIndex == 1 && !config.DualStream)
            {
                // Zero-copy GPU pipeline: D3D11va -> ddagrab -> h264_nvenc directly in VRAM
                ffmpegArgs = $"-loglevel warning -stats -stats_period 2.0 -fflags nobuffer -flags low_delay -init_hw_device d3d11va -filter_complex \"{capturePlan.DdaGrabFilter}\" {encoderArgs} -b:v {bitrate} -rtsp_transport tcp -f rtsp {rtspUrl}";
            }
            else
            {
                string inputArgs = capturePlan.InputArguments;

                if (config.DualStream)
                {
                    // Single color-space conversion (BGRA -> YUV420P) shared across both streams + fast_bilinear downscale
                    ffmpegArgs = $"-loglevel warning -stats -stats_period 2.0 -fflags nobuffer -flags low_delay {inputArgs} -filter_complex \"[0:v]format=yuv420p,split=2[vmain][vlow];[vlow]scale=854:480:flags=fast_bilinear[vlowout]\" -map \"[vmain]\" {encoderArgs} -b:v {bitrate} -rtsp_transport tcp -f rtsp {rtspUrl} -map \"[vlowout]\" {encoderArgs} -b:v 500k -rtsp_transport tcp -f rtsp {rtspUrlLow}";
                }
                else
                {
                    ffmpegArgs = $"-loglevel warning -stats -stats_period 2.0 -fflags nobuffer -flags low_delay {inputArgs} {encoderArgs} -b:v {bitrate} -pix_fmt yuv420p -rtsp_transport tcp -f rtsp {rtspUrl}";
                }
            }

            ffmpegProcess = new Process();
            ffmpegProcess.StartInfo = new ProcessStartInfo
            {
                FileName = ffmpegExe,
                Arguments = ffmpegArgs,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            ffmpegProcess.EnableRaisingEvents = true;
            var startedFfmpeg = ffmpegProcess;
            startedFfmpeg.Exited += (s, e) => HandleProcessExit(startedFfmpeg, StreamProcessKind.Ffmpeg);
            ffmpegProcess.OutputDataReceived += (s, e) => { if (e.Data != null) Console.WriteLine("[FFMPEG] " + e.Data); };
            ffmpegProcess.ErrorDataReceived += (s, e) => HandleProcessDiagnostic(StreamProcessKind.Ffmpeg, e.Data, "FFMPEG");
            ffmpegProcess.Start();
            healthTracker.MarkStarted(StreamProcessKind.Ffmpeg, DateTimeOffset.Now);
            jobObject.AddProcess(ffmpegProcess);
            ffmpegProcess.BeginOutputReadLine();
            ffmpegProcess.BeginErrorReadLine();

            if (!forceGdigrab)
            {
                var startedProc = ffmpegProcess;
                System.Threading.Tasks.Task.Run(async () =>
                {
                    await System.Threading.Tasks.Task.Delay(1500).ConfigureAwait(false);
                    lock (lifecycleSync)
                    {
                        // Stop/dispose and fallback recovery are serialized so a delayed
                        // fallback cannot restart FFmpeg after the user stops the stream.
                        if (disposed || ffmpegProcess == null || !ReferenceEquals(ffmpegProcess, startedProc)) return;
                        try
                        {
                            if (startedProc.HasExited)
                            {
                                forceGdigrab = true;
                                CaptureFallbackReason = "DXGI encerrou durante a inicialização; tentando GDI.";
                                Console.WriteLine("[CAPTURE] " + CaptureFallbackReason);
                                LaunchFFmpeg(currentConfig);
                            }
                        }
                        catch (InvalidOperationException)
                        {
                            // The process may have exited between the state check and inspection.
                        }
                    }
                });
            }
        }

        private void HandleProcessDiagnostic(StreamProcessKind kind, string line, string prefix)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (kind == StreamProcessKind.Ffmpeg && FfmpegStatsParser.TryParse(line, out var metrics))
            {
                healthTracker.RecordMetrics(metrics);
                return;
            }

            Console.WriteLine($"[{prefix}] {line}");
            healthTracker.RecordDiagnostic(kind, line);
        }

        private void HandleProcessExit(Process process, StreamProcessKind kind)
        {
            try
            {
                lock (lifecycleSync)
                {
                    if (expectedExits.Remove(process)) return;

                    int? exitCode = null;
                    try { exitCode = process.ExitCode; } catch { }
                    healthTracker.MarkExited(kind, exitCode, expected: false, exitedAt: DateTimeOffset.Now);
                    Console.WriteLine($"[HEALTH] {kind} encerrou inesperadamente. Código: {exitCode?.ToString() ?? "desconhecido"}.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HEALTH] Falha ao registrar encerramento de {kind}: {ex.Message}");
            }
        }

        public void StopProcesses()
        {
            lock (lifecycleSync)
            {
                var ff = ffmpegProcess;
                ffmpegProcess = null;
                if (ff != null)
                {
                    expectedExits.Add(ff);
                    try
                    {
                        bool alreadyExited = ff.HasExited;
                        healthTracker.MarkExited(StreamProcessKind.Ffmpeg, alreadyExited ? ff.ExitCode : (int?)null,
                            expected: !alreadyExited, exitedAt: DateTimeOffset.Now);
                        if (!alreadyExited) ff.Kill();
                    }
                    catch { }
                    try { ff.Dispose(); } catch { }
                }

                var mtx = mediamtxProcess;
                mediamtxProcess = null;
                if (mtx != null)
                {
                    expectedExits.Add(mtx);
                    try
                    {
                        bool alreadyExited = mtx.HasExited;
                        healthTracker.MarkExited(StreamProcessKind.MediaMtx, alreadyExited ? mtx.ExitCode : (int?)null,
                            expected: !alreadyExited, exitedAt: DateTimeOffset.Now);
                        if (!alreadyExited) mtx.Kill();
                    }
                    catch { }
                    try { mtx.Dispose(); } catch { }
                }
            }
        }

        public void Dispose()
        {
            lock (lifecycleSync)
            {
                if (disposed) return;
                StopProcesses();
                disposed = true;
                jobObject.Dispose();
                rtspHealthMonitor.Dispose();
            }
        }
    }
}
