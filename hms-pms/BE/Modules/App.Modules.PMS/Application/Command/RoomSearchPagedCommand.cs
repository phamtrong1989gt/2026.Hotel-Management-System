using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm phòng phân trang (GET SearchPaged; R-02-05-19): lọc Khu vực · Tầng · Loại phòng · Trạng thái, tìm theo Mã (chứa); thứ tự mặc định <c>Order</c> rồi <c>Code</c>; cỡ trang mặc định 50, tối đa 100; không có truy vấn trả toàn bộ phòng.
/// Hàng lọc dựng khoá <c>&lt;cột&gt;_find</c> ở FE (lessons #1); cột lưới giữ tên phẳng (<c>zoneName</c> · <c>floorName</c> · <c>roomTypeName</c>) — lọc theo Id qua <c>filterParam</c>.
/// </summary>
public class RoomSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Lọc theo khu vực (Id); <c>null</c> = tất cả.</summary>
    public int? ZoneId { get; set; }

    /// <summary>Lọc theo tầng (Id); <c>null</c> = tất cả.</summary>
    public int? FloorId { get; set; }

    /// <summary>Lọc theo loại phòng (Id); <c>null</c> = tất cả.</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Tìm theo Mã (chứa, không phân biệt hoa thường theo collation CSDL).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Lọc Trạng thái: <c>true</c> Sử dụng · <c>false</c> Ngừng sử dụng · <c>null</c> tất cả.</summary>
    public bool? Status { get; set; }
}
