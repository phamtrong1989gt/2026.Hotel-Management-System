using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <summary>Trần số đơn của một lần đọc (một trang danh sách).</summary>
    private const int MaxSummaryOrders = 100;

    /// <summary>Ngưỡng coi là còn nợ (bỏ sai số cộng số thực — cùng ngưỡng lối tắt «Còn nợ»).</summary>
    private const decimal OwingThreshold = 0.005m;

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chỉ đơn / phòng-đơn / giao dịch của khách sạn đang chọn (repository có phạm vi) ⇒ Id khách sạn khác không có dòng trả về. Folio = phòng-đơn nhận ghi hoặc sổ quỹ chung; số dư = Σ Total không trang 100.
    /// Folio còn nợ chỉ trả khi tổng nợ của các Folio dương LỚN HƠN số dư gộp (nếu dương) — tức số gộp đang che. Mã phòng theo cùng tập phòng-đơn dùng để đếm «n phòng» của danh sách đơn.
    /// [Side-effect] Chỉ đọc; số lần đọc cố định (không phụ thuộc số đơn).
    /// </remarks>
    public async Task<APIResponse<List<FolioOrderSummaryDTO>>> GetOrderSummaries(FolioOrderSummaryQuery query, CancellationToken ct = default)
    {
        try
        {
            var wanted = (query.ReservationIds ?? []).Where(x => x > 0).Distinct().Take(MaxSummaryOrders).ToList();
            if (wanted.Count == 0)
                return APIResponseWith<List<FolioOrderSummaryDTO>>.StatusOk([]);
            var ids = (await _reservations.GetAllAsync(x => wanted.Contains(x.Id), ct)).Select(x => x.Id).ToList();
            if (ids.Count == 0)
                return APIResponseWith<List<FolioOrderSummaryDTO>>.StatusOk([]);

            var rooms = await _reservationRooms.GetAllAsync(x => ids.Contains(x.ReservationId), ct);
            var codes = await RoomCodesAsync(rooms.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList(), ct);
            var lines = await _transactions.SearchAsync(x => ids.Contains(x.ReservationId) && x.Page != FolioRules.CancelledPage, null,
                x => new { x.ReservationId, x.FolioReservationRoomId, x.Total }, ct);
            var folios = lines.GroupBy(x => (x.ReservationId, x.FolioReservationRoomId))
                .Select(g => (g.Key.ReservationId, Balance: g.Sum(x => x.Total)))
                .ToLookup(x => x.ReservationId, x => x.Balance);

            return APIResponseWith<List<FolioOrderSummaryDTO>>.StatusOk(ids.Select(id =>
            {
                var all = rooms.Where(x => x.ReservationId == id).ToList();
                var live = all.Where(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout).ToList();
                var counted = live.Count > 0 ? live : all;
                var owing = folios[id].Where(x => x > OwingThreshold).ToList();
                var hidden = owing.Sum() - Math.Max(0, folios[id].Sum()) > OwingThreshold;
                return new FolioOrderSummaryDTO
                {
                    ReservationId = id,
                    UnassignedRooms = counted.Count(x => x.RoomId is null),
                    RoomCodes = counted.Where(x => x.RoomId is { } roomId && codes.ContainsKey(roomId))
                        .Select(x => codes[x.RoomId!.Value]).Distinct().Order(StringComparer.OrdinalIgnoreCase).ToList(),
                    HiddenOwingCount = hidden ? owing.Count : 0,
                    HiddenOwingAmount = hidden ? owing.Sum() : 0,
                };
            }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<FolioOrderSummaryDTO>>(ex); }
    }

    /// <summary>
    /// Tồn của sản phẩm theo dõi kho ở kho mà mỗi dịch vụ bán từ đó (kho của dịch vụ, trống ⇒ Kho chính — cùng <see cref="SaleWarehouseAsync"/>) tại ngày hệ thống. Khoá = (kho, sản phẩm).
    /// Máy chủ cho bán âm (R-12-05-14) nên đây chỉ là số để người bán nhìn. Một lần đọc sổ kho cho mọi kho. Chưa có repository sổ kho ⇒ trống.
    /// </summary>
    private async Task<(Dictionary<int, int?> Warehouses, Dictionary<(int Warehouse, int Product), decimal> Stock)> SaleStockAsync(
        IReadOnlyCollection<Service> services, bool anyTracked, DateTime? systemDate, CancellationToken ct)
    {
        if (_stockMovements is null || !anyTracked)
            return ([], []);
        var main = services.Any(x => x.WarehouseId is null) ? (await _warehouses.FirstOrDefaultAsync(x => x.Code == FolioRules.MainWarehouseCode, cancellationToken: ct))?.Id : null;
        var warehouses = services.ToDictionary(x => x.Id, x => x.WarehouseId ?? main);
        var warehouseIds = warehouses.Values.Where(x => x != null).Select(x => x!.Value).Distinct().ToList();
        if (warehouseIds.Count == 0)
            return (warehouses, []);
        var totals = await _stockMovements.GetStockTotalsAsync(warehouseIds, systemDate, true, ct);
        return (warehouses, totals.Where(x => x.WarehouseId != null).ToDictionary(x => (x.WarehouseId!.Value, x.ProductId), x => x.Stock));
    }
}
