using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;

namespace App.Tests.PMS.Modules.GuestClass;

/// <summary>Một «request» của giàn thử hạng khách: ngữ cảnh khách sạn đã phân giải + dịch vụ thật + log kỹ thuật thu được.</summary>
/// <param name="Hotel">Ngữ cảnh khách sạn của request (đọc <c>Violation</c>).</param>
/// <param name="Service">Dịch vụ hạng khách.</param>
/// <param name="Logs">Log kỹ thuật của dịch vụ.</param>
public sealed record GuestClassRequest(HotelContext Hotel, GuestClassService Service, ListLogger<GuestClassService> Logs)
{
    /// <summary>Lỗi kỹ thuật đã ghi (để thông báo của ca đỏ nói rõ nguyên nhân).</summary>
    public string Errors => string.Join(" | ", Logs.Entries.Select(x => $"{x.Message} {x.Exception?.Message}"));
}
