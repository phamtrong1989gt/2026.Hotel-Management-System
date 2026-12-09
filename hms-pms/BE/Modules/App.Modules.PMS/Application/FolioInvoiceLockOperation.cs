namespace App.Modules.PMS.Application;

/// <summary>Thao tác của GATE-07 mà Folio hỏi phần hoá đơn (R-09-06-44).</summary>
public enum FolioInvoiceLockOperation : byte
{
    /// <summary>Huỷ giao dịch (K16, cả giao dịch cũ của «Huỷ và ghi lại»).</summary>
    Cancel = 0,

    /// <summary>Chuyển trang trong cùng Folio.</summary>
    MovePage = 1,

    /// <summary>Chuyển sang Folio khác.</summary>
    MoveFolio = 2,
}
