using System.Text;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm THUẦN tính tiền và chữ của hoá đơn (không chạm CSDL): chia ngược thuế (R-09-01-13), đơn giá hiển thị (R-09-01-11), số tiền bằng chữ tiếng Việt (R-09-01-18).
/// </summary>
public static class EInvoiceMath
{
    private static readonly string[] Digits = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];

    /// <summary>
    /// Hàm làm gì: chia ngược <paramref name="total"/> theo thuế suất (R-09-01-13): trước thuế = total / (1 + rate/100) làm tròn đồng nguyên NỬA LÊN theo giá trị tuyệt đối rồi giữ dấu; thuế = total − trước thuế; rate 0 ⇒ (total, 0).
    /// Tham số: <paramref name="total"/> — <c>Transaction.Total</c> có dấu; <paramref name="taxRate"/> — phần trăm. Trả về: (trước thuế, thuế). Tác dụng phụ: không.
    /// </summary>
    /// <param name="total">Tổng có dấu.</param>
    /// <param name="taxRate">Thuế suất phần trăm.</param>
    /// <returns>(Trước thuế, thuế).</returns>
    public static (decimal BeforeTax, decimal Tax) Split(decimal total, decimal taxRate)
    {
        if (taxRate == 0)
            return (total, 0m);
        var abs = Math.Abs(total) / (1m + taxRate / 100m);
        var rounded = Math.Round(abs, 0, MidpointRounding.AwayFromZero);
        var before = total < 0 ? -rounded : rounded;
        return (before, total - before);
    }

    /// <summary>Hàm làm gì: đơn giá hiển thị = trước thuế / số lượng làm tròn 2 chữ số (R-09-01-11). Tham số: <paramref name="beforeTax"/>, <paramref name="quantity"/>. Trả về: đơn giá (0 khi số lượng 0). Tác dụng phụ: không.</summary>
    /// <param name="beforeTax">Trước thuế.</param>
    /// <param name="quantity">Số lượng.</param>
    /// <returns>Đơn giá.</returns>
    public static decimal UnitPrice(decimal beforeTax, decimal quantity)
        => quantity == 0 ? 0m : Math.Round(beforeTax / quantity, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Hàm làm gì: đọc <paramref name="amount"/> bằng chữ tiếng Việt (R-09-01-18): bỏ phần thập phân, nhóm ba chữ số với nghìn / triệu / tỷ / nghìn tỷ, «lẻ», «mươi», «mười», «mốt», «lăm», «bốn»; chữ đầu viết hoa; kết thúc «đồng chẵn».
    /// Số âm (hoá đơn điều chỉnh) đọc «Âm …» [AI-PROPOSED — nguồn không nêu]. Tham số: <paramref name="amount"/> — số tiền. Trả về: chuỗi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="amount">Số tiền.</param>
    /// <returns>Chuỗi bằng chữ.</returns>
    public static string AmountInWords(decimal amount)
    {
        var whole = (long)Math.Truncate(Math.Abs(amount));
        var text = whole == 0 ? "không" : ReadNumber(whole);
        var result = (amount < 0 && whole > 0 ? "âm " : string.Empty) + text + " đồng chẵn";
        return char.ToUpper(result[0], System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + result[1..];
    }

    /// <summary>Đọc một số nguyên dương thành chữ tiếng Việt.</summary>
    private static string ReadNumber(long value)
    {
        var parts = new List<string>();
        var billions = value / 1_000_000_000;
        var rest = value % 1_000_000_000;
        if (billions > 0)
            parts.Add(ReadBelowBillion(billions, full: false) + " tỷ");
        if (rest > 0)
            parts.Add(ReadBelowBillion(rest, full: billions > 0));
        return string.Join(" ", parts);
    }

    /// <summary>Đọc phần dưới một tỷ thành chữ.</summary>
    private static string ReadBelowBillion(long value, bool full)
    {
        var groups = new[] { (value / 1_000_000) % 1000, (value / 1000) % 1000, value % 1000 };
        var units = new[] { " triệu", " nghìn", string.Empty };
        var builder = new StringBuilder();
        var started = full;
        for (var i = 0; i < groups.Length; i++)
        {
            if (groups[i] == 0)
                continue;
            if (builder.Length > 0)
                builder.Append(' ');
            builder.Append(ReadTriple((int)groups[i], started)).Append(units[i]);
            started = true;
        }
        return builder.ToString();
    }

    /// <summary>Đọc một nhóm ba chữ số thành chữ.</summary>
    private static string ReadTriple(int value, bool full)
    {
        var hundred = value / 100;
        var ten = value / 10 % 10;
        var unit = value % 10;
        var words = new List<string>();
        if (hundred > 0 || full)
            words.Add(Digits[hundred] + " trăm");
        if (ten == 0)
        {
            if (unit > 0)
            {
                if (hundred > 0 || full)
                    words.Add("lẻ");
                words.Add(Digits[unit]);
            }
        }
        else if (ten == 1)
        {
            words.Add("mười");
            if (unit == 5)
                words.Add("lăm");
            else if (unit > 0)
                words.Add(Digits[unit]);
        }
        else
        {
            words.Add(Digits[ten] + " mươi");
            if (unit == 1)
                words.Add("mốt");
            else if (unit == 5)
                words.Add("lăm");
            else if (unit > 0)
                words.Add(Digits[unit]);
        }
        return string.Join(" ", words);
    }
}
