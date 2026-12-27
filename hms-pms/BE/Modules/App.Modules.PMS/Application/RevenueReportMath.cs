using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT nơi duy nhất cho công thức chỉ số của MOD-15 (PRD §3; OQ-M15-033 — định nghĩa SRS). Hàm THUẦN, không đọc CSDL: dịch vụ đọc dòng chiếu cột rồi đưa vào đây để cộng
/// (SQLite của test không SUM decimal — cùng cách <c>TransactionRepository.SumByBillAsync</c>; decisions #5). Test đột biến nhắm vào các hàm này.
/// </summary>
public static class RevenueReportMath
{
    /// <summary>Hàm làm gì: làm tròn «nửa lên» (R-15-01-23; số âm làm tròn xa 0 — decisions #9). Tham số: <paramref name="value"/>, <paramref name="digits"/>. Trả về: số đã làm tròn. Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị.</param>
    /// <param name="digits">Số chữ số thập phân.</param>
    /// <returns>Giá trị đã làm tròn.</returns>
    public static decimal RoundHalfUp(decimal value, int digits) => Math.Round(value, digits, MidpointRounding.AwayFromZero);

    /// <summary>Hàm làm gì: phần trăm một chữ số (Công suất, Tỷ trọng — R-15-01-23, R-15-04-27): mẫu 0 ⇒ <c>null</c> (hiển thị «-»); KHÔNG cắt 100. Tác dụng phụ: không.</summary>
    /// <param name="numerator">Tử số.</param>
    /// <param name="denominator">Mẫu số.</param>
    /// <returns>Phần trăm hoặc <c>null</c>.</returns>
    public static decimal? Percent(decimal numerator, decimal denominator)
        => denominator == 0 ? null : RoundHalfUp(numerator * 100m / denominator, 1);

    /// <summary>Hàm làm gì: tỉ số đồng nguyên (ADR = Doanh thu phòng ÷ Phòng-đêm bán; RevPAR = Doanh thu phòng ÷ Phòng-đêm khả dụng — R-15-02-25, R-15-03-23): mẫu 0 ⇒ <c>null</c>; âm giữ dấu. Tác dụng phụ: không.</summary>
    /// <param name="numerator">Tử số (tiền).</param>
    /// <param name="denominator">Mẫu số (phòng-đêm).</param>
    /// <returns>Tỉ số hoặc <c>null</c>.</returns>
    public static decimal? Ratio(decimal numerator, decimal denominator)
        => denominator == 0 ? null : RoundHalfUp(numerator / denominator, 0);

    /// <summary>
    /// Hàm làm gì: trạng thái từng ngày theo dòng Close / Reopen có <c>Id</c> lớn nhất (bỏ SetDate — R-15-01-13, R-15-08-8). Tham số: <paramref name="logs"/> — dòng NightAuditLog của khách sạn.
    /// Trả về: ngày ⇒ trạng thái. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logs">Dòng nhật ký đóng ngày.</param>
    /// <returns>Trạng thái theo ngày.</returns>
    public static Dictionary<DateTime, RevenueReportDayState> DayStates(IEnumerable<NightAuditLog> logs)
        => logs.Where(x => x.Action is ENightAuditAction.Close or ENightAuditAction.Reopen)
            .GroupBy(x => x.Date.Date)
            .ToDictionary(g => g.Key, g => { var last = g.OrderByDescending(x => x.Id).First(); return new RevenueReportDayState(last.Id, last.Action == ENightAuditAction.Close); });

    /// <summary>Hàm làm gì: MỘT phép xét «Tạm tính» (R-15-01-13, R-15-02-14): X ≥ D, hoặc X &lt; D mà dòng mới nhất là Reopen. Tác dụng phụ: không.</summary>
    /// <param name="day">Ngày X.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <param name="states">Trạng thái ngày.</param>
    /// <returns>true khi Tạm tính.</returns>
    public static bool IsProvisional(DateTime day, DateTime systemDate, IReadOnlyDictionary<DateTime, RevenueReportDayState> states)
        => day.Date >= systemDate.Date || (states.TryGetValue(day.Date, out var state) && state.Reopened);

    /// <summary>Hàm làm gì: ngày X là ngày đã mở lại chưa đóng lại (X &lt; D). Tác dụng phụ: không.</summary>
    /// <param name="day">Ngày X.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <param name="states">Trạng thái ngày.</param>
    /// <returns>true khi đã mở lại chưa đóng lại.</returns>
    public static bool IsReopened(DateTime day, DateTime systemDate, IReadOnlyDictionary<DateTime, RevenueReportDayState> states)
        => day.Date < systemDate.Date && states.TryGetValue(day.Date, out var state) && state.Reopened;

