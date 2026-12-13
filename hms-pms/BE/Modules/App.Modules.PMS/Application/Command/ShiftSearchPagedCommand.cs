using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang ca (GET SearchPaged và Count; màn «Tất cả ca», R-10-05-3 / 4 / 5) — kế thừa <see cref="BaseSearchPagedCommand"/>. KHÔNG có <c>HotelId</c>.
/// Khoảng ngày <see cref="OpenedAtFrom"/> / <see cref="OpenedAtTo"/> chỉ áp cho ca ĐÃ ĐÓNG: ca chưa đóng luôn hiện (D1); mặc định ngày là việc của giao diện (6 ngày trước → hôm nay), xoá trống = không giới hạn.
/// <para>BẢO MẬT (D6): thuộc tính có tên (hoặc tên bỏ hậu tố From / To) trùng cột thực thể là trường lọc được của «Bộ lọc nâng cao». CHỈ khai cột người có quyền Index đã thấy trên lưới và không lộ đếm mù:
/// <c>Id, OpenedAt, ClosedAt, Status, OpeningCash, RecountCount</c>. TUYỆT ĐỐI KHÔNG thêm <c>ExpectedCash</c>, <c>CountedCash</c>, <c>Difference</c>, <c>FirstCountedCash</c>, <c>LastViewedCountedCash</c> — lọc theo chúng dò được số qua số dòng.</para>
/// </summary>
public class ShiftSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Đúng một ca (mở sâu <c>?shiftId=</c>) — bỏ khoảng ngày.</summary>
    public int? Id { get; set; }

    /// <summary>Từ ngày (theo ngày của <c>OpenedAt</c>, gồm đầu mút).</summary>
    public DateOnly? OpenedAtFrom { get; set; }

    /// <summary>Đến ngày (gồm đầu mút).</summary>
    public DateOnly? OpenedAtTo { get; set; }

    /// <summary>Lọc theo chủ ca — ô lọc cột «Người dùng», chọn từ <c>SearchUsers</c> (không nằm trong «Bộ lọc nâng cao»: người dùng không biết mã số tài khoản).</summary>
    [SearchIgnore]
    public int? UserId { get; set; }

    /// <summary>Lọc theo trạng thái (0 Đang mở · 1 Đã đóng · 2 Chờ duyệt đóng); trống = tất cả.</summary>
    public byte? Status { get; set; }

    /// <summary>true = «Chưa đóng» (Status 0 và 2) — ưu tiên hơn <see cref="Status"/>.</summary>
    public bool? Unclosed { get; set; }

    /// <summary>Giờ đóng.</summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>Đóng từ ngày (ngày hệ thống lúc đóng ca, gồm đầu mút) — ô lọc cột «Giờ đóng»; có lọc thì ca chưa đóng không hiện.</summary>
    [SearchIgnore]
    public DateOnly? ClosedAtFrom { get; set; }

    /// <summary>Đóng đến ngày (gồm đầu mút).</summary>
    [SearchIgnore]
    public DateOnly? ClosedAtTo { get; set; }

    /// <summary>Loại đóng (0 Thường · 1 Cưỡng bức) — ô lọc cột «Loại đóng»; có lọc thì ca chưa đóng không hiện.</summary>
    [SearchIgnore]
    public byte? CloseKind { get; set; }

    /// <summary>Tiền đầu ca.</summary>
    public decimal? OpeningCash { get; set; }

    /// <summary>Số lần đếm lại.</summary>
    public int? RecountCount { get; set; }
}
