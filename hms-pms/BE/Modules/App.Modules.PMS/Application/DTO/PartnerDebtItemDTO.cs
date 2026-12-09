namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng danh sách công nợ đối tác (M1 — R-08-11-42): đối tác + công nợ còn lại, dư chưa phân bổ, bốn thẻ tuổi nợ tại ngày hệ thống hiện tại (R-08-11-10…14).</summary>
public class PartnerDebtItemDTO
{
    /// <summary>Mã đối tác (<c>Partner.Id</c>).</summary>
    public int Id { get; set; }

    /// <summary>Mã đối tác (chữ).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Trạng thái đối tác (true = Sử dụng; Ngừng sử dụng vẫn hiện — R-08-11-5).</summary>
    public bool Status { get; set; }

    /// <summary>Đối tác mặc định Khách lẻ (không thu được — R-08-11-4).</summary>
    public bool IsDefault { get; set; }

    /// <summary>Công nợ còn lại (R-08-11-10).</summary>
    public decimal Debt { get; set; }

    /// <summary>Dư chưa phân bổ (R-08-11-12).</summary>
    public decimal Unallocated { get; set; }

    /// <summary>Thẻ tuổi nợ 0–30 ngày (R-08-11-14).</summary>
    public decimal Age0To30 { get; set; }

    /// <summary>Thẻ tuổi nợ 31–60 ngày.</summary>
    public decimal Age31To60 { get; set; }

    /// <summary>Thẻ tuổi nợ 61–90 ngày.</summary>
    public decimal Age61To90 { get; set; }

    /// <summary>Thẻ tuổi nợ trên 90 ngày.</summary>
    public decimal AgeOver90 { get; set; }
}
