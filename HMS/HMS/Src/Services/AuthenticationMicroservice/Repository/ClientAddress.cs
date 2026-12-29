using System.Net;
using System.Net.Sockets;

namespace AuthenticationMicroservice.Repository
{
	public static class ClientAddress
	{
		/// <summary>
		/// False for a private, loopback or missing address: the host didn't pass the real client through, so a limit
		/// on that address would be shared by every caller.
		/// </summary>
		public static bool IsPublic(IPAddress? address)
		{
			if (address is null)
			{
				return false;
			}

			var ip = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
			if (IPAddress.IsLoopback(ip))
			{
				return false;
			}

			if (ip.AddressFamily == AddressFamily.InterNetworkV6)
			{
				return !ip.IsIPv6LinkLocal && !ip.IsIPv6UniqueLocal;
			}

			var bytes = ip.GetAddressBytes();
			return !(bytes[0] == 10
				|| (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
				|| (bytes[0] == 192 && bytes[1] == 168)
				|| (bytes[0] == 169 && bytes[1] == 254)
				|| (bytes[0] == 100 && bytes[1] is >= 64 and <= 127));
		}
	}
}
