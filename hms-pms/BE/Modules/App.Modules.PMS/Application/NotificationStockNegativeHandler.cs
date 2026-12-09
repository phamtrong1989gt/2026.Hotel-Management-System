using System.Globalization;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-14 nhận EV-13 <see cref="StockNegativeEvent"/> (F-14-06 R-14-06-7): cảnh báo tồn kho âm theo (kho, sản phẩm, ngày hệ thống); tên kho trống nếu không đọc được; tên sản phẩm không đọc được ⇒ Failed KHONG_DOC_DUOC_DU_LIEU (R-14-06-15).
/// EV-13 phát TRONG giao dịch ghi kho ⇒ ghi ở scope riêng (<see cref="NotificationEventScope"/>), không chặn / không đổi kết quả nghiệp vụ (R-14-06-16).
/// </summary>
public sealed class NotificationStockNegativeHandler : IEventHandler<StockNegativeEvent>
{
    private readonly NotificationEventScope _scope;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ chạy scope riêng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="scope">Bộ chạy scope riêng.</param>
    public NotificationStockNegativeHandler(NotificationEventScope scope) => _scope = scope;

    /// <inheritdoc />
    public Task HandleAsync(StockNegativeEvent @event, CancellationToken ct = default)
        => _scope.RunAsync("EV-13", @event?.HotelId ?? 0, async (sp, token) =>
        {
            var e = @event!;
            var productId = e.ProductId;
            var warehouseId = e.WarehouseId;
            var product = (await sp.GetRequiredService<IProductRepository>().SearchAsync(predicate: x => x.Id == productId, select: x => x.Name, cancellationToken: token)).FirstOrDefault();
            var warehouse = (await sp.GetRequiredService<IWarehouseRepository>().SearchAsync(predicate: x => x.Id == warehouseId, select: x => x.Name, cancellationToken: token)).FirstOrDefault();
            var vi = CultureInfo.GetCultureInfo("vi-VN");
            var values = new Dictionary<string, string?>
            {
                [NotificationVariables.ProductName] = product,
                [NotificationVariables.WarehouseName] = warehouse,
                [NotificationVariables.CurrentStock] = e.CurrentStock.ToString("#,##0.###", vi),
                [NotificationVariables.BusinessDate] = e.BusinessDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            };
            var scope = $"W{warehouseId}@P{productId}@{NotificationLogRules.Day(e.BusinessDate)}";
            await sp.GetRequiredService<INotificationAlertWriter>().WriteAsync(
                new NotificationAlertRequest(e.HotelId, NotificationTriggerCodes.StockNegativeAlert, scope, $"EV-13:SM{e.StockMovementId}", values, IsDataUnreadable: string.IsNullOrWhiteSpace(product)), token);
        }, ct);
}
