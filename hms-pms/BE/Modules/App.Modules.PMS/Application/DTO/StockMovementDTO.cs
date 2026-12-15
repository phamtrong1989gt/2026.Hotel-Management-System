using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dòng sổ biến động kho M2 (F-12-02 R-12-02-5…17). <see cref="StockChange"/> và <see cref="IsAuto"/> TÍNH RA, không lưu.
/// </summary>
public class StockMovementDTO
{
    /// <summary>Id dòng sổ.</summary>
    public int Id { get; set; }

    /// <summary>Ngày (ngày thuần).</summary>
    public DateTime Date { get; set; }

    /// <summary>Sản phẩm.</summary>
    public int ProductId { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string ProductCode { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Kho.</summary>
    public int WarehouseId { get; set; }

    /// <summary>Tên kho (kho đã ngừng vẫn hiện tên — R-12-02-9).</summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>Kho đang Sử dụng.</summary>
    public bool WarehouseActive { get; set; } = true;

    /// <summary>Loại.</summary>
    public EStockMovementType Type { get; set; }

    /// <summary>Số lượng đúng giá trị lưu.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Thay đổi tồn có dấu (R-12-02-6).</summary>
    public decimal StockChange { get; set; }

    /// <summary>Tự sinh (có mã dòng chi tiết) hay Thủ công (R-12-02-7).</summary>
    public bool IsAuto { get; set; }

    /// <summary>Mã dòng chi tiết giao dịch (dòng Tự sinh).</summary>
    public int? ReferenceTransactionItemId { get; set; }

    /// <summary>Số phiếu chuyển kho (R-12-02-8).</summary>
    public int? TransferId { get; set; }

    /// <summary>Số phiếu nhập kho (F-12-03, A-197) — có với dòng Nhập của phiếu và dòng Xuất «Huỷ nhập»; FE dựng chứng từ «Phiếu nhập #n» (R-12-02-26).</summary>
    public int? StockReceiptId { get; set; }

    /// <summary>Nghiệp vụ tính ra (R-12-02-25); null khi không suy được.</summary>
    public EStockOperation? Operation { get; set; }

    /// <summary>Giao dịch nguồn của dòng Tự sinh (cột Chứng từ, nút «Xem giao dịch»).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Số phiếu kiểm kê đã ghi dòng này (cột Chứng từ — R-12-02-26).</summary>
    public int? StockCountId { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }

    /// <summary>Thời điểm ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người ghi (tên — R-12-02-16).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }
}
