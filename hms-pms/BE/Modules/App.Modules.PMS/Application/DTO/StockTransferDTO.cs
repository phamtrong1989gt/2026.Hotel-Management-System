using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một phiếu chuyển kho của danh sách (R-12-07-27). KHÔNG có <c>HotelId</c>. Tên / mã sản phẩm, tên + cờ Sử dụng của hai kho do dịch vụ gắn (đọc qua repository có phạm vi);
/// người tạo gắn qua <c>IUserMappingService</c> (chỉ Id + tên hiển thị + ảnh).
/// </summary>
public class StockTransferDTO
{
    /// <summary>Số phiếu (bằng <c>TransferId</c> của hai dòng kho).</summary>
    public int Id { get; set; }

    /// <summary>Ngày chuyển (ngày hệ thống lúc ghi).</summary>
    public DateTime Date { get; set; }

    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Kho nguồn.</summary>
    public int FromWarehouseId { get; set; }

    /// <summary>Tên kho nguồn.</summary>
    public string FromWarehouseName { get; set; } = string.Empty;

    /// <summary>Kho nguồn đang Sử dụng (false ⇒ giao diện thêm «(đã ngừng)»).</summary>
    public bool FromWarehouseActive { get; set; } = true;

    /// <summary>Kho đích.</summary>
    public int ToWarehouseId { get; set; }

    /// <summary>Tên kho đích.</summary>
    public string ToWarehouseName { get; set; } = string.Empty;

    /// <summary>Kho đích đang Sử dụng (false ⇒ giao diện thêm «(đã ngừng)»).</summary>
    public bool ToWarehouseActive { get; set; } = true;

    /// <summary>Số lượng chuyển (3 chữ số thập phân).</summary>
    public decimal Quantity { get; set; }

    /// <summary>Ghi chú của phiếu.</summary>
    public string? Note { get; set; }

    /// <summary>Thời điểm tạo (giờ UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (tên hiển thị).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }
}
