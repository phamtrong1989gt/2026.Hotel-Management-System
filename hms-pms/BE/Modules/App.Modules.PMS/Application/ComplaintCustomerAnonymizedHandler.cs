using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-13 nhận EV-24 — key K56 (F-13-01 R-13-01-33…37; OQ-M13-009 mà #41 hoãn, làm ở đợt 2 Customer theo A-121 mục 2): ghi đè <c>Description</c> của MỌI khiếu nại của đơn có khách đã ẩn danh hoá
/// (kể cả nhóm Chưa xử lý xong) bằng «ĐÃ ẨN DANH», thêm <c>ResolvedNote</c> với khiếu nại đã đóng. Nhóm Chưa xử lý xong: đặt <c>UpdatedDate</c> = thời điểm ghi đè, giữ <c>UpdatedUser</c>
/// (lệnh sửa mang mốc cũ nhận ERR-STATE); nhóm đã đóng: giữ <c>UpdatedDate</c> / <c>UpdatedUser</c> (R-13-01-34). Đã che rồi ⇒ bỏ qua, không đổi gì (R-13-01-35).
/// Nhật ký «Description: đã đổi» / «ResolvedNote: đã đổi», KHÔNG chép nội dung (R-13-01-36). Chỉ khiếu nại cùng <c>HotelId</c> của phong bì (R-13-01-32).
/// <para>Chạy ĐỒNG BỘ trong giao dịch ẩn danh hoá (H3 hiện hành — A-55 outbox chờ lõi; decisions #38 của Customer) thay vì giao dịch riêng mỗi khiếu nại; lỗi ⇒ ẩn danh hoá hoàn tác.
/// Tệp MỚI (interface hẹp phía Complaint) — không sửa luồng #41.</para>
/// </summary>
public sealed class ComplaintCustomerAnonymizedHandler : IEventHandler<CustomerAnonymizedEvent>
{
    /// <summary>Đối tượng nhật ký.</summary>
    public const string LogObject = "Complaint";

    private readonly IComplaintRepository _complaints;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly ILogService _logService;
    private readonly ILogger<ComplaintCustomerAnonymizedHandler> _logger;

    /// <summary>Hàm làm gì: khởi tạo bộ nhận. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="complaints">Repository khiếu nại (có phạm vi).</param>
    /// <param name="reservations">Repository đơn (VW-04).</param>
    /// <param name="roomCustomers">Repository khách ở phòng (VW-21).</param>
    /// <param name="reservationRooms">Repository phòng-đơn.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public ComplaintCustomerAnonymizedHandler(
        IComplaintRepository complaints, IReservationRepository reservations, IReservationRoomCustomerRepository roomCustomers, IReservationRoomRepository reservationRooms,
        ILogService logService, ILogger<ComplaintCustomerAnonymizedHandler> logger)
    {
        _complaints = complaints;
        _reservations = reservations;
        _roomCustomers = roomCustomers;
        _reservationRooms = reservationRooms;
        _logService = logService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task HandleAsync(CustomerAnonymizedEvent @event, CancellationToken ct = default)
    {
        // [Guard] Phong bì thiếu mã khách ⇒ không ghi đè, ghi log vận hành (R-13-01-37).
        if (@event.CustomerId <= 0 || @event.HotelId <= 0)
        {
            _logger.LogError("EV-24 thiếu mã khách hoặc khách sạn — bỏ qua ghi đè mô tả khiếu nại");
            return;
        }

        var reservationIds = (await ComplaintCustomerReservations.ByCustomerAsync([@event.CustomerId], _reservations, _roomCustomers, _reservationRooms, ct))
            .Values.SelectMany(x => x).Distinct().ToList();
        if (reservationIds.Count == 0)
            return;

        var hotelId = @event.HotelId;
        var complaints = await _complaints.SearchAsync(false, x => x.HotelId == hotelId && reservationIds.Contains(x.ReservationId), q => q.OrderBy(x => x.Id), cancellationToken: ct);
        var touched = new List<Complaint>();
        foreach (var complaint in complaints)
        {
            var closed = complaint.Status == EComplaintStatus.Resolved;
            var lines = new List<string>();
            if (complaint.Description != ComplaintRules.Anonymized)
            {
                complaint.Description = ComplaintRules.Anonymized;
                lines.Add("Description: đã đổi");
            }
            if (closed && complaint.ResolvedNote != ComplaintRules.Anonymized)
            {
                complaint.ResolvedNote = ComplaintRules.Anonymized;
                lines.Add("ResolvedNote: đã đổi");
            }
            if (lines.Count == 0)
                continue;   // R-13-01-35: đã che ⇒ không đổi gì, kể cả UpdatedDate
            if (!closed)
                complaint.UpdatedDate = @event.OccurredAt;   // R-13-01-34: giữ UpdatedUser

            touched.Add(complaint);
            _complaints.Update(complaint);
            foreach (var line in lines)
                await _logService.AddLogAsync("Complaint", complaint.Id, $"{line} (ẩn danh hoá khách #{@event.CustomerId})");
        }
        if (touched.Count == 0)
            return;

        try
        {
            await _complaints.SaveChangesAsync(ct);
        }
        catch
        {
            // Bỏ thay đổi chưa lưu để lần lưu khác trong cùng yêu cầu (lô ẩn danh hoá) không ghi nhầm khiếu nại của khách chưa ẩn danh được.
            foreach (var complaint in touched)
                await _complaints.ReloadEntityAsync(complaint, CancellationToken.None);
            throw;
        }
    }
}
