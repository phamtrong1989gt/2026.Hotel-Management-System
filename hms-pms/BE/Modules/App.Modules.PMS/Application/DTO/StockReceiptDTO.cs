using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một phiếu nhập kho của danh sách (F-12-03 R-12-03-29) — cũng là phần đầu của chi tiết (<see cref="StockReceiptDetailDTO"/>) và của kết quả lệnh (<see cref="StockReceiptSaveResultDTO"/>). KHÔNG có <c>HotelId</c>.
/// Tên kho + cờ Sử dụng, số dòng, tên hai sản phẩm đầu do dịch vụ gắn bằng truy vấn gộp (không N+1); người lập / người huỷ gắn qua <c>IUserMappingService</c> (chỉ Id + tên hiển thị + ảnh).
/// </summary>
public class StockReceiptDTO
{
    /// <summary>Số phiếu (bằng <c>StockReceiptId</c> của các dòng sổ kho của phiếu).</summary>
    public int Id { get; set; }

    /// <summary>Ngày phiếu (ngày hệ thống lúc lập).</summary>
    public DateTime Date { get; set; }

    /// <summary>Kho nhập.</summary>
    public int WarehouseId { get; set; }

    /// <summary>Tên kho (kho đã ngừng vẫn hiện tên).</summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>Kho đang Sử dụng (false ⇒ giao diện thêm «(đã ngừng)»).</summary>
    public bool WarehouseActive { get; set; } = true;

    /// <summary>Nhà cung cấp gõ tay.</summary>
    public string? SupplierName { get; set; }

    /// <summary>Ghi chú của phiếu.</summary>
    public string? Note { get; set; }

    /// <summary>Trạng thái: 1 Đã nhập · 2 Đã huỷ.</summary>
    public EStockReceiptStatus Status { get; set; }

    /// <summary>Số dòng (sản phẩm) của phiếu.</summary>
    public int LineCount { get; set; }

    /// <summary>Tên của tối đa HAI sản phẩm đầu theo thứ tự dòng sổ (FE ghép «A, B +N» bằng <see cref="LineCount"/>).</summary>
    public List<string> ProductNames { get; set; } = [];

    /// <summary>Thời điểm lập (giờ UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người lập (Id; 0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người lập (tên hiển thị).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Thời điểm huỷ (giờ UTC+7); trống khi chưa huỷ.</summary>
    public DateTime? CancelledDate { get; set; }

    /// <summary>Người huỷ (Id); trống khi chưa huỷ.</summary>
    public int? CancelledUser { get; set; }

    /// <summary>Người huỷ (tên hiển thị).</summary>
    public MinApplicationUserDTO? CancelledUserObject { get; set; }

    /// <summary>Lý do huỷ; trống khi chưa huỷ.</summary>
    public string? CancelReason { get; set; }
}
