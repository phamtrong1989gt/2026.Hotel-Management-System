using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelReconcileRunner"/> (A-212). KHÔNG gọi kênh, KHÔNG tính số phòng trống: job đẩy tính tại lúc đẩy.
/// <para>[Rule] Lấy cả loại phòng ĐÃ NGỪNG: ngừng loại không phát sự kiện mà kênh phải được đẩy về hết phòng — ghi thừa chỉ tốn một lượt so, ghi thiếu thì kênh tiếp tục bán.</para>
/// <para>[Rule] Khi chưa có job đẩy, dòng đang chờ phủ được khoảng mới nên hàng đợi không phình theo mỗi 15 phút.</para>
/// </summary>
public sealed class ChannelReconcileRunner : IChannelReconcileRunner
{
    private readonly IChannelChangeRepository _changes;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly ITimeSystemView _timeSystem;

    public ChannelReconcileRunner(IChannelChangeRepository changes, IRoomTypeRepository roomTypes, ITimeSystemView timeSystem)
    {
        _changes = changes;
        _roomTypes = roomTypes;
        _timeSystem = timeSystem;
    }

    public async Task<int> EnqueueAsync(IReadOnlyList<ChannelReconcileTier> tiers, int pushDays, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(tiers);
        // Chưa có ngày hệ thống ⇒ khách sạn chưa vận hành, chưa có gì để đẩy.
        if (await _timeSystem.GetAsync(ct) is not { } system)
            return 0;

        // Dòng bị Hotel Link từ chối được thử lại theo nhịp đối soát (cách lần trước ít nhất một giờ).
        await ChannelFailedRows.RequeueAsync(_changes, null, userAction: false, ct);

        var today = DateOnly.FromDateTime(system.Date);
        var windows = tiers.Select(x => ChannelReconcileRules.Window(x, today, pushDays)).Where(x => x is not null).Select(x => x!.Value).ToList();
        if (windows.Count == 0)
            return 0;

        var types = (await _roomTypes.GetAllAsync(x => x.HotelId == system.HotelId, ct)).Select(x => x.Id).ToList();
        var pending = (await _changes.GetAllAsync(x => x.HotelId == system.HotelId && x.Status == EChannelChangeStatus.Pending && x.DateTo >= today, ct)).ToList();

        var now = AppClock.Now;   // [giờ-thật] mốc xếp hàng và lần thử kế, không phải ngày nghiệp vụ
        var rows = new List<ChannelChange>();
        foreach (var typeId in types)
        {
            foreach (var (from, to) in windows)
            {
                if (pending.Exists(x => x.RoomTypeId == typeId && x.DateFrom <= from && x.DateTo >= to))
                    continue;
                rows.Add(new ChannelChange
                {
                    HotelId = system.HotelId, RoomTypeId = typeId, DateFrom = from, DateTo = to,
                    SourceEventCode = ChannelReconcileRules.SourceCode,
                    Status = EChannelChangeStatus.Pending, NextAttemptAt = now, CreatedDate = now,
                });
            }
        }

        if (rows.Count == 0)
            return 0;
        await _changes.AddRangeAsync(rows, ct);
        await _changes.SaveChangesAsync(ct);
        return rows.Count;
    }
}
