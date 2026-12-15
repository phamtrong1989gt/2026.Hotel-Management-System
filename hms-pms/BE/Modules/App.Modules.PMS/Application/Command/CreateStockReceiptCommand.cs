using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh LẬP phiếu nhập kho (POST Create; K57 <c>ReceiveStock</c>, R-12-03-1…26, A-197). <c>HotelId</c> và ngày phiếu KHÔNG có trong lệnh (máy chủ suy từ vai trò và ngày hệ thống — R-12-03-2 / 7).
/// <para>[Rule] <see cref="WarehouseId"/> và danh sách dòng khai kiểu «chưa chọn» và KHÔNG <c>[Required]</c>: dịch vụ tự kiểm để mỗi lệnh sai nhận đúng MỘT câu theo thứ tự của bảng «Ngoại lệ &amp; mã lỗi».
/// <see cref="ExpectedDate"/> là CHUỖI để ngày sai định dạng cũng nhận <c>ERR-INPUT</c> (R-12-03-12) thay vì lỗi giải mã của khung. <see cref="RequestId"/> sinh MỘT lần mỗi ý định lập phiếu (R-12-03-15).</para>
/// </summary>
public class CreateStockReceiptCommand
{
    private string? _supplierName;
    private string? _note;

    /// <summary>Kho nhập (đang Sử dụng, cùng khách sạn; một phiếu MỘT kho — R-12-03-4).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>
    /// Nhà cung cấp gõ tay ≤ 200 (R-12-03-19). Bỏ khoảng trắng đầu / cuối NGAY khi gán để trần của khung (R78) đo đúng giá trị dịch vụ lưu —
    /// 200 ký tự kèm khoảng trắng thừa không bị từ chối trước khi tra <c>RequestId</c> (R-12-03-15).
    /// </summary>
    [MaxLength(200, ErrorMessage = "Nhà cung cấp tối đa 200 ký tự.")]
    public string? SupplierName
    {
        get => _supplierName;
        set => _supplierName = value?.Trim();
    }

    /// <summary>Ghi chú ≤ 500 (R-12-03-8); bỏ khoảng trắng đầu / cuối ngay khi gán (lý do như <see cref="SupplierName"/>).</summary>
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note
    {
        get => _note;
        set => _note = value?.Trim();
    }

    /// <summary>Các dòng của phiếu: 1 đến 200, mỗi sản phẩm tối đa một dòng (R-12-03-20).</summary>
    public List<StockReceiptLineItem> Lines { get; set; } = [];

    /// <summary>Ngày hệ thống hộp đã đọc lúc mở, dạng <c>yyyy-MM-dd</c> (R-12-03-12).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Mã ý định thao tác (≤ 64) — chống gửi trùng (R-12-03-15).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
