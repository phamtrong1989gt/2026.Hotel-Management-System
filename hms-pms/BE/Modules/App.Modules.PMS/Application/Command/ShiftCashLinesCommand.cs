using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh đọc chi tiết một khoản của «Tiền trong ca» (GET GetCashLines; decisions #41, #52): chỉ đọc, ca đang mở của CHÍNH người gọi (không nhận mã ca). Lọc THEO CỘT (các ô là «và»), sắp <c>SortBy</c> = <c>time</c> · <c>who</c> ·
/// <c>amount</c> với <c>SortType</c> = <c>asc</c> / <c>desc</c> (mặc định giờ ghi mới nhất trước), phân trang ở máy chủ (10 / tối đa 50). Chữ khớp theo «chứa», tối đa 100 ký tự mỗi ô.
/// </summary>
public class ShiftCashLinesCommand : BaseSearchPagedCommand
{
    /// <summary>Loại khoản: 0 = thu tiền mặt của khách · 1 = hoàn tiền cho khách · 2 = nộp két · 3 = chi tiền mặt.</summary>
    public int Kind { get; set; }

    /// <summary>Thu / hoàn: khớp mã đặt phòng HOẶC tên người đặt HOẶC số phòng; nộp két / chi: người nhận.</summary>
    public string? Who { get; set; }

    /// <summary>Thu / hoàn: phương thức / nội dung; nộp két / chi: lý do.</summary>
    public string? Content { get; set; }

    /// <summary>Mã tham chiếu thanh toán (chỉ thu / hoàn; nộp két / chi bỏ qua).</summary>
    public string? Ref { get; set; }

    /// <summary>Số tiền BẰNG đúng giá trị này (số dương như trên màn).</summary>
    public decimal? Amount { get; set; }
}
