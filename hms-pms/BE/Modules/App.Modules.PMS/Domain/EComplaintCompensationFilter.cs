using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Giá trị bộ lọc «Có đền bù» của danh sách khiếu nại (F-13-04 R-13-04-8; KHÔNG là cột của bảng): bỏ trống = Tất cả. Phân biệt Có / Đã huỷ cần đọc VW-05 (giao dịch ở trang 100 và có giao dịch đảo dấu).</summary>
public enum EComplaintCompensationFilter : byte
{
    /// <summary>Không — <c>TransactionId</c> trống.</summary>
    [Display(Name = "Không")]
    None = 0,

    /// <summary>Có — <c>TransactionId</c> có giá trị và giao dịch chưa huỷ (đền bù hiệu lực).</summary>
    [Display(Name = "Có")]
    Active = 1,

    /// <summary>Đã huỷ — <c>TransactionId</c> có giá trị và giao dịch đã huỷ.</summary>
    [Display(Name = "Đã huỷ")]
    Cancelled = 2,
}
