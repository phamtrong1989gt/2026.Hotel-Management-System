using System.Globalization;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Hàm THUẦN của ánh xạ mức thuế (F-09-05): miền mức thuế, cặp hợp lệ mức ↔ loại (R-09-05-6), ba mức phổ biến (R-09-05-9), định dạng hiện.</summary>
public static class EInvoiceTaxRateRules
{
    /// <summary>Mã lý do lưu cùng <c>ERR-STATE</c> khi dòng ánh xạ đã đổi so với lúc mở hộp Sửa (A-145).</summary>
    public const string ReasonStale = "TAX_RATE_MAP_CHANGED";

    /// <summary>Câu miền mức thuế.</summary>
    public const string MsgRateInvalid = "Mức thuế phải từ 0 đến 100, tối đa 3 chữ số thập phân";

    /// <summary>Câu loại ngoài enum [AI-PROPOSED].</summary>
    public const string MsgTypeInvalid = "Loại thuế suất không hợp lệ";

    /// <summary>Câu trùng mức (R-09-05-4).</summary>
    public const string MsgDuplicate = "Mức thuế đã được ánh xạ";

    /// <summary>Câu đổi mức khi sửa [AI-PROPOSED].</summary>
    public const string MsgImmutable = "Không đổi được mức thuế của ánh xạ; hãy xoá rồi thêm lại";

    /// <summary>Câu khi không còn mức phổ biến nào để thêm (R-09-05-10).</summary>
    public const string MsgNothingToSeed = "Không có mức nào cần thêm";

    /// <summary>Câu khi hai lệnh đồng thời xung đột [AI-PROPOSED].</summary>
    public const string MsgBusy = "Ánh xạ vừa được người khác thay đổi, vui lòng thử lại.";

    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    private static readonly (decimal Rate, ETaxRateType Type)[] Pairs =
    [
        (0m, ETaxRateType.Percent0), (5m, ETaxRateType.Percent5), (8m, ETaxRateType.Percent8), (10m, ETaxRateType.Percent10),
        (0m, ETaxRateType.KCT_KhongChiuThue), (0m, ETaxRateType.KKKNT_KhongKeKhai),
    ];

    /// <summary>Ba mức của nút «Thêm ba mức phổ biến» — KHÔNG có mức 0 (R-09-05-9).</summary>
    public static IReadOnlyList<(decimal Rate, ETaxRateType Type)> Defaults { get; } =
        [(5m, ETaxRateType.Percent5), (8m, ETaxRateType.Percent8), (10m, ETaxRateType.Percent10)];

    /// <summary>Mức thuế hợp miền: 0..100, tối đa 3 chữ số thập phân (R-09-05-3).</summary>
    /// <param name="rate">Mức.</param>
    /// <returns>Hợp lệ.</returns>
    public static bool IsValidRate(decimal rate) => rate is >= 0m and <= 100m && decimal.Round(rate, 3) == rate;

    /// <summary>Cặp mức ↔ loại hợp lệ (R-09-05-6).</summary>
    /// <param name="rate">Mức.</param>
    /// <param name="type">Loại.</param>
    /// <returns>Hợp lệ.</returns>
    public static bool IsValidPair(decimal rate, ETaxRateType type) => Pairs.Any(x => x.Rate == rate && x.Type == type);

    /// <summary>Loại gán được cho một mức; rỗng = mức không ánh xạ được (R-09-05-7, -16).</summary>
    /// <param name="rate">Mức.</param>
    /// <returns>Các loại.</returns>
    public static List<ETaxRateType> AllowedTypes(decimal rate) => Pairs.Where(x => x.Rate == rate).Select(x => x.Type).ToList();

    /// <summary>Mức thuế kiểu vi-VN, bỏ số 0 thừa: <c>8</c>, <c>3,5</c> (R-09-05-23).</summary>
    /// <param name="rate">Mức.</param>
    /// <returns>Chuỗi không có dấu %.</returns>
    public static string Format(decimal rate) => rate.ToString("0.###", Vietnamese);

    /// <summary>Câu «Loại «[tên]» không khớp mức thuế [x]%» (tên loại tự mở đầu bằng «Thuế suất» nên câu không lặp cụm đó).</summary>
    /// <param name="rate">Mức.</param>
    /// <param name="type">Loại.</param>
    /// <returns>Câu.</returns>
    public static string PairMismatch(decimal rate, ETaxRateType type) => $"Loại «{type.ToDisplayName()}» không khớp mức thuế {Format(rate)}%";

    /// <summary>Dòng nhật ký thêm (R-09-05-22).</summary>
    /// <param name="rate">Mức.</param>
    /// <param name="type">Loại.</param>
    /// <returns>Dòng.</returns>
    public static string CreatedLine(decimal rate, ETaxRateType type) => $"Thêm ánh xạ mức thuế {Format(rate)}%: {type.ToDisplayName()}";

    /// <summary>Dòng nhật ký của mỗi mức nạp từ nút ba mức phổ biến.</summary>
    /// <param name="rate">Mức.</param>
    /// <param name="type">Loại.</param>
    /// <returns>Dòng.</returns>
    public static string SeededLine(decimal rate, ETaxRateType type) => CreatedLine(rate, type) + " (thêm ba mức phổ biến)";

    /// <summary>Dòng nhật ký xoá.</summary>
    /// <param name="rate">Mức.</param>
    /// <param name="type">Loại.</param>
    /// <returns>Dòng.</returns>
    public static string DeletedLine(decimal rate, ETaxRateType type) => $"Xoá ánh xạ mức thuế {Format(rate)}%: {type.ToDisplayName()}";

    /// <summary>Dòng nhật ký sửa «Loại thuế suất: cũ → mới».</summary>
    /// <param name="before">Cũ.</param>
    /// <param name="after">Mới.</param>
    /// <returns>Dòng.</returns>
    public static string ChangedLine(ETaxRateType before, ETaxRateType after) => $"Loại thuế suất: {before.ToDisplayName()} → {after.ToDisplayName()}";

    /// <summary>Thông báo sau khi nạp: mức đã thêm và mức bỏ qua [AI-PROPOSED câu chữ].</summary>
    /// <param name="added">Mức đã thêm.</param>
    /// <param name="skipped">Mức bỏ qua.</param>
    /// <returns>Câu.</returns>
    public static string SeedNotice(IReadOnlyCollection<decimal> added, IReadOnlyCollection<decimal> skipped)
    {
        if (added.Count == 0)
            return MsgNothingToSeed;
        var notice = $"Đã thêm mức {Join(added)}";
        return skipped.Count == 0 ? notice : $"{notice}; bỏ qua mức đã có {Join(skipped)}";
    }

    private static string Join(IEnumerable<decimal> rates) => string.Join(", ", rates.Select(x => $"{Format(x)}%"));
}
