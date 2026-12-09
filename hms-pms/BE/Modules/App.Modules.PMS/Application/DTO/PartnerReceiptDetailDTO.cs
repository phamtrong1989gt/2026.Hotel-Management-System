namespace App.Modules.PMS.Application.DTO;

/// <summary>Chi tiết một phiếu (M6): thông tin phiếu, liên kết đảo, dòng phân bổ, tổng phân bổ và dư chưa phân bổ của phiếu.</summary>
public class PartnerReceiptDetailDTO : PartnerReceiptItemDTO
{
    /// <summary>Đối tác.</summary>
    public int PartnerId { get; set; }

    /// <summary>Mã đối tác.</summary>
    public string PartnerCode { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Ngày hệ thống của phiếu đảo trỏ về phiếu này (nếu có).</summary>
    public DateTime? ReversedByDate { get; set; }

    /// <summary>Dư chưa phân bổ của phiếu = Số tiền − Tổng phân bổ (0 ở phiếu đảo).</summary>
    public decimal Unallocated { get; set; }

    /// <summary>Dòng phân bổ (≤ 200 — R-08-11-27).</summary>
    // R88-OK: có trần cứng 200 dòng mỗi phiếu (R-08-11-27, máy chủ chặn lúc ghi) và phiếu chỉ ghi thêm — M6 hiện trọn bảng phân bổ cùng tổng / dư của phiếu
    public List<PartnerReceiptAllocationLineDTO> Allocations { get; set; } = [];
}
