using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Điều kiện lọc của danh sách ca (F-10-05, màn «Tất cả ca»), dùng CHUNG cho <c>SearchPaged</c> và <c>Count</c> để lưới và số trên hàng chip không lệch nhau.
/// Gồm ba phần VÀ với nhau: các ô lọc theo tên cột và «Bộ lọc nâng cao» do lõi dựng (<c>SearchBuilder.BuildPredicate</c>; trường lọc được = thuộc tính khai trong lệnh tìm, trừ <c>[SearchIgnore]</c>),
/// chủ ca / «Chưa đóng», khoảng ngày mở ca, khoảng ngày đóng ca và loại đóng. Phạm vi khách sạn do repository thêm — cây điều kiện không nới được phạm vi.
/// </summary>
public static class ShiftSearchFilter
{
    /// <summary>
    /// Hàm làm gì: dựng điều kiện của lệnh tìm. Khoảng ngày <c>OpenedAtFrom</c> / <c>OpenedAtTo</c> tính theo NGÀY HỆ THỐNG lúc mở ca (<c>BusinessDate</c>; ca cũ chưa có thì ngày thật của <c>OpenedAt</c>) và chỉ áp cho ca ĐÃ ĐÓNG — ca đang mở / chờ duyệt đóng luôn khớp dù ngoài khoảng (D1);
    /// lọc đúng một ca (<c>Id</c>, mở sâu từ Đóng ngày) thì bỏ khoảng ngày. Lọc theo ngày đóng (<c>ClosedAtFrom</c> / <c>ClosedAtTo</c>, ngày hệ thống lúc đóng) hoặc loại đóng (<c>CloseKind</c>) thì chỉ còn ca ĐÃ ĐÓNG. Tham số: <paramref name="command"/> — lệnh tìm (các ô tự lọc được gỡ tạm trong lúc lõi dựng rồi trả lại);
    /// <paramref name="withStatus"/> — false = bỏ trạng thái và «Chưa đóng» (dùng khi đếm chip). Trả về: điều kiện lọc. Tác dụng phụ: ghi trạng thái bộ lọc nâng cao vào lệnh
    /// (lõi đọc để trả danh sách trường và từ chối bộ lọc sai bằng HTTP 400) — vì vậy phải gọi TRƯỚC mọi nhánh trả lỗi của lời tìm.
    /// </summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="withStatus">Có áp trạng thái hay không.</param>
    /// <returns>Điều kiện lọc ca.</returns>
    public static Expression<Func<Shift, bool>> Build(ShiftSearchPagedCommand command, bool withStatus)
    {
        var from = command.OpenedAtFrom;
        var to = command.OpenedAtTo;
        var status = command.Status;
        var unclosed = withStatus && command.Unclosed == true;
        Expression<Func<Shift, bool>> byColumns;
        try
        {
            command.OpenedAtFrom = null;
            command.OpenedAtTo = null;
            if (!withStatus || unclosed)
                command.Status = null;   // «Chưa đóng» ưu tiên hơn trạng thái (R-10-05-4)
            byColumns = SearchBuilder.BuildPredicate<Shift, ShiftSearchPagedCommand>(command);
        }
        finally
        {
            command.OpenedAtFrom = from;
            command.OpenedAtTo = to;
            command.Status = status;
        }

        var userId = command.UserId;
        var oneShift = command.Id is not null;
        var fromAt = oneShift || from is null ? (DateTime?)null : from.Value.ToDateTime(TimeOnly.MinValue);
        var beforeAt = oneShift || to is null ? (DateTime?)null : to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var closedFrom = command.ClosedAtFrom?.ToDateTime(TimeOnly.MinValue);
        var closedBefore = command.ClosedAtTo?.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var kind = command.CloseKind is { } k ? (EShiftCloseKind?)(EShiftCloseKind)k : null;
        var closedOnly = closedFrom is not null || closedBefore is not null || kind is not null;   // lọc theo «lúc đóng» thì ca chưa đóng không được chen vào
        Expression<Func<Shift, bool>> byHand = x => (userId == null || x.UserId == userId)
            && (!unclosed || x.Status != EShiftStatus.Closed)
            && (!closedOnly || x.Status == EShiftStatus.Closed)
            && (kind == null || x.CloseKind == kind)
            && (closedFrom == null || (x.ClosedBusinessDate ?? x.ClosedAt) >= closedFrom)
            && (closedBefore == null || (x.ClosedBusinessDate ?? x.ClosedAt) < closedBefore)
            && (x.Status != EShiftStatus.Closed || ((fromAt == null || (x.BusinessDate ?? x.OpenedAt) >= fromAt) && (beforeAt == null || (x.BusinessDate ?? x.OpenedAt) < beforeAt)));   // ngày hệ thống lúc mở ca (decisions #44); ca cũ chưa có ⇒ ngày thật
        return SearchBuilder.Combine(byHand, byColumns);
    }

    /// <summary>
    /// Hàm làm gì: sắp danh sách ca — ca CHƯA ĐÓNG luôn đứng trước ca đã đóng (D1), trong mỗi nhóm theo cột người dùng chọn, mặc định giờ mở giảm dần; mã ca giảm dần phá hoà để phân trang ổn định.
    /// Tham số: <paramref name="query"/> — truy vấn đã lọc; <paramref name="sortBy"/> — cột đã qua danh sách cho phép (rỗng = mặc định); <paramref name="ascending"/> — chiều sắp. Trả về: truy vấn đã sắp. Tác dụng phụ: không.
    /// </summary>
    /// <param name="query">Truy vấn đã lọc.</param>
    /// <param name="sortBy">Tên cột sắp.</param>
    /// <param name="ascending">Chiều sắp.</param>
    /// <returns>Truy vấn đã sắp.</returns>
    public static IOrderedQueryable<Shift> Order(IQueryable<Shift> query, string sortBy, bool ascending)
    {
        var unclosedFirst = query.OrderBy(x => x.Status == EShiftStatus.Closed);
        var sorted = sortBy.Split(',')[0].Trim().ToUpperInvariant() switch
        {
            "ID" => ascending ? unclosedFirst.ThenBy(x => x.Id) : unclosedFirst.ThenByDescending(x => x.Id),
            "OPENEDAT" => ascending ? unclosedFirst.ThenBy(x => x.OpenedAt) : unclosedFirst.ThenByDescending(x => x.OpenedAt),
            "CLOSEDAT" => ascending ? unclosedFirst.ThenBy(x => x.ClosedAt) : unclosedFirst.ThenByDescending(x => x.ClosedAt),
            "OPENINGCASH" => ascending ? unclosedFirst.ThenBy(x => x.OpeningCash) : unclosedFirst.ThenByDescending(x => x.OpeningCash),
            "STATUS" => ascending ? unclosedFirst.ThenBy(x => x.Status) : unclosedFirst.ThenByDescending(x => x.Status),
            _ => unclosedFirst.ThenByDescending(x => x.OpenedAt),
        };
        return sorted.ThenByDescending(x => x.Id);
    }
}
