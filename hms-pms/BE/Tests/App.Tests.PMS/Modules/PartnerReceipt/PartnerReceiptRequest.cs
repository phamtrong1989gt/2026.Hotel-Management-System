using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Folio;
using Microsoft.Extensions.Logging;
using Moq;
using PTCore.Application;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>Một «yêu cầu» của người dùng trên dịch vụ #32 (DbContext + ngữ cảnh khách sạn riêng).</summary>
public sealed record PartnerReceiptRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    PartnerReceiptService Service,
    FakePartnerReceiptRowLock Locks,
    FakeFolioRowLock FolioLocks,
    List<string> Journal,
    ListLogger<PartnerReceiptService> ServiceLog,
    IPartnerDebtView DebtView,
    IPartnerReceiptAllocationCheck AllocationCheck,
    Mock<IExportService> Export)
{
    /// <summary>Lỗi / cảnh báo kỹ thuật của dịch vụ (để thông báo khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}
