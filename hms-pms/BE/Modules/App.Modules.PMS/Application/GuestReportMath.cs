using System.Globalization;
using System.Text;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Công thức THUẦN của sáu báo cáo khách (PRD §3 — định nghĩa chỉ số theo đề xuất SRS, DEV CHỐT 2): không đọc CSDL, không đồng hồ ⇒ test số liệu + đột biến trực tiếp. Dịch vụ chỉ đọc dữ liệu rồi gọi các hàm ở đây.
/// </summary>
public static class GuestReportMath
{
    /// <summary>Hàm làm gì: làm tròn nửa lên (xa 0) <paramref name="digits"/> chữ số (BR-M15-008). Tham số: giá trị, số chữ số. Trả về: số đã làm tròn. Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị.</param>
    /// <param name="digits">Số chữ số thập phân.</param>
    /// <returns>Số đã làm tròn.</returns>
    public static decimal RoundHalfUp(decimal value, int digits) => Math.Round(value, digits, MidpointRounding.AwayFromZero);

    /// <summary>Hàm làm gì: tỷ lệ % một chữ số = round½↑(tử ÷ mẫu × 100, 1); mẫu 0 ⇒ null («-») (R-15-14-22, R-15-15-17). Tham số: tử, mẫu. Trả về: % hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="numerator">Tử.</param>
    /// <param name="denominator">Mẫu.</param>
    /// <returns>Phần trăm hoặc null.</returns>
    public static decimal? Percent(decimal numerator, decimal denominator) => denominator == 0 ? null : RoundHalfUp(numerator * 100m / denominator, 1);

    /// <summary>Hàm làm gì: trung bình hai chữ số = round½↑(tổng ÷ số phòng-đơn, 2); mẫu 0 ⇒ null (R-15-16-17). Tham số: tổng, mẫu. Trả về: số hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="sum">Tổng.</param>
    /// <param name="count">Mẫu.</param>
    /// <returns>Trung bình hoặc null.</returns>
    public static decimal? Average(decimal sum, decimal count) => count == 0 ? null : RoundHalfUp(sum / count, 2);

    /// <summary>
    /// Hàm làm gì: dòng khách có ở phòng-đơn trong kỳ không (R-15-14-11): date(giờ vào riêng) ≤ Đến VÀ date(giờ rời riêng ?? giờ trả của phòng-đơn) ≥ Từ — khách đã gỡ trước Từ không tính.
    /// Tham số: giờ vào / rời của khách, giờ trả của phòng-đơn, kỳ. Trả về: true khi tính. Tác dụng phụ: không.
    /// </summary>
    /// <param name="guestIn">Giờ vào riêng của khách.</param>
    /// <param name="guestOut">Giờ rời riêng (trống = còn ở).</param>
    /// <param name="stayOut">Giờ trả của phòng-đơn.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <returns>true khi dòng khách thuộc kỳ.</returns>
    public static bool GuestInRange(DateTime guestIn, DateTime? guestOut, DateTime stayOut, DateTime from, DateTime to)
        => guestIn.Date <= to.Date && (guestOut ?? stayOut).Date >= from.Date;

    /// <summary>Hàm làm gì: phòng-đơn lưu trú trong kỳ của F-15-14 (R-15-14-10): Checkin / Checkout, date(nhận) ≤ Đến, date(trả) ≥ Từ (trả đúng Từ vẫn vào). Tác dụng phụ: không.</summary>
    /// <param name="status">Trạng thái.</param>
    /// <param name="checkIn">Giờ nhận.</param>
    /// <param name="checkOut">Giờ trả.</param>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <returns>true khi thuộc tập.</returns>
    public static bool IsStayInRange(EReservationRoomStatus status, DateTime checkIn, DateTime checkOut, DateTime from, DateTime to)
        => status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout && checkIn.Date <= to.Date && checkOut.Date >= from.Date;

    /// <summary>Hàm làm gì: số đêm theo lịch của MỘT phòng-đơn (R-15-16-12, R-15-19-17): thuê giờ 0; thuê ngày max(0, date(trả) − date(nhận)). Tác dụng phụ: không.</summary>
    /// <param name="rental">Thuê ngày / giờ.</param>
    /// <param name="checkIn">Giờ nhận.</param>
    /// <param name="checkOut">Giờ trả.</param>
    /// <returns>Số đêm.</returns>
    public static int Nights(ERentalType rental, DateTime checkIn, DateTime checkOut)
        => rental == ERentalType.Hour ? 0 : Math.Max(0, (checkOut.Date - checkIn.Date).Days);

