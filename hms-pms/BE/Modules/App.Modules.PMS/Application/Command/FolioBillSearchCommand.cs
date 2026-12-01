using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc bảng bill của đơn (GET SearchBills; R-08-01-9, VW-22): mỗi bill có giao dịch một dòng, phân trang 50 (tối đa 100), sổ quỹ chung đứng đầu rồi Folio rồi trang tăng dần.</summary>
public class FolioBillSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Id đơn (bắt buộc).</summary>
    public int ReservationId { get; set; }

    /// <summary>Lọc theo dấu số dư (VW-22, R-08-09-25): <c>NonZero</c> (khác 0) · <c>Positive</c> · <c>Negative</c>; trống = mọi bill. Kết hợp với <see cref="OnlyOpenFolios"/> bằng «và». Bill ở trang 100 luôn bằng 0 nên bị <c>NonZero</c> loại.</summary>
    public string? BalanceSign { get; set; }

    /// <summary>Chỉ bill của Folio CHƯA đóng sổ (hộp «Thanh toán các bill còn số dư» — R-08-03-28).</summary>
    public bool OnlyOpenFolios { get; set; }
}
