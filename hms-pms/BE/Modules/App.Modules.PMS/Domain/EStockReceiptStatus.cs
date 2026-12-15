using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Trạng thái phiếu nhập kho (<c>tinyint</c>; MOD-12 · F-12-03, A-197, <c>StockReceipt.Status</c>). Chỉ đổi MỘT lần từ <see cref="Posted"/> sang <see cref="Cancelled"/> (<c>CK_StockReceipt_Cancel</c>); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02).
/// </summary>
public enum EStockReceiptStatus : byte
{
    /// <summary>Đã nhập — phiếu đã vào kho ngay khi lưu (không nháp, không duyệt).</summary>
    [Display(Name = "Đã nhập")]
    Posted = 1,

    /// <summary>Đã huỷ — đã ghi dòng Xuất đối ứng cho từng dòng; trạng thái cuối, không huỷ lần hai.</summary>
    [Display(Name = "Đã huỷ")]
    Cancelled = 2,
}
