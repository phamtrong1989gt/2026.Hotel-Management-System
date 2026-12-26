using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Bọc VW-02 THẬT, ghi vào nhật ký lời gọi ĐỌC tồn («stock-read») để chứng minh khoá độc quyền theo khách sạn được lấy TRƯỚC khi đọc tồn (A-109).</summary>
public sealed class RecordingReservationAvailability : IReservationAvailability
{
    private readonly IReservationAvailability _inner;
    private readonly List<string> _journal;

    public RecordingReservationAvailability(IReservationAvailability inner, List<string> journal)
    {
        _inner = inner;
        _journal = journal;
    }

    public DateTime BusinessNow(DateTime systemDate) => _inner.BusinessNow(systemDate);

    public Task<List<ReservationAvailabilityDTO>> GetByRoomTypeAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        _journal.Add("stock-read");
        return _inner.GetByRoomTypeAsync(roomTypeId, from, to, ct);
    }

    public Task<List<ReservationNightAvailabilityDTO>> GetNightlyAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        _journal.Add("stock-read");
        return _inner.GetNightlyAsync(roomTypeId, from, to, ct);
    }

    public Task<List<ReservationAvailabilityDTO>> GetByWindowAsync(int? roomTypeId, DateTime checkIn, DateTime checkOut, ReservationStockSettings settings, CancellationToken ct = default)
    {
        _journal.Add("stock-read");
        return _inner.GetByWindowAsync(roomTypeId, checkIn, checkOut, settings, ct);
    }

    public Task<ReservationStockWindow> CheckDemandAsync(int roomTypeId, IReadOnlyCollection<ReservationStockSpan> demand, ReservationStockSettings settings, CancellationToken ct = default)
    {
        _journal.Add("stock-read");
        return _inner.CheckDemandAsync(roomTypeId, demand, settings, ct);
    }

    public Task<ReservationStockWindow> CheckDemandAsync(int roomTypeId, IReadOnlyCollection<ReservationStockSpan> demand, ReservationStockSettings settings, DateTime businessNow, CancellationToken ct = default)
    {
        _journal.Add("stock-read");
        return _inner.CheckDemandAsync(roomTypeId, demand, settings, businessNow, ct);
    }

    /// <summary>Hàm kiểm tồn khi GIẢM phòng bán (đề bài «tồn phòng» 2026-12-26): ghi «supply-read» để test thấy cổng có gọi hàm chung, rồi chuyển cho VW-02 thật.</summary>
    public Task<List<ReservationSupplyShortage>> CheckSupplyCutAsync(ReservationSupplyChange change, ReservationStockSettings settings, CancellationToken ct = default)
    {
        _journal.Add("supply-read");
        return _inner.CheckSupplyCutAsync(change, settings, ct);
    }

    public Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, CancellationToken ct = default)
        => _inner.FindConflictAsync(roomId, from, to, excludeReservationRoomId, bufferMinutes, ct);

    public Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, DateTime businessNow, CancellationToken ct = default)
        => _inner.FindConflictAsync(roomId, from, to, excludeReservationRoomId, bufferMinutes, businessNow, ct);

    public Task<App.Modules.PMS.Domain.RoomBlock?> FindBlockAsync(int roomId, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default)
        => _inner.FindBlockAsync(roomId, from, to, systemDate, ct);

    public Task<HashSet<int>> FindBlockedRoomIdsAsync(IReadOnlyCollection<int> roomIds, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default)
        => _inner.FindBlockedRoomIdsAsync(roomIds, from, to, systemDate, ct);
}
