using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IEInvoiceProviderService"/> (F-09-04). Mọi đọc / ghi đi qua repository CÓ PHẠM VI khách sạn (H1); chức năng KHÔNG đổi hoá đơn nào và KHÔNG phát sự kiện (R-09-04-2, -18).
/// Ba phần: tệp này (dựng) · <c>.Read.cs</c> (đọc, không giải mã khoá) · <c>.Write.cs</c> (thêm / sửa cấu hình) · <c>.Setting.cs</c> (thiết lập).
/// </summary>
/// <remarks>[Security] Dịch vụ KHÔNG ghi log lệnh hay giá trị khoá; chỉ log mã <c>RequestId</c>.</remarks>
public partial class EInvoiceProviderService : IEInvoiceProviderService
{
    private readonly ILogger _logger;
    private readonly IEInvoiceProviderConfigRepository _configs;
    private readonly IEInvoiceProviderConfigValueRepository _values;
    private readonly IEInvoiceSettingRepository _settings;
    private readonly IEInvoiceRepository _invoices;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Tham số: repository cấu hình / khoá riêng / thiết lập / hoá đơn (chỉ đọc) / khách sạn / <c>CommandRequest</c>, ngữ cảnh khách sạn, nhật ký, người dùng, giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log.</param>
    /// <param name="configs">Cấu hình.</param>
    /// <param name="values">Khoá riêng.</param>
    /// <param name="settings">Thiết lập.</param>
    /// <param name="invoices">Hoá đơn (chỉ đọc).</param>
    /// <param name="hotels">Khách sạn (chỉ đọc).</param>
    /// <param name="requests">Khoá chống gửi trùng.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký.</param>
    /// <param name="currentUser">Người dùng.</param>
    /// <param name="transaction">Giao dịch.</param>
    public EInvoiceProviderService(
        ILogger<EInvoiceProviderService> logger,
        IEInvoiceProviderConfigRepository configs,
        IEInvoiceProviderConfigValueRepository values,
        IEInvoiceSettingRepository settings,
        IEInvoiceRepository invoices,
        IHotelRepository hotels,
        ICommandRequestRepository requests,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _configs = configs;
        _values = values;
        _settings = settings;
        _invoices = invoices;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _guard = new CommandRequestGuard(requests, transaction, logger);
    }

    /// <summary>Hàm làm gì: khách sạn của vai trò (R-09-04-1). Tham số: <paramref name="ct"/> — token huỷ. Trả về: khách sạn hoặc null. Tác dụng phụ: một lần đọc; đơn vị chưa gán khách sạn ⇒ ném (fail-closed).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn.</returns>
    private async Task<Hotel?> LoadHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }
}
