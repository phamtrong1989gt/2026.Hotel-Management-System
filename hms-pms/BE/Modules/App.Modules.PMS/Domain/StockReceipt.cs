using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Phiếu nhập kho — nhiều sản phẩm vào MỘT kho trong một lần lưu (MOD-12 · F-12-03, K57 / K81, A-197). Lưu là vào kho ngay (không nháp, không duyệt); sai thì HUỶ cả phiếu bằng dòng <c>Export</c> đối ứng,
/// KHÔNG xoá, KHÔNG sửa dòng sổ kho cũ. Dòng của phiếu = các dòng <see cref="StockMovement"/> có <see cref="StockMovement.StockReceiptId"/> = <see cref="Id"/> (không có bảng dòng riêng).
/// Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/StockReceipt.sql</c> (bảng AUD2 + thông tin huỷ: chỉ <c>CreatedDate</c> / <c>CreatedUser</c>, không có <c>UpdatedDate</c> / <c>UpdatedUser</c>). Không khoá ngoại vật lý (A-60).
/// <c>CK_StockReceipt_Cancel</c> bảo đảm thông tin huỷ chỉ có khi <see cref="Status"/> là <see cref="EStockReceiptStatus.Cancelled"/>.</para>
/// </summary>
public class StockReceipt : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY) — số phiếu, bằng <see cref="StockMovement.StockReceiptId"/> của các dòng sổ của phiếu.</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến, bằng khách sạn của kho và của mọi sản phẩm trong phiếu (BR-M12-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Kho nhập (<see cref="Warehouse.Id"/>), đang Sử dụng lúc lập phiếu (BR-M12-083); một phiếu một kho; không khoá ngoại (chỉ mục <c>IX_StockReceipt_WarehouseId</c>).</summary>
    public int WarehouseId { get; set; }

    /// <summary>Ngày phiếu (ngày thuần, giờ 00:00:00), bằng ngày hệ thống lúc lập phiếu (BR-M12-006).</summary>
    public DateTime Date { get; set; }

    /// <summary>Nhà cung cấp gõ tay, ≤ 200 ký tự; không có danh mục nhà cung cấp (R-12-03-19).</summary>
    [MaxLength(200)]
    public string? SupplierName { get; set; }

    /// <summary>Ghi chú ≤ 500 ký tự.</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Trạng thái phiếu (<c>tinyint</c>): 1 Đã nhập, 2 Đã huỷ.</summary>
    public EStockReceiptStatus Status { get; set; } = EStockReceiptStatus.Posted;

    /// <summary>Thời điểm huỷ, giờ Việt Nam; chỉ có khi <see cref="Status"/> = Đã huỷ.</summary>
    public DateTime? CancelledDate { get; set; }

    /// <summary>Người huỷ; chỉ có khi <see cref="Status"/> = Đã huỷ.</summary>
    public int? CancelledUser { get; set; }

    /// <summary>Lý do huỷ, bắt buộc khi <see cref="Status"/> = Đã huỷ, ≤ 500 ký tự.</summary>
    [MaxLength(500)]
    public string? CancelReason { get; set; }

    /// <summary>Thời điểm lập phiếu (AUD2) — giờ Việt Nam (BR-M12-007).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người bấm Lưu (AUD2) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }
}
