namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bước của lịch sử trạng thái hoá đơn dựng từ cột của <c>EInvoice</c> (không có bảng lịch sử riêng — F-09-06 R-09-06-15).</summary>
public class EInvoiceStatusHistoryDTO
{
    /// <summary>MÃ bước (FE dịch bằng i18n): <c>Created</c> · <c>Signed</c> · <c>Issued</c> · <c>Cancelled</c>.</summary>
    public string Step { get; set; } = string.Empty;

    /// <summary>Thời điểm.</summary>
    public DateTime? At { get; set; }

    /// <summary>Mã người thực hiện.</summary>
    public int? UserId { get; set; }

    /// <summary>Tên người thực hiện (0 = «Hệ thống»; không tra được thì hiện mã — R-09-06-12).</summary>
    public string? UserName { get; set; }

    /// <summary>Lý do huỷ (nguyên văn người dùng nhập).</summary>
    public string? Note { get; set; }

    /// <summary>Số văn bản thoả thuận (bước Huỷ, khi có).</summary>
    public string? AgreementRef { get; set; }

    /// <summary>Ngày văn bản thoả thuận (bước Huỷ, khi có).</summary>
    public DateOnly? AgreementDate { get; set; }
}
