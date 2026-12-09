using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// VW-19 gợi ý xếp phòng (F-06-12 M06-F12-SUGGEST, R-06-12-3…9): CHỈ ĐỌC, XÁC ĐỊNH, không giữ chỗ, trong MỘT đơn. Tập ứng viên C(p) lấy từ hàm gán phòng CÓ SẴN
/// (<c>GetEmptyRooms</c> của F-06-03 — cùng loại, trống kể cả đệm CF-17, không khoá hiệu lực, đang Sử dụng); thuật toán tham lam theo mã phòng-đơn (OQ-M06-058 giữ, D91):
/// ghép cặp liền nhau tìm phòng thông nhau, còn lại nhận phòng đầu tiên theo Floor.Order → Room.Order → mã. Áp dụng qua khung lô (loại Xếp phòng tự động).
/// </summary>
public partial class ReservationBatchService
{
    /// <inheritdoc />
    public async Task<APIResponse<ReservationRoomSuggestionDTO>> SuggestRooms(int reservationId, CancellationToken ct = default)
    {
        try
        {
            var reservation = await FindReservationAsync(reservationId, ct);
            if (reservation is null)
                return APIResponseWith<ReservationRoomSuggestionDTO>.WithMessage(false, ReservationBatchRules.MsgNotFound, nameof(reservationId));
            if (!Open(reservation))
                return APIResponseWith<ReservationRoomSuggestionDTO>.WithMessage(false, ReservationBatchRules.MsgReadOnlyOrder);
            var limit = (await CurrentHotelAsync(ct))?.MaxRoomsPerReservation ?? 100;
            var candidates = (await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id && x.Status == EReservationRoomStatus.Booked && x.RoomId == null, ct))
                .OrderBy(x => x.Id).Take(limit).ToList();
            if (candidates.Count == 0)
                return APIResponseWith<ReservationRoomSuggestionDTO>.WithMessage(false, ReservationBatchRules.MsgNoCandidate, "NO_CANDIDATE");

            // C(p) theo hàm gán phòng đơn lẻ (không nhân bản INV-15 / khoá / đệm).
            var free = new Dictionary<int, List<int>>();
            foreach (var p in candidates)
            {
                ct.ThrowIfCancellationRequested();
                var empty = await _single.GetEmptyRooms(p.Id, ct);
                free[p.Id] = empty.Status && empty.Data is not null ? empty.Data.Rooms.Select(x => x.RoomId).ToList() : [];
            }
            var roomIds = free.Values.SelectMany(x => x).Distinct().ToList();
            var rooms = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var floorIds = rooms.Values.Select(x => x.FloorId).Distinct().ToList();
            var floorOrder = floorIds.Count == 0 ? [] : (await _floors.GetAllAsync(x => floorIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Order);
            var links = roomIds.Count == 0 ? [] : await _connections.GetAllAsync(x => roomIds.Contains(x.RoomId) || roomIds.Contains(x.ConnectedRoomId), ct);
            var connected = links.SelectMany(x => new[] { (x.RoomId, x.ConnectedRoomId), (x.ConnectedRoomId, x.RoomId) }).ToHashSet();

            var ordered = free.ToDictionary(x => x.Key, x => x.Value.Where(rooms.ContainsKey)
                .OrderBy(id => floorOrder.TryGetValue(rooms[id].FloorId, out var order) ? order : int.MaxValue)
                .ThenBy(id => rooms[id].Order).ThenBy(id => rooms[id].Code, StringComparer.OrdinalIgnoreCase).ToList());
            var picks = Suggest(candidates.Select(x => x.Id).ToList(), ordered, connected);

            var result = new ReservationRoomSuggestionDTO { ReservationId = reservation.Id, SystemDate = (await _timeSystem.GetAsync(ct))?.Date };
            foreach (var p in candidates)
            {
                if (picks.TryGetValue(p.Id, out var pick))
                    result.Rows.Add(new ReservationRoomSuggestionRowDTO
                    {
                        ReservationRoomId = p.Id, RoomTypeId = p.RoomTypeId, CheckInTime = p.CheckInTime, CheckOutTime = p.CheckOutTime,
                        RoomId = pick.RoomId, RoomCode = rooms[pick.RoomId].Code, IsConnected = pick.Connected,
                    });
                else
                    result.MissingReservationRoomIds.Add(p.Id);
            }
            if (result.Rows.Count == 0)
                result.Message = ReservationBatchRules.MsgNoEmptyRooms;
            return APIResponseWith<ReservationRoomSuggestionDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationRoomSuggestionDTO>(ex); }
    }

    /// <summary>
    /// Thuật toán VW-19 THUẦN (xác định): <paramref name="order"/> = P theo mã phòng-đơn tăng dần; <paramref name="free"/> = C(p) đã sắp Floor.Order → Room.Order → mã;
    /// <paramref name="connected"/> = cặp phòng thông nhau (hai chiều). Bước 1 (R-06-12-6): cặp liền nhau (1–2, 3–4…) — a đầu tiên của C(p) có b thông nhau thuộc C(q) chưa dùng.
    /// Bước 2 (R-06-12-7): phòng-đơn còn lại theo thứ tự P nhận phòng đầu tiên chưa dùng. Một phòng chỉ gợi ý MỘT lần (R-06-12-8).
    /// </summary>
    /// <param name="order">P.</param>
    /// <param name="free">C(p).</param>
    /// <param name="connected">Cặp thông nhau.</param>
    /// <returns>Phòng gợi ý theo phòng-đơn (+ nhãn thông nhau).</returns>
    public static Dictionary<int, (int RoomId, bool Connected)> Suggest(IReadOnlyList<int> order, IReadOnlyDictionary<int, List<int>> free, IReadOnlySet<(int, int)> connected)
    {
        var used = new HashSet<int>();
        var picks = new Dictionary<int, (int RoomId, bool Connected)>();
        if (order.Count >= 2)
        {
            for (var i = 0; i + 1 < order.Count; i += 2)
            {
                var p = order[i];
                var q = order[i + 1];
                foreach (var a in free.GetValueOrDefault(p) ?? [])
                {
                    if (used.Contains(a))
                        continue;
                    var b = (free.GetValueOrDefault(q) ?? []).FirstOrDefault(x => x != a && !used.Contains(x) && connected.Contains((a, x)));
                    if (b == 0)
                        continue;
                    picks[p] = (a, true);
                    picks[q] = (b, true);
                    used.Add(a);
                    used.Add(b);
                    break;
                }
            }
        }
        foreach (var p in order)
        {
            if (picks.ContainsKey(p))
                continue;
            var room = (free.GetValueOrDefault(p) ?? []).FirstOrDefault(x => !used.Contains(x));
            if (room == 0)
                continue;
            picks[p] = (room, false);
            used.Add(room);
        }
        return picks;
    }
}
