using System.Globalization;
using System.Text;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Công thức THUẦN của Báo cáo vận hành (MOD-15, module #47 — định nghĩa ở PRD.md §3): KHÔNG đọc CSDL, KHÔNG đồng hồ — để test số liệu và đột biến công thức (A-128 mục 5).
/// Tiền cộng từ cột đã lưu, KHÔNG tính lại DC-04, KHÔNG làm tròn lại; chỉ số suy ra làm tròn «nửa lên» (AwayFromZero — decisions #18), mẫu số 0 ⇒ null («-»).
/// </summary>
public static class OperationsReportMath
{
    /// <summary>Hàm làm gì: làm tròn nửa lên (AwayFromZero). Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị.</param>
    /// <param name="digits">Số chữ số thập phân.</param>
    /// <returns>Giá trị đã làm tròn.</returns>
    public static decimal RoundHalfUp(decimal value, int digits) => Math.Round(value, digits, MidpointRounding.AwayFromZero);

    /// <summary>Hàm làm gì: phần trăm một chữ số (Công suất, Tỷ lệ — R-15-07-10, R-15-12-19); mẫu 0 ⇒ null. Tác dụng phụ: không.</summary>
    /// <param name="numerator">Tử.</param>
    /// <param name="denominator">Mẫu.</param>
    /// <returns>Phần trăm hoặc null.</returns>
    public static decimal? Percent(decimal numerator, decimal denominator)
        => denominator == 0 ? null : RoundHalfUp(numerator * 100m / denominator, 1);

    /// <summary>Hàm làm gì: tỉ số về đồng nguyên (ADR, RevPAR — R-15-07-11); mẫu 0 ⇒ null. Tác dụng phụ: không.</summary>
    /// <param name="numerator">Tử.</param>
    /// <param name="denominator">Mẫu.</param>
    /// <returns>Tỉ số hoặc null.</returns>
    public static decimal? Ratio(decimal numerator, decimal denominator)
        => denominator == 0 ? null : RoundHalfUp(numerator / denominator, 0);

    /// <summary>Hàm làm gì: chữ thường, bỏ dấu tiếng Việt (so khớp không phân biệt hoa thường và dấu — R-15-05-11). Tác dụng phụ: không.</summary>
    /// <param name="text">Chuỗi.</param>
    /// <returns>Chuỗi đã gấp.</returns>
    public static string Fold(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        var normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        return builder.ToString().Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
    }

    /// <summary>Hàm làm gì: chuỗi bất kỳ trong <paramref name="values"/> chứa từ khoá đã gấp (khớp một phần — R-15-05-12). Tác dụng phụ: không.</summary>
    /// <param name="keyword">Từ khoá đã gấp (null = không lọc).</param>
    /// <param name="values">Các ô được so.</param>
    /// <returns>true khi khớp (hoặc không lọc).</returns>
    public static bool Matches(string? keyword, params string?[] values)
        => keyword is null || values.Any(v => Fold(v).Contains(keyword, StringComparison.Ordinal));

    /// <summary>Hàm làm gì: «A, B, C và N khách khác» (≤ 3 tên — R-15-05-19); rỗng ⇒ «-». Tác dụng phụ: không.</summary>
    /// <param name="names">Tên theo thứ tự.</param>
    /// <returns>Chuỗi hiển thị.</returns>
    public static string GuestNames(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
            return "-";
        var shown = string.Join(", ", names.Take(OperationsReportRules.MaxGuestNames));
        return names.Count > OperationsReportRules.MaxGuestNames ? $"{shown} và {names.Count - OperationsReportRules.MaxGuestNames} khách khác" : shown;
    }

    /// <summary>
    /// Hàm làm gì: khách của phòng-đơn còn ở tại ngày X (R-15-06-15, R-15-07-18): date(giờ vào riêng ?? giờ vào phòng-đơn) ≤ X ≤ date(giờ rời riêng ?? giờ rời phòng-đơn). Tác dụng phụ: không.
    /// </summary>
    /// <param name="guestIn">Giờ vào riêng của khách.</param>
    /// <param name="guestOut">Giờ rời riêng của khách.</param>
    /// <param name="stayIn">Giờ nhận của phòng-đơn.</param>
    /// <param name="stayOut">Giờ trả của phòng-đơn.</param>
    /// <param name="day">Ngày X.</param>
    /// <returns>true khi còn ở.</returns>
    public static bool IsGuestAt(DateTime? guestIn, DateTime? guestOut, DateTime stayIn, DateTime stayOut, DateTime day)
        => (guestIn ?? stayIn).Date <= day.Date && (guestOut ?? stayOut).Date >= day.Date;

    /// <summary>Hàm làm gì: trạng thái đóng ngày theo dòng Close/Reopen Id lớn nhất của từng ngày (bỏ SetDate — R-15-07-7). Tác dụng phụ: không.</summary>
    /// <param name="logs">Dòng nhật ký đóng ngày.</param>
    /// <returns>Ngày → trạng thái.</returns>
    public static Dictionary<DateTime, OperationsReportDayState> DayStates(IEnumerable<NightAuditLog> logs)
        => logs.Where(x => x.Action is ENightAuditAction.Close or ENightAuditAction.Reopen)
            .GroupBy(x => x.Date.Date)
            .ToDictionary(g => g.Key, g => { var last = g.OrderByDescending(x => x.Id).First(); return new OperationsReportDayState(last.Id, last.Action == ENightAuditAction.Close); });

    /// <summary>
    /// Hàm làm gì: nhãn số liệu ngày X theo MỘT thứ tự xét (R-15-07-7, R-15-10-14) kèm câu giải thích. Tác dụng phụ: không.
    /// </summary>
    /// <param name="day">X.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="states">Trạng thái đóng ngày.</param>
    /// <param name="snapshotLogIds">Id dòng Close CÓ dòng NightAuditAvailability.</param>
    /// <returns>Nhãn + câu.</returns>
    public static (EOperationsDataState State, string? Note) DataState(DateTime day, DateTime systemDate, IReadOnlyDictionary<DateTime, OperationsReportDayState> states, IReadOnlySet<int> snapshotLogIds)
    {
        if (day.Date >= systemDate.Date)
            return (EOperationsDataState.Provisional, OperationsReportRules.MsgSystemDayNote);
        if (!states.TryGetValue(day.Date, out var state))
            return (EOperationsDataState.NoSnapshot, OperationsReportRules.MsgNoCloseNote);
        if (!state.Closed)
            return (EOperationsDataState.Provisional, OperationsReportRules.MsgReopenedNote);
        return snapshotLogIds.Contains(state.LatestId) ? (EOperationsDataState.Closed, null) : (EOperationsDataState.NoSnapshot, OperationsReportRules.MsgNoSnapshotNote);
    }

    /// <summary>Hàm làm gì: phòng-đơn thuộc Phòng bán (R-15-07-10): thuê ngày, Checkin / Checkout. Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <returns>true khi đếm.</returns>
    public static bool IsSold(OperationsReportStayRow stay)
        => stay.RentalType == ERentalType.Day && stay.Status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout;

    /// <summary>Hàm làm gì: phòng-đơn phủ đêm X: date(CheckInTime) ≤ X &lt; date(CheckOutTime) (R-15-07-10). Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <param name="night">Đêm X.</param>
    /// <returns>true khi phủ.</returns>
    public static bool Covers(OperationsReportStayRow stay, DateTime night)
        => stay.CheckInTime.Date <= night.Date && night.Date < stay.CheckOutTime.Date;

    /// <summary>Hàm làm gì: Phòng bán của đêm X = số phòng-đơn IsSold phủ X. Tác dụng phụ: không.</summary>
    /// <param name="stays">Phòng-đơn.</param>
    /// <param name="night">Đêm X.</param>
    /// <returns>Số phòng bán.</returns>
    public static int SoldOn(IEnumerable<OperationsReportStayRow> stays, DateTime night)
        => stays.Count(x => IsSold(x) && Covers(x, night));

    /// <summary>Hàm làm gì: giao dịch thuộc Doanh thu phòng (Revenue, mã gán ∈ ba mã — R-15-07-11). Tác dụng phụ: không.</summary>
    /// <param name="tx">Giao dịch.</param>
    /// <returns>true khi thuộc.</returns>
    public static bool IsRoomRevenue(OperationsReportTxRow tx)
        => IsRoomCharge(tx) && !tx.IsNonLodging;

    /// <summary>Hàm làm gì: giao dịch mang mã tiền phòng, chưa xét loại phòng. Tác dụng phụ: không.</summary>
    /// <param name="tx">Giao dịch.</param>
    /// <returns>true khi là tiền phòng.</returns>
    public static bool IsRoomCharge(OperationsReportTxRow tx)
        => tx.Nature == OperationsReportRules.NatureRevenue && tx.BindingCode is not null && OperationsReportRules.RoomRevenueCodes.Contains(tx.BindingCode);

    /// <summary>Hàm làm gì: tiền phòng của loại Không lưu trú — trường riêng, không vào ADR / RevPAR (A-238). Tác dụng phụ: không.</summary>
    /// <param name="rows">Giao dịch.</param>
    /// <returns>Tổng.</returns>
    public static decimal NonLodgingRevenue(IEnumerable<OperationsReportTxRow> rows) => rows.Where(x => x.IsNonLodging).Sum(x => x.Total);

    /// <summary>Hàm làm gì: Σ Total của Doanh thu phòng. Tác dụng phụ: không.</summary>
    /// <param name="rows">Giao dịch.</param>
    /// <returns>Doanh thu phòng.</returns>
    public static decimal RoomRevenue(IEnumerable<OperationsReportTxRow> rows) => rows.Where(IsRoomRevenue).Sum(x => x.Total);

    /// <summary>Hàm làm gì: «-» khi khách sạn chưa gán ROOM_DAY VÀ tập giao dịch không có ROOM_DAY (đủ hai vế — R-15-07-12). Tác dụng phụ: không.</summary>
    /// <param name="hotelHasRoomDay">Khách sạn đã gán ROOM_DAY.</param>
    /// <param name="rows">Giao dịch của X.</param>
    /// <returns>true khi chưa cấu hình.</returns>
    public static bool RoomDayNotConfigured(bool hotelHasRoomDay, IEnumerable<OperationsReportTxRow> rows)
        => !hotelHasRoomDay && !rows.Any(x => x.BindingCode == OperationsReportRules.RoomDay);

    /// <summary>Hàm làm gì: giao dịch đền bù (R-15-12-9): Revenue, mã gán COMPENSATION, Page ≠ 100. Tác dụng phụ: không.</summary>
    /// <param name="tx">Giao dịch.</param>
    /// <returns>true khi là đền bù.</returns>
    public static bool IsCompensation(OperationsReportTxRow tx)
        => tx.Nature == OperationsReportRules.NatureRevenue && tx.Page != OperationsReportRules.CancelledPage && tx.BindingCode == OperationsReportRules.Compensation;

    /// <summary>
    /// Hàm làm gì: giao dịch điều chỉnh (R-15-12-11, 12): Revenue, mã gán ≠ COMPENSATION, Page ≠ 100, VÀ (PostMode Adjustment HOẶC (ReferentType Edit VÀ PostMode Normal / trống)) — hai tập rời nhau.
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="tx">Giao dịch.</param>
    /// <returns>true khi là điều chỉnh.</returns>
    public static bool IsAdjustment(OperationsReportTxRow tx)
        => tx.Nature == OperationsReportRules.NatureRevenue && tx.Page != OperationsReportRules.CancelledPage && tx.BindingCode != OperationsReportRules.Compensation
            && (tx.PostMode == OperationsReportRules.PostModeAdjustment || (tx.ReferentType == OperationsReportRules.ReferentEdit && (tx.PostMode ?? 0) == 0));

    /// <summary>Hàm làm gì: thứ Hai của tuần lịch chứa ngày (R-15-12-26). Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Thứ Hai.</returns>
    public static DateTime WeekStart(DateTime date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-offset);
    }

    /// <summary>Hàm làm gì: các ngày [from, to]. Tác dụng phụ: không.</summary>
    /// <param name="from">Từ.</param>
    /// <param name="to">Đến.</param>
    /// <returns>Danh sách ngày.</returns>
    public static List<DateTime> Days(DateTime from, DateTime to)
        => Enumerable.Range(0, Math.Max((to.Date - from.Date).Days + 1, 0)).Select(i => from.Date.AddDays(i)).ToList();

    /// <summary>Hàm làm gì: chữ ký một lượt đọc ngày D (số dòng + bốn tổng tiền theo nhóm — R-15-07-21). Tác dụng phụ: không.</summary>
    /// <param name="rows">Giao dịch.</param>
    /// <returns>Chữ ký.</returns>
    public static string Signature(IReadOnlyCollection<OperationsReportTxRow> rows)
        => rows.Count.ToString(CultureInfo.InvariantCulture) + "|" + string.Join(";", rows
            .GroupBy(x => (x.ServiceId, x.BindingCode, x.Nature, x.IsDiscountTrans, x.TaxRate, x.CreatedUser))
            .OrderBy(g => g.Key.ServiceId).ThenBy(g => g.Key.BindingCode, StringComparer.Ordinal).ThenBy(g => g.Key.Nature).ThenBy(g => g.Key.IsDiscountTrans).ThenBy(g => g.Key.TaxRate).ThenBy(g => g.Key.CreatedUser)
            .Select(g => string.Create(CultureInfo.InvariantCulture,
                $"{g.Key.ServiceId}:{g.Key.BindingCode}:{g.Key.Nature}:{g.Key.IsDiscountTrans}:{g.Key.TaxRate}:{g.Key.CreatedUser}:{g.Count()}:{g.Sum(x => x.Total)}:{g.Sum(x => x.TotalFirstTax)}:{g.Sum(x => x.TotalService)}:{g.Sum(x => x.TotalTax)}")));

    /// <summary>Hàm làm gì: phép kiểm cộng — hai số phải bằng nhau, sai ⇒ REPORT_FAILED mang tên phép kiểm (R-15-05-42). Tác dụng phụ: ném lỗi.</summary>
    /// <param name="check">Tên phép kiểm.</param>
    /// <param name="left">Vế trái.</param>
    /// <param name="right">Vế phải.</param>
    public static void EnsureEqual(string check, decimal left, decimal right)
    {
        if (left != right)
            throw new OperationsReportException(OperationsReportRules.CodeReportFailed, OperationsReportRules.MsgReportFailed, check);
    }
}
