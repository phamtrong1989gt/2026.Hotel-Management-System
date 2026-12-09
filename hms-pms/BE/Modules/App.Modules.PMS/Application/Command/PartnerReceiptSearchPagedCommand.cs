using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm phiếu thu / phiếu đảo của một đối tác (GET SearchReceipts; M2 tab «Phiếu thu» — UI-08-11-6), mới nhất trước.</summary>
public class PartnerReceiptSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Đối tác (cùng khách sạn — khác ⇒ 403).</summary>
    public int PartnerId { get; set; }
}
