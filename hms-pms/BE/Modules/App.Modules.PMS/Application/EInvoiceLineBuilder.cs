using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng dòng hoá đơn THUẦN (không chạm CSDL — kiểm được bằng test hàm): mỗi giao dịch một dòng (R-09-01-11), gộp dòng (R-09-01-32), tổng hợp thuế (R-09-01-17), tách nhóm theo trần (R-09-01-10).
/// Tiền chia ngược bằng <see cref="EInvoiceMath.Split"/>; tổng dòng luôn bằng tổng <c>Total</c> nguồn (INV-23).
/// </summary>
public static class EInvoiceLineBuilder
{
    private const int DescriptionMax = 500;
    private const int UnitMax = 50;
    private const int ItemCodeMax = 50;
    private const byte BillTypeProducts = 1;
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>
    /// Hàm làm gì: dựng dòng từ giao dịch nguồn ĐÃ tra loại thuế suất. Tham số: <paramref name="rows"/> — giao dịch Revenue hiệu lực của các bill; <paramref name="merge"/> — bật gộp dòng.
    /// Trả về: dòng theo thứ tự (ReservationId, Folio sổ quỹ chung trước, Page, DateSystem, mã giao dịch), <c>LineNo</c> từ 1. Tác dụng phụ: không. Dòng có loại thuế null bị bỏ (dịch vụ đã chặn MUC_THUE_CHUA_ANH_XA trước).
    /// </summary>
    /// <param name="rows">Giao dịch nguồn.</param>
    /// <param name="merge">Gộp dòng.</param>
    /// <param name="groupRoom">Gom tiền phòng theo đêm liền nhau (độc lập với Gộp dòng).</param>
    /// <returns>Dòng đã dựng.</returns>
    public static List<EInvoiceBuiltLine> Build(IEnumerable<EInvoiceSourceRow> rows, bool merge, bool groupRoom = false)
    {
        var ordered = rows.Where(x => x.TaxRateType is not null).OrderBy(SortKey).ToList();
        var runs = groupRoom ? RoomRuns(ordered) : [];
        var lines = new List<EInvoiceBuiltLine>();
        var groups = new Dictionary<(int ServiceId, string ServiceName, decimal UnitPrice, ETaxRateType TaxRateType), EInvoiceBuiltLine>();
        var groupRows = new Dictionary<EInvoiceBuiltLine, List<EInvoiceSourceRow>>();
        foreach (var row in ordered)
        {
            if (runs.TryGetValue(row.TransactionId, out var run))
            {
                if (run[0].TransactionId == row.TransactionId)
                    lines.Add(RoomLine(run));
                continue;
            }
            var (before, tax) = EInvoiceMath.Split(row.Total, row.TaxRate);
            if (merge && row.Total > 0 && row.BillType != BillTypeProducts)
            {
                var key = (row.ServiceId, row.ServiceName, EInvoiceMath.UnitPrice(before, row.Quantity), row.TaxRateType!.Value);
                if (!groups.TryGetValue(key, out var group))
                {
                    group = NewLine(row, before, tax);
                    group.TransactionId = null;
                    group.IsDiscountLine = false;
                    group.Quantity = 0;
                    group.AmountBeforeTax = 0;
                    group.TaxAmount = 0;
                    groups[key] = group;
                    groupRows[group] = [];
                    lines.Add(group);
                }
                group.Quantity += row.Quantity;
                group.AmountBeforeTax += before;
                group.TaxAmount += tax;
                group.Sources.Add(new EInvoiceBuiltSource(row.TransactionId, row.Quantity, before, tax));
                groupRows[group].Add(row);
                continue;
            }
            lines.Add(NewLine(row, before, tax));
        }

        foreach (var (line, members) in groupRows)
        {
            line.UnitPrice = EInvoiceMath.UnitPrice(line.AmountBeforeTax, line.Quantity);
            line.Description = Cut(MergedDescription(members, line.Unit), DescriptionMax);
        }
        for (var i = 0; i < lines.Count; i++)
            lines[i].LineNo = i + 1;
        return lines;
    }

    /// <summary>Hàm làm gì: tổng hợp thuế theo loại (R-09-01-17). Tham số: <paramref name="lines"/>. Trả về: (loại, tổng trước thuế, tổng thuế) theo loại tăng dần. Tác dụng phụ: không.</summary>
    /// <param name="lines">Dòng.</param>
    /// <returns>Tổng hợp.</returns>
    public static List<(ETaxRateType TaxRateType, decimal BeforeTax, decimal Tax)> Summarize(IEnumerable<EInvoiceBuiltLine> lines)
        => lines.GroupBy(x => x.TaxRateType).OrderBy(x => x.Key)
            .Select(g => (g.Key, g.Sum(x => x.AmountBeforeTax), g.Sum(x => x.TaxAmount))).ToList();

