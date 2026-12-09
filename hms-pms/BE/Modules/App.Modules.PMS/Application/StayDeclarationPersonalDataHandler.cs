using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài TỐI THIỂU chỗ cắm F-07-06 của #37 (<see cref="IStayDeclarationPersonalDataHandler"/>) + nhận EV-24 / EV-30 (A-129 mục 5) — tệp MỚI, không sửa tệp của #37; chạy ĐỒNG BỘ trong giao dịch của lệnh MOD-03.
/// <para>EV-24 (R-07-06-4/6/7): hồ sơ của khách (cùng <c>HotelId</c>), chưa đóng băng: chưa Đã khai báo ⇒ làm trống <c>FullName</c>, <c>IdentificationCard</c>, <c>Note</c>, <c>ErrorMessage</c>, <c>IdDocRevision</c>,
/// đặt <c>IsPersonalDataCleared</c> + <c>PersonalDataClearedAt</c>; Đã khai báo ⇒ chỉ đặt <c>ErasureRequestedAt</c> (dọn ở K50 khi hết CF-25). Giữ <c>Status</c>, <c>CustomerId</c>, <c>IdentificationType</c>.</para>
/// <para>EV-30 (R-07-06-12/14/15): hồ sơ của khách bị gộp, chưa đóng băng: phòng-đơn chưa có hồ sơ khách giữ ⇒ đổi <c>CustomerId</c>; đã có ⇒ <c>IsObsolete</c> true (chưa Đã khai báo thì dọn thêm như EV-24).</para>
/// Mỗi hồ sơ đổi ghi một dòng <c>StayDeclarationHistory</c> (Trigger «EV-24» / «EV-30», chỉ mã). KHÔNG ghi <c>adm.Log</c> (R-07-06-25).
/// Chưa làm (backlog #37): dọn ngay hồ sơ Đã khai báo đã quá CF-25 (R-07-06-5), xoá file tạm của lô (R-07-06-8), làm mới phòng-đơn sau EV-30 (R-07-06-13), chống lặp theo EventId (A-55).
/// </summary>
public sealed class StayDeclarationPersonalDataHandler : IStayDeclarationPersonalDataHandler, IEventHandler<CustomerAnonymizedEvent>, IEventHandler<CustomerMergedEvent>
{
    /// <summary>Trigger lịch sử của EV-24.</summary>
    public const string TriggerAnonymized = "EV-24";

    /// <summary>Trigger lịch sử của EV-30.</summary>
    public const string TriggerMerged = "EV-30";

    private readonly IStayDeclarationRepository _declarations;
    private readonly IStayDeclarationHistoryRepository _history;

    /// <summary>Hàm làm gì: khởi tạo bộ nhận. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="declarations">Hồ sơ khai báo (có phạm vi khách sạn).</param>
    /// <param name="history">Lịch sử hồ sơ khai báo.</param>
    public StayDeclarationPersonalDataHandler(IStayDeclarationRepository declarations, IStayDeclarationHistoryRepository history)
    {
        _declarations = declarations;
        _history = history;
    }

    /// <inheritdoc />
    public Task HandleAsync(CustomerAnonymizedEvent @event, CancellationToken ct = default)
        => OnCustomerAnonymizedAsync(@event.HotelId, @event.CustomerId, $"EV-24:{@event.HotelId}:{@event.CustomerId}:{@event.OccurredAt.Ticks}", ct);

    /// <inheritdoc />
    public Task HandleAsync(CustomerMergedEvent @event, CancellationToken ct = default)
        => OnCustomersMergedAsync(@event.HotelId, @event.KeepCustomerId, @event.MergedCustomerId, $"EV-30:{@event.HotelId}:{@event.MergedCustomerId}:{@event.OccurredAt.Ticks}", ct);

    /// <inheritdoc />
    public async Task OnCustomerAnonymizedAsync(int hotelId, int customerId, string eventId, CancellationToken ct = default)
    {
        var now = AppClock.Now;
        var rows = await _declarations.SearchAsync(false, x => x.HotelId == hotelId && x.CustomerId == customerId && !x.IsPersonalDataCleared && x.ErasureRequestedAt == null, q => q.OrderBy(x => x.Id), cancellationToken: ct);
        foreach (var row in rows)
        {
            if (row.Status == EStayDeclarationStatus.Declared)
                row.ErasureRequestedAt = now;   // R-07-06-6: giữ nguyên nội dung tới hết CF-25
            else
                Clear(row, now);
            _declarations.Update(row);
            await AddHistoryAsync(row, TriggerAnonymized, now, ct);
        }
        if (rows.Count > 0)
            await _declarations.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task OnCustomersMergedAsync(int hotelId, int keptCustomerId, int mergedCustomerId, string eventId, CancellationToken ct = default)
    {
        var now = AppClock.Now;
        var rows = await _declarations.SearchAsync(false, x => x.HotelId == hotelId && (x.CustomerId == mergedCustomerId || x.CustomerId == keptCustomerId), q => q.OrderBy(x => x.Id), cancellationToken: ct);
        var keeperRooms = rows.Where(x => x.CustomerId == keptCustomerId).Select(x => x.ReservationRoomId).ToHashSet();
        var changed = false;
        foreach (var row in rows.Where(x => x.CustomerId == mergedCustomerId && !x.IsPersonalDataCleared && x.ErasureRequestedAt == null))
        {
            if (keeperRooms.Contains(row.ReservationRoomId))
            {
                row.IsObsolete = true;   // R-07-06-14: trùng khoá duy nhất ⇒ hết hiệu lực
                if (row.Status != EStayDeclarationStatus.Declared)
                    Clear(row, now);
            }
            else
            {
                row.CustomerId = keptCustomerId;   // R-07-06-12: giữ Status và mọi cột đã khai
            }
            _declarations.Update(row);
            await AddHistoryAsync(row, TriggerMerged, now, ct);
            changed = true;
        }
        if (changed)
            await _declarations.SaveChangesAsync(ct);
    }

    private static void Clear(StayDeclaration row, DateTime now)
    {
        row.FullName = null;
        row.IdentificationCard = null;
        row.Note = null;
        row.ErrorMessage = null;
        row.IdDocRevision = null;
        row.IsPersonalDataCleared = true;
        row.PersonalDataClearedAt = now;
    }

    private Task AddHistoryAsync(StayDeclaration row, string trigger, DateTime now, CancellationToken ct)
        => _history.AddAsync(new StayDeclarationHistory { StayDeclarationId = row.Id, FromStatus = null, ToStatus = row.Status, Trigger = trigger, CreatedDate = now, CreatedUser = 0 }, ct);
}
