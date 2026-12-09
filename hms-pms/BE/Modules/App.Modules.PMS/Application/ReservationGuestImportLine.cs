namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT dòng dữ liệu đọc từ tệp nhập khách (R-06-13-4): giữ CHỮ nguyên văn của 9 cột theo đúng thứ tự mẫu. Chỉ sống trong bộ nhớ của lượt xử lý — KHÔNG lưu, KHÔNG ghi nhật ký (R-06-13-19).
/// </summary>
public sealed class ReservationGuestImportLine
{
    /// <summary>Số dòng của TỆP như Excel hiện (dòng tiêu đề = 1 ở CSV; xlsx theo số dòng của trang tính) — = <c>BatchOperationItem.ItemNo</c>; tăng dần, có thể nhảy cóc khi có dòng trống (review R3 minor, A-146).</summary>
    public int RowNo { get; set; }

    /// <summary>Cột «Mã phòng».</summary>
    public string? RoomCode { get; set; }

    /// <summary>Cột «Thứ tự phòng-đơn».</summary>
    public string? RoomOrder { get; set; }

    /// <summary>Cột «Họ tên».</summary>
    public string? FullName { get; set; }

    /// <summary>Cột «Giới tính».</summary>
    public string? Sex { get; set; }

    /// <summary>Cột «Quốc tịch».</summary>
    public string? Nationality { get; set; }

    /// <summary>Cột «Số giấy tờ».</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Cột «Loại giấy tờ».</summary>
    public string? IdentificationType { get; set; }

    /// <summary>Cột «Ngày sinh» (dd/MM/yyyy).</summary>
    public string? Birthday { get; set; }

    /// <summary>Cột «Giờ vào» (dd/MM/yyyy HH:mm, UTC+7).</summary>
    public string? CheckInTime { get; set; }
}
