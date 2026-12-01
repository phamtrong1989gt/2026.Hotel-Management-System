using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Huỷ và ghi lại (POST ReplaceTransaction; K18, F-08-04 R-08-04-29…43, M14): sửa MỘT giao dịch ghi sai bằng cách huỷ nó (đảo dấu, như K16) rồi ghi MỘT giao dịch mới (CMD-02 chế độ <c>Normal</c>) trong MỘT giao dịch cơ sở dữ liệu.
/// Lệnh mang GIÁ TRỊ CUỐI của mọi ô (hộp mở với ô là giá trị cũ — R-08-04-32), máy chủ so với giao dịch cũ; chưa đổi ô nào ⇒ <c>NO_CHANGE</c>. Hành động nhạy cảm (<c>default: deny</c>). Mang <c>ExpectedDate</c>, <c>ExpectedUpdated</c> và <c>RequestId</c>.
/// </summary>
public class ReplaceFolioTransactionCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Mã giao dịch cũ cần thay (đúng MỘT).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn giao dịch nào")]
    public int? TransactionId { get; set; }

    /// <summary>Lý do huỷ và ghi lại (1..500 sau khi cắt) — lưu ở <c>Note</c> của giao dịch đảo dấu và ở nhật ký (R-08-04-37).</summary>
    [Required(ErrorMessage = "Phải nhập lý do huỷ và ghi lại")]
    public string? Reason { get; set; }

    /// <summary>Dịch vụ của giao dịch mới (bằng dịch vụ cũ khi không đổi).</summary>
    [Required(ErrorMessage = "Vui lòng chọn dịch vụ")]
    public int? ServiceId { get; set; }

    /// <summary>Phòng-đơn phát sinh của giao dịch mới (trống = không có phòng phát sinh).</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Phòng-đơn của Folio đích; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) đích 1..CF-08 (mặc định bill cũ, không theo DC-17 — R-08-04-32).</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Số lượng (dịch vụ doanh thu <c>BillType</c> 0).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Giá (dịch vụ doanh thu <c>BillType</c> 0; chỉ đổi được khi dịch vụ cho sửa giá).</summary>
    public decimal? Price { get; set; }

    /// <summary>Chiết khấu theo phần trăm 0..100 (không nhập đồng thời với <see cref="DiscountPrice"/>).</summary>
    public decimal? DiscountRate { get; set; }

    /// <summary>Chiết khấu theo số tiền.</summary>
    public decimal? DiscountPrice { get; set; }

    /// <summary>Số tiền DƯƠNG của giao dịch thanh toán / đặt cọc / hoàn tiền (R-08-04-32).</summary>
    public decimal? Amount { get; set; }

    /// <summary>Các dòng sản phẩm của dịch vụ <c>BillType</c> 1.</summary>
    public List<FolioProductLine>? Products { get; set; }

    /// <summary>Ghi chú của giao dịch mới (≤ 500).</summary>
    public string? Note { get; set; }

    /// <summary>Mã tham chiếu của giao dịch thanh toán mới (điền sẵn bằng mã cũ — R-08-04-41).</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Dấu trạng thái của giao dịch cũ lúc mở hộp (R-08-04-39).</summary>
    [Required(ErrorMessage = "Thiếu dấu trạng thái của giao dịch, hãy tải lại màn hình rồi làm lại")]
    public FolioExpectedState? ExpectedUpdated { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp.</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
