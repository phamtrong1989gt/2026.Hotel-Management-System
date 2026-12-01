using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh lưu thông tin khách của MỘT bill (POST SavePageInfo; F-08-01 R-08-01-21…26, TX-26): sáu ô nhập tay, mọi ô không bắt buộc; cả sáu ô trống sau khi cắt khoảng trắng thì dòng đã có bị xoá. Không mang <c>ExpectedDate</c> (R-08-01-26).</summary>
public class SaveFolioPageInfoCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Phòng-đơn của Folio; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) 1..99.</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Tên người nhận (≤ 200).</summary>
    public string? ReceiverName { get; set; }

    /// <summary>Địa chỉ (≤ 500).</summary>
    public string? ReceiverAddress { get; set; }

    /// <summary>Mã số thuế (≤ 20).</summary>
    public string? ReceiverTaxCode { get; set; }

    /// <summary>Điện thoại (≤ 20; chữ số, dấu cộng, khoảng trắng, dấu gạch).</summary>
    public string? ReceiverPhone { get; set; }

    /// <summary>Email (≤ 100; đúng định dạng).</summary>
    public string? ReceiverEmail { get; set; }

    /// <summary>Ghi chú của bill (≤ 500).</summary>
    public string? Note { get; set; }

    /// <summary><c>UpdatedDate ?? CreatedDate</c> của dòng lúc mở hộp (trống khi bill chưa có dòng) — R-08-01-25. FE gửi lại NGUYÊN CHUỖI đã nhận.</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-01-25).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
