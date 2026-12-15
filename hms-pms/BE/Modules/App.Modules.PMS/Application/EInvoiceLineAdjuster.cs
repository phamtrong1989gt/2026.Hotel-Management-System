using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Áp điều chỉnh tay lên dòng hoá đơn (quyết định EInvoice #39), THUẦN. Tập giao dịch nguồn và số tiền của chúng KHÔNG đổi (INV-23): nguồn lấy từ dòng dựng tự động của các bill
/// đang chọn, gắn vào dòng người dùng gửi; nguồn không được dòng nào nhận thì gắn vào dòng cùng loại thuế đầu tiên, không có thì dòng đầu. Tổng dòng (gồm thuế) phải BẰNG tổng nguồn.
/// </summary>
public static class EInvoiceLineAdjuster
{
    private const decimal MaxQuantity = 9_999_999.999m;
    private const decimal MaxMoney = 9_999_999_999_999m;
    private const int DescriptionMax = 500;
    private const int UnitMax = 50;
    private const int ItemCodeMax = 50;
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Hàm làm gì: dòng đã dựng → dòng nhập (giữ nguyên nội dung, kèm nguồn). Trả về: dòng nhập. Tác dụng phụ: không.</summary>
    /// <param name="line">Dòng.</param>
    /// <returns>Dòng nhập.</returns>
    public static EInvoiceLineInput ToInput(EInvoiceBuiltLine line) => new()
    {
        LineNo = line.LineNo, Description = line.Description, ItemCode = line.ItemCode, Unit = line.Unit, Quantity = line.Quantity, UnitPrice = line.UnitPrice,
        AmountBeforeTax = line.AmountBeforeTax, TaxRateType = line.TaxRateType, TaxAmount = line.TaxAmount, SourceTransactionIds = SourceIds(line),
    };

    /// <summary>Hàm làm gì: mã giao dịch nguồn của một dòng. Trả về: danh sách (rỗng ở dòng tự thêm). Tác dụng phụ: không.</summary>
    /// <param name="line">Dòng.</param>
    /// <returns>Mã giao dịch.</returns>
    public static List<int> SourceIds(EInvoiceBuiltLine line)
        => line.Sources.Count > 0 ? line.Sources.Select(x => x.TransactionId).ToList() : line.TransactionId is { } id ? [id] : [];

    /// <summary>
    /// Hàm làm gì: dựng dòng mới từ dòng người dùng gửi, gắn nguồn hiện hành, kiểm từng dòng, số dòng và tổng. Tham số: <paramref name="previous"/> — dòng người dùng đang xem (ghi nhật ký trước / sau);
    /// <paramref name="current"/> — dòng dựng tự động của bill đang chọn (nguồn và tổng chuẩn); <paramref name="inputs"/> — dòng sau sửa; <paramref name="maxLines"/> — trần dòng. Trả về: dòng, vướng, nhật ký. Tác dụng phụ: không.
    /// </summary>
    /// <param name="previous">Dòng trước.</param>
    /// <param name="current">Dòng tự động hiện hành.</param>
    /// <param name="inputs">Dòng nhập.</param>
    /// <param name="maxLines">Trần dòng.</param>
    /// <returns>Kết quả.</returns>
    public static EInvoiceAdjustResult Apply(IReadOnlyList<EInvoiceBuiltLine> previous, IReadOnlyList<EInvoiceBuiltLine> current, IReadOnlyList<EInvoiceLineInput> inputs, int maxLines)
    {
        var issues = new List<EInvoiceIssueDTO>();
        // Vượt trần dòng ⇒ trả lỗi NGAY, trước khi dựng bất kỳ chuỗi vướng / dòng nào (chặn tốn bộ nhớ khi gửi hàng chục nghìn dòng).
        if (inputs.Count > maxLines)
        {
            issues.Add(Block(EInvoiceRules.CodeLinesOverLimit, $"Hoá đơn có {inputs.Count} dòng, vượt trần {maxLines} dòng của một hoá đơn"));
            return new EInvoiceAdjustResult([], issues, []);
        }
        var sources = CurrentSources(current);
        var used = new HashSet<int>();
        var lines = new List<EInvoiceBuiltLine>(inputs.Count);
        for (var i = 0; i < inputs.Count; i++)
        {
            var input = inputs[i];
            var number = i + 1;
            var line = new EInvoiceBuiltLine
            {
                LineNo = number,
                Description = input.Description?.Trim() ?? string.Empty,
                ItemCode = string.IsNullOrWhiteSpace(input.ItemCode) ? null : input.ItemCode.Trim(),
                Unit = input.Unit?.Trim() ?? string.Empty,
                Quantity = Math.Round(input.Quantity ?? 0m, 3, MidpointRounding.AwayFromZero),
                UnitPrice = Math.Round(input.UnitPrice ?? 0m, 2, MidpointRounding.AwayFromZero),
                AmountBeforeTax = input.AmountBeforeTax ?? 0m,
                TaxAmount = input.TaxAmount ?? 0m,
                TaxRateType = input.TaxRateType ?? ETaxRateType.Percent0,
            };
            var bad = LineProblem(input, line);
            if (bad is not null)
                issues.Add(Block(EInvoiceRules.CodeLineInvalid, $"Dòng {number}: {bad}"));
            foreach (var id in input.SourceTransactionIds ?? [])
            {
                if (!sources.TryGetValue(id, out var source) || !used.Add(id))
                    continue;
                if (line.Sources.Count == 0)
                    line.Bill = source.Bill;
                line.Sources.Add(source.Source);
            }
            lines.Add(line);
        }

        if (lines.Count == 0)
            issues.Add(Block(EInvoiceRules.CodeLineInvalid, EInvoiceRules.MsgNoLines));
        else
        {
            foreach (var (id, source) in sources.Where(x => !used.Contains(x.Key)))
            {
                var target = lines.FirstOrDefault(x => x.TaxRateType == source.Type) ?? lines[0];
                if (target.Sources.Count == 0)
                    target.Bill = source.Bill;
                target.Sources.Add(source.Source);
                used.Add(id);
            }
        }

        var total = lines.Sum(x => x.AmountBeforeTax + x.TaxAmount);
        var sourceTotal = current.Sum(x => x.AmountBeforeTax + x.TaxAmount);
        if (lines.Count > 0 && total != sourceTotal)
            issues.Add(Block(EInvoiceRules.CodeTotalMismatch, EInvoiceRules.MsgTotalMismatch(total, sourceTotal)));
        return new EInvoiceAdjustResult(lines, issues, Changes(previous, inputs, lines));
    }

    /// <summary>Câu lỗi của một dòng hoặc null.</summary>
    private static string? LineProblem(EInvoiceLineInput input, EInvoiceBuiltLine line)
    {
        if (line.Description.Length == 0)
            return "hãy nhập mô tả";
        if (line.Description.Length > DescriptionMax)
            return $"mô tả tối đa {DescriptionMax} ký tự";
        if (line.Unit.Length == 0 || line.Unit.Length > UnitMax)
            return $"đơn vị tính bắt buộc, tối đa {UnitMax} ký tự";
        if (line.ItemCode is { Length: > ItemCodeMax })
            return $"mã hàng tối đa {ItemCodeMax} ký tự";
        if (input.Quantity is null || input.UnitPrice is null || input.AmountBeforeTax is null || input.TaxAmount is null || input.TaxRateType is null || !Enum.IsDefined(input.TaxRateType.Value))
            return "nhập đủ số lượng, đơn giá, tiền trước thuế, loại thuế và tiền thuế";
        if (Math.Abs(line.Quantity) > MaxQuantity || Math.Abs(line.UnitPrice) > MaxMoney || Math.Abs(line.AmountBeforeTax) > MaxMoney || Math.Abs(line.TaxAmount) > MaxMoney)
            return "số quá lớn";
        return line.AmountBeforeTax != Math.Truncate(line.AmountBeforeTax) || line.TaxAmount != Math.Truncate(line.TaxAmount) ? "tiền trước thuế và tiền thuế là đồng nguyên" : null;
    }

    /// <summary>Nguồn hiện hành theo mã giao dịch.</summary>
    private static Dictionary<int, (EInvoiceBuiltSource Source, ETaxRateType Type, EInvoiceBillKey Bill)> CurrentSources(IReadOnlyList<EInvoiceBuiltLine> current)
    {
        var map = new Dictionary<int, (EInvoiceBuiltSource, ETaxRateType, EInvoiceBillKey)>();
        foreach (var line in current)
        {
            if (line.Sources.Count > 0)
            {
                foreach (var source in line.Sources)
                    map[source.TransactionId] = (source, line.TaxRateType, line.Bill);
            }
            else if (line.TransactionId is { } id)
            {
                map[id] = (new EInvoiceBuiltSource(id, line.Quantity, line.AmountBeforeTax, line.TaxAmount), line.TaxRateType, line.Bill);
            }
        }
        return map;
    }

    /// <summary>Dòng nhật ký «cũ → mới» của điều chỉnh: dòng đổi, dòng thêm, dòng bỏ.</summary>
    private static List<string> Changes(IReadOnlyList<EInvoiceBuiltLine> previous, IReadOnlyList<EInvoiceLineInput> inputs, IReadOnlyList<EInvoiceBuiltLine> lines)
    {
        var log = new List<string>();
        var byNumber = previous.GroupBy(x => x.LineNo).ToDictionary(x => x.Key, x => x.First());
        var kept = new HashSet<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (inputs[i].LineNo is not { } number || !byNumber.TryGetValue(number, out var old) || !kept.Add(number))
            {
                log.Add($"Thêm dòng {line.LineNo}: {Describe(line)}");
                continue;
            }
            var diffs = new List<string>();
            Diff(diffs, "Mô tả", ChangeLogText.Quote(old.Description, 200), ChangeLogText.Quote(line.Description, 200));
            Diff(diffs, "Mã hàng", ChangeLogText.Quote(old.ItemCode, ItemCodeMax), ChangeLogText.Quote(line.ItemCode, ItemCodeMax));
            Diff(diffs, "ĐVT", ChangeLogText.Quote(old.Unit, UnitMax), ChangeLogText.Quote(line.Unit, UnitMax));
            Diff(diffs, "Số lượng", Number(old.Quantity), Number(line.Quantity));
            Diff(diffs, "Đơn giá", Price(old.UnitPrice), Price(line.UnitPrice));
            Diff(diffs, "Trước thuế", FolioRules.FormatMoney(old.AmountBeforeTax), FolioRules.FormatMoney(line.AmountBeforeTax));
            Diff(diffs, "Loại thuế", old.TaxRateType.ToDisplayName(), line.TaxRateType.ToDisplayName());
            Diff(diffs, "Tiền thuế", FolioRules.FormatMoney(old.TaxAmount), FolioRules.FormatMoney(line.TaxAmount));
            if (diffs.Count > 0)
                log.Add($"Dòng {number} → dòng {line.LineNo}: {string.Join("; ", diffs)}");
        }
        log.AddRange(previous.Where(x => !kept.Contains(x.LineNo)).Select(x => $"Bỏ dòng {x.LineNo}: {Describe(x)}"));
        return log;
    }

    /// <summary>Tóm tắt một dòng cho nhật ký.</summary>
    private static string Describe(EInvoiceBuiltLine x)
        => $"{ChangeLogText.Quote(x.Description, 200)} | {Number(x.Quantity)} {x.Unit} x {Price(x.UnitPrice)} | trước thuế {FolioRules.FormatMoney(x.AmountBeforeTax)} | {x.TaxRateType.ToDisplayName()} | thuế {FolioRules.FormatMoney(x.TaxAmount)}";

    /// <summary>Thêm «trường: cũ → mới» khi khác.</summary>
    private static void Diff(List<string> diffs, string field, string old, string now)
    {
        if (!string.Equals(old, now, StringComparison.Ordinal))
            diffs.Add($"{field}: {old} → {now}");
    }

    /// <summary>Số lượng kiểu Việt.</summary>
    private static string Number(decimal value) => value.ToString("#,##0.###", Vi);

    /// <summary>Đơn giá kiểu Việt.</summary>
    private static string Price(decimal value) => value.ToString("#,##0.##", Vi);

    /// <summary>Một vướng Chặn.</summary>
    private static EInvoiceIssueDTO Block(string code, string message) => new() { Code = code, Message = message, Level = EInvoiceIssueLevel.Block };
}
