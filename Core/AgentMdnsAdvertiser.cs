using System;
using System.Linq;
using System.Net;
using Makaretu.Dns;

namespace ScreenToRTSP.Core
{
    /// <summary>Publishes the management endpoint on the local link using DNS-SD/mDNS.</summary>
    public sealed class AgentMdnsAdvertiser : IDisposable
    {
        public const string ServiceType = "_screentortsp._tcp";
        private readonly ServiceDiscovery _discovery;
        private readonly ServiceProfile _profile;

        public AgentMdnsAdvertiser(int port)
        {
            var addresses = MulticastService.GetIPAddresses()
                .Where(IsPrivateAddress)
                .ToArray();

            _discovery = new ServiceDiscovery();
            _profile = new ServiceProfile(Environment.MachineName, ServiceType, checked((ushort)port), addresses);
            _profile.AddProperty("product", "ScreenToRTSP");
            _profile.AddProperty("version", "1");
            _profile.AddProperty("scheme", "https");
            _discovery.Advertise(_profile);
            _discovery.Announce(_profile);
        }

        private static bool IsPrivateAddress(IPAddress address)
        {
            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                return address.IsIPv6UniqueLocal;

            var bytes = address.GetAddressBytes();
            return address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                (bytes[0] == 10 ||
                 (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                 (bytes[0] == 192 && bytes[1] == 168));
        }

        public void Dispose()
        {
            try { _discovery.Unadvertise(_profile); } catch { }
            _discovery.Dispose();
        }
    }
}
