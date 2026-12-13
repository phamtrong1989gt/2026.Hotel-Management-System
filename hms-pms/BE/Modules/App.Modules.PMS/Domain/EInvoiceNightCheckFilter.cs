using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Bộ lọc «Hoá đơn cần xem lại» của danh sách tra cứu hoá đơn (F-09-06 R-09-06-10, 11; #35): ba điều kiện ở R-09-06-47…49 (chỉ để lọc, không dính Đóng ngày). Không lưu ở bảng nào — chỉ là giá trị lọc.
/// </summary>
[CategoryEnum]
public enum EInvoiceNightCheckFilter : byte
{
    /// <summary>Không lọc (mặc định).</summary>
    [Display(Name = "Không lọc")]
    None = 0,

    /// <summary>Lệch nguồn so với giao dịch (R-09-06-47 — cần NightCheckDate / SignedFrom / SignedTo).</summary>
    [Display(Name = "Lệch nguồn so với giao dịch")]
    SourceMismatch = 1,

    /// <summary>Ký chưa phát hành quá 24 giờ (R-09-06-48).</summary>
    [Display(Name = "Ký chưa phát hành quá 24 giờ")]
    SignedNotIssued = 2,

    /// <summary>Nháp của đơn hoàn tất trong ngày D (R-09-06-49).</summary>
    [Display(Name = "Nháp của đơn hoàn tất trong ngày")]
    DraftOfCompletedOrder = 3,
}