    /// <summary>
    /// Hàm làm gì: dựng bảng + khối tổng hợp của F-15-14 (R-15-14-17…23) từ thuộc tính của từng khách KHÁC NHAU. Khách ẩn danh ⇒ MỘT dòng «Đã ẩn danh hoá» (không chia); không hạng ⇒ «Chưa phân hạng»;
    /// trong nước theo cờ IsMainCurrency; sắp Số khách ↓ rồi tên ↑, hai dòng đặc biệt cuối. Tham số: khách, tra quốc tịch, tra hạng, cách xem. Trả về: (dòng, hàng Tổng, khối tổng hợp). Tác dụng phụ: không.
    /// </summary>
    /// <param name="guests">(NationalityId, GuestClassId, IsAnonymized) của mỗi khách khác nhau.</param>
    /// <param name="nationalities">Quốc tịch: Id ⇒ (tên, trong nước).</param>
    /// <param name="classes">Hạng: Id ⇒ (tên, nổi bật).</param>
    /// <param name="viewMode">0 Theo quốc tịch · 1 Theo hạng khách.</param>
    /// <param name="staysWithoutGuest">Phòng-đơn lưu trú chưa gán khách.</param>
    /// <returns>Dòng, hàng Tổng, khối tổng hợp.</returns>
    public static (List<GuestReportGuestRowDTO> Rows, GuestReportGuestRowDTO Total, GuestReportGuestSummaryDTO Summary) GuestRows(
        IReadOnlyCollection<(int NationalityId, int? GuestClassId, bool IsAnonymized)> guests,
        IReadOnlyDictionary<int, (string Name, bool Domestic)> nationalities,
        IReadOnlyDictionary<int, (string Name, bool Highlighted)> classes,
        int viewMode,
        int staysWithoutGuest)
    {
        var named = guests.Where(x => !x.IsAnonymized).ToList();
        var anonymized = guests.Count - named.Count;
        var domestic = named.Count(x => nationalities.TryGetValue(x.NationalityId, out var n) && n.Domestic);
        var summary = new GuestReportGuestSummaryDTO
        {
            Domestic = domestic, Foreign = named.Count - domestic, Anonymized = anonymized, TotalGuests = guests.Count, StaysWithoutGuest = staysWithoutGuest,
        };

        List<GuestReportGuestRowDTO> rows;
        GuestReportGuestRowDTO? unclassified = null;
        if (viewMode == 0)
        {
            rows = named.GroupBy(x => x.NationalityId).Select(g =>
            {
                var known = nationalities.TryGetValue(g.Key, out var n);
                return new GuestReportGuestRowDTO { Id = g.Key, Label = known ? n.Name : g.Key.ToString(CultureInfo.InvariantCulture), IsDomestic = known && n.Domestic, Guests = g.Count() };
            }).ToList();
        }
        else
        {
            rows = named.Where(x => x.GuestClassId is not null).GroupBy(x => x.GuestClassId!.Value).Select(g =>
            {
                var known = classes.TryGetValue(g.Key, out var c);
                return new GuestReportGuestRowDTO { Id = g.Key, Label = known ? c.Name : g.Key.ToString(CultureInfo.InvariantCulture), IsHighlighted = known && c.Highlighted, Guests = g.Count() };
            }).ToList();
            var none = named.Count(x => x.GuestClassId is null);
            if (none > 0)
                unclassified = new GuestReportGuestRowDTO { Label = GuestReportRules.LabelUnclassified, Guests = none };
        }

        rows = rows.OrderByDescending(x => x.Guests).ThenBy(x => x.Label, StringComparer.InvariantCultureIgnoreCase).ToList();
        if (unclassified is not null)
            rows.Add(unclassified);
        if (anonymized > 0)
            rows.Add(new GuestReportGuestRowDTO { Label = GuestReportRules.LabelAnonymized, Guests = anonymized });
        foreach (var row in rows)
            row.SharePercent = Percent(row.Guests, guests.Count);
        var total = new GuestReportGuestRowDTO { Label = GuestReportRules.LabelTotal, Guests = rows.Sum(x => x.Guests), SharePercent = guests.Count == 0 ? null : 100.0m };
        if (total.Guests != summary.TotalGuests)
            throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "SumRows=TotalGuests");   // R-15-14-23
        return (rows, total, summary);
    }

    /// <summary>
    /// Hàm làm gì: cộng MỘT phòng-đơn vào dòng của F-15-15 (R-15-15-11): Đã đặt +1 với mọi trạng thái 0…4 (Booked gồm tạm giữ — OQ-M15-059); Huỷ khi Cancel; Không đến khi NoShow. Trạng thái ngoài năm giá trị không đếm (CR-11).
    /// Tham số: dòng, trạng thái. Trả về: không. Tác dụng phụ: sửa <paramref name="row"/>.
    /// </summary>
    /// <param name="row">Dòng.</param>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    public static void CountStay(GuestReportCancelRowDTO row, EReservationRoomStatus status)
    {
        if (status is not (EReservationRoomStatus.NoShow or EReservationRoomStatus.Booked or EReservationRoomStatus.Cancel or EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout))
            return;
        row.Booked++;
        if (status == EReservationRoomStatus.Cancel)
            row.Cancelled++;
        else if (status == EReservationRoomStatus.NoShow)
            row.NoShow++;
    }

    /// <summary>Hàm làm gì: ba tỷ lệ của một dòng F-15-15 từ các số nguyên (R-15-15-17). Tham số: dòng. Trả về: không. Tác dụng phụ: sửa dòng.</summary>
    /// <param name="row">Dòng.</param>
    public static void CancelRates(GuestReportCancelRowDTO row)
    {
        row.CancelPercent = Percent(row.Cancelled, row.Booked);
        row.NoShowPercent = Percent(row.NoShow, row.Booked);
        row.CancelNoShowPercent = Percent(row.Cancelled + row.NoShow, row.Booked);
    }

    /// <summary>
    /// Hàm làm gì: hàng Tổng F-15-15 = TỔNG tử ÷ TỔNG mẫu (không trung bình tỷ lệ); Phí huỷ null khi chưa cấu hình (R-15-15-17, 20, 24). Tham số: dòng, cờ chưa cấu hình. Trả về: hàng Tổng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rows">Mọi dòng.</param>
    /// <param name="feeNotConfigured">Chưa cấu hình CANCEL_FEE.</param>
    /// <returns>Hàng Tổng.</returns>
    public static GuestReportCancelRowDTO CancelTotal(IReadOnlyCollection<GuestReportCancelRowDTO> rows, bool feeNotConfigured)
    {
        var total = new GuestReportCancelRowDTO
        {
            Label = GuestReportRules.LabelTotal, Booked = rows.Sum(x => x.Booked), Cancelled = rows.Sum(x => x.Cancelled), NoShow = rows.Sum(x => x.NoShow),
            CancelFee = feeNotConfigured ? null : rows.Sum(x => x.CancelFee ?? 0m),
        };
        CancelRates(total);
        return total;
    }

    /// <summary>
    /// Hàm làm gì: dựng dòng F-15-16 theo loại phòng (R-15-16-12…17): Số phòng-đơn, Tổng số đêm, Tổng số khách, hai trung bình; sắp Số phòng-đơn ↓ rồi tên ↑; hàng Tổng = tổng ÷ tổng.
    /// Tham số: phòng-đơn (loại, số đêm, số khách), tên loại phòng. Trả về: (dòng, hàng Tổng). Tác dụng phụ: không.
    /// </summary>
    /// <param name="stays">(RoomTypeId, Nights, Guests) của mỗi phòng-đơn.</param>
    /// <param name="typeNames">Tên loại phòng.</param>
    /// <returns>Dòng và hàng Tổng.</returns>
    public static (List<GuestReportStayRowDTO> Rows, GuestReportStayRowDTO Total) StayRows(IEnumerable<(int RoomTypeId, int Nights, int Guests)> stays, IReadOnlyDictionary<int, string> typeNames)
    {
        var rows = stays.GroupBy(x => x.RoomTypeId).Select(g => new GuestReportStayRowDTO
        {
            Id = g.Key, Label = typeNames.GetValueOrDefault(g.Key) ?? g.Key.ToString(CultureInfo.InvariantCulture), Stays = g.Count(), Nights = g.Sum(x => x.Nights), Guests = g.Sum(x => x.Guests),
        }).OrderByDescending(x => x.Stays).ThenBy(x => x.Label, StringComparer.Ordinal).ToList();
        foreach (var row in rows)
        {
            row.AverageNights = Average(row.Nights, row.Stays);
            row.AverageGuests = Average(row.Guests, row.Stays);
        }

        var total = new GuestReportStayRowDTO { Label = GuestReportRules.LabelTotal, Stays = rows.Sum(x => x.Stays), Nights = rows.Sum(x => x.Nights), Guests = rows.Sum(x => x.Guests) };
        total.AverageNights = Average(total.Nights, total.Stays);
        total.AverageGuests = Average(total.Guests, total.Stays);
        return (rows, total);
    }

    /// <summary>
    /// Hàm làm gì: bảng tổng theo hình thức thanh toán (R-15-18-23…25): mỗi ServiceId một dòng; Thanh toán / Đặt cọc / Hoàn tiền / Ghi công nợ = SỐ ĐỐI của Σ Total theo PaymentKind; Thực thu = ba cột đầu (không Ghi công nợ).
    /// Tham số: giao dịch Payment (đã lọc), tên dịch vụ. Trả về: (dòng, Tổng cộng). Tác dụng phụ: không.
    /// </summary>
    /// <param name="txs">Giao dịch.</param>
    /// <param name="serviceNames">Tên hình thức.</param>
    /// <returns>Dòng và hàng Tổng cộng.</returns>
    public static (List<GuestReportPaymentMethodRowDTO> Rows, GuestReportPaymentMethodRowDTO Total) MethodRows(IEnumerable<GuestReportTxRow> txs, IReadOnlyDictionary<int, string> serviceNames)
    {
        var rows = txs.GroupBy(x => (x.ServiceId, x.IsCash)).Select(g =>
        {
            var row = new GuestReportPaymentMethodRowDTO
            {
                ServiceId = g.Key.ServiceId, ServiceName = serviceNames.GetValueOrDefault(g.Key.ServiceId) ?? g.Key.ServiceId.ToString(CultureInfo.InvariantCulture), IsCash = g.Key.IsCash,
                Payment = -g.Where(x => (x.PaymentKind ?? GuestReportRules.KindPayment) == GuestReportRules.KindPayment).Sum(x => x.Total),
                Deposit = -g.Where(x => x.PaymentKind == GuestReportRules.KindDeposit).Sum(x => x.Total),
                Refund = -g.Where(x => x.PaymentKind == GuestReportRules.KindRefund).Sum(x => x.Total),
                Receivable = -g.Where(x => x.PaymentKind == GuestReportRules.KindReceivable).Sum(x => x.Total),
            };
            row.NetReceived = row.Payment + row.Deposit + row.Refund;
            return row;
        }).OrderBy(x => x.ServiceName, StringComparer.Ordinal).ThenBy(x => x.IsCash).ToList();
        var total = new GuestReportPaymentMethodRowDTO
        {
            ServiceName = "Tổng cộng", Payment = rows.Sum(x => x.Payment), Deposit = rows.Sum(x => x.Deposit), Refund = rows.Sum(x => x.Refund), Receivable = rows.Sum(x => x.Receivable),
            NetReceived = rows.Sum(x => x.NetReceived),
        };
        return (rows, total);
    }

    /// <summary>
    /// Hàm làm gì: bảng tiền mặt theo ca (R-15-18-26, 27): CHỈ IsCash; mỗi giao dịch vào ca và dấu của chính nó — Thu = Σ |Total| của Total &lt; 0, Chi = Σ Total của Total &gt; 0; nhóm HasRealCash = 0 ⇒ dòng riêng
    /// «Sửa sổ không có tiền thật» của ca; Thực thu tiền mặt = Thu − Chi. Sắp: ca tăng dần, «Không gắn ca» cuối. Tham số: giao dịch Payment KHÔNG lọc trang. Trả về: (dòng, Tổng cộng). Tác dụng phụ: không.
    /// </summary>
    /// <param name="txs">Giao dịch.</param>
    /// <returns>Dòng và hàng Tổng cộng.</returns>
    public static (List<GuestReportShiftRowDTO> Rows, GuestReportShiftRowDTO Total) ShiftRows(IEnumerable<GuestReportTxRow> txs)
    {
        var rows = txs.Where(x => x.IsCash && x.ReferentType != FolioRules.ReferentSplit).GroupBy(x => (x.ShiftId, NoRealCash: !x.HasRealCash)).Select(g =>
        {
            var cashIn = -g.Where(x => x.Total < 0).Sum(x => x.Total);
            var cashOut = g.Where(x => x.Total > 0).Sum(x => x.Total);
            var label = g.Key.ShiftId is { } id ? id.ToString(CultureInfo.InvariantCulture) : GuestReportRules.LabelNoShift;
            return new GuestReportShiftRowDTO
            {
                ShiftId = g.Key.ShiftId, NoRealCash = g.Key.NoRealCash, Label = g.Key.NoRealCash ? $"{label} — {GuestReportRules.LabelNoRealCash}" : label, CashIn = cashIn, CashOut = cashOut, NetCash = cashIn - cashOut,
            };
        }).OrderBy(x => x.ShiftId is null).ThenBy(x => x.ShiftId).ThenBy(x => x.NoRealCash).ToList();
        var total = new GuestReportShiftRowDTO { Label = "Tổng cộng", CashIn = rows.Sum(x => x.CashIn), CashOut = rows.Sum(x => x.CashOut), NetCash = rows.Sum(x => x.NetCash) };
        return (rows, total);
    }

    /// <summary>
    /// Hàm làm gì: nhóm của MỘT giao dịch theo R-15-19-20, 27: Revenue ⇒ Giảm giá toàn đơn (IsDiscountTrans) · Tiền phòng (ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT) · Dịch vụ khác; Payment ⇒ nhãn PaymentKind.
    /// Tham số: các cột của giao dịch. Trả về: tên nhóm. Tác dụng phụ: không.
    /// </summary>
    /// <param name="nature">Nature.</param>
    /// <param name="bindingCode">Mã gán đã chép.</param>
    /// <param name="isDiscount">Giảm giá toàn đơn.</param>
    /// <param name="paymentKind">PaymentKind.</param>
    /// <returns>Nhóm.</returns>
    public static string OrderGroup(byte nature, string? bindingCode, bool isDiscount, byte? paymentKind)
    {
        if (nature == GuestReportRules.NaturePayment)
            return GuestReportRules.PaymentKindLabel(paymentKind);
        if (isDiscount)
            return "Giảm giá toàn đơn";
        return bindingCode is not null && GuestReportRules.RoomChargeCodes.Contains(bindingCode) ? "Tiền phòng" : "Dịch vụ khác";
    }

    /// <summary>
    /// Hàm làm gì: cột tiền CẢ ĐỜI của một đơn (R-15-19-19…21): Tiền phòng · Dịch vụ khác · Giảm giá toàn đơn · Tổng cộng (= Σ Revenue) · Đã thanh toán = −Σ Payment kind 0, 1, 2 · Ghi công nợ = −Σ kind 3 ·
    /// Còn lại = Tổng cộng − Đã thanh toán. KHÔNG lọc trang (cặp huỷ tự triệt tiêu). Tham số: dòng đơn, giao dịch của đơn. Trả về: không. Tác dụng phụ: sửa <paramref name="row"/>.
    /// </summary>
    /// <param name="row">Dòng đơn.</param>
    /// <param name="txs">Giao dịch của đơn.</param>
    public static void OrderMoney(GuestReportOrderRowDTO row, IEnumerable<GuestReportTxRow> txs)
    {
        decimal room = 0, other = 0, discount = 0, paid = 0, receivable = 0;
        var any = false;
        foreach (var tx in txs)
        {
            any = true;
            switch (OrderGroup(tx.Nature, tx.BindingCode, tx.IsDiscountTrans, tx.PaymentKind))
            {
                case "Tiền phòng": room += tx.Total; break;
                case "Giảm giá toàn đơn": discount += tx.Total; break;
                case "Dịch vụ khác": other += tx.Total; break;
                case "Ghi công nợ": receivable -= tx.Total; break;
                default: paid -= tx.Total; break;   // Thanh toán / Đặt cọc / Hoàn tiền
            }
        }

        row.RoomCharge = room;
        row.OtherServices = other;
        row.ServiceAmount = room + other;
        row.Discount = discount;
        row.Total = room + other + discount;
        row.Paid = paid;
        row.Receivable = receivable;
        row.Remaining = row.Total - paid;
        row.HasTransactions = any;
    }

    /// <summary>
    /// Hàm làm gì: cột phòng của một đơn (R-15-19-16, 17) từ phòng-đơn Booked / Checkin / Checkout: mã phòng tăng dần nối «, » + «Chưa xếp N»; ngày nhận sớm nhất; ngày trả muộn nhất; Σ số đêm. Không có phòng-đơn ⇒ «-».
    /// Tham số: dòng đơn, phòng-đơn, mã phòng. Trả về: không. Tác dụng phụ: sửa <paramref name="row"/>.
    /// </summary>
    /// <param name="row">Dòng đơn.</param>
    /// <param name="stays">Phòng-đơn của đơn (mọi trạng thái — hàm tự lọc).</param>
    /// <param name="roomCodes">Mã phòng theo Id.</param>
    public static void OrderRooms(GuestReportOrderRowDTO row, IEnumerable<GuestReportStayRow> stays, IReadOnlyDictionary<int, string> roomCodes)
    {
        var set = stays.Where(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout).ToList();
        if (set.Count == 0)
        {
            row.RoomCodes = "-";
            row.CheckIn = row.CheckOut = null;
            row.Nights = null;
            return;
        }

        var codes = set.Where(x => x.RoomId is not null).Select(x => roomCodes.GetValueOrDefault(x.RoomId!.Value) ?? string.Empty).Where(x => x.Length > 0).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
        var unassigned = set.Count(x => x.RoomId is null);
        if (unassigned > 0)
            codes.Add($"Chưa xếp {unassigned}");
        row.RoomCodes = codes.Count == 0 ? "-" : string.Join(", ", codes);
        row.CheckIn = set.Min(x => x.CheckInTime);
        row.CheckOut = set.Max(x => x.CheckOutTime);
        row.Nights = set.Sum(x => Nights(x.RentalType, x.CheckInTime, x.CheckOutTime));
    }

    /// <summary>
    /// Hàm làm gì: hàng Tổng F-15-19 (R-15-19-28): số đơn, Σ số đêm, Σ mọi cột tiền giữ dấu; kiểm Tổng cộng = Tiền phòng + Dịch vụ khác + Giảm giá và Còn lại = Tổng cộng − Đã thanh toán (sai ⇒ REPORT_FAILED).
    /// Tham số: mọi dòng đơn. Trả về: hàng Tổng. Tác dụng phụ: ném khi phép kiểm sai.
    /// </summary>
    /// <param name="rows">Mọi đơn khớp bộ lọc.</param>
    /// <returns>Hàng Tổng.</returns>
    public static GuestReportOrderRowDTO OrderTotal(IReadOnlyCollection<GuestReportOrderRowDTO> rows)
    {
        var total = new GuestReportOrderRowDTO
        {
            BookingReference = GuestReportRules.LabelTotal, RoomCodes = string.Empty, Count = rows.Count, Nights = rows.Sum(x => x.Nights ?? 0),
            RoomCharge = rows.Sum(x => x.RoomCharge), OtherServices = rows.Sum(x => x.OtherServices), ServiceAmount = rows.Sum(x => x.ServiceAmount), Discount = rows.Sum(x => x.Discount), Total = rows.Sum(x => x.Total),
            Paid = rows.Sum(x => x.Paid), Receivable = rows.Sum(x => x.Receivable), Remaining = rows.Sum(x => x.Remaining), PartnerDebtRemaining = rows.Sum(x => x.PartnerDebtRemaining),
        };
        if (total.Total != total.RoomCharge + total.OtherServices + total.Discount || total.Remaining != total.Total - total.Paid)
            throw new GuestReportException(GuestReportRules.CodeReportFailed, GuestReportRules.MsgReportFailed, "OrderTotal");
        return total;
    }

    /// <summary>Hàm làm gì: chuỗi so khớp không phân biệt hoa thường và DẤU (gồm «đ») — ô tìm số phòng (R-15-17-9, R-15-19-9). Tham số: chuỗi. Trả về: chuỗi đã gấp. Tác dụng phụ: không.</summary>
    /// <param name="text">Chuỗi.</param>
    /// <returns>Chuỗi đã gấp.</returns>
    public static string Fold(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        var normalized = text.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c switch { 'đ' => 'd', 'Đ' => 'D', _ => c });
        }

        return builder.ToString().Normalize(NormalizationForm.FormC).ToUpperInvariant();
    }

    /// <summary>Hàm làm gì: chữ ký một lượt đọc của phần ngày D (OQ-M15-056): số dòng + các tổng tiền — hai lượt liền nhau cùng chữ ký ⇒ ổn định. Tham số: các số. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="parts">Số dòng và các tổng.</param>
    /// <returns>Chữ ký.</returns>
    public static string Signature(params decimal[] parts) => string.Join("|", parts.Select(x => x.ToString(CultureInfo.InvariantCulture)));
}
