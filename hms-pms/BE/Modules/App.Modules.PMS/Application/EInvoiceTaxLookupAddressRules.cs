using System.Net;
using System.Net.Sockets;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Địa chỉ IP nguồn tra cứu được phép nối tới. Dựa trên <see cref="SsrfGuard.IsPublicAddress"/> của lõi, chặn THÊM các dạng IPv6 bọc IPv4
/// mà lõi coi là công khai (NAT64, 6to4, Teredo, tương thích IPv4, SIIT <c>::ffff:0:a.b.c.d</c>, ISATAP <c>…:5efe:a.b.c.d</c>) và địa chỉ dịch vụ metadata / wire server của Azure.
/// </summary>
public static class EInvoiceTaxLookupAddressRules
{
    /// <summary>Máy chủ nội bộ của nền tảng Azure (168.63.129.16) — nằm ở dải công khai nhưng chỉ phục vụ máy ảo, không bao giờ là nguồn tra cứu.</summary>
    private static readonly IPAddress _azureWireServer = IPAddress.Parse("168.63.129.16");

    /// <summary>Được phép nối tới hay không.</summary>
    public static bool IsAllowedTarget(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (!SsrfGuard.IsPublicAddress(address))
            return false;
        if (address.Equals(_azureWireServer))
            return false;
        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return true;

        var b = address.GetAddressBytes();
        if (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B)
            return false;                                                   // NAT64 64:ff9b::/32
        if (b[0] == 0x20 && b[1] == 0x02)
            return false;                                                   // 6to4 2002::/16
        if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && b[3] == 0x00)
            return false;                                                   // Teredo 2001::/32
        if (b.Take(8).All(x => x == 0) && b[8] == 0xFF && b[9] == 0xFF && b[10] == 0x00 && b[11] == 0x00)
            return false;                                                   // SIIT ::ffff:0:a.b.c.d (RFC 6145) — IPv4 bọc trong phần đuôi
        if (b[10] == 0x5E && b[11] == 0xFE && b[9] == 0x00 && (b[8] == 0x00 || b[8] == 0x02))
            return false;                                                   // ISATAP …:0:5efe:a.b.c.d / …:200:5efe:a.b.c.d (RFC 5214)
        return b.Take(12).Any(x => x != 0);                                 // ::/96 tương thích IPv4
    }
}