    /// <summary>Hàm làm gì: phòng-đơn thuộc Phòng bán (R-15-01-18, 21): thuê NGÀY, Checkin hoặc Checkout. Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <returns>true khi tính vào Phòng bán.</returns>
    public static bool IsSold(RevenueReportStayRow stay)
        => stay.RentalType == ERentalType.Day && stay.Status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout;

    /// <summary>Hàm làm gì: phòng-đơn thuộc Đã đặt chưa đến (R-15-01-24): thuê NGÀY, Booked (gồm đơn tạm giữ). Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <returns>true khi tính vào Đã đặt chưa đến.</returns>
    public static bool IsBooked(RevenueReportStayRow stay)
        => stay.RentalType == ERentalType.Day && stay.Status == EReservationRoomStatus.Booked;

    /// <summary>Hàm làm gì: phòng-đơn giữ đêm X: date(CheckInTime) ≤ X &lt; date(CheckOutTime) (R-15-01-18, 29 — nhận = trả ⇒ 0 đêm). Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <param name="night">Đêm X.</param>
    /// <returns>true khi giữ đêm X.</returns>
    public static bool Covers(RevenueReportStayRow stay, DateTime night)
        => stay.CheckInTime.Date <= night.Date && night.Date < stay.CheckOutTime.Date;

    /// <summary>
    /// Hàm làm gì: đếm phòng-đêm theo (đêm, loại phòng HIỆN TẠI của phòng-đơn — R-15-01-26) cho các phòng-đơn thoả <paramref name="filter"/> trong [<paramref name="from"/>, <paramref name="to"/>].
    /// Trả về: (đêm, loại phòng) ⇒ số. Tác dụng phụ: không.
    /// </summary>
    /// <param name="stays">Phòng-đơn.</param>
    /// <param name="from">Đêm đầu.</param>
    /// <param name="to">Đêm cuối.</param>
    /// <param name="filter">Điều kiện (vd <see cref="IsSold"/>).</param>
    /// <param name="ct">Token huỷ (kiểm mỗi phòng-đơn).</param>
    /// <returns>Số phòng-đêm.</returns>
    public static Dictionary<(DateTime Night, int RoomTypeId), int> CountNights(IEnumerable<RevenueReportStayRow> stays, DateTime from, DateTime to, Func<RevenueReportStayRow, bool> filter, CancellationToken ct = default)
    {
        var result = new Dictionary<(DateTime, int), int>();
        foreach (var stay in stays.Where(filter))
        {
            ct.ThrowIfCancellationRequested();   // A-131 mục 2: vòng cộng trong bộ nhớ dừng được khi quá 60 giây / huỷ
            var start = stay.CheckInTime.Date < from.Date ? from.Date : stay.CheckInTime.Date;
            var lastNight = stay.CheckOutTime.Date.AddDays(-1);
            var end = lastNight > to.Date ? to.Date : lastNight;
            for (var night = start; night <= end; night = night.AddDays(1))
            {
                var key = (night, stay.RoomTypeId);
                result[key] = result.GetValueOrDefault(key) + 1;
            }
        }

        return result;
    }

    /// <summary>
    /// Hàm làm gì: Phòng khả dụng theo (đêm, loại phòng) (R-15-01-14…17, R-15-03-20): nhóm (a) — X &lt; D, dòng mới nhất là Close và dòng Close đó CÓ dòng lưu ⇒ <c>AvailableRooms</c> (loại thiếu dòng ⇒ 0);
    /// nhóm (b) — còn lại ⇒ <c>TotalRooms</c> của VW-02 (<paramref name="totalRooms"/>, thiếu ⇒ 0). Tác dụng phụ: không.
    /// </summary>
    /// <param name="nights">Các đêm.</param>
    /// <param name="roomTypeIds">Loại phòng tính.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <param name="states">Trạng thái ngày.</param>
    /// <param name="snapshots">Mã dòng Close ⇒ (loại phòng ⇒ AvailableRooms).</param>
    /// <param name="totalRooms">VW-02: (đêm, loại phòng) ⇒ TotalRooms.</param>
    /// <param name="ct">Token huỷ (kiểm mỗi đêm).</param>
    /// <returns>(đêm, loại phòng) ⇒ Phòng khả dụng.</returns>
    public static Dictionary<(DateTime Night, int RoomTypeId), int> Available(
        IEnumerable<DateTime> nights, IReadOnlyCollection<int> roomTypeIds, DateTime systemDate, IReadOnlyDictionary<DateTime, RevenueReportDayState> states,
        IReadOnlyDictionary<int, Dictionary<int, int>> snapshots, IReadOnlyDictionary<(DateTime, int), int> totalRooms, CancellationToken ct = default)
    {
        var result = new Dictionary<(DateTime, int), int>();
        foreach (var night in nights)
        {
            ct.ThrowIfCancellationRequested();
            var snapshot = SnapshotOf(night, systemDate, states, snapshots);
            foreach (var type in roomTypeIds)
                result[(night.Date, type)] = snapshot is not null ? snapshot.GetValueOrDefault(type) : totalRooms.GetValueOrDefault((night.Date, type));
        }

        return result;
    }

