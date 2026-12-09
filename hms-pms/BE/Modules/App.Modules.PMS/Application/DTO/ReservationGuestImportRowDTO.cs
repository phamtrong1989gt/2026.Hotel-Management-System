namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// MỘT dòng xem trước của tệp nhập khách (R-06-13-9): số giấy tờ hiện NGUYÊN VĂN như trong tệp cho người được vào màn (D90) — CHỈ trả về, KHÔNG lưu ở bảng nào của MOD-06 (R-06-13-19).
/// </summary>
public class ReservationGuestImportRowDTO
{
    /// <summary>Số dòng dữ liệu của tệp (từ 1, không tính dòng tiêu đề).</summary>
    public int RowNo { get; set; }

    /// <summary>Phòng-đơn đã xác định.</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Ô «Mã phòng».</summary>
    public string? RoomCode { get; set; }

    /// <summary>Ô «Thứ tự phòng-đơn».</summary>
    public string? RoomOrder { get; set; }

    /// <summary>Họ tên.</summary>
    public string? FullName { get; set; }

    /// <summary>Số giấy tờ (nguyên văn tệp).</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Mức.</summary>
    public EReservationBatchRowLevel Level { get; set; }

    /// <summary>Mã lỗi đầu tiên (R-06-13-7) hoặc mã cảnh báo (<c>TRUNG_HO_SO</c>, <c>TRUNG_TRONG_FILE</c>).</summary>
    public string? Code { get; set; }

    /// <summary>Thông điệp (không chứa số giấy tờ).</summary>
    public string? Message { get; set; }
}
