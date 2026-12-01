namespace App.Modules.PMS.Application;

/// <summary>
/// Tính toán tiền của Folio — MỘT hàm tính thuế phí cho MỌI đường ghi (R-08-02-15, DC-04) và phân bổ phần dư lớn nhất của điều chỉnh nhiều giao dịch (R-08-02-29). Hàm thuần, không đọc CSDL.
/// Làm tròn: nửa lên về đồng nguyên theo giá trị tuyệt đối (<see cref="MidpointRounding.AwayFromZero"/>) để giao dịch đảo dấu bằng đúng số âm của gốc. [AI-PROPOSED: OQ-M08-001 chờ kế toán thuế xác nhận cách làm tròn âm].
/// </summary>
public static class FolioMath
{
    /// <summary>Làm tròn nửa lên về đồng nguyên (giá trị tuyệt đối).</summary>
    /// <param name="value">Số cần làm tròn.</param>
    /// <returns>Số đồng nguyên.</returns>
    public static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Hàm làm gì: tính bốn thành phần tiền của một dòng Revenue. Tham số: <paramref name="price"/> — đơn giá; <paramref name="quantity"/> — số lượng có dấu; <paramref name="discountRate"/> — % chiết khấu (0..100) HOẶC <paramref name="discountPrice"/> — số tiền chiết khấu (không nhập đồng thời);
    /// <paramref name="taxRate"/> / <paramref name="serviceRate"/> — phần trăm; <paramref name="isNet"/> — giá đã gồm thuế phí. Trả về: <see cref="FolioAmounts"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="price">Đơn giá.</param>
    /// <param name="quantity">Số lượng có dấu.</param>
    /// <param name="discountRate">Chiết khấu theo phần trăm.</param>
    /// <param name="discountPrice">Chiết khấu theo số tiền (cho cả dòng).</param>
    /// <param name="taxRate">Thuế suất (%).</param>
    /// <param name="serviceRate">Phí phục vụ (%).</param>
    /// <param name="isNet">Giá đã gồm thuế phí.</param>
    /// <returns>Bốn thành phần và tổng.</returns>
    public static FolioAmounts Compute(decimal price, decimal quantity, decimal discountRate, decimal discountPrice, decimal taxRate, decimal serviceRate, bool isNet)
    {
        var gross = Round(price * quantity);
        var discount = discountRate > 0
            ? Round(gross * discountRate / 100m)
            : Math.Sign(gross) * Math.Min(Math.Abs(gross), Math.Abs(discountPrice));
        var basis = gross - discount;

        if (isNet)
        {
            // Tách ngược theo thứ tự: giá thuần thô → phí → thuế; giá thuần = phần còn lại (dồn phần dư làm tròn vào doanh thu thuần).
            var raw = basis / (1m + serviceRate / 100m) / (1m + taxRate / 100m);
            var service = Round(raw * serviceRate / 100m);
            var tax = Round((raw + raw * serviceRate / 100m) * taxRate / 100m);
            return new FolioAmounts(discount, basis - service - tax, service, tax, basis);
        }

        var serviceFee = Round(basis * serviceRate / 100m);
        var taxFee = Round((basis + serviceFee) * taxRate / 100m);
        return new FolioAmounts(discount, basis, serviceFee, taxFee, basis + serviceFee + taxFee);
    }

    /// <summary>
    /// Hàm làm gì: chia số giảm <paramref name="total"/> cho các giao dịch theo phần dư lớn nhất có chặn trần (R-08-02-29): số thô = D × R ÷ S; lấy phần nguyên, phần dư còn lại chia cho gốc có phần thập phân lớn nhất, hoà thì Id lớn hơn trước; không gốc nào giảm quá R.
    /// Tham số: <paramref name="total"/> — D (số nguyên đồng &gt; 0, không vượt tổng R); <paramref name="remains"/> — (Id, R) với R &gt; 0. Trả về: Id → phần giảm (tổng đúng bằng D). Tác dụng phụ: không.
    /// </summary>
    /// <param name="total">Số giảm D.</param>
    /// <param name="remains">Id và Total còn lại của từng gốc.</param>
    /// <returns>Phần giảm theo Id.</returns>
    public static Dictionary<int, decimal> Allocate(decimal total, IReadOnlyList<(int Id, decimal Remain)> remains)
    {
        var sum = remains.Sum(x => x.Remain);
        var rows = remains.Select(x =>
        {
            var raw = total * x.Remain / sum;
            var whole = Math.Floor(raw);
            return (x.Id, x.Remain, Whole: whole, Frac: raw - whole);
        }).ToList();

        var left = total - rows.Sum(x => x.Whole);
        var shares = rows.ToDictionary(x => x.Id, x => x.Whole);
        foreach (var row in rows.OrderByDescending(x => x.Frac).ThenByDescending(x => x.Id))
        {
            if (left <= 0)
                break;
            if (shares[row.Id] < row.Remain)
            {
                shares[row.Id] += 1;
                left -= 1;
            }
        }

        return shares;
    }

    /// <summary>Chia theo tỷ lệ <paramref name="part"/> / <paramref name="whole"/> rồi làm tròn nửa lên về đồng; <paramref name="whole"/> bằng 0 ⇒ 0.</summary>
    /// <param name="amount">Số gốc.</param>
    /// <param name="part">Tử số.</param>
    /// <param name="whole">Mẫu số.</param>
    /// <returns>Phần theo tỷ lệ.</returns>
    public static decimal Share(decimal amount, decimal part, decimal whole) => whole == 0 ? 0 : Round(amount * part / whole);

    /// <summary>
    /// Chia <paramref name="share"/> thành ba thành phần (giá thuần, phí, thuế) mà mỗi thành phần KHÔNG vượt phần còn lại tương ứng của gốc (<paramref name="remainFirst"/>, <paramref name="remainService"/>, <paramref name="remainTax"/>);
    /// phần dư của thành phần chạm trần dồn sang thành phần còn chỗ (thuế → giá thuần → phí) nên Σ = share khi share ≤ tổng còn lại (R-08-02-29).
    /// </summary>
    /// <param name="share">Phần giảm của gốc.</param>
    /// <param name="first">Giá thuần theo tỷ lệ.</param>
    /// <param name="service">Phí theo tỷ lệ.</param>
    /// <param name="tax">Thuế (phần dư).</param>
    /// <param name="remainFirst">Giá thuần còn lại.</param>
    /// <param name="remainService">Phí còn lại.</param>
    /// <param name="remainTax">Thuế còn lại.</param>
    /// <returns>Ba thành phần đã chặn trần.</returns>
    public static (decimal First, decimal Service, decimal Tax) SplitCapped(decimal share, decimal first, decimal service, decimal tax, decimal remainFirst, decimal remainService, decimal remainTax)
    {
        var f = Math.Min(first, remainFirst);
        var s = Math.Min(service, remainService);
        var t = Math.Min(tax, remainTax);
        var left = share - f - s - t;
        var toTax = Math.Min(left, remainTax - t);
        t += toTax;
        left -= toTax;
        var toFirst = Math.Min(left, remainFirst - f);
        f += toFirst;
        left -= toFirst;
        s += Math.Min(left, remainService - s);
        return (f, s, t);
    }
}
