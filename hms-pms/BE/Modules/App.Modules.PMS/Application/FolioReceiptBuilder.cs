using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Đổi các giao dịch của một bill thành nội dung ĐƯA CHO KHÁCH của Phiếu thanh toán (F-08-07 R-08-07-8, R-08-07-9; dev 2026-12-28): không con số nào âm — ý nghĩa nằm ở bảng, cột và nhãn, không nằm ở dấu của sổ.
/// Hàm thuần, không đọc CSDL; bản in PDF và khung xem trước dùng chung kết quả này nên luôn khớp nhau.
/// </summary>
public static class FolioReceiptBuilder
{
    /// <summary>Đầu tên dòng khi đảo một khoản thu mà dòng gốc không cùng trang.</summary>
    public const string VoidPaymentPrefix = "Huỷ khoản thu: ";

    /// <summary>Đầu tên dòng khi đảo một khoản hoàn mà dòng gốc không cùng trang.</summary>
    public const string VoidRefundPrefix = "Huỷ khoản hoàn: ";

    /// <summary>Đầu tên dòng khi đảo một khoản công nợ đối tác mà dòng gốc không cùng trang.</summary>
    public const string VoidReceivablePrefix = "Huỷ ghi nợ công ty: ";

    private const byte ReferentEdit = 2;
    private const byte NatureRevenue = 0;
    private const byte PaymentKindRefund = 2;
    private const byte PaymentKindReceivable = 3;

    /// <summary>Sai số làm tròn (đồng) cho mỗi đơn vị số lượng khi xét một dòng điều chỉnh có đúng là «bớt trọn số lượng»: tiền trước thuế, phí và thuế làm tròn riêng nên lệch tối đa ba đồng.</summary>
    private const decimal RoundingPerUnit = 3m;

    /// <summary>
    /// Hàm làm gì: dựng dòng dịch vụ, dòng thanh toán và các số của MỘT trang từ giao dịch hiệu lực của trang đó.
    /// Dòng điều chỉnh (<c>ReferentType</c> Edit) có dòng gốc cùng trang thì gộp vào dòng gốc, gộp còn 0 thì không in; không cùng trang thì thành khoản giảm hoặc dòng «Huỷ …». Tác dụng phụ: không.
    /// </summary>
    /// <param name="rows">Giao dịch hiệu lực của trang (không có trang 100).</param>
    /// <param name="items">Dòng sản phẩm của các giao dịch bán theo sản phẩm (thừa dòng của giao dịch khác cũng được).</param>
    /// <returns>Dòng dịch vụ, dòng thanh toán (đều theo ngày hệ thống rồi mã) và các số của trang.</returns>
    public static (List<FolioReceiptLineDTO> Lines, List<FolioReceiptPaymentDTO> Payments, FolioReceiptSums Sums) Build(IReadOnlyCollection<Transaction> rows, IReadOnlyCollection<TransactionItem> items)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(items);

        // Chỉ gộp vào dòng gốc THẬT (bản thân không phải dòng điều chỉnh): dòng trỏ vòng / trỏ vào một dòng điều chỉnh khác vẫn đứng riêng, không mất tiền của nó.
        var roots = rows.Where(x => x.ReferentType != ReferentEdit).ToDictionary(x => x.Id);
        Transaction? RootOf(Transaction row) => row.ReferentType == ReferentEdit && row.ReferentId is { } id && roots.TryGetValue(id, out var root) && root.Nature == row.Nature ? root : null;
        var corrections = rows.Where(x => RootOf(x) is not null).ToLookup(x => x.ReferentId!.Value);

        List<FolioReceiptLineDTO> lines = [];
        List<FolioReceiptPaymentDTO> payments = [];
        decimal discount = 0m, adjustment = 0m, refunded = 0m, fee = 0m, tax = 0m;
        var hasVoid = false;
        foreach (var row in rows.Where(x => RootOf(x) is null).OrderBy(x => x.DateSystem).ThenBy(x => x.Id))
        {
            var merged = corrections[row.Id].ToList();
            var total = row.Total + merged.Sum(x => x.Total);
            if (total == 0 && merged.Count > 0)
                continue;   // đã điều chỉnh hết: như chưa phát sinh

            if (row.Nature != NatureRevenue)
            {
                var payment = PaymentOf(row, total);
                payments.Add(payment);
                if (row.PaymentKind == PaymentKindReceivable)
                    continue;
                refunded += payment.RefundAmount ?? 0m;
                hasVoid |= payment.RefundAmount is not null && row.PaymentKind != PaymentKindRefund;
                continue;
            }

            if (total < 0)
            {
                if (row.IsDiscountTrans || row.BindingCode == FolioRules.BindingCompensation)
                    discount -= total;
                else
                    adjustment -= total;
                continue;
            }

            lines.Add(LineOf(row, merged, total, items));
            fee += row.TotalService + merged.Sum(x => x.TotalService);
            tax += row.TotalTax + merged.Sum(x => x.TotalTax);
        }

