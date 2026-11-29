using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh chuyển kho (POST CreateStockTransfer; K58 <c>TransferStock</c>, R-12-07-3…19). <c>HotelId</c> và ngày phiếu KHÔNG có trong lệnh (máy chủ suy từ vai trò và ngày hệ thống — R-12-07-2 / 12).
/// <para>[Rule] Ba Id và số lượng khai kiểu «chưa chọn» và KHÔNG <c>[Required]</c>: dịch vụ tự kiểm để mỗi lệnh sai nhận đúng MỘT câu theo ĐÚNG thứ tự R-12-07-9. <see cref="ExpectedDate"/> là CHUỖI để ngày sai định dạng
/// cũng nhận <c>ERR-INPUT</c> (R-12-07-16) thay vì lỗi giải mã của khung. <see cref="RequestId"/> sinh MỘT lần mỗi ý định thao tác (R-12-07-19).</para>
/// </summary>
public class CreateStockTransferCommand
{
    private string? _note;

    /// <summary>Sản phẩm cần chuyển (R-12-07-4).</summary>
    public int? ProductId { get; set; }

    /// <summary>Kho nguồn (R-12-07-5).</summary>
    public int? FromWarehouseId { get; set; }

    /// <summary>Kho đích (R-12-07-6 / 7).</summary>
    public int? ToWarehouseId { get; set; }

    /// <summary>Số lượng chuyển theo đơn vị tính của sản phẩm (R-12-07-8) — nhận NGUYÊN giá trị client gửi, không làm tròn.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>
    /// Ghi chú ≤ 500 (R-12-07-13). Bỏ khoảng trắng đầu / cuối NGAY khi gán để trần của khung (R78: chuỗi vào cột hữu hạn phải khai <c>[MaxLength]</c>) đo đúng giá trị dịch vụ kiểm và lưu —
    /// 500 ký tự kèm khoảng trắng thừa không bị từ chối trước khi tra <c>RequestId</c> (R-12-07-19).
    /// </summary>
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note
    {
        get => _note;
        set => _note = value?.Trim();
    }

    /// <summary>Ngày hệ thống hộp đã đọc lúc mở, dạng <c>yyyy-MM-dd</c> (R-12-07-16).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Tồn kho nguồn hộp đã hiện cho người dùng, có thể âm (R-12-07-18).</summary>
    public decimal? ExpectedStock { get; set; }

    /// <summary>Mã ý định thao tác (≤ 64) — chống gửi trùng (R-12-07-19).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