    /// <summary>
    /// Hàm làm gì: tách bill thành nhóm theo trần (R-09-01-10): sắp bill (đơn, Folio sổ quỹ chung trước, trang), thêm bill vào nhóm hiện tại khi số dòng (dựng lại theo <paramref name="merge"/>) và số đơn khác nhau vẫn không vượt trần, ngược lại mở nhóm mới.
    /// Tham số: <paramref name="rows"/> — mọi giao dịch nguồn; <paramref name="merge"/>; <paramref name="maxLines"/>; <paramref name="maxOrders"/>. Trả về: (nhóm bill, bill một mình vượt trần dòng + số dòng của nó). Tác dụng phụ: không.
    /// </summary>
    /// <param name="rows">Giao dịch nguồn.</param>
    /// <param name="merge">Gộp dòng.</param>
    /// <param name="maxLines">Trần dòng.</param>
    /// <param name="maxOrders">Trần đơn.</param>
    /// <param name="groupRoom">Gom tiền phòng.</param>
    /// <returns>Nhóm bill hoặc bill không tách được.</returns>
    public static (List<List<EInvoiceBillKey>> Groups, (EInvoiceBillKey Bill, int Lines)? Oversized) SplitByLimit(IReadOnlyList<EInvoiceSourceRow> rows, bool merge, int maxLines, int maxOrders, bool groupRoom = false)
    {
        var bills = rows.Select(x => x.Bill).Distinct().OrderBy(x => x.ReservationId).ThenBy(x => x.FolioReservationRoomId.HasValue).ThenBy(x => x.FolioReservationRoomId).ThenBy(x => x.Page).ToList();
        var byBill = rows.GroupBy(x => x.Bill).ToDictionary(x => x.Key, x => x.ToList());
        var groups = new List<List<EInvoiceBillKey>>();
        var current = new List<EInvoiceBillKey>();
        foreach (var bill in bills)
        {
            var alone = Build(byBill[bill], merge, groupRoom).Count;
            if (alone > maxLines)
                return (groups, (bill, alone));
            var candidate = current.Append(bill).ToList();
            var lineCount = Build(candidate.SelectMany(x => byBill[x]), merge, groupRoom).Count;
            var orderCount = candidate.Select(x => x.ReservationId).Distinct().Count();
            if (current.Count > 0 && (lineCount > maxLines || orderCount > maxOrders))
            {
                groups.Add(current);
                current = [bill];
            }
            else
            {
                current = candidate;
            }
        }
        if (current.Count > 0)
            groups.Add(current);
        return (groups, null);
    }

    /// <summary>Hàm làm gì: đếm mã số thuế có đúng 10 hoặc 13 chữ số không (bỏ khoảng trắng / gạch nối — R-09-01-25). Tham số: <paramref name="taxCode"/>. Trả về: true khi trống hoặc đúng định dạng. Tác dụng phụ: không.</summary>
    /// <param name="taxCode">Mã số thuế.</param>
    /// <returns>Đúng định dạng.</returns>
    public static bool IsTaxCodeFormatOk(string? taxCode)
    {
        if (string.IsNullOrWhiteSpace(taxCode))
            return true;
        var digits = taxCode.Where(c => c != ' ' && c != '-').ToList();
        return digits.All(char.IsDigit) && (digits.Count == 10 || digits.Count == 13);
    }

    /// <summary>Tạo một dòng hoá đơn từ một dòng nguồn với tiền trước thuế và tiền thuế đã tính.</summary>
    private static EInvoiceBuiltLine NewLine(EInvoiceSourceRow row, decimal before, decimal tax) => new()
    {
        Description = Cut(Describe(row), DescriptionMax),
        ItemCode = string.IsNullOrWhiteSpace(row.ServiceCode) ? null : Cut(row.ServiceCode.Trim(), ItemCodeMax),
        Unit = Cut(string.IsNullOrWhiteSpace(row.UnitName) ? EInvoiceRules.DefaultUnit : row.UnitName.Trim(), UnitMax),
        Quantity = row.Quantity,
        UnitPrice = EInvoiceMath.UnitPrice(before, row.Quantity),
        AmountBeforeTax = before,
        TaxRateType = row.TaxRateType!.Value,
        TaxAmount = tax,
        TransactionId = row.TransactionId,
        IsDiscountLine = row.IsDiscountTrans,
        Bill = row.Bill,
    };