    /// <summary>Hàm làm gì: số chốt nhóm (a) của đêm X hoặc <c>null</c> (đêm thuộc nhóm b). Tác dụng phụ: không.</summary>
    /// <param name="night">Đêm X.</param>
    /// <param name="systemDate">D.</param>
    /// <param name="states">Trạng thái ngày.</param>
    /// <param name="snapshots">Số chốt theo dòng Close.</param>
    /// <returns>Số chốt theo loại phòng hoặc <c>null</c>.</returns>
    public static Dictionary<int, int>? SnapshotOf(DateTime night, DateTime systemDate, IReadOnlyDictionary<DateTime, RevenueReportDayState> states, IReadOnlyDictionary<int, Dictionary<int, int>> snapshots)
        => night.Date < systemDate.Date && states.TryGetValue(night.Date, out var state) && state.Closed && snapshots.TryGetValue(state.LatestId, out var rows) && rows.Count > 0 ? rows : null;

    /// <summary>Hàm làm gì: giao dịch thuộc Doanh thu phòng (R-15-02-15): Revenue, KHÔNG phải Giảm giá toàn đơn, mã gán ROOM_DAY / EAL_IN / EAL_OUT (decisions #8). Tác dụng phụ: không.</summary>
    /// <param name="tx">Giao dịch.</param>
    /// <returns>true khi thuộc Doanh thu phòng.</returns>
    public static bool IsRoomRevenue(RevenueReportTxRow tx)
        => IsRoomCharge(tx) && !tx.IsNonLodging;

    /// <summary>Hàm làm gì: giao dịch mang mã tiền phòng (ROOM_DAY / EAL_IN / EAL_OUT), chưa xét loại phòng. Tác dụng phụ: không.</summary>
    /// <param name="tx">Giao dịch.</param>
    /// <returns>true khi là tiền phòng.</returns>
    public static bool IsRoomCharge(RevenueReportTxRow tx)
        => tx.Nature == RevenueReportRules.NatureRevenue && !tx.IsDiscountTrans && tx.BindingCode is not null && RevenueReportRules.RoomRevenueCodes.Contains(tx.BindingCode);

    /// <summary>Hàm làm gì: tiền phòng của loại Không lưu trú — trường riêng, không vào ADR / RevPAR (A-238). Tác dụng phụ: không.</summary>
    /// <param name="rows">Giao dịch.</param>
    /// <returns>Tổng.</returns>
    public static decimal NonLodgingRevenue(IEnumerable<RevenueReportTxRow> rows) => rows.Where(x => x.IsNonLodging).Sum(x => x.Total);

    /// <summary>Hàm làm gì: tổng <c>Total</c> của giao dịch Revenue (không Giảm giá) mang mã gán <paramref name="code"/>. Tác dụng phụ: không.</summary>
    /// <param name="rows">Giao dịch.</param>
    /// <param name="code">Mã gán.</param>
    /// <returns>Tổng.</returns>
    public static decimal SumByBinding(IEnumerable<RevenueReportTxRow> rows, string code)
        => rows.Where(x => x.Nature == RevenueReportRules.NatureRevenue && !x.IsDiscountTrans && x.BindingCode == code && !x.IsNonLodging).Sum(x => x.Total);

