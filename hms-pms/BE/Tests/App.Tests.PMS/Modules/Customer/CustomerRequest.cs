using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Một «request» của giàn: ngữ cảnh khách sạn + các thành phần dùng chung một DbContext.</summary>
public sealed record CustomerRequest(
    HotelContext Hotel,
    OperationalContext Db,
    CustomerService Service,
    CustomerCommands Commands,
    CustomerDirectory Directory,
    CustomerExportSource Export,
    CustomerImportService Import,
    CustomerRepository Repository,
    CustomerChannelConsentRepository Consents,
    IResponseService Response,
    ILogService Log,
    ListLogger<CustomerService> Logs,
    ListLogger<CustomerCommands> CommandLogs,
    RecordingEventPublisher Events,
    PartnerService Partners)
{
    /// <summary>Lỗi kỹ thuật đã ghi (để thông báo của ca đỏ nói rõ nguyên nhân).</summary>
    public string Errors => string.Join(" | ", Logs.Entries.Concat<object>(CommandLogs.Entries).Select(x => x switch
    {
        ListLogger<CustomerService>.LogEntry a => $"{a.Message} {a.Exception?.Message}",
        ListLogger<CustomerCommands>.LogEntry b => $"{b.Message} {b.Exception?.Message}",
        _ => string.Empty,
    }));
}
