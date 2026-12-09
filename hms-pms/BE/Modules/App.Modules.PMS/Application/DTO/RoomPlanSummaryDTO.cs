namespace App.Modules.PMS.Application.DTO;

/// <summary>Phần đầu của Sơ đồ phòng (GET GetSummary): ô đếm + nhóm khu ▸ tầng + số phòng ngoài tập cho thuê còn đơn mở + kết quả lọc Mã đặt phòng.</summary>
public class RoomPlanSummaryDTO
{
    /// <summary>Ngày hệ thống D.</summary>
    public DateTime SystemDate { get; set; }

    /// <summary>Mười hai ô đếm.</summary>
    public RoomPlanCountsDTO Counts { get; set; } = new();

    // R88-OK: danh sách TÍNH TOÁN — đúng chín phần tử theo thứ tự ERoomPlanDisplayStatus, không phải bản ghi con.
    /// <summary>Số phòng theo CHÍN trạng thái hiển thị (R-05-01-45): cùng tập phòng và cùng quy tắc loại phòng ngoài tập với <see cref="Counts"/>, KHÔNG phụ thuộc Mã đặt phòng; cộng đủ chín dòng = Tổng + Hỏng.</summary>
    public List<RoomPlanDisplayCountDTO> DisplayTotals { get; set; } = [];

    /// <summary>Nhóm khu ▸ tầng (Zone.Code, Floor.Order).</summary>
    public List<RoomPlanGroupDTO> Groups { get; set; } = [];

    /// <summary>Số phòng «ngoài tập cho thuê còn đơn mở» (R-05-01-37).</summary>
    public int OutOfSetCount { get; set; }

    /// <summary>Kết quả lọc Mã đặt phòng: null (không lọc / có khớp) · TOO_MANY_BOOKINGS · NO_BOOKING_MATCH (R-05-02-29).</summary>
    public string? BookingResultCode { get; set; }

    /// <summary>Câu hiển thị kèm mã trên.</summary>
    public string? BookingMessage { get; set; }
}
