using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    private const string HiddenUntilClosed = "ẩn tới khi đóng ca";

    /// <summary>
    /// Báo cáo bàn giao ca (M15, F-10-05): cùng sáu khối và thứ tự với hộp báo cáo. Ca chưa đóng mà người xem là chủ ca (<c>NumbersHidden</c>) thì
    /// KHÔNG có khối 3, 4, 5 và sáu số tiền mặt kỳ vọng ghi «ẩn tới khi đóng ca».
    /// </summary>
    /// <param name="report">Báo cáo do <c>IShiftService.GetById</c> dựng (đã ẩn số theo người xem).</param>
    /// <param name="appendix">Danh sách giao dịch của ca; rỗng = không in kèm. Bị bỏ qua khi số bị ẩn.</param>
    /// <returns>Chứng từ A4 dọc.</returns>
    public static ReportDocument Shift(ShiftReportDTO report, IReadOnlyList<ShiftTransactionDTO> appendix)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(appendix);
        var shift = report.Shift;
        var hidden = report.NumbersHidden;
        string Secret(decimal? value) => hidden ? HiddenUntilClosed : MoneyOrDash(value);

        var cash = Pairs(
            "Tiền mặt",
            ("Tiền đầu ca lúc mở", Money(report.OpeningCashAtOpen)),
            ("Số bàn giao", MoneyOrDash(report.SuggestedOpeningCash)),
            ("Số lệch so với bàn giao", MoneyOrDash(report.OpeningDelta)),
            ("Lý do khác số bàn giao", Text(report.OpeningReason)),
            ("Tổng thu", Secret(report.TotalCashIn)),
            ("Tổng chi", Secret(report.TotalCashOut)),
            ("Nộp quỹ", Secret(report.TotalDrop)),
            ("Chi tiền mặt", Secret(report.TotalPayout)),
            ("Kỳ vọng", Secret(report.ExpectedCash)),
            ("Đếm thực tế", Secret(shift.CountedCash)),
            ("Số đếm lần đầu", Secret(report.FirstCountedCash)),
            ("Thời điểm đếm lần đầu", hidden ? "—" : Moment(SystemAt(report.FirstCountedBusinessDate, report.FirstCountedAt))),
            ("Số lần đếm lại", report.RecountCount.ToString()),
            ("Chênh lệch", Secret(shift.Difference)),
            ("Lý do chênh lệch", hidden ? "—" : Text(report.DifferenceReason)),
            ("Người duyệt / đóng cưỡng bức", Text(string.Join(" — ", new[] { report.ApproverName, report.ApproverNote }.Where(part => !string.IsNullOrWhiteSpace(part))))));

        var tables = new List<ReportTable> { cash };
        var notes = new List<string>();
        if (hidden)
        {
            notes.Add("Ca của bạn chưa đóng: báo cáo chỉ hiện các số tiền mặt sau khi đóng ca.");
        }
        else
        {
            tables.AddRange(ShiftMoneyTables(report));
            if (appendix.Count > 0) tables.Add(ShiftAppendix(appendix));
        }

        // Đầu trang ở đây chỉ là DỰ PHÒNG (tên khách sạn từ báo cáo) cho bản dựng thuần / test; bản in thật do PmsReportPrinter thay bằng đầu trang của khách sạn đang chọn (A-226).
        // Tiêu đề KHÔNG mang số ca (A-226): «Mã ca» (R-10-05-10, để gõ vào ô Ca của báo cáo thanh toán của khách) nằm ở dòng thông tin có nhãn; tên ca định nghĩa và ngày kinh doanh nằm cạnh đó.
        var info = new List<ReportInfo>
        {
            new("Khách sạn", report.HotelName),
            new("Mã ca", shift.Id.ToString()),
        };
        if (!string.IsNullOrWhiteSpace(report.ShiftDefinitionName))
            info.Add(new("Ca", report.ShiftDefinitionName));
        info.Add(new("Ngày kinh doanh", ReportValueText.Of(shift.BusinessDate ?? shift.OpenedAt, "dd/MM/yyyy")));

        return new ReportDocument(HotelHeader(report.HotelName, null, null, null), "BÁO CÁO BÀN GIAO CA")
        {
            Subtitle = report.IsDraft ? "Bản tạm, ca chưa đóng" : null,
            FontSize = 9,
            Info =
            [
                .. info,
                new("Chủ ca", string.IsNullOrWhiteSpace(shift.UserObject?.DisplayName) ? shift.UserId.ToString() : shift.UserObject.DisplayName),
                new("Giờ mở", Moment(SystemAt(shift.BusinessDate, shift.OpenedAt))),
                new("Giờ đóng", Moment(SystemAt(shift.ClosedBusinessDate, shift.ClosedAt))),
                new("Loại đóng", shift.CloseKind is null ? "—" : shift.CloseKind == EShiftCloseKind.Forced ? "Cưỡng bức" : "Thường"),
                new("Trạng thái", report.Status switch { EShiftStatus.Open => "Đang mở", EShiftStatus.PendingClose => "Chờ duyệt đóng", EShiftStatus.Closed => "Đã đóng", _ => "—" }),
            ],
            Tables = tables,
            Notes = notes,
            Signatures = ["Người giao ca", "Người nhận ca", "Quản lý"],
        };
    }

    /// <summary>Khối 3, 4 và bốn phần của khối 5.</summary>
    private static IEnumerable<ReportTable> ShiftMoneyTables(ShiftReportDTO report)
    {
        yield return Grid(
            "Theo phương thức thanh toán",
            [Left("Phương thức", 2), Center("Tiền mặt"), Right("Số GD thu"), Right("Tổng thu", 1.3f), Right("Số GD chi"), Right("Tổng chi", 1.3f), Right("Thu trừ chi", 1.3f)],
            report.Methods.Select(x => new[] { x.ServiceName, x.IsCash ? "Có" : "Không", x.ReceiptCount.ToString(), Money(x.ReceiptTotal), x.PaymentCount.ToString(), Money(x.PaymentTotal), Money(x.Net) }));
        if (report.Settles.Count > 0) yield return Settles("Sửa sổ (không có tiền mặt thật)", report.Settles);

        yield return Grid(
            "Theo ngày kinh doanh",
            [Center("Ngày", 1.2f), Right("Thu tiền mặt"), Right("Chi tiền mặt"), Right("Sửa sổ"), Right("Thu không tiền mặt"), Right("Chi không tiền mặt")],
            report.Days.Select(x => new[] { ReportValueText.Of(x.Date, "dd/MM/yyyy"), Money(x.CashIn), Money(x.CashOut), Money(x.Settle), Money(x.NonCashIn), Money(x.NonCashOut) }));
        if (report.DayCuts.Count > 0)
            yield return Grid(
                "Mốc đóng ngày trong ca",
                [Center("Ngày"), Center("Đóng lúc"), Left("Người đóng ngày", 2)],
                report.DayCuts.Select(x => new[] { x.BusinessDate is { } day ? ReportValueText.Of(day, "dd/MM/yyyy") : "Không rõ", Moment(x.CutAt), string.IsNullOrWhiteSpace(x.CutByName) ? "Không rõ" : x.CutByName }));

        yield return Movements("Nộp quỹ", report.Drops, report.DropCount);
        yield return Movements("Chi tiền mặt", report.Payouts, report.PayoutCount);
        yield return Grid(
            report.OpeningEditCount > report.OpeningEdits.Count ? $"Sửa tiền đầu ca (chỉ hiện {report.OpeningEdits.Count} lần sửa gần nhất, tổng {report.OpeningEditCount} lần)" : "Sửa tiền đầu ca",
            [Center("Giờ sửa", 1.4f), Left("Người sửa", 1.4f), Right("Số cũ"), Right("Số mới"), Left("Lý do", 2), Left("Ghi chú", 1.4f)],
            report.OpeningEdits.Select(x => new[]
            {
                Moment(SystemAt(x.BusinessDate, x.CreatedDate)), x.EditedByName ?? string.Empty, Money(x.OldOpeningCash), Money(x.NewOpeningCash), x.EditReason,
                x.WrittenAfterFirstCount ? "Ghi sau lần đếm đầu" : string.Empty,
            }));
        yield return Settles($"Giao dịch đảo dấu tiền mặt có tiền thật: {report.Reversals.RealCount} giao dịch, tổng {Money(report.Reversals.RealTotal)}", report.Reversals.Settles);
    }

    private static ReportTable Settles(string title, IEnumerable<ShiftSettleRowDTO> rows) => Grid(
        title,
        [Center("Ngày"), Left("Phương thức", 2), Right("Số tiền")],
        rows.Select(x => new[] { ReportValueText.Of(x.DateSystem, "dd/MM/yyyy"), x.ServiceName, Money(x.Total) }));

    private static ReportTable Movements(string title, IReadOnlyList<ShiftCashMovementDTO> rows, int total) => Grid(
        total > rows.Count ? $"{title} (chỉ hiện {rows.Count} khoản gần nhất, tổng {total} khoản)" : title,
        [Center("Giờ ghi", 1.4f), Right("Số tiền"), Left("Lý do", 2), Left("Người nhận", 1.3f), Left("Trạng thái", 1.3f), Left("Ghi chú", 1.3f)],
        rows.Select(x => new[]
        {
            Moment(x.CreatedDate), Money(x.Amount), x.Reason, x.Recipient ?? string.Empty,
            x.IsVoided ? (string.IsNullOrWhiteSpace(x.VoidReason) ? "Đã huỷ" : $"Đã huỷ: {x.VoidReason}")
                : x.ApprovalStatus switch { null => "Hiệu lực", EShiftCashApprovalStatus.Pending => "Chờ xác nhận", EShiftCashApprovalStatus.Confirmed => "Đã xác nhận", _ => "Bị từ chối" },
            string.Join(" · ", new[] { x.WrittenAfterFirstCount ? "Ghi sau lần đếm đầu" : null, x.VoidedAfterFirstCount ? "Huỷ sau lần đếm đầu" : null }.Where(mark => mark is not null)),
        }));

    private static ReportTable ShiftAppendix(IReadOnlyList<ShiftTransactionDTO> rows) => Grid(
        "Danh sách giao dịch của ca",
        [Right("Mã GD"), Center("Giờ ghi", 1.4f), Center("Ngày", 1.1f), Right("Mã đơn"), Left("Phương thức", 1.6f), Left("Mã tham chiếu", 1.4f), Right("Số tiền", 1.2f)],
        rows.Select(x => new[]
        {
            x.Id.ToString(), Moment(x.CreatedDate), ReportValueText.Of(x.DateSystem, "dd/MM/yyyy"), x.ReservationId.ToString(), x.ServiceName, x.PaymentRef ?? string.Empty, Money(x.Total),
        }));

    private static ReportTable Grid(string title, List<ReportTableColumn> columns, IEnumerable<string[]> rows)
        => new(columns, [.. rows.Select(cells => new ReportTableRow([.. cells]))], title);

    private static ReportTableColumn Left(string title, float weight = 1) => new(title, weight);

    private static ReportTableColumn Center(string title, float weight = 1) => new(title, weight, ReportColumnAlign.Center);

    private static ReportTableColumn Right(string title, float weight = 1) => new(title, weight, ReportColumnAlign.Right);

    private static string MoneyOrDash(decimal? value) => value is { } amount ? Money(amount) : "—";

    private static string Text(string? value) => string.IsNullOrWhiteSpace(value) ? "—" : value;

    /// <summary>Ngày hệ thống ghép với giờ thật trong ngày (decisions #43 của module Shift); thiếu ngày hệ thống thì giữ giờ thật.</summary>
    private static DateTime? SystemAt(DateTime? businessDate, DateTime? real)
        => real is not { } moment ? null : businessDate is { } day ? day.Date + moment.TimeOfDay : moment;
}
