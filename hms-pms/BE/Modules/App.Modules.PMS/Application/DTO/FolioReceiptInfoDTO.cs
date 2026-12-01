namespace App.Modules.PMS.Application.DTO;

/// <summary>Sáu cột thông tin khách nhập tay của bill in trên phiếu (R-08-07-7). Dữ liệu cá nhân: chỉ trả cho người đã được xem Folio, KHÔNG vào nhật ký (R-08-07-15); KHÔNG có số giấy tờ (R-08-07-10).</summary>
public class FolioReceiptInfoDTO
{
    /// <summary>Tên người nhận.</summary>
    public string? ReceiverName { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? ReceiverAddress { get; set; }

    /// <summary>Mã số thuế.</summary>
    public string? ReceiverTaxCode { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? ReceiverPhone { get; set; }

    /// <summary>Email.</summary>
    public string? ReceiverEmail { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }
}
