using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm Receivable của một đối tác (GET SearchReceivables; M2 tab «Giao dịch công nợ» — R-08-11-11, UI-08-11-5).</summary>
public class PartnerReceivableSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Đối tác (cùng khách sạn — khác ⇒ 403).</summary>
    public int PartnerId { get; set; }

    /// <summary>Chỉ dòng còn nợ &gt; 0 (chip «Còn nợ»); trống = true.</summary>
    public bool? OnlyOutstanding { get; set; }
}
