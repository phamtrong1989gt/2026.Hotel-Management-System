namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phần (một trang / bill) của Phiếu thanh toán: thông tin khách riêng của trang (nếu có), thân phiếu nhóm theo loại dịch vụ và các số cuối của trang (R-08-07-7…9).</summary>
public class FolioReceiptSectionDTO
{
    /// <summary>Trang (bill).</summary>
    public int Page { get; set; }

    /// <summary>Thông tin khách nhập tay của bill; trống khi bill chưa nhập — KHÔNG in phần này (R-08-07-7).</summary>
    public FolioReceiptInfoDTO? Info { get; set; }

    /// <summary>Thân phiếu nhóm theo loại dịch vụ. // R88-OK: các nhóm loại dịch vụ của MỘT bill, tính để in.</summary>
    public List<FolioReceiptGroupDTO> Groups { get; set; } = [];

    /// <summary>Tổng tiền dịch vụ của trang.</summary>
    public decimal ServiceTotal { get; set; }

    /// <summary>Tổng đã thanh toán của trang.</summary>
    public decimal PaidTotal { get; set; }

    /// <summary>Công nợ đối tác của trang.</summary>
    public decimal ReceivableTotal { get; set; }

    /// <summary>Còn lại của trang.</summary>
    public decimal Balance { get; set; }
}
