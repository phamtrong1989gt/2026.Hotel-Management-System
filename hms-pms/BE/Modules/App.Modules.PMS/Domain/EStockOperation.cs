using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nghiệp vụ của một dòng sổ biến động kho (F-12-02 R-12-02-25; dev chốt 2026-12-13) — TÍNH RA từ <c>ReferenceTransactionItemId</c>, <c>TransferId</c>, <c>Type</c> và dấu <c>Quantity</c> của dòng chi tiết nguồn; không lưu.
/// Bốn giá trị của dòng tự sinh suy theo CÙNG luật <see cref="EStockSourceKind"/> (F-12-05 R-12-05-21).
/// </summary>
public enum EStockOperation : byte
{
    /// <summary>Nhập tay (Import không tự sinh, không chuyển kho).</summary>
    [Display(Name = "Nhập hàng")]
    Receive = 0,

    /// <summary>Dòng tự sinh: bán.</summary>
    [Display(Name = "Bán hàng")]
    Sale = 1,

    /// <summary>Dòng tự sinh: trả hàng một phần.</summary>
    [Display(Name = "Trả hàng")]
    Return = 2,

    /// <summary>Dòng tự sinh: huỷ giao dịch bán.</summary>
    [Display(Name = "Huỷ bán")]
    SaleCancelled = 3,

    /// <summary>Dòng tự sinh: huỷ giao dịch trả hàng.</summary>
    [Display(Name = "Huỷ trả hàng")]
    ReturnCancelled = 4,

    /// <summary>Phiếu chuyển kho: dòng xuất ở kho nguồn.</summary>
    [Display(Name = "Chuyển đi")]
    TransferOut = 5,

    /// <summary>Phiếu chuyển kho: dòng nhập ở kho đích.</summary>
    [Display(Name = "Chuyển đến")]
    TransferIn = 6,

    /// <summary>Điều chỉnh theo phiếu kiểm kê.</summary>
    [Display(Name = "Kiểm kê")]
    Count = 7,

    /// <summary>Huỷ phiếu nhập kho: dòng Xuất đối ứng mang số phiếu nhập (F-12-03 R-12-03-28, A-197); cùng nhóm «Nhập hàng» với dòng Nhập của phiếu.</summary>
    [Display(Name = "Huỷ nhập")]
    ReceiptCancelled = 8,
}