        var money = FolioRules.MoneyOf(rows.Select(x => (x.Nature, x.PaymentKind, x.Total)));
        return (lines, payments, new FolioReceiptSums(money, lines.Sum(x => x.Total), discount, adjustment, refunded, hasVoid, fee, tax));
    }

    /// <summary>
    /// Hàm làm gì: các dòng của phần tổng theo thứ tự đọc (R-08-07-9); bỏ dòng bằng 0 trừ «Còn phải trả»; số âm thì đổi sang mã có nhãn khác. Tác dụng phụ: không.
    /// </summary>
    /// <param name="sums">Số của phạm vi in.</param>
    /// <returns>Tối đa tám dòng, số không âm.</returns>
    public static List<FolioReceiptTotalDTO> Totals(FolioReceiptSums sums)
    {
        ArgumentNullException.ThrowIfNull(sums);
        List<FolioReceiptTotalDTO> all =
        [
            Of(FolioReceiptTotalKeys.Service, sums.Service),
            Of(FolioReceiptTotalKeys.Discount, sums.Discount),
            Of(FolioReceiptTotalKeys.Adjustment, sums.Adjustment),
            Signed(sums.Money.Service, FolioReceiptTotalKeys.Payable, FolioReceiptTotalKeys.PayableBack, strong: true),
            Of(FolioReceiptTotalKeys.Paid, sums.Money.CashNet + sums.Refunded),   // tiền thật đã thu ròng + phần đã hoàn = tiền khách từng trả
            Of(sums.HasVoid ? FolioReceiptTotalKeys.RefundedOrVoided : FolioReceiptTotalKeys.Refunded, sums.Refunded),
            Signed(sums.Money.Receivable, FolioReceiptTotalKeys.Receivable, FolioReceiptTotalKeys.ReceivableBack, strong: false),
        ];
        return [.. all.Where(x => x.Amount != 0), Signed(sums.Money.Balance, FolioReceiptTotalKeys.Remaining, FolioReceiptTotalKeys.RemainingBack, strong: true)];

        static FolioReceiptTotalDTO Of(string key, decimal amount) => new() { Key = key, Amount = amount };

        static FolioReceiptTotalDTO Signed(decimal value, string key, string backKey, bool strong) => new() { Key = value < 0 ? backKey : key, Amount = Math.Abs(value), Strong = strong };
    }

    /// <summary>Một dòng của bảng «Thanh toán»: sổ ghi khoản thu và công nợ bằng số âm, hoàn tiền bằng số dương; dòng ngược dấu với loại của nó là dòng đảo.</summary>
    private static FolioReceiptPaymentDTO PaymentOf(Transaction row, decimal total)
    {
        var refund = row.PaymentKind == PaymentKindRefund;
        var prefix = (refund, total) switch
        {
            (true, < 0) => VoidRefundPrefix,
            (false, > 0) => row.PaymentKind == PaymentKindReceivable ? VoidReceivablePrefix : VoidPaymentPrefix,
            _ => string.Empty,
        };
        return new FolioReceiptPaymentDTO
        {
            Id = row.Id, DateSystem = row.DateSystem, Name = prefix + row.ServiceName,
            Amount = total <= 0 ? 0m - total : null, RefundAmount = total > 0 ? total : null, IsVoid = prefix.Length > 0,
        };
    }

    /// <summary>
    /// Một dòng dịch vụ sau khi gộp điều chỉnh. Số lượng bớt được khi mọi dòng điều chỉnh đúng bằng phần tiền của số lượng đó (và số còn lại không lẻ ra); không thì giữ số lượng, đơn giá của dòng gốc
    /// và đưa phần giảm vào chiết khấu, để SL × đơn giá − chiết khấu vẫn ra thành tiền (giá CHƯA gồm thuế phí thì ra tiền trước thuế, nên chỉ đưa phần giảm trước thuế). Bán theo sản phẩm: đơn giá là tổng tiền sản phẩm còn lại.
    /// </summary>
    private static FolioReceiptLineDTO LineOf(Transaction root, List<Transaction> corrections, decimal total, IReadOnlyCollection<TransactionItem> items)
    {
        var (quantity, price, discount) = (root.Quantity, root.Price, root.TotalDiscount);
        if (corrections.Count > 0)
        {
            var left = root.Quantity - corrections.Sum(x => Math.Abs(x.Quantity));
            var wholeUnits = left > 0 && (left == Math.Truncate(left) || root.Quantity != Math.Truncate(root.Quantity))
                && corrections.All(x => Math.Abs((root.Total * Math.Abs(x.Quantity)) - (Math.Abs(x.Total) * root.Quantity)) <= RoundingPerUnit * root.Quantity);
            if (root.BillType == (byte)EBillType.BillItems)
                (price, discount) = (root.Price - corrections.Sum(x => Math.Abs(x.Price)), root.TotalDiscount + corrections.Sum(x => x.TotalDiscount));
            else if (wholeUnits)
                (quantity, discount) = (left, root.TotalDiscount + corrections.Sum(x => x.TotalDiscount));
            else
                discount = root.TotalDiscount - corrections.Sum(x => root.IsNET ? x.Total : x.TotalFirstTax);
        }

        return new FolioReceiptLineDTO
        {
            Id = root.Id, DateSystem = root.DateSystem, ServiceName = root.ServiceName,
            Quantity = Math.Abs(quantity), Price = Math.Abs(price), TotalDiscount = Math.Max(0m, discount), Total = total,
            Items = ItemsOf(root, corrections, items),
        };
    }

    /// <summary>Sản phẩm của dòng gốc trừ phần đã điều chỉnh, theo (sản phẩm, giá); sản phẩm đã trả hết thì bỏ.</summary>
    private static List<FolioReceiptItemDTO> ItemsOf(Transaction root, List<Transaction> corrections, IReadOnlyCollection<TransactionItem> items)
    {
        var ids = corrections.Select(x => x.Id).Append(root.Id).ToHashSet();
        return [.. items.Where(x => ids.Contains(x.TransactionId)).OrderBy(x => x.Id).GroupBy(x => (x.ProductId, x.Price))
            .Select(g => new FolioReceiptItemDTO { ProductName = g.First().ProductName, Quantity = g.Sum(x => x.Quantity), Price = g.Key.Price, Total = g.Sum(x => x.Total) })
            .Where(x => x.Quantity > 0 && x.Total >= 0)];
    }
}