    /// <summary>Hàm làm gì: tổng Giảm giá toàn đơn (Revenue + IsDiscountTrans — R-15-02-29). Tác dụng phụ: không.</summary>
    /// <param name="rows">Giao dịch.</param>
    /// <returns>Tổng (thường âm).</returns>
    public static decimal SumDiscount(IEnumerable<RevenueReportTxRow> rows)
        => rows.Where(x => x.Nature == RevenueReportRules.NatureRevenue && x.IsDiscountTrans).Sum(x => x.Total);

    /// <summary>Hàm làm gì: điều kiện gốc «chưa cấu hình ROOM_DAY» (R-15-02-28): chưa gán VÀ kỳ không có giao dịch ROOM_DAY (đủ hai vế). Tác dụng phụ: không.</summary>
    /// <param name="hotelHasRoomDayBinding">Khách sạn hiện đã gán ROOM_DAY.</param>
    /// <param name="rows">Giao dịch của kỳ.</param>
    /// <returns>true khi phải cảnh báo và hiện «-».</returns>
    public static bool RoomDayNotConfigured(bool hotelHasRoomDayBinding, IEnumerable<RevenueReportTxRow> rows)
        => !hotelHasRoomDayBinding && !rows.Any(x => x.BindingCode == RevenueReportRules.RoomDay);

    /// <summary>Hàm làm gì: khoá kỳ — ngày, hoặc ngày đầu tháng khi Theo tháng (R-15-02-12). Tác dụng phụ: không.</summary>
    /// <param name="day">Ngày.</param>
    /// <param name="monthly">Theo tháng.</param>
    /// <returns>Khoá kỳ.</returns>
    public static DateTime PeriodKey(DateTime day, bool monthly) => monthly ? new DateTime(day.Year, day.Month, 1) : day.Date;

    /// <summary>Hàm làm gì: các ngày của khoảng [from, to]. Tác dụng phụ: không.</summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <returns>Danh sách ngày tăng dần.</returns>
    public static List<DateTime> Days(DateTime from, DateTime to)
        => Enumerable.Range(0, Math.Max((to.Date - from.Date).Days + 1, 0)).Select(i => from.Date.AddDays(i)).ToList();

    /// <summary>
    /// Hàm làm gì: chữ ký của một lượt đọc phần ngày D (R-15-02-22): số dòng + từng tổng <c>Total</c> / <c>TotalFirstTax</c> / <c>TotalService</c> / <c>TotalTax</c> theo nhóm (dịch vụ, mã gán, Nature, giảm giá, thuế suất, người ghi).
    /// Hai lượt liền nhau cùng chữ ký ⇒ nhận. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rows">Giao dịch của lượt.</param>
    /// <returns>Chữ ký.</returns>
    public static string Signature(IReadOnlyCollection<RevenueReportTxRow> rows)
        => rows.Count.ToString(CultureInfo.InvariantCulture) + "|" + string.Join(";", rows
            .GroupBy(x => (x.ServiceId, x.BindingCode, x.Nature, x.IsDiscountTrans, x.TaxRate, x.CreatedUser))
            .OrderBy(g => g.Key.ServiceId).ThenBy(g => g.Key.BindingCode, StringComparer.Ordinal).ThenBy(g => g.Key.Nature).ThenBy(g => g.Key.IsDiscountTrans).ThenBy(g => g.Key.TaxRate).ThenBy(g => g.Key.CreatedUser)
            .Select(g => string.Create(CultureInfo.InvariantCulture,
                $"{g.Key.ServiceId}:{g.Key.BindingCode}:{g.Key.Nature}:{g.Key.IsDiscountTrans}:{g.Key.TaxRate}:{g.Key.CreatedUser}:{g.Count()}:{g.Sum(x => x.Total)}:{g.Sum(x => x.TotalFirstTax)}:{g.Sum(x => x.TotalService)}:{g.Sum(x => x.TotalTax)}")));

    /// <summary>Hàm làm gì: phép kiểm cộng (R-15-01-35): <paramref name="rowsSum"/> phải bằng <paramref name="total"/>; khác ⇒ ném REPORT_FAILED. Tác dụng phụ: ném <see cref="RevenueReportException"/>.</summary>
    /// <param name="check">Tên phép kiểm (ghi nhật ký máy chủ).</param>
    /// <param name="rowsSum">Tổng các dòng.</param>
    /// <param name="total">Hàng Tổng.</param>
    public static void EnsureSum(string check, decimal rowsSum, decimal total)
    {
        if (rowsSum != total)
            throw new RevenueReportException(RevenueReportRules.CodeReportFailed, RevenueReportRules.MsgReportFailed, check);
    }
}
