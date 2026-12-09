using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-06 đăng ký TỐI THIỂU vào GATE-11 (A-129 mục 1; F-03-05 R-03-05-6, F-03-07 R-03-07-9): khách đang ở — có dòng <c>ReservationRoomCustomer</c> chưa rời (<c>CheckOutTime</c> trống) của phòng-đơn
/// <c>Checkin</c> ⇒ MỘT vướng mức CHẶN <c>DANG_O</c> mỗi phòng-đơn, cho cả ẩn danh hoá, gộp và lô. Chỉ đọc qua repository có sẵn (có phạm vi khách sạn), không sửa tệp của #28.
/// Chưa làm: cảnh báo phòng-đơn Booked + danh sách mã đặt phòng (R-03-05-8) và kiểm «thời hạn lưu» CF-28 của lô (R-03-05-30) — backlog cho chuỗi #28.
/// </summary>
public sealed class ReservationCustomerGateCheck : ICustomerGateCheck
{
    /// <summary>Mã vướng «khách đang ở».</summary>
    public const string CodeCheckedIn = "DANG_O";

    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: khởi tạo kiểm. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="roomCustomers">Khách ở phòng (VW-21).</param>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="reservations">Đơn (mã đặt phòng cho thông điệp).</param>
    public ReservationCustomerGateCheck(IReservationRoomCustomerRepository roomCustomers, IReservationRoomRepository reservationRooms, IReservationRepository reservations)
    {
        _roomCustomers = roomCustomers;
        _reservationRooms = reservationRooms;
        _reservations = reservations;
    }

    /// <inheritdoc />
    public string Source => "MOD-06";

    /// <inheritdoc />
    public async Task<CustomerGateCheckResult> CheckAsync(CustomerGateRequest request, CancellationToken ct)
    {
        var ids = request.CustomerIds.Distinct().ToList();
        var hotelId = request.HotelId;
        var staying = await _roomCustomers.SearchAsync(x => x.HotelId == hotelId && ids.Contains(x.CustomerId) && x.CheckOutTime == null, select: x => new { x.CustomerId, x.ReservationRoomId }, cancellationToken: ct);
        if (staying.Count == 0)
            return new CustomerGateCheckResult();

        var roomIds = staying.Select(x => x.ReservationRoomId).Distinct().ToList();
        var checkedIn = (await _reservationRooms.SearchAsync(x => roomIds.Contains(x.Id) && x.Status == EReservationRoomStatus.Checkin, select: x => new { x.Id, x.ReservationId }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.ReservationId);
        if (checkedIn.Count == 0)
            return new CustomerGateCheckResult();

        var reservationIds = checkedIn.Values.Distinct().ToList();
        var references = (await _reservations.SearchAsync(x => reservationIds.Contains(x.Id), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.BookingReference);
        var issues = staying.Where(x => checkedIn.ContainsKey(x.ReservationRoomId)).Select(x => new CustomerGateIssueDTO
        {
            CustomerId = x.CustomerId,
            Source = Source,
            Code = CodeCheckedIn,
            Message = $"Khách đang ở phòng-đơn của đơn {references.GetValueOrDefault(checkedIn[x.ReservationRoomId])}",
            Level = ECustomerGateLevel.Block,
        }).ToList();
        return new CustomerGateCheckResult { Issues = issues };
    }
}
