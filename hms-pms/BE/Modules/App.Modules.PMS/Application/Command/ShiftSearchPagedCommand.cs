using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang ca (GET SearchPaged; M14 danh sách ca, M12 ca chưa đóng; R-10-05-3 / 4 / 5) — kế thừa <see cref="BaseSearchPagedCommand"/>. KHÔNG có <c>HotelId</c>.
/// Khi <see cref="Unclosed"/> hoặc <see cref="Status"/> là Đang mở / Chờ duyệt đóng thì <see cref="OpenedAtFrom"/> / <see cref="OpenedAtTo"/> BỊ BỎ QUA (R-10-05-4); mặc định ngày là việc của giao diện (6 ngày trước → hôm nay), xoá trống = không giới hạn.
/// </summary>
public class ShiftSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Từ ngày (theo ngày của <c>OpenedAt</c>, gồm đầu mút).</summary>
    public DateOnly? OpenedAtFrom { get; set; }

    /// <summary>Đến ngày (gồm đầu mút).</summary>
    public DateOnly? OpenedAtTo { get; set; }

    /// <summary>Lọc theo chủ ca.</summary>
    public int? UserId { get; set; }

    /// <summary>Lọc theo trạng thái (0 Đang mở · 1 Đã đóng · 2 Chờ duyệt đóng); trống = tất cả.</summary>
    public byte? Status { get; set; }

    /// <summary>true = «Chưa đóng» (Status 0 và 2) — ưu tiên hơn <see cref="Status"/>.</summary>
    public bool? Unclosed { get; set; }
}
