using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Nút Làm mới dữ liệu của <see cref="DeclarationService"/> (K44 do Lễ tân bấm — F-07-01 R-07-01-37, 38) và làm mới tự động trước lệnh ghi (R-07-02-5, R-07-03-7, 13, 14).</summary>
public partial class DeclarationService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Khoảng bắt buộc, ≤ 31 ngày; mỗi ĐƠN một nhóm / một giao dịch (TX-17); nhóm lỗi đếm vào phòng-đơn lỗi và bỏ qua, nhóm khác tiếp tục (R-07-01-14, 37).
    /// [Side-effect] MỘT dòng nhật ký (khoảng ngày + bốn số; KHÔNG họ tên / số giấy tờ — R-07-01-38, 45), ghi trong giao dịch riêng sau khi các nhóm xong.
    /// </remarks>
    public async Task<APIResponse<DeclarationRefreshResultDTO>> RefreshAsync(DeclarationRefreshCommand command, CancellationToken ct = default)
    {
        try
        {
            var rangeError = DeclarationRules.CheckRange(command.ArrivalDateFrom, command.ArrivalDateTo, DeclarationRules.MsgRangeTooLarge);
            if (rangeError is not null)
                return APIResponseWith<DeclarationRefreshResultDTO>.WithMessage(false, rangeError, nameof(command.ArrivalDateFrom));

            var from = command.ArrivalDateFrom!.Value.Date;
            var to = command.ArrivalDateTo!.Value.Date;
            var rooms = await _declarations.FindRoomsToRefreshAsync(from, to.AddDays(1), ct);
            var refresher = Refresher();
            var total = DeclarationRefreshOutcome.None;
            var failed = 0;
            foreach (var group in rooms.GroupBy(x => x.ReservationId))
            {
                var ids = group.Select(x => x.ReservationRoomId).ToList();
                try
                {
                    total = total.Add(await refresher.RefreshAsync(ids, StayDeclarationTriggers.Refresh, ct));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed += ids.Count;
                    _logger.LogWarning(ex, "Làm mới khai báo lỗi ở đơn {ReservationId} ({RoomCount} phòng-đơn) — bỏ qua nhóm", group.Key, ids.Count);
                }
            }

            var result = new DeclarationRefreshResultDTO { Created = total.Created, Updated = total.Updated, Obsoleted = total.Obsoleted, FailedRooms = failed };
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _logService.AddLogAsync("Declaration", 0,
                    $"RefreshDeclaration: làm mới dữ liệu khai báo ngày đến {from:dd/MM/yyyy} – {to:dd/MM/yyyy}: {result.Created} hồ sơ mới, {result.Updated} cập nhật, {result.Obsoleted} hết hiệu lực, {result.FailedRooms} phòng-đơn lỗi");
                await _declarations.SaveChangesAsync(ct);
            }, cancellationToken: ct);
            return APIResponseWith<DeclarationRefreshResultDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationRefreshResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: làm mới phòng-đơn của các hồ sơ trước lệnh ghi (R-07-02-5, R-07-03-7) THEO NHÓM ĐƠN — mỗi đơn MỘT giao dịch như nút Làm mới (R-07-01-25); nhóm lỗi thì lùi về TỪNG phòng-đơn
    /// để một phòng hỏng không kéo cả đơn (A-130). Tham số: hồ sơ (lấy phòng-đơn + đơn); token huỷ. Trả về: tập phòng-đơn làm mới LỖI. Tác dụng phụ: ghi hồ sơ / lịch sử (REFRESH).
    /// </summary>
    /// <param name="rows">Hồ sơ cần làm mới phòng-đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn làm mới lỗi.</returns>
    private async Task<HashSet<int>> RefreshRoomsAsync(IEnumerable<StayDeclaration> rows, CancellationToken ct)
    {
        var failed = new HashSet<int>();
        var refresher = Refresher();
        foreach (var group in rows.GroupBy(x => x.ReservationId).OrderBy(g => g.Key))
        {
            var ids = group.Select(x => x.ReservationRoomId).Distinct().OrderBy(x => x).ToList();
            try
            {
                await refresher.RefreshAsync(ids, StayDeclarationTriggers.Refresh, ct);
                continue;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Làm mới khai báo trước lệnh ghi lỗi ở đơn {ReservationId} — thử lại từng phòng-đơn", group.Key);
            }

            foreach (var id in ids)
            {
                try
                {
                    await refresher.RefreshAsync([id], StayDeclarationTriggers.Refresh, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed.Add(id);
                    _logger.LogWarning(ex, "Làm mới khai báo trước lệnh ghi lỗi ở phòng-đơn {ReservationRoomId}", id);
                }
            }
        }

        return failed;
    }
}
