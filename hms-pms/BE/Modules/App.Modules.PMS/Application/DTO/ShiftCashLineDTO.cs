namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng chi tiết của một khoản trong «Tiền trong ca» (GET GetCashLines; decisions #41): giao dịch thu / hoàn tiền mặt hoặc khoản nộp két / chi. Số tiền luôn DƯƠNG; tổng các dòng của một loại = số tổng ở phiếu đóng ca.</summary>
public class ShiftCashLineDTO
{
    /// <summary>Mã dòng (mã giao dịch hoặc mã khoản nộp két / chi).</summary>
    public int Id { get; set; }

    /// <summary>Giờ ghi (giờ thật của máy chủ).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày hệ thống của dòng: <c>Transaction.DateSystem</c> (thu / hoàn) hoặc <c>ShiftCashMovement.BusinessDate</c> (nộp két / chi; trống với khoản cũ có từ trước khi có cột). Hiển thị «ngày hệ thống + giờ» (decisions #43).</summary>
    public DateTime? DateSystem { get; set; }

    /// <summary>Nội dung: tên phương thức đã chép vào giao dịch, hoặc lý do của khoản nộp két / chi.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Thông tin thêm: mã tham chiếu thanh toán (giao dịch) hoặc người nhận (khoản chi); trống nếu không có.</summary>
    public string? Note { get; set; }

    /// <summary>Mã đơn đặt phòng của giao dịch (0 với khoản nộp két / chi).</summary>
    public int ReservationId { get; set; }

    /// <summary>Số tiền (dương).</summary>
    public decimal Amount { get; set; }

    /// <summary>Mã đặt phòng (<c>Reservation.BookingReference</c>) của giao dịch; trống với khoản nộp két / chi (decisions #52).</summary>
    public string? ReservationRef { get; set; }

    /// <summary>Tên người đặt (<c>Reservation.OrdererFullName</c>) của giao dịch; trống với khoản nộp két / chi.</summary>
    public string? GuestName { get; set; }

    /// <summary>Số phòng (<c>Room.Code</c> theo <c>Transaction.RoomId</c> chép lúc ghi); trống khi giao dịch không gắn phòng hoặc là khoản nộp két / chi.</summary>
    public string? RoomCode { get; set; }
}
