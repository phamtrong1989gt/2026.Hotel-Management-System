using System.Diagnostics;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-13 đăng ký vào GATE-11 (F-13-01 R-13-01-29…32; F-03-05 R-03-05-8, F-03-07 R-03-07-9): mỗi khiếu nại thuộc nhóm Chưa xử lý xong (Open, InProgress) của đơn có khách ⇒ MỘT vướng mức CẢNH BÁO
/// <c>KHIEU_NAI_CHUA_DONG</c> «Khách có khiếu nại chưa xử lý xong: mã [Id] của đơn [BookingReference]» với cả hai thao tác; KHÔNG trả vướng chặn; không kiểm «thời hạn lưu» của lô (R-03-05-30, R-13-01-38).
/// Quá CF-12 giây ⇒ dừng đọc, trả vướng đã tìm kèm cờ cắt (R-13-01-31). Chỉ đọc; chỉ khách sạn của lời gọi. Tệp MỚI (A-121 mục 2) — interface hẹp phía Complaint, không sửa luồng #41.
/// </summary>
public sealed class ComplaintCustomerGateCheck : ICustomerGateCheck
{
    /// <summary>Mã vướng (R-13-01-30).</summary>
    public const string CodeOpenComplaint = "KHIEU_NAI_CHUA_DONG";

    /// <summary>Số mã đơn mỗi truy vấn khiếu nại (R-13-01-29 bước 2).</summary>
    private const int ReservationChunk = 100;

    private readonly IComplaintRepository _complaints;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly IReservationRoomRepository _reservationRooms;

    /// <summary>Hàm làm gì: khởi tạo kiểm. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="complaints">Repository khiếu nại (có phạm vi).</param>
    /// <param name="reservations">Repository đơn (VW-04).</param>
    /// <param name="roomCustomers">Repository khách ở phòng (VW-21).</param>
    /// <param name="reservationRooms">Repository phòng-đơn.</param>
    public ComplaintCustomerGateCheck(IComplaintRepository complaints, IReservationRepository reservations, IReservationRoomCustomerRepository roomCustomers, IReservationRoomRepository reservationRooms)
    {
        _complaints = complaints;
        _reservations = reservations;
        _roomCustomers = roomCustomers;
        _reservationRooms = reservationRooms;
    }

    /// <inheritdoc />
    public string Source => "MOD-13";

    /// <inheritdoc />
    public async Task<CustomerGateCheckResult> CheckAsync(CustomerGateRequest request, CancellationToken ct)
    {
        var clock = Stopwatch.StartNew();
        var limit = TimeSpan.FromSeconds(Math.Max(1, request.CheckTimeoutSeconds));
        var byCustomer = await ComplaintCustomerReservations.ByCustomerAsync(request.CustomerIds, _reservations, _roomCustomers, _reservationRooms, ct);
        var reservationIds = byCustomer.Values.SelectMany(x => x).Distinct().Order().ToList();

        var open = new List<(int Id, int ReservationId)>();
        var truncated = false;
        var hotelId = request.HotelId;
        foreach (var chunk in reservationIds.Chunk(ReservationChunk))
        {
            if (clock.Elapsed > limit)
            {
                truncated = true;   // R-13-01-31: cờ cắt — kết quả hợp lệ, không phải QUA_THOI_GIAN
                break;
            }
            var part = chunk.ToList();
            open.AddRange((await _complaints.SearchAsync(
                    x => x.HotelId == hotelId && part.Contains(x.ReservationId) && x.Status != EComplaintStatus.Resolved,
                    q => q.OrderBy(x => x.Id),
                    select: x => new { x.Id, x.ReservationId },
                    cancellationToken: ct))
                .Select(x => (x.Id, x.ReservationId)));
        }
        if (open.Count == 0)
            return new CustomerGateCheckResult { Truncated = truncated };

        var withComplaint = open.Select(x => x.ReservationId).Distinct().ToList();
        var references = (await _reservations.SearchAsync(x => withComplaint.Contains(x.Id), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.BookingReference);

        var issues = new List<CustomerGateIssueDTO>();
        foreach (var (customerId, reservations) in byCustomer)
        {
            issues.AddRange(open.Where(x => reservations.Contains(x.ReservationId)).Select(x => new CustomerGateIssueDTO
            {
                CustomerId = customerId,
                Source = Source,
                Code = CodeOpenComplaint,
                Message = $"Khách có khiếu nại chưa xử lý xong: mã {x.Id} của đơn {references.GetValueOrDefault(x.ReservationId)}",
                Level = ECustomerGateLevel.Warn,
            }));
        }
        return new CustomerGateCheckResult { Issues = issues, Truncated = truncated };
    }
}
