using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Makaretu.Dns;

namespace ScreenToRTSP.Manager
{
    public sealed class DiscoveredAgent
    {
        public string Name { get; init; }
        public IPAddress Address { get; init; }
        public int Port { get; init; } = 8890;
        public string Url => Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6
            ? $"https://[{Address}]:{Port}"
            : $"https://{Address}:{Port}";
        public override string ToString() => $"{Name}  —  {Address}:{Port}";
    }

    public sealed class AgentDiscoveryService
    {
        public async Task<DiscoveredAgent[]> DiscoverAsync(TimeSpan? duration = null)
        {
            var found = new ConcurrentDictionary<string, DiscoveredAgent>(StringComparer.OrdinalIgnoreCase);
            var hosts = new ConcurrentDictionary<string, (string Name, int Port)>(StringComparer.OrdinalIgnoreCase);
            using var mdns = new MulticastService();
            using var discovery = new ServiceDiscovery(mdns);

            discovery.ServiceInstanceDiscovered += (_, args) =>
            {
                var instance = args.ServiceInstanceName.ToString().TrimEnd('.');
                if (!instance.EndsWith("._screentortsp._tcp.local", StringComparison.OrdinalIgnoreCase))
                    return;
                mdns.SendQuery(args.ServiceInstanceName, type: DnsType.SRV);
            };

            mdns.AnswerReceived += (_, args) =>
            {
                var records = args.Message.Answers.Concat(args.Message.AdditionalRecords).ToArray();
                foreach (var srv in records.OfType<SRVRecord>())
                {
                    var target = srv.Target.ToString();
                    var instance = srv.Name.ToString();
                    var name = instance.Split('.')[0];
                    hosts[target] = (name, srv.Port);
                    mdns.SendQuery(srv.Target, type: DnsType.A);
                    mdns.SendQuery(srv.Target, type: DnsType.AAAA);
                }

                foreach (var address in records.OfType<AddressRecord>())
                {
                    if (hosts.TryGetValue(address.Name.ToString(), out var host) &&
                        !IPAddress.IsLoopback(address.Address) &&
                        !address.Address.IsIPv6LinkLocal)
                    {
                        var key = address.Address.ToString();
                        found[key] = new DiscoveredAgent
                        {
                            Name = host.Name,
                            Address = address.Address,
                            Port = host.Port
                        };
                    }
                }
            };

            mdns.Start();
            discovery.QueryServiceInstances("_screentortsp._tcp");
            await Task.Delay(duration ?? TimeSpan.FromSeconds(4));
            return found.Values.OrderBy(x => x.Name).ThenBy(x => x.Address.ToString()).ToArray();
        }
    }
}
