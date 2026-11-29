using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>Một «request» của giàn thử đơn vị tính: ngữ cảnh khách sạn đã phân giải + dịch vụ thật + log kỹ thuật thu được.</summary>
/// <param name="Hotel">Ngữ cảnh khách sạn của request (đọc <c>Violation</c>).</param>
/// <param name="Service">Dịch vụ đơn vị tính.</param>
/// <param name="Logs">Log kỹ thuật của dịch vụ.</param>
public sealed record MeasureUnitRequest(HotelContext Hotel, UnitService Service, ListLogger<UnitService> Logs)
{
    /// <summary>Lỗi kỹ thuật đã ghi (để thông báo của ca đỏ nói rõ nguyên nhân).</summary>
    public string Errors => string.Join(" | ", Logs.Entries.Select(x => $"{x.Message} {x.Exception?.Message}"));
}
