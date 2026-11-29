using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.StockTransfer;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Một yêu cầu giả: DbContext, ngữ cảnh khách sạn, hai dịch vụ, log và bộ ghi mức cô lập.</summary>
public sealed record EInvoiceProviderRequest(
    OperationalContext Db,
    HotelContext Hotel,
    EInvoiceProviderService Service,
    EInvoiceTaxRateMapService Tax,
    RecordingTransactionExecutor Transaction,
    ListLogger<EInvoiceProviderService> Log);
