using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace uWarden.Security.Configuration
{
    internal sealed class IpRule
    {
        private readonly byte[] _network;
        private readonly int _prefix;

        private IpRule(byte[] network, int prefix)
        {
            _network = network;
            _prefix = prefix;
        }

        public static bool TryParse(string? value, out IpRule? rule)
        {
            rule = null;

            var parts = (value ?? string.Empty).Trim().Split('/', 2);

            if (!IPAddress.TryParse(parts[0], out var address))
                return false;

            if (address.AddressFamily == AddressFamily.InterNetwork && address.ToString() != parts[0])
                return false;

            var network = Normalize(address).GetAddressBytes();
            var totalBits = network.Length * 8;
            var prefix = totalBits;

            if (parts.Length == 2 &&
                (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out prefix) || prefix < 0 || prefix > totalBits))
                return false;

            rule = new IpRule(network, prefix);
            return true;
        }

        public bool Matches(IPAddress address)
        {
            var bytes = Normalize(address).GetAddressBytes();

            if (bytes.Length != _network.Length)
                return false;

            var fullBytes = _prefix / 8;
            var remainingBits = _prefix % 8;

            for (var i = 0; i < fullBytes; i++)
            {
                if (bytes[i] != _network[i])
                    return false;
            }

            if (remainingBits == 0)
                return true;

            var mask = (byte)(0xFF << (8 - remainingBits));

            return (bytes[fullBytes] & mask) == (_network[fullBytes] & mask);
        }

        private static IPAddress Normalize(IPAddress address)
            => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
    }
}
