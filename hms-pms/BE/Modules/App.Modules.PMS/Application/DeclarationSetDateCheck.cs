using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm MOD-07 đăng ký vào GATE-06 CHỈ cho Sửa ngày hệ thống (F-07-01 R-07-01-47, 48; F-11-05 R-11-05-16; A-138 (1) — nối điểm cắm decisions #10 / backlog của Declaration): đã có hồ sơ khai báo lưu trú
/// <c>IsObsolete</c> false mang ngày đến (<c>ArrivedAt</c>, giờ Việt Nam) từ <c>FromDate</c> ⇒ vướng mức CHẶN <c>KHAI_BAO_CO_DU_LIEU</c> (hồ sơ có <c>ErasureRequestedAt</c> vẫn tính). Mở lại ngày
/// (<c>Operation</c> ≠ SetDate) ⇒ đạt (không áp — R-07-01-47). Lớp MỚI, CHỈ ĐỌC, dạng tập theo khách sạn (H1 qua repository có phạm vi): một lần đếm thật + một lần đọc tối đa
/// <see cref="MaxRows"/> dòng chiếu cột để nhóm theo đơn (≤ 200 dòng chi tiết, KHÔNG họ tên / số giấy tờ).
/// </summary>
public sealed class DeclarationSetDateCheck : INightAuditCheck
{
    /// <summary>Mã vướng (cũng là mã kiểm ở GATE-06) — R-07-01-47.</summary>
    public const string IssueCode = "KHAI_BAO_CO_DU_LIEU";

    /// <summary>Trần số hồ sơ đọc để nhóm theo đơn (đếm tổng vẫn THẬT) [AI-PROPOSED — A-131(2)].</summary>
    public const int MaxRows = 5000;

    private readonly IStayDeclarationRepository _declarations;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository hồ sơ khai báo, đơn (có phạm vi khách sạn, chỉ đọc). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    /// <param name="reservations">Đơn đặt phòng (mã đặt phòng).</param>
    public DeclarationSetDateCheck(IStayDeclarationRepository declarations, IReservationRepository reservations)
    {
        _declarations = declarations;
        _reservations = reservations;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(IssueCode, "MOD-07", NightAuditGate.Reopen);

    /// <summary>Hàm làm gì: câu vướng của R-07-01-47 kèm phần của một đơn. Tham số: tổng hồ sơ, FromDate, mã đơn, số hồ sơ của đơn, ngày đến sớm nhất. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="total">Tổng số hồ sơ.</param>
    /// <param name="fromDate">FromDate.</param>
    /// <param name="booking">Mã đặt phòng.</param>
    /// <param name="count">Số hồ sơ của đơn.</param>
    /// <param name="earliest">Ngày đến sớm nhất của đơn.</param>
    /// <returns>Thông điệp.</returns>
    public static string Message(int total, DateTime fromDate, string booking, int count, DateTime earliest)
        => $"Đã có {total} hồ sơ khai báo lưu trú mang ngày đến từ {NightAuditRules.Day(fromDate)}; không sửa được ngày hệ thống. Đơn {booking}: {count} hồ sơ, ngày đến sớm nhất {NightAuditRules.Day(earliest)}.";

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Operation != ENightAuditAction.SetDate)
            return NightAuditCheckResult.Pass();   // R-07-01-47: không áp cho Mở lại ngày

        var from = context.BusinessDate.Date;
        var total = await _declarations.CountAsync(x => !x.IsObsolete && x.ArrivedAt != null && x.ArrivedAt >= from, ct);
        if (total == 0)
            return NightAuditCheckResult.Pass();

        var rows = await _declarations.SearchTopAsync(MaxRows, x => !x.IsObsolete && x.ArrivedAt != null && x.ArrivedAt >= from,
            q => q.OrderBy(x => x.ArrivedAt).ThenBy(x => x.Id), x => new StayDeclaration { Id = x.Id, ReservationId = x.ReservationId, ArrivedAt = x.ArrivedAt }, cancellationToken: ct);
        var groups = rows.GroupBy(x => x.ReservationId)
            .Select(g => (ReservationId: g.Key, Count: g.Count(), Earliest: g.Min(x => x.ArrivedAt!.Value)))
            .OrderBy(x => x.Earliest).ThenBy(x => x.ReservationId)
            .Take(NightAuditCheckResult.MaxDetailRows)
            .ToList();
        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, groups.Select(x => x.ReservationId), ct);
        var link = "/main/declaration?arrivalDateFrom=" + from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return NightAuditCheckResult.From(groups.Select(g =>
        {
            var booking = bookings.GetValueOrDefault(g.ReservationId, g.ReservationId.ToString(CultureInfo.InvariantCulture));
            return new NightAuditIssue(IssueCode, Message(total, from, booking, g.Count, g.Earliest), NightAuditIssueLevel.Block, $"Đơn {booking}", null, null, link);
        }));
    }
}
