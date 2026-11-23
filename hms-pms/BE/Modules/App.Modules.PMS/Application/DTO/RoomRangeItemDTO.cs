namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng của bảng Xem trước / kết quả Tạo theo dải (R-02-05-24/25/27): mã, Thứ tự dự kiến, kết quả và lý do. Xem trước dùng <c>VALID</c> · <c>SKIPPED</c> · <c>BLOCKED</c>; kết quả Tạo dùng <c>CREATED</c> · <c>SKIPPED</c> · <c>FAILED</c>.
/// </summary>
public class RoomRangeItemDTO
{
    /// <summary>Kết quả Hợp lệ (xem trước).</summary>
    public const string Valid = "VALID";

    /// <summary>Kết quả Bỏ qua (mã đã tồn tại / trùng trong dải).</summary>
    public const string Skipped = "SKIPPED";

    /// <summary>Kết quả Chặn (xem trước).</summary>
    public const string Blocked = "BLOCKED";

    /// <summary>Kết quả Đã tạo (sau Tạo).</summary>
    public const string Created = "CREATED";

    /// <summary>Kết quả Lỗi (sau Tạo — vỡ ràng buộc giữa chừng).</summary>
    public const string Failed = "FAILED";

    /// <summary>Thứ tự của dòng trong dải / tệp (từ 1) — số dòng của tệp ở Nhập file.</summary>
    public int Index { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Thứ tự (<c>Order</c>) dự kiến của phòng.</summary>
    public int Order { get; set; }

    /// <summary>Kết quả: <c>VALID</c> · <c>SKIPPED</c> · <c>BLOCKED</c> · <c>CREATED</c> · <c>FAILED</c>.</summary>
    public string Result { get; set; } = string.Empty;

    /// <summary>Lý do (rỗng khi Hợp lệ / Đã tạo).</summary>
    public string Reason { get; set; } = string.Empty;
}
