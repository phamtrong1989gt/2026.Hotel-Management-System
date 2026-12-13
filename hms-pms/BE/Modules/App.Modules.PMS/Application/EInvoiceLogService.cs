using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tra cứu hoá đơn và nhật ký nhà cung cấp (<see cref="IEInvoiceLogService"/>; MOD-09 · F-09-06 — module #35, A-147). CHỈ ĐỌC qua repository có phạm vi khách sạn (H1, A-84):
/// KHÔNG tiêm DbContext, KHÔNG UpdateWhereAsync / ExecuteUpdate, KHÔNG cache theo khách sạn. Ghi duy nhất: <c>adm.Log</c> khi xem payload (R-09-06-25, 26).
/// Chi tiết hoá đơn dùng lại <see cref="IEInvoiceService.GetById"/> của #34 (helper có sẵn) rồi bổ sung phần riêng của F-09-06.
/// </summary>
public partial class EInvoiceLogService : IEInvoiceLogService
{
    private readonly ILogger _logger;
    private readonly IEInvoiceRepository _invoices;
    private readonly IEInvoiceReservationRepository _invoiceBills;
    private readonly IEInvoiceItemRepository _items;
    private readonly IEInvoiceItemSourceRepository _itemSources;
    private readonly IEInvoiceProviderLogRepository _providerLogs;
    private readonly IEInvoiceProviderRefRepository _providerRefs;
    private readonly IEInvoiceSettingRepository _settings;
    private readonly IReservationRepository _reservations;
    private readonly ITransactionRepository _transactions;
    private readonly ITimeSystemView _timeSystem;
    private readonly IEInvoiceService _invoiceService;
    private readonly EInvoiceBillReader _bills;
    private readonly EInvoiceNightCheckQuery _nightCheck;
    private readonly ILogService _logService;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng dịch vụ. Tham số: repository có phạm vi khách sạn (chỉ đọc), VW-01, dịch vụ hoá đơn #34 (chi tiết), bộ đọc bill, truy vấn lọc hoá đơn cần xem lại, nhật ký lõi, tra tên người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Ghi log máy chủ (KHÔNG ghi payload).</param>
    /// <param name="invoices">Hoá đơn.</param>
    /// <param name="invoiceBills">Bill của hoá đơn.</param>
    /// <param name="items">Dòng hoá đơn.</param>
    /// <param name="itemSources">Bảng kê dòng gộp.</param>
    /// <param name="providerLogs">Nhật ký nhà cung cấp.</param>
    /// <param name="providerRefs">Mã định danh nhà cung cấp.</param>
    /// <param name="settings">Thiết lập hoá đơn (RetentionYears).</param>
    /// <param name="reservations">Đơn (mã đặt phòng).</param>
    /// <param name="transactions">Giao dịch (VW-05 — quy mã giao dịch ra bill).</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="invoiceService">Dịch vụ hoá đơn #34 (dùng lại chi tiết).</param>
    /// <param name="bills">Bộ đọc bill của #34 (tên Folio).</param>
    /// <param name="nightCheck">Điều kiện lọc hoá đơn cần xem lại (R-09-06-11).</param>
    /// <param name="logService">Nhật ký lõi (adm.Log).</param>
    /// <param name="userMapping">Tra tên người dùng của lõi.</param>
    public EInvoiceLogService(
        ILogger<EInvoiceLogService> logger,
        IEInvoiceRepository invoices,
        IEInvoiceReservationRepository invoiceBills,
        IEInvoiceItemRepository items,
        IEInvoiceItemSourceRepository itemSources,
        IEInvoiceProviderLogRepository providerLogs,
        IEInvoiceProviderRefRepository providerRefs,
        IEInvoiceSettingRepository settings,
        IReservationRepository reservations,
        ITransactionRepository transactions,
        ITimeSystemView timeSystem,
        IEInvoiceService invoiceService,
        EInvoiceBillReader bills,
        EInvoiceNightCheckQuery nightCheck,
        ILogService logService,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _invoices = invoices;
        _invoiceBills = invoiceBills;
        _items = items;
        _itemSources = itemSources;
        _providerLogs = providerLogs;
        _providerRefs = providerRefs;
        _settings = settings;
        _reservations = reservations;
        _transactions = transactions;
        _timeSystem = timeSystem;
        _invoiceService = invoiceService;
        _bills = bills;
        _nightCheck = nightCheck;
        _logService = logService;
        _userMapping = userMapping;
    }

    /// <summary>Từ chối có mã (<c>Status</c> false + <c>Message</c>; mã ở <c>ErrorCode</c> không dùng — câu là hợp đồng).</summary>
    private static APIResponse<T> Reject<T>(string message) => APIResponseWith<T>.WithMessage(false, message);

    /// <summary>Hàm làm gì: tên người dùng theo mã (0 = «Hệ thống»; không tra được thì hiện mã — R-09-06-12). Tham số: mã; token. Trả về: mã → tên. Tác dụng phụ: chỉ đọc (lõi).</summary>
    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var ids = userIds.Distinct().ToList();
        var refs = ids.Where(x => x != 0).Select(id => new FolioUserRef { UserId = id }).ToList();
        if (refs.Count > 0)
            await _userMapping.MapUserObjectsAsync<FolioUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        var names = refs.ToDictionary(x => x.UserId, x => x.UserObject?.DisplayName is { Length: > 0 } name ? name : x.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (ids.Contains(0))
            names[0] = EInvoiceLogRules.SystemUser;
        return names;
    }

    /// <summary>Hàm làm gì: thời hạn lưu của khách sạn (chưa có dòng / giá trị ≤ 0 thì 10 — R-09-06-9). Tham số: token. Trả về: số năm. Tác dụng phụ: chỉ đọc.</summary>
    private async Task<int> RetentionYearsAsync(CancellationToken ct)
    {
        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        return setting is { RetentionYears: > 0 } ? setting.RetentionYears : EInvoiceLogRules.DefaultRetentionYears;
    }

    /// <summary>Hàm làm gì: mốc của thời hạn lưu — hoá đơn có <c>LegalInvoiceDate</c> TRƯỚC mốc này là đã quá hạn (L + N năm &lt; ngày đồng hồ UTC+7 — R-09-06-9). Tham số: số năm. Trả về: mốc. Tác dụng phụ: không.</summary>
    private static DateOnly RetentionCutoff(int years) => DateOnly.FromDateTime(PTCore.Common.AppClock.Now).AddYears(-years);
}
