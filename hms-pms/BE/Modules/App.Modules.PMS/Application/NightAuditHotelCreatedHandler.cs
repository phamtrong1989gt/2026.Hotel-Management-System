using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-18 của MOD-11 (K22, F-11-01 R-11-01-1…11): tạo ĐÚNG MỘT dòng <see cref="TimeSystem"/> cho khách sạn vừa thêm, ĐỒNG BỘ trong giao dịch của K77. Không endpoint, không quyền, không nhật ký (R-11-01-1, 22), không <c>EventId</c> / hộp nhận / <c>CommandRequest</c> (R-11-01-11, 25);
/// không mở giao dịch riêng, không nuốt lỗi. Từ chối nghiệp vụ bằng <see cref="EventRejectedException"/> ⇒ K77 rollback toàn bộ (R-11-01-4).
/// <para>Ghi cho khách sạn MỚI (khác ngữ cảnh của người đang tạo, kể cả ngữ cảnh rỗng ở khách sạn đầu tiên) bằng đường ghi HẸP H1b <c>AddForNewHotelAsync</c> — chỉ INSERT, chỉ khách sạn vừa INSERT trong chính giao dịch này; gate <c>HotelScopeArchitectureTests</c> liệt kê tệp này là người gọi được phép (quyết định A-95).</para>
/// </summary>
public sealed class NightAuditHotelCreatedHandler : IEventHandler<HotelCreatedEvent>
{
    private readonly ITimeSystemRepository _timeSystemRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly ILogger<NightAuditHotelCreatedHandler> _logger;

    /// <summary>
    /// Hàm làm gì: khởi tạo bên nhận. Tham số: <paramref name="timeSystemRepository"/> — repository ngày hệ thống (cùng DbContext với giao dịch của nơi phát); <paramref name="hotelRepository"/> — đọc khách sạn vừa ghi; <paramref name="logger"/> — log kỹ thuật.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="timeSystemRepository">Repository ngày hệ thống.</param>
    /// <param name="hotelRepository">Repository khách sạn.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public NightAuditHotelCreatedHandler(ITimeSystemRepository timeSystemRepository, IHotelRepository hotelRepository, ILogger<NightAuditHotelCreatedHandler> logger)
    {
        _timeSystemRepository = timeSystemRepository;
        _hotelRepository = hotelRepository;
        _logger = logger;
    }

    /// <summary>
    /// Hàm làm gì: tạo dòng ngày hệ thống của khách sạn mới. Tham số: <paramref name="event"/> — EV-18 (Id khách sạn mới + ngày hệ thống bắt đầu); <paramref name="ct"/> — token huỷ.
    /// Trả về: tác vụ hoàn tất khi dòng đã được lưu trong giao dịch. Tác dụng phụ: INSERT đúng một dòng <c>TimeSystem</c> và <c>SaveChanges</c> (chưa commit — nơi phát commit).
    /// </summary>
    /// <remarks>
    /// [Rule] Thứ tự: thiếu ngày (R-11-01-5) → chuẩn hoá UTC+7, giờ 00:00 (R-11-01-9) → hai cận (R-11-01-6, 7; lùi quá khứ chấp nhận — R-11-01-8) → ghi. Trùng khách sạn CHỈ bắt bằng <c>UX_TimeSystem_HotelId</c> (R-11-01-10, 11) — không đọc trước.
    /// [Side-effect] Ném <see cref="EventRejectedException"/> khi từ chối; ném <see cref="InvalidOperationException"/> / lỗi H1b khi sự kiện không trỏ tới khách sạn vừa ghi trong giao dịch đang mở.
    /// </remarks>
    /// <param name="event">Sự kiện EV-18.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public async Task HandleAsync(HotelCreatedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        // [Guard] Sự kiện không mang ngày bắt đầu ⇒ từ chối (R-11-01-5).
        if (@event.InitialBusinessDate == default)
            throw Reject(NightAuditDateRules.StartDateRequiredCode, NightAuditDateRules.StartDateRequiredMessage);

        var businessDate = NightAuditDateRules.ToBusinessDate(@event.InitialBusinessDate);
        // [Guard] Hai cận kiểm LẠI ở bên nhận, trên ngày đã cắt giờ (R-11-01-6, 7, 9).
        if (NightAuditDateRules.CheckStartDate(businessDate, NightAuditDateRules.ClockDate()) is { } invalid)
            throw Reject(invalid.Code, invalid.Message);

        // [Guard] Khách sạn phải đọc được trong giao dịch đang mở; thiếu = sự kiện sai (lỗi lập trình), không phải lời từ chối cho người dùng.
        var hotel = await _hotelRepository.GetByIdAsync(@event.HotelId, cancellationToken: ct)
            ?? throw new InvalidOperationException($"EV-18 trỏ tới khách sạn #{@event.HotelId} không đọc được trong giao dịch hiện tại.");

        try
        {
            await _timeSystemRepository.AddForNewHotelAsync(hotel, new TimeSystem { Date = businessDate }, ct);
            await _timeSystemRepository.SaveChangesAsync(ct);   // lưu NGAY để vi phạm chỉ mục duy nhất lộ ra ở đây (chưa commit)
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // [Guard] Khách sạn đã có dòng ngày hệ thống ⇒ từ chối, dòng cũ giữ nguyên (R-11-01-10, 11; INV-24).
            throw Reject(NightAuditDateRules.TimeSystemExistsCode, NightAuditDateRules.TimeSystemExistsMessage, ex);
        }
    }

    /// <summary>
    /// Hàm làm gì: ghi một dòng cảnh báo (mã từ chối, không dữ liệu nhập) rồi dựng lời từ chối. Tham số: <paramref name="code"/> — mã; <paramref name="message"/> — câu cho người dùng; <paramref name="cause"/> — nguyên nhân.
    /// Trả về: ngoại lệ để <c>throw</c>. Tác dụng phụ: một dòng log mức Warning.
    /// </summary>
    /// <param name="code">Mã từ chối.</param>
    /// <param name="message">Câu hiện cho người dùng.</param>
    /// <param name="cause">Nguyên nhân kỹ thuật.</param>
    /// <returns>Lời từ chối.</returns>
    private EventRejectedException Reject(string code, string message, Exception? cause = null)
    {
        _logger.LogWarning("Ngày hệ thống từ chối sự kiện thêm khách sạn: {RejectionCode}", code);
        return new EventRejectedException(code, message, cause);
    }
}
