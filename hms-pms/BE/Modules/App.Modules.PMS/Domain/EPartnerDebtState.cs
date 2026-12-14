using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái công nợ của đối tác — chip lọc ở màn «Công nợ đối tác» (F-08-11). KHÔNG lưu CSDL: tính từ công nợ còn lại tại ngày hệ thống.</summary>
public enum EPartnerDebtState : byte
{
    /// <summary>Công nợ còn lại khác 0.</summary>
    [Display(Name = "Còn nợ")]
    Owing = 1,

    /// <summary>Đã phát sinh công nợ và nay công nợ còn lại bằng 0 (đã thu hết hoặc giao dịch đã đảo).</summary>
    [Display(Name = "Hết nợ")]
    Settled = 2,
}
