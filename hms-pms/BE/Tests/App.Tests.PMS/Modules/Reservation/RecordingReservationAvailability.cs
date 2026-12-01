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

    public Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, CancellationToken ct = default)
        => _inner.FindConflictAsync(roomId, from, to, excludeReservationRoomId, bufferMinutes, ct);

    public Task<App.Modules.PMS.Domain.RoomBlock?> FindBlockAsync(int roomId, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default)
        => _inner.FindBlockAsync(roomId, from, to, systemDate, ct);
}
