namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh hộp lập phiếu thu (M3): đối tác, công nợ, ngày hệ thống (= <c>ExpectedDate</c>), dịch vụ chọn được và Receivable còn nợ cũ nhất trước (R-08-11-15, 23, 27).</summary>
public class PartnerReceiptCreateContextDTO
{
    /// <summary>Đối tác.</summary>
    public int PartnerId { get; set; }

    /// <summary>Mã đối tác.</summary>
    public string PartnerCode { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Trạng thái đối tác.</summary>
    public bool PartnerStatus { get; set; }

    /// <summary>Đối tác mặc định Khách lẻ.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Công nợ còn lại.</summary>
    public decimal Debt { get; set; }

    /// <summary>Dư chưa phân bổ hiện có.</summary>
    public decimal Unallocated { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (gửi lại làm <c>ExpectedDate</c>).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Dịch vụ chọn được (rỗng ⇒ «Khách sạn chưa cấu hình dịch vụ thanh toán không tiền mặt»).</summary>
    public List<PartnerReceiptServiceOptionDTO> Services { get; set; } = [];

    /// <summary>Receivable còn nợ &gt; 0, cũ nhất trước, tối đa 500 dòng.</summary>
    public List<PartnerReceivableLineDTO> Receivables { get; set; } = [];

    /// <summary>Tổng số Receivable còn nợ (khi lớn hơn số dòng trả về).</summary>
    public int ReceivableTotal { get; set; }
}
