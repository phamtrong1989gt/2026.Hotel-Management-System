using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Ngữ cảnh ba nhóm báo cáo (ngày hệ thống, danh mục của ô lọc), đọc một lần trong mỗi yêu cầu.</summary>
public sealed class PmsReportContexts(IRevenueReportService revenue, IOperationsReportService operations, IGuestReportService guest)
{
    private Task<RevenueReportContextDTO>? _revenue;
    private Task<OperationsReportContextDTO>? _operations;
    private Task<GuestReportContextDTO>? _guest;

    /// <summary>Ngữ cảnh Báo cáo doanh thu.</summary>
    public Task<RevenueReportContextDTO> RevenueAsync(CancellationToken ct) => _revenue ??= LoadAsync(revenue.GetContext(ct));

    /// <summary>Ngữ cảnh Báo cáo vận hành.</summary>
    public Task<OperationsReportContextDTO> OperationsAsync(CancellationToken ct) => _operations ??= LoadAsync(operations.GetContext(ct));

    /// <summary>Ngữ cảnh Báo cáo khách.</summary>
    public Task<GuestReportContextDTO> GuestAsync(CancellationToken ct) => _guest ??= LoadAsync(guest.GetContext(ct));

    // Chưa có ngày hệ thống / chưa chọn khách sạn ⇒ ô lọc không có mặc định; lúc chạy đường nghiệp vụ tự báo lý do.
    private static async Task<T> LoadAsync<T>(Task<APIResponse<T>> call) where T : class, new()
    {
        try
        {
            return (await call).Data ?? new T();
        }
        catch (HotelContextRequiredException)
        {
            return new T();
        }
    }
}
