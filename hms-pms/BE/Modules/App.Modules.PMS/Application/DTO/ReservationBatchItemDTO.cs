using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>MỘT dòng ở bảng kết quả lô (R-06-11-28): phòng-đơn, phòng, kết quả, mã; lô Huỷ / NoShow thêm phí đã ghi; lô nhập thêm khách đã gán. KHÔNG số giấy tờ đã lưu.</summary>
public class ReservationBatchItemDTO
{
    /// <summary>Lô.</summary>
    public int BatchId { get; set; }

    /// <summary>Số thứ tự dòng (lô nhập: số dòng của tệp).</summary>
    public int ItemNo { get; set; }

    /// <summary>Phòng-đơn (trống khi chưa xác định / chưa tạo).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Mã phòng (đọc lúc trả kết quả).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Kết quả.</summary>
    public EBatchItemResult Result { get; set; }

    /// <summary>Mã kết quả (<c>HOLD</c> = Chờ quyết định, không đếm vào Bỏ qua).</summary>
    public string? ResultCode { get; set; }

    /// <summary>Thông điệp của lần chạy này (không lưu — chỉ có khi dòng vừa chạy).</summary>
    public string? Message { get; set; }

    /// <summary>Phí huỷ đã ghi (chỉ đọc).</summary>
    public decimal? FeeAmount { get; set; }

    /// <summary>Khách đã gán (lô nhập).</summary>
    public int? CustomerId { get; set; }

    /// <summary>Họ tên khách đã gán (lô nhập; VW-09 — dev 2026-12-03, review vệ tinh A G7); trống khi không đọc được. KHÔNG số giấy tờ.</summary>
    public string? CustomerName { get; set; }

    /// <summary>Nội dung dòng <c>HOLD</c> đọc lại từ tệp tạm (họ tên, số giấy tờ nguyên văn — D90; trống khi tệp đã xoá).</summary>
    public string? HoldContent { get; set; }
}
