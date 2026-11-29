using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt VW-01 (<see cref="ITimeSystemView"/>) trên repository có phạm vi của <c>TimeSystem</c>: <c>HotelId</c> lấy từ ngữ cảnh H1, ngày lấy bằng <see cref="ITimeSystemRepository.GetBusinessDateAsync"/> (R-11-01-16, 18).
/// </summary>
public sealed class TimeSystemView : ITimeSystemView
{
    private readonly ITimeSystemRepository _timeSystemRepository;
    private readonly IHotelContext _hotelContext;

    /// <summary>
    /// Hàm làm gì: khởi tạo cửa đọc. Tham số: <paramref name="timeSystemRepository"/> — repository ngày hệ thống; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="timeSystemRepository">Repository ngày hệ thống.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    public TimeSystemView(ITimeSystemRepository timeSystemRepository, IHotelContext hotelContext)
    {
        _timeSystemRepository = timeSystemRepository;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đơn vị chưa gán khách sạn ⇒ ghi vi phạm phạm vi (400) rồi ném. [Side-effect] Một lần đọc CSDL.</remarks>
    public async Task<TimeSystemViewDTO?> GetAsync(CancellationToken ct = default)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var date = await _timeSystemRepository.GetBusinessDateAsync(ct);
        return date is null ? null : new TimeSystemViewDTO { HotelId = hotelId, Date = date.Value };
    }
}
