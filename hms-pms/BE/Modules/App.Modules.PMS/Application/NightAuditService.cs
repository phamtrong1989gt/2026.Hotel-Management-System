using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ của MOD-11 (đợt 1: F-11-01 xem ngày hệ thống). CHỈ ĐỌC (R-11-01-24): không ghi, không khoá, không sự kiện, không nhật ký. Khách sạn suy từ vai trò đang dùng (H1; client không gửi <c>HotelId</c>).
/// Phụ thuộc: <see cref="ITimeSystemView"/> (VW-01 — nút «Tải lại» đọc lại từ đây), <see cref="IHotelRepository"/> (CHỈ đọc Mã / Tên khách sạn đang chọn), <see cref="IHotelContext"/>.
/// </summary>
public sealed class NightAuditService : INightAuditService
{
    /// <summary>Câu khi khách sạn chưa có dòng ngày hệ thống (R-11-01-17, mã gợi ý <c>NO_SYSTEM_DATE</c>).</summary>
    public const string NoSystemDateMessage = "Khách sạn chưa có ngày hệ thống";

    private readonly ILogger<NightAuditService> _logger;
    private readonly ITimeSystemView _timeSystemView;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ. Tham số: <paramref name="logger"/> — log kỹ thuật; <paramref name="timeSystemView"/> — VW-01; <paramref name="hotelRepository"/> — đọc khách sạn; <paramref name="hotelContext"/> — ngữ cảnh khách sạn.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="timeSystemView">Cửa đọc VW-01.</param>
    /// <param name="hotelRepository">Repository khách sạn (chỉ đọc).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    public NightAuditService(ILogger<NightAuditService> logger, ITimeSystemView timeSystemView, IHotelRepository hotelRepository, IHotelContext hotelContext)
    {
        _logger = logger;
        _timeSystemView = timeSystemView;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chưa có dòng ⇒ THÀNH CÔNG với <c>HasBusinessDate = false</c> kèm câu «Khách sạn chưa có ngày hệ thống» — giao diện hiện trạng thái rỗng, không phải lỗi nạp (R-11-01-17) [AI-PROPOSED].
    /// <c>ClockDate</c> / <c>LagDays</c> tính ra khi đọc (R-11-01-14, 15). Đơn vị chưa gán khách sạn ⇒ bộ lọc phạm vi trả 400.
    /// </remarks>
    public async Task<APIResponse<NightAuditCurrentDateDTO>> GetCurrentDate(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotelRepository.GetByIdAsync(hotelId, cancellationToken: ct);
            // [Guard] Khách sạn của vai trò không còn đọc được ⇒ không bịa dữ liệu hiển thị.
            if (hotel is null)
                return APIResponseWith<NightAuditCurrentDateDTO>.WithMessage(false, ResponseMessages.NotFound);

            var row = await _timeSystemView.GetAsync(ct);
            var clockDate = NightAuditDateRules.ClockDate();
            var data = new NightAuditCurrentDateDTO
            {
                HotelId = hotel.Id,
                HotelCode = hotel.Code,
                HotelName = hotel.Name,
                HasBusinessDate = row is not null,
                BusinessDate = row?.Date,
                ClockDate = clockDate,
                LagDays = row is null ? null : NightAuditDateRules.LagDays(clockDate, row.Date),
            };

            var response = APIResponseWith<NightAuditCurrentDateDTO>.StatusOk(data);
            if (row is null) response.Message = NoSystemDateMessage;
            return response;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditCurrentDateDTO>(ex); }
    }
}
