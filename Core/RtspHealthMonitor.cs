using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ScreenToRTSP.Core
{
    public enum RtspPathState
    {
        Stopped,
        Starting,
        Available,
        NoReaders,
        Missing,
        NoFlow,
        ApiUnavailable
    }

    public sealed class RtspPathHealth
    {
        public string PathName { get; set; } = string.Empty;
        public RtspPathState State { get; set; }
        public bool Available { get; set; }
        public int ReaderCount { get; set; }
        public ulong InboundBytes { get; set; }
        public DateTimeOffset? LastDataAt { get; set; }
        public DateTimeOffset CheckedAt { get; set; }
        public string Error { get; set; }
        public string StatusText
        {
            get
            {
                switch (State)
                {
                    case RtspPathState.Stopped: return "Parado";
                    case RtspPathState.Starting: return "Inicializando";
                    case RtspPathState.Available: return "Disponível";
                    case RtspPathState.NoReaders: return "Disponível · sem leitores";
                    case RtspPathState.Missing: return "Caminho não publicado";
                    case RtspPathState.NoFlow: return "Sem fluxo de dados";
                    default: return "API MediaMTX indisponível";
                }
            }
        }
    }

    public sealed class RtspHealthSnapshot
    {
        public bool ApiAvailable { get; set; }
        public DateTimeOffset CheckedAt { get; set; }
        public string Error { get; set; }
        public RtspPathHealth Main { get; set; }
        public RtspPathHealth Low { get; set; }
    }

    /// <summary>
    /// Polls MediaMTX Control API on loopback. It never opens an RTSP reader and
    /// therefore does not create an artificial client in Frigate/MediaMTX.
    /// </summary>
    public sealed class RtspHealthMonitor : IDisposable
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        private readonly Dictionary<string, (ulong Bytes, DateTimeOffset LastAdvance)> _traffic = new Dictionary<string, (ulong, DateTimeOffset)>(StringComparer.OrdinalIgnoreCase);
        private readonly object _sync = new object();
        private readonly TimeSpan _noFlowThreshold;

        public RtspHealthMonitor(TimeSpan? noFlowThreshold = null)
        {
            _noFlowThreshold = noFlowThreshold ?? TimeSpan.FromSeconds(8);
        }

        public async Task<RtspHealthSnapshot> CheckAsync(string apiBaseUrl, string streamName, bool dualStream, bool transmitting, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            string mainName = NormalizePath(streamName);
            string lowName = mainName + "_low";
            if (!transmitting)
            {
                lock (_sync) _traffic.Clear();
                return new RtspHealthSnapshot
                {
                    ApiAvailable = true,
                    CheckedAt = now,
                    Main = CreateStopped(mainName, now),
                    Low = dualStream ? CreateStopped(lowName, now) : null
                };
            }

            try
            {
                using var response = await Http.GetAsync(apiBaseUrl.TrimEnd('/') + "/v3/paths/list", cancellationToken).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
                var paths = ParsePaths(document.RootElement);
                return new RtspHealthSnapshot
                {
                    ApiAvailable = true,
                    CheckedAt = now,
                    Main = EvaluatePath(paths, mainName, now),
                    Low = dualStream ? EvaluatePath(paths, lowName, now) : null
                };
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException || ex is InvalidOperationException)
            {
                return new RtspHealthSnapshot
                {
                    ApiAvailable = false,
                    CheckedAt = now,
                    Error = ex.Message,
                    Main = CreateApiUnavailable(mainName, now, ex.Message),
                    Low = dualStream ? CreateApiUnavailable(lowName, now, ex.Message) : null
                };
            }
        }

        public static string NormalizePath(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "camera1";

            string normalized = value.Trim().Trim('/');
            return string.IsNullOrWhiteSpace(normalized) ? "camera1" : normalized;
        }

        public static Dictionary<string, (bool Online, ulong InboundBytes, int ReaderCount)> ParsePaths(JsonElement root)
        {
            var result = new Dictionary<string, (bool, ulong, int)>(StringComparer.OrdinalIgnoreCase);
            if (!root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
                return result;

            foreach (var item in items.EnumerateArray())
            {
                if (!item.TryGetProperty("name", out var nameElement)) continue;
                string name = nameElement.GetString();
                if (string.IsNullOrWhiteSpace(name)) continue;

                bool online = ReadBool(item, "online") || ReadBool(item, "available") || ReadBool(item, "ready");
                ulong bytes = ReadUInt64(item, "inboundBytes");
                int readers = ReadInt32(item, "readerCount");
                if (readers == 0 && item.TryGetProperty("readers", out var readerArray) && readerArray.ValueKind == JsonValueKind.Array)
                    readers = readerArray.GetArrayLength();

                result[name] = (online, bytes, readers);
            }
            return result;
        }

        private RtspPathHealth EvaluatePath(Dictionary<string, (bool Online, ulong InboundBytes, int ReaderCount)> paths, string name, DateTimeOffset now)
        {
            if (!paths.TryGetValue(name, out var path))
                return new RtspPathHealth { PathName = name, State = RtspPathState.Missing, CheckedAt = now };

            DateTimeOffset? lastData = null;
            lock (_sync)
            {
                if (!_traffic.TryGetValue(name, out var previous) || path.InboundBytes > previous.Bytes)
                    _traffic[name] = (path.InboundBytes, now);
                else if (path.InboundBytes < previous.Bytes)
                    _traffic[name] = (path.InboundBytes, now);

                lastData = _traffic[name].LastAdvance;
            }

            var state = !path.Online
                ? RtspPathState.Starting
                : now - lastData.Value > _noFlowThreshold
                    ? RtspPathState.NoFlow
                    : path.ReaderCount == 0 ? RtspPathState.NoReaders : RtspPathState.Available;

            return new RtspPathHealth
            {
                PathName = name,
                State = state,
                Available = path.Online,
                ReaderCount = path.ReaderCount,
                InboundBytes = path.InboundBytes,
                LastDataAt = lastData,
                CheckedAt = now
            };
        }

        private static RtspPathHealth CreateStopped(string name, DateTimeOffset now) =>
            new RtspPathHealth { PathName = name, State = RtspPathState.Stopped, CheckedAt = now };

        private static RtspPathHealth CreateApiUnavailable(string name, DateTimeOffset now, string error) =>
            new RtspPathHealth { PathName = name, State = RtspPathState.ApiUnavailable, CheckedAt = now, Error = error };

        private static bool ReadBool(JsonElement element, string property) =>
            element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.True;

        private static ulong ReadUInt64(JsonElement element, string property)
        {
            if (element.TryGetProperty(property, out var value) && value.TryGetUInt64(out var number))
                return number;
            // MediaMTX versions before inboundBytes exposed the same counter as bytesReceived.
            if (property == "inboundBytes" && element.TryGetProperty("bytesReceived", out var legacy) && legacy.TryGetUInt64(out var legacyNumber))
                return legacyNumber;
            return 0;
        }

        private static int ReadInt32(JsonElement element, string property) =>
            element.TryGetProperty(property, out var value) && value.TryGetInt32(out var number) ? number : 0;

        public void Dispose()
        {
            lock (_sync) _traffic.Clear();
        }
    }
}