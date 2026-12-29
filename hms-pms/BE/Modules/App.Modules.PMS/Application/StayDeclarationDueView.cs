using App.Modules.PMS.Persistence;
using PTCore.Common;
using PTCore.Modules.Category.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="IStayDeclarationDueView"/>: tập hồ sơ lấy từ kiểm Đóng ngày <see cref="DeclarationOverdueNightAuditCheck"/> (NA-05), khách chưa có hồ sơ lấy từ <see cref="DeclarationMissingRecords"/> (cùng NA-31).</summary>
public sealed class StayDeclarationDueView : IStayDeclarationDueView
{
    private readonly IStayDeclarationRepository _declarations;
    private readonly IStayDeclarationSettingRepository _settings;
    private readonly INationalityRepository _nationalities;

    /// <summary>Hàm làm gì: khởi tạo khung nhìn. Tham số: repository hồ sơ, cấu hình, quốc tịch của lõi (đều chỉ đọc). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    /// <param name="settings">Cấu hình khai báo.</param>
    /// <param name="nationalities">Quốc tịch.</param>
    public StayDeclarationDueView(IStayDeclarationRepository declarations, IStayDeclarationSettingRepository settings, INationalityRepository nationalities)
    {
        _declarations = declarations;
        _settings = settings;
        _nationalities = nationalities;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Hạn của khách chưa có hồ sơ tính như lúc lập hồ sơ: mốc = giờ đến của phòng (R-07-01-11). Phòng đang ở chưa nhập khách không nằm trong khung nhìn: đơn đã có việc nhập khách riêng.
    /// [Side-effect] Chỉ đọc; đơn đã khai báo hết thì không đọc cấu hình và quốc tịch.
    /// </remarks>
    public async Task<StayDeclarationDue> GetByReservationAsync(int reservationId, DateTime businessDate, CancellationToken ct = default)
    {
        var now = AppClock.Now;
        var businessNow = ReservationActualTimeRules.ActualNow(now, businessDate);
        var guests = await DeclarationMissingRecords.GuestsAsync(_declarations, reservationId, now, businessDate, ct);
        var filter = DeclarationOverdueNightAuditCheck.Undeclared(reservationId);
        var hasRecords = (await _declarations.CountByStatusAsync(filter, ct)).Count > 0;
        if (guests.Count == 0 && !hasRecords)
            return new StayDeclarationDue([], businessNow);

        var (values, nationalities) = await DeclarationOverdueNightAuditCheck.DeadlineSourcesAsync(_settings, _nationalities, ct);
        var rows = hasRecords ? await _declarations.ListDueAsync(filter, DeclarationRules.DeadlineQuery(values, nationalities, businessNow), ct) : [];
        var main = nationalities.ToDictionary(x => x.Id, x => (bool?)x.IsMainCurrency);
        rows.AddRange(guests.Select(x => new StayDeclarationDueRow(
            x.ReservationRoomId, true, false, DeclarationRules.Deadline(x.ArrivedAt, DeclarationRules.GuestKind(x.CustomerId, main.GetValueOrDefault(x.NationalityId)), false, values))));
        return new StayDeclarationDue(rows, businessNow);
    }
}
