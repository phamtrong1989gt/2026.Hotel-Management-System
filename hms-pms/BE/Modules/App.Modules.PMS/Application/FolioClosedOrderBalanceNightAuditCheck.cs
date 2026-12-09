using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-07 <c>SO_DU_DON_KHAC_0</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-43; F-11-02 R-11-02-24; A-114 mục 2). Lớp MỚI của module Folio, dùng lại VW-22 <see cref="IFolioBalanceView.GetBillsAsync"/> (DC-16 của MOD-08,
/// KHÔNG viết lại). CHỈ ĐỌC. Đơn đã vào trạng thái CUỐI (Checkout / Cancel / NoShow) trong ngày D (đọc <c>StatusDateSystem</c> của phòng-đơn): mỗi bill khác 0 là một vướng.
/// Người thực hiện của bill (người ghi giao dịch mới nhất) CHƯA trả ở VW-22 ⇒ để trống («Không xác định») [AI-PROPOSED].
/// </summary>
public sealed class FolioClosedOrderBalanceNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "SO_DU_DON_KHAC_0";

    private const int BillPageSize = 100;

    private static readonly EReservationRoomStatus[] FinalStatuses = [EReservationRoomStatus.Checkout, EReservationRoomStatus.Cancel, EReservationRoomStatus.NoShow];

    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRepository _reservations;
    private readonly IFolioBalanceView _balances;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, đơn, VW-06 / VW-22. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="balances">VW-06 / VW-22.</param>
    public FolioClosedOrderBalanceNightAuditCheck(IReservationRoomRepository rooms, IReservationRepository reservations, IFolioBalanceView balances)
    {
        _rooms = rooms;
        _reservations = reservations;
        _balances = balances;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-07", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-07 «Theo ngày» (R-11-06-15): đơn có StatusDateSystem = D — điều kiện đã đọc theo ngày, không cần nhánh riêng.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = DateOnly.FromDateTime(context.BusinessDate.Date);
        var touched = (await _rooms.SearchAsync(predicate: x => x.StatusDateSystem == day && FinalStatuses.Contains(x.Status), select: x => x.ReservationId, cancellationToken: ct)).Distinct().ToList();
        if (touched.Count == 0)
            return NightAuditCheckResult.Pass();

        var orders = (await _reservations.SearchAsync(predicate: x => touched.Contains(x.Id) && FinalStatuses.Contains(x.Status), select: x => new { x.Id, x.BookingReference }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.BookingReference);
        if (orders.Count == 0)
            return NightAuditCheckResult.Pass();

        var issues = new List<NightAuditIssue>();
        for (var page = 1; ; page++)
        {
            var bills = await _balances.GetBillsAsync(new FolioBillQuery(orders.Keys.ToList(), null, page, BillPageSize), ct);
            if (!bills.IsAccepted)
                throw new InvalidOperationException(bills.ErrorMessage ?? "VW-22 từ chối truy vấn bill.");
            foreach (var bill in bills.Items.Where(x => x.Balance != 0))
            {
                var booking = orders.GetValueOrDefault(bill.ReservationId, bill.ReservationId.ToString(CultureInfo.InvariantCulture));
                var folio = bill.FolioReservationRoomId is { } roomId ? $"phòng-đơn {roomId.ToString(CultureInfo.InvariantCulture)}" : "MAIN";
                issues.Add(new NightAuditIssue(IssueCode,
                    $"Đơn {booking} đã đóng nhưng bill trang {bill.Page.ToString(CultureInfo.InvariantCulture)} của Folio {folio} còn số dư {bill.Balance.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))}",
                    NightAuditIssueLevel.Block, $"Đơn {booking}", null, null, $"/main/folio?reservationId={bill.ReservationId.ToString(CultureInfo.InvariantCulture)}"));
            }

            if (page * BillPageSize >= bills.Total || bills.Items.Count == 0)
                break;
        }

        return NightAuditCheckResult.From(issues);
    }
}