    /// <summary>Diễn giải của một dòng nguồn khi không gộp.</summary>
    private static string Describe(EInvoiceSourceRow row)
    {
        if (row.BillType == BillTypeProducts && row.Products.Count > 0)
            return string.Join("; ", row.Products.Select(p => $"{row.ServiceName}: {p}"));
        var text = row.ServiceName;
        if (row.RoomId is not null && !string.IsNullOrWhiteSpace(row.RoomCode))
            text += $" - Phòng {row.RoomCode}";
        return text + $" - {row.DateSystem:dd/MM/yyyy}";
    }

    /// <summary>Diễn giải của dòng gộp từ nhiều dòng nguồn cùng mặt hàng.</summary>
    private static string MergedDescription(List<EInvoiceSourceRow> members, string unit)
    {
        var name = members[0].ServiceName;
        var total = members.Sum(x => x.Quantity);
        var rooms = members.Where(x => x.RoomId is not null).Select(x => x.RoomId).Distinct().Count();
        if (rooms == 0)
            return $"{name} - {total.ToString("0.###", Vi)} {unit}";
        var perRoom = Math.Round(total / rooms, 3, MidpointRounding.AwayFromZero);
        return $"{name} - {rooms} phòng × {perRoom.ToString("0.###", Vi)} {unit}";
    }

    /// <summary>
    /// Gom đêm (quyết định #37): dòng tiền phòng theo ngày (<c>ROOM_DAY</c> gốc, một đêm, dương, không chiết khấu) cùng đơn, phòng, dịch vụ, số tiền một đêm và thuế suất, các ngày LIỀN nhau thành một chuỗi.
    /// Ngày của đêm = ngày hệ thống của giao dịch (Transaction không lưu ngày đêm riêng). Trả về: mã giao dịch → chuỗi của nó (chuỗi xếp theo ngày).
    /// </summary>
    private static Dictionary<int, List<EInvoiceSourceRow>> RoomRuns(IReadOnlyList<EInvoiceSourceRow> rows)
    {
        var result = new Dictionary<int, List<EInvoiceSourceRow>>();
        var candidates = rows.Where(x => x.BindingCode == FolioRules.BindingRoomDay && !x.IsCorrection && x.RoomId is not null && x.Total > 0 && x.Quantity == 1 && !x.IsDiscountTrans && x.BillType != BillTypeProducts);
        foreach (var group in candidates.GroupBy(x => (x.Bill.ReservationId, x.RoomId, x.ServiceId, x.Total, x.TaxRate, x.TaxRateType)))
        {
            var open = new List<List<EInvoiceSourceRow>>();
            foreach (var row in group.OrderBy(x => x.DateSystem.Date).ThenBy(x => x.TransactionId))
            {
                var run = open.FirstOrDefault(x => x[^1].DateSystem.Date == row.DateSystem.Date.AddDays(-1));
                if (run is null)
                    open.Add(run = []);
                run.Add(row);
                result[row.TransactionId] = run;
            }
        }
        return result;
    }

    /// <summary>Một dòng tiền phòng gom: «Tiền phòng {phòng} từ ngày … đến ngày …(đêm cuối + 1)», ĐVT đêm; dòng một đêm giữ mã giao dịch.</summary>
    private static EInvoiceBuiltLine RoomLine(IReadOnlyList<EInvoiceSourceRow> run)
    {
        var first = run[0];
        var parts = run.Select(x => (Row: x, Money: EInvoiceMath.Split(x.Total, x.TaxRate))).ToList();
        var before = parts.Sum(x => x.Money.BeforeTax);
        var tax = parts.Sum(x => x.Money.Tax);
        var line = NewLine(first, before, tax);
        line.Description = Cut(EInvoiceRules.MsgRoomNights(first.RoomCode, first.DateSystem.Date, run[^1].DateSystem.Date.AddDays(1)), DescriptionMax);
        line.Unit = EInvoiceRules.RoomNightUnit;
        line.Quantity = run.Count;
        line.UnitPrice = EInvoiceMath.UnitPrice(before, run.Count);
        if (run.Count > 1)
        {
            line.TransactionId = null;
            line.IsDiscountLine = false;
            line.Sources.AddRange(parts.Select(x => new EInvoiceBuiltSource(x.Row.TransactionId, x.Row.Quantity, x.Money.BeforeTax, x.Money.Tax)));
        }
        return line;
    }

    /// <summary>Khoá sắp xếp ổn định cho dòng nguồn (nhóm, loại, ngày, Id).</summary>
    private static (int, bool, int, int, DateTime, int) SortKey(EInvoiceSourceRow row)
        => (row.Bill.ReservationId, row.Bill.FolioReservationRoomId.HasValue, row.Bill.FolioReservationRoomId ?? 0, row.Bill.Page, row.DateSystem, row.TransactionId);

    /// <summary>Cắt chuỗi về độ dài tối đa.</summary>
    private static string Cut(string value, int max) => value.Length <= max ? value : value[..max];
}
