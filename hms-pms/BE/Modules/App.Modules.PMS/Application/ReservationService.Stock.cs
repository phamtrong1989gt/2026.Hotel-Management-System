using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tồn THẬT cho mọi lệnh làm TĂNG số phòng-đơn giữ chỗ của một loại phòng — ĐỔI 2026-12-04 theo dev «phòng nào không đủ thì KHÔNG THỂ tạo đơn được» (decisions #95; F-06-02 R-06-02-8, F-06-04 R-06-04-12 / -15 / -20,
/// F-06-15 R-06-15-8): số phòng yêu cầu KHÔNG được vượt Tồn VW-02; thiếu ⇒ <c>HET_PHONG</c>, không ghi gì. CF-16 (<c>Hotel.OverbookingLimit</c>) KHÔNG còn nới.
/// ĐỔI 2026-12-04 theo dev (decisions #104 — «A trả muộn 15:00, B nhận sớm 10:00 ⇒ 10 phòng chỉ còn 9»): so theo KHOẢNG THỜI GIAN thay từng đêm — mỗi dòng cần [giờ nhận, giờ trả + đệm CF-17),
/// cộng dồn mọi dòng cùng loại (A-109), thiếu khi ở MỘT thời điểm nhu cầu &gt; phòng trống (<see cref="ReservationStockTimeline"/>). Đúng giờ chuẩn ⇒ y hệt so từng đêm.
/// Gọi SAU khoá tồn của khách sạn (A-109, thứ tự khoá A-146 giữ nguyên) và TRƯỚC lần ghi đầu (lessons #26).
/// </summary>
public partial class ReservationService
{
    /// <summary>Nhu cầu giữ chỗ của MỘT dòng: chỉ số dòng (-1 = lệnh một phòng-đơn), loại phòng, số phòng, các khoảng thời gian cần (đã gồm đệm), ngày nhận / trả hiển thị, ô gắn lỗi.</summary>
    private sealed record StockDemand(int Index, int RoomTypeId, string? TypeName, int Count, IReadOnlyCollection<(DateTime From, DateTime To)> Spans, DateTime From, DateTime To, string? Field);

    /// <summary>Tham số Tồn theo khoảng thời gian của khách sạn đang mở (giờ chuẩn CF-07 + đệm dọn CF-17 — decisions #104).</summary>
    private async Task<ReservationStockSettings> StockSettingsAsync(CancellationToken ct) => ReservationStockSettings.Of(await CurrentHotelAsync(ct));

    /// <summary>
    /// Khoảng phòng-đơn CHIẾM Tồn (decisions #104): thuê ngày = [giờ nhận, giờ trả + đệm); THUÊ GIỜ ⇒ RỖNG (ĐỔI 2026-12-04 theo dev, decisions #95.1 — «đơn thuê theo giờ thì không quan tâm,
    /// coi như phòng đó trống»: không kiểm Tồn, không HET_PHONG). Trùng PHÒNG THẬT vẫn chặn ở INV-15 (<see cref="CheckRoomFreeAsync{TResult}"/> / FindConflictAsync) — không qua hàm này.
    /// </summary>
    private static List<(DateTime From, DateTime To)> StockSpans(ERentalType rental, DateTime checkIn, DateTime checkOut, ReservationStockSettings settings)
        => rental == ERentalType.Hour || checkOut <= checkIn ? [] : [(checkIn, checkOut + settings.Buffer)];

    /// <summary>
    /// Hàm làm gì: cộng dồn nhu cầu theo loại phòng trên MỌI dòng (A-109) rồi quét Tồn theo khoảng thời gian (một lần đọc mỗi loại, kể cả loại đã Ngừng khi hỏi đúng loại — A-146 mục 7).
    /// Có thời điểm nhu cầu &gt; phòng trống ⇒ loại đó thiếu. Tham số: các dòng nhu cầu, tham số Tồn, token huỷ. Trả về: mỗi loại thiếu một mục (theo thứ tự dòng đầu tiên của loại); rỗng = đủ phòng.
    /// Tác dụng phụ: không ghi.
    /// </summary>
    private Task<List<ReservationStockShortageDTO>> FindShortagesAsync(IReadOnlyCollection<StockDemand> demands, ReservationStockSettings settings, CancellationToken ct)
        => FindShortagesAsync(demands, settings, null, ct);

    /// <summary>
    /// Như bản không mốc giờ; <paramref name="businessNow"/> có giá trị ⇒ quét Tồn theo ĐÚNG mốc giờ nghiệp vụ nơi gọi đã đọc (THÊM 2026-12-04, review lần 3 đợt #107 — decisions #108:
    /// EditRoom đọc đồng hồ MỘT lần cho phần cũ của chính phòng-đơn và cho quét Tồn); null ⇒ VW-02 tự đọc đồng hồ (đường cũ). Tác dụng phụ: không ghi.
    /// </summary>
    private async Task<List<ReservationStockShortageDTO>> FindShortagesAsync(IReadOnlyCollection<StockDemand> demands, ReservationStockSettings settings, DateTime? businessNow, CancellationToken ct)
    {
        var result = new List<ReservationStockShortageDTO>();
        foreach (var group in demands.Where(x => x.Count > 0 && x.Spans.Count > 0).GroupBy(x => x.RoomTypeId).OrderBy(g => g.Min(x => x.Index)))
        {
            var spans = group.SelectMany(x => x.Spans.Select(s => new ReservationStockSpan(s.From, s.To, x.Count))).ToList();
            var window = businessNow is { } now
                ? await _availability.CheckDemandAsync(group.Key, spans, settings, now, ct)
                : await _availability.CheckDemandAsync(group.Key, spans, settings, ct);
            if (!window.Short)
                continue;

            var at = window.ShortAt ?? spans.Min(x => x.From);
            var first = group.OrderBy(x => x.Index).FirstOrDefault(x => x.Spans.Any(s => s.From <= at && at < s.To)) ?? group.OrderBy(x => x.Index).First();
            var from = group.Min(x => x.From).Date;
            var to = group.Max(x => x.To).Date;
            var available = Math.Max(0, window.Available);
            result.Add(new ReservationStockShortageDTO
            {
                LineIndex = first.Index >= 0 ? first.Index : null, Field = first.Field ?? string.Empty, RoomTypeId = group.Key, RoomTypeName = first.TypeName,
                Requested = window.Requested, Available = available, ShortAt = at, From = from, To = to, Message = ReservationRules.MsgNoRooms(first.TypeName, available, from, to),
            });
        }

        return result;
    }

    /// <summary>
    /// Hàm làm gì: Tồn THẬT cho MỘT phòng-đơn chiếm thêm các khoảng <paramref name="spans"/> của loại <paramref name="typeId"/> (Thêm phòng, đổi ngày / giờ làm dài thêm / gia hạn, đổi loại phòng,
    /// hoàn tác Huỷ / NoShow). Tham số: loại, tên loại, các khoảng thêm, ngày nhận / trả hiển thị trong câu, ô gắn lỗi (null = không gắn ô), tham số Tồn, token huỷ. Trả về: mục thiếu hoặc null
    /// (đủ / không có khoảng). Tác dụng phụ: không ghi.
    /// </summary>
    private async Task<ReservationStockShortageDTO?> StockCheckAsync(int typeId, string? typeName, IReadOnlyCollection<(DateTime From, DateTime To)> spans, DateTime from, DateTime to, string? field,
        ReservationStockSettings settings, CancellationToken ct)
        => spans.Count == 0 ? null : (await FindShortagesAsync([new StockDemand(-1, typeId, typeName, 1, spans, from, to, field)], settings, ct)).FirstOrDefault();

    /// <summary>Như bản trên, quét Tồn theo mốc giờ nghiệp vụ <paramref name="businessNow"/> nơi gọi đã đọc (decisions #108 — không đọc đồng hồ lần hai). Tác dụng phụ: không ghi.</summary>
    private async Task<ReservationStockShortageDTO?> StockCheckAsync(int typeId, string? typeName, IReadOnlyCollection<(DateTime From, DateTime To)> spans, DateTime from, DateTime to, string? field,
        ReservationStockSettings settings, DateTime businessNow, CancellationToken ct)
        => spans.Count == 0 ? null : (await FindShortagesAsync([new StockDemand(-1, typeId, typeName, 1, spans, from, to, field)], settings, businessNow, ct)).FirstOrDefault();

    /// <summary>Từ chối <c>HET_PHONG</c> của lệnh một phòng-đơn: câu của mục thiếu, ô gắn lỗi (nếu có); KHÔNG lưu theo RequestId (chỉ OK được lưu).</summary>
    private static Attempt<TResult> NoRooms<TResult>(ReservationStockShortageDTO shortage) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, shortage.Message, string.IsNullOrEmpty(shortage.Field) ? null : shortage.Field);
        response.Data = new TResult { ResultCode = ReservationRules.CodeNoRooms };
        return new Attempt<TResult>(response);
    }
}
