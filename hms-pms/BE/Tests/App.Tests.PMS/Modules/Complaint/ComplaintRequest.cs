using App.Modules.PMS.Application;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Folio;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>Một «yêu cầu» của người dùng trên giàn khiếu nại: dịch vụ khiếu nại + yêu cầu Folio CÙNG DbContext / giao dịch / nhật ký khoá.</summary>
/// <param name="Service">Dịch vụ khiếu nại.</param>
/// <param name="Folio">Yêu cầu Folio cùng ngữ cảnh (khoá giả TX-05, nhật ký khoá, DbContext).</param>
/// <param name="Lock">Khoá hàng khiếu nại giả.</param>
/// <param name="ServiceLog">Log của dịch vụ khiếu nại.</param>
public sealed record ComplaintRequest(ComplaintService Service, FolioRequest Folio, FakeComplaintRowLock Lock, ListLogger<ComplaintService> ServiceLog)
{
    /// <summary>Các dòng nhật ký khoá (Folio + Complaint) theo thứ tự.</summary>
    public List<string> Journal => Folio.Journal;

    /// <summary>Lỗi đã log (giúp đọc test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)))
                            + " " + Folio.Errors;
}
