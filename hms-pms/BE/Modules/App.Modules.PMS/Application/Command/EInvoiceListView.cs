namespace App.Modules.PMS.Application.Command;

/// <summary>Nhóm danh sách hoá đơn: M1 nháp · M6 chờ ký / đã ký · M8 đã phát hành (R-09-01-55, R-09-02-39, R-09-03-19).</summary>
public enum EInvoiceListView
{
    /// <summary>Nháp.</summary>
    Draft = 0,

    /// <summary>Chờ ký và đã ký.</summary>
    Sign = 1,

    /// <summary>Đã phát hành / điều chỉnh / thay thế / huỷ.</summary>
    Issued = 2,

    /// <summary>Mọi trạng thái — danh sách hoá đơn một màn (quyết định #35).</summary>
    All = 3,
}
