using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phiếu thu (Kind 0) hoặc phiếu đảo (Kind 1) ở tab «Phiếu thu» của M2 (UI-08-11-6).</summary>
public class PartnerReceiptItemDTO
{
    /// <summary>Số phiếu.</summary>
    public int Id { get; set; }

    /// <summary>0 Phiếu thu · 1 Phiếu đảo.</summary>
    public byte Kind { get; set; }

    /// <summary>Dịch vụ thanh toán.</summary>
    public int ServiceId { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Mã tham chiếu (phiếu đảo trống).</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Số tiền (luôn dương).</summary>
    public decimal Amount { get; set; }

    /// <summary>Ngày hệ thống của phiếu.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Ghi chú; lý do đảo ở phiếu đảo.</summary>
    public string? Note { get; set; }

    /// <summary>Phiếu gốc bị đảo (chỉ phiếu đảo).</summary>
    public int? ReversesReceiptId { get; set; }

    /// <summary>Phiếu thu đã bị đảo (PT.DaDao — R-08-11-2).</summary>
    public bool IsReversed { get; set; }

    /// <summary>Số phiếu đảo trỏ về phiếu này (nếu có).</summary>
    public int? ReversedById { get; set; }

    /// <summary>Tổng phân bổ của phiếu.</summary>
    public decimal AllocatedAmount { get; set; }

    /// <summary>Số dòng phân bổ (số giao dịch trở lại còn nợ khi đảo — M5).</summary>
    public int AllocationCount { get; set; }

    /// <summary>Thời điểm ghi thật.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người ghi (tên hiển thị của lõi).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }
}
