namespace App.Modules.PMS.Application.DTO;

/// <summary>MỘT dòng của bảng xem trước lô (R-06-11-22): không có họ tên / số giấy tờ khách (R-06-11-36).</summary>
public class ReservationBatchPreviewRowDTO
{
    /// <summary>Số thứ tự dòng của lô (1..n, theo thứ tự chạy).</summary>
    public int ItemNo { get; set; }

    /// <summary>Phòng-đơn (trống ở dòng «Thêm nhiều phòng» chưa tạo).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Mã phòng hiện tại (hoặc phòng gợi ý ở lô xếp phòng).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Loại phòng.</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Mức.</summary>
    public EReservationBatchRowLevel Level { get; set; }

    /// <summary>Mã chặn / bỏ qua (R-06-11-8).</summary>
    public string? Code { get; set; }

    /// <summary>Thông điệp nguyên văn của thao tác đơn lẻ.</summary>
    public string? Message { get; set; }

    /// <summary>Cảnh báo mềm của dòng.</summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>Phí huỷ gợi ý / đã nhập (lô Huỷ / NoShow).</summary>
    public decimal? FeeAmount { get; set; }

    /// <summary>Tổng số dư bill còn lại của dòng (VW-22) — chỉ hiển thị.</summary>
    public decimal? Balance { get; set; }
}
