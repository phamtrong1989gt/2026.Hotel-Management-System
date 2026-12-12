using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số danh sách tồn kho M1 và đếm chip Tình trạng (F-12-01 R-12-01-8, 10, 11, 13, 17): Ngày tra · Kho (≤ 100) · Xem theo từng kho · Tình trạng (nhiều) · Từ khoá (Mã / Tên).
/// </summary>
public class StockInventorySearchCommand : BaseSearchPagedCommand
{
    /// <summary>Ngày tra (trống = ngày hệ thống; chưa có ngày ⇒ mọi dòng — R-12-01-9).</summary>
    public DateOnly? AsOfDate { get; set; }

    /// <summary>Các kho (chuỗi Id nối phẩy; trống = mọi kho; kể cả kho đã ngừng).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? WarehouseId { get; set; }

    /// <summary>Chỉ một sản phẩm (lối sửa từ kiểm Đóng ngày «/main/stock?productId=»); trống = mọi sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Xem theo từng kho (mặc định tắt).</summary>
    public bool? ByWarehouse { get; set; }

    /// <summary>Các Tình trạng (<c>EStockLevel</c>, chuỗi số nối phẩy; trống = tất cả).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    public List<int>? Level { get; set; }

    /// <summary>Từ khoá khớp Mã hoặc Tên sản phẩm (không phân biệt hoa thường).</summary>
    public string? Key { get; set; }
}
