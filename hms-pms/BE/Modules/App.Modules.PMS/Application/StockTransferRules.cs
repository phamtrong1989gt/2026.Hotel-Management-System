using System.Globalization;
using System.Linq.Expressions;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN và câu thông báo của chuyển kho (F-12-07 R-12-07-4…18) — không đọc CSDL, không trạng thái; câu giữ NGUYÊN VĂN bảng «Ngoại lệ & mã lỗi».
/// Số trong câu của chuyển kho viết kiểu Việt Nam «1.234,5» (R-12-07-8), không phụ thuộc culture của máy.
/// </summary>
public static class StockTransferRules
{
    /// <summary>Số lượng chuyển lớn nhất (<c>decimal(10,3)</c>).</summary>
    public const decimal MaxQuantity = 9999999.999m;

    /// <summary>Số chữ số thập phân tối đa của số lượng.</summary>
    public const int QuantityScale = 3;

    /// <summary>Độ dài tối đa của ghi chú phiếu và ghi chú dòng kho.</summary>
    public const int NoteMaxLength = 500;

    /// <summary>Số giây cộng thêm vào <c>Hotel.GateRunTimeoutSeconds</c> thành thời hạn chờ khoá (R-12-07-17).</summary>
    public const int LockGraceSeconds = 5;

    /// <summary>Mã lỗi: thiếu / sai <c>ExpectedDate</c> hoặc thiếu <c>ExpectedStock</c>.</summary>
    public const string CodeErrInput = "ERR-INPUT";

    /// <summary>Mã lỗi: ngày hệ thống đã đổi.</summary>
    public const string CodeErrDay = "ERR-DAY";

    /// <summary>Mã lỗi: chờ khoá quá hạn.</summary>
    public const string CodeErrBusy = "ERR-BUSY";

    /// <summary>Mã lỗi: khách sạn chưa có ngày hệ thống.</summary>
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";

    /// <summary>Mã nguyên nhân lưu ở <c>CommandRequest.ReasonCode</c> của <c>ERR-STATE</c>.</summary>
    public const string ReasonStockChanged = "STOCK_CHANGED";

    /// <summary>Câu: chưa chọn sản phẩm.</summary>
    public const string MsgProductRequired = "Vui lòng chọn sản phẩm.";

    /// <summary>Câu: sản phẩm không theo dõi kho.</summary>
    public const string MsgProductNotTracked = "Sản phẩm không theo dõi kho";

    /// <summary>Câu: sản phẩm đã ngừng.</summary>
    public const string MsgProductInactive = "Sản phẩm đã ngừng sử dụng";

    /// <summary>Câu: chưa chọn kho nguồn.</summary>
    public const string MsgSourceRequired = "Vui lòng chọn kho nguồn.";

    /// <summary>Câu: chưa chọn kho đích.</summary>
    public const string MsgTargetRequired = "Vui lòng chọn kho đích.";

    /// <summary>Câu: kho nguồn khác khách sạn.</summary>
    public const string MsgSourceInvalid = "Kho nguồn không thuộc khách sạn này";

    /// <summary>Câu: kho đích khác khách sạn hoặc đã ngừng.</summary>
    public const string MsgTargetInvalid = "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng";

    /// <summary>Câu: hai kho trùng nhau.</summary>
    public const string MsgSameWarehouse = "Kho nguồn và kho đích phải khác nhau";

    /// <summary>Câu: số lượng trống hoặc ≤ 0.</summary>
    public const string MsgQuantityNotPositive = "Số lượng chuyển phải lớn hơn 0";

    /// <summary>Câu: số lượng vượt trần.</summary>
    public const string MsgQuantityTooLarge = "Số lượng chuyển tối đa 9.999.999,999";

    /// <summary>Câu: số lượng quá 3 chữ số lẻ.</summary>
    public const string MsgQuantityScale = "Số lượng chuyển tối đa 3 chữ số thập phân";

    /// <summary>Câu: ghi chú quá dài.</summary>
    public const string MsgNoteTooLong = "Ghi chú tối đa 500 ký tự.";

    /// <summary>Câu: chưa có ngày hệ thống.</summary>
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";

    /// <summary>Câu <c>ERR-INPUT</c>.</summary>
    public const string MsgErrInput = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại";

    /// <summary>Câu <c>ERR-BUSY</c>.</summary>
    public const string MsgErrBusy = "Hệ thống đang đóng ngày, thử lại sau ít phút";

    /// <summary>Câu <c>ERR-STATE</c> dự phòng khi bản lưu không đọc được.</summary>
    public const string MsgStateFallback = "Tồn của sản phẩm ở kho nguồn đã đổi kể từ lúc bạn xem; kiểm tra lại số lượng rồi xác nhận.";

    /// <summary>Câu: Từ ngày lớn hơn Đến ngày (danh sách).</summary>
    public const string MsgRangeInvalid = "Từ ngày không được lớn hơn Đến ngày.";

    /// <summary>Câu: bộ lọc ngoài miền (danh sách).</summary>
    public const string MsgFilterInvalid = "Bộ lọc không hợp lệ.";

    private static readonly string[] _businessDateFormats = ["yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm:ss"];

    private static readonly NumberFormatInfo _sentenceNumbers = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = "," };

    /// <summary>
    /// Hàm làm gì: kiểm số lượng theo R-12-07-8, đúng MỘT câu theo thứ tự trống / ≤ 0 → vượt trần → quá 3 chữ số lẻ. Tham số: <paramref name="quantity"/> — giá trị client gửi.
    /// Trả về: câu lỗi hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không (không làm tròn).
    /// </summary>
    /// <param name="quantity">Số lượng.</param>
    /// <returns>Câu lỗi hoặc null.</returns>
    public static string? CheckQuantity(decimal? quantity)
    {
        if (quantity is not { } value || value <= 0)
            return MsgQuantityNotPositive;
        if (value > MaxQuantity)
            return MsgQuantityTooLarge;
        return decimal.Round(value, QuantityScale) != value ? MsgQuantityScale : null;
    }

    /// <summary>
    /// Hàm làm gì: đọc <c>ExpectedDate</c> — chỉ nhận ngày thuần <c>yyyy-MM-dd</c> hoặc <c>yyyy-MM-ddT00:00:00</c>. Tham số: <paramref name="text"/> — chuỗi client gửi; <paramref name="day"/> — ngày đọc được.
    /// Trả về: <c>false</c> khi trống, sai định dạng hoặc mang giờ khác 00:00 (⇒ <c>ERR-INPUT</c>). Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Chuỗi ngày.</param>
    /// <param name="day">Ngày đọc được.</param>
    /// <returns>Đọc được hay không.</returns>
    public static bool TryParseBusinessDate(string? text, out DateTime day)
    {
        if (!DateTime.TryParseExact(text?.Trim(), _businessDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
            return false;
        return day.TimeOfDay == TimeSpan.Zero;
    }

    /// <summary>Hàm làm gì: chuẩn hoá ghi chú phiếu — bỏ khoảng trắng đầu / cuối, rỗng ⇒ <c>null</c>. Tham số: <paramref name="note"/>. Trả về: ghi chú đã chuẩn hoá. Tác dụng phụ: không.</summary>
    /// <param name="note">Ghi chú thô.</param>
    /// <returns>Ghi chú hoặc null.</returns>
    public static string? CleanNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    /// <summary>
    /// Hàm làm gì: ghi chú của MỘT dòng kho (R-12-07-15): «Chuyển kho [số phiếu]» + «: ghi chú» khi có, cắt còn tối đa 500 ký tự (chỉ cắt phần ghi chú). Tham số: <paramref name="transferId"/> — số phiếu; <paramref name="note"/> — ghi chú đã chuẩn hoá.
    /// Trả về: chuỗi ≤ 500, không cắt đôi một ký tự ngoài mặt phẳng cơ bản (cặp surrogate). Tác dụng phụ: không.
    /// </summary>
    /// <param name="transferId">Số phiếu.</param>
    /// <param name="note">Ghi chú phiếu.</param>
    /// <returns>Ghi chú dòng kho.</returns>
    public static string MovementNote(int transferId, string? note)
    {
        var prefix = string.Create(CultureInfo.InvariantCulture, $"Chuyển kho {transferId}");
        if (string.IsNullOrEmpty(note))
            return prefix;

        var full = $"{prefix}: {note}";
        if (full.Length <= NoteMaxLength)
            return full;
        var length = char.IsHighSurrogate(full[NoteMaxLength - 1]) ? NoteMaxLength - 1 : NoteMaxLength;
        return full[..length];
    }

    /// <summary>Phép chiếu của truy vấn nạp ô lọc Sản phẩm: ĐÚNG các cột mà <see cref="ProductFilterOptions"/> đọc, không nạp nguyên bản ghi sản phẩm.</summary>
    public static readonly Expression<Func<Product, Product>> ProductFilterColumns =
        x => new Product { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status, UseWarehouse = x.UseWarehouse };

    /// <summary>
    /// Hàm làm gì: dựng mục của ô lọc Sản phẩm (R-12-07-25): chữ là tên, kèm đuôi tình trạng (<see cref="ProductStateSuffix"/>); HAI sản phẩm trở lên trùng tên (không phân biệt hoa thường) thì các mục đó thêm « · [mã]» sau tên.
    /// Tham số: <paramref name="products"/> — sản phẩm của khách sạn. Trả về: mục theo Mã. Tác dụng phụ: không.
    /// </summary>
    /// <param name="products">Sản phẩm.</param>
    /// <returns>Mục ô lọc.</returns>
    public static List<StockTransferFilterOptionDTO> ProductFilterOptions(IEnumerable<Product> products)
    {
        var list = products.OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase).Select(x => (Product: x, Name: string.IsNullOrWhiteSpace(x.Name) ? x.Code : x.Name.Trim())).ToList();
        var repeated = list.GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Where(x => x.Count() > 1).Select(x => x.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return list
            .Select(x => new StockTransferFilterOptionDTO
            {
                Id = x.Product.Id,
                Name = (repeated.Contains(x.Name) ? $"{x.Name} · {x.Product.Code}" : x.Name) + ProductStateSuffix(x.Product.Status, x.Product.UseWarehouse),
            })
            .ToList();
    }

    /// <summary>Hàm làm gì: đuôi nhãn nêu sản phẩm không còn chuyển được ở ô lọc [AI-PROPOSED]. Tham số: cờ Sử dụng và cờ theo dõi kho. Trả về: «» khi còn chuyển được, ngược lại «(đã ngừng)» / «(không theo dõi kho)» / cả hai. Tác dụng phụ: không.</summary>
    /// <param name="active">Sản phẩm đang Sử dụng.</param>
    /// <param name="tracked">Sản phẩm theo dõi tồn kho.</param>
    /// <returns>Đuôi nhãn.</returns>
    public static string ProductStateSuffix(bool active, bool tracked) => (active, tracked) switch
    {
        (true, true) => string.Empty,
        (false, true) => " (đã ngừng)",
        (true, false) => " (không theo dõi kho)",
        _ => " (đã ngừng, không theo dõi kho)",
    };

    /// <summary>Hàm làm gì: tồn thay đổi do một dòng sổ kho (LF-M12-02): Xuất trừ, Nhập và Điều chỉnh (có dấu) cộng. Tham số: loại + số lượng lưu. Trả về: số có dấu. Tác dụng phụ: không.</summary>
    /// <param name="type">Loại dòng.</param>
    /// <param name="quantity">Số lượng lưu.</param>
    /// <returns>Thay đổi tồn.</returns>
    public static decimal StockChange(EStockMovementType type, decimal quantity) => type == EStockMovementType.Export ? -quantity : quantity;

    /// <summary>
    /// Hàm làm gì: hiện số lượng / tồn / số tiền trong CÂU thông báo và nhật ký của kho (chuyển kho, Kiểm kê, Nhập kho, Kiểm toàn vẹn) theo kiểu Việt Nam «1.234,5» (tối đa 3 chữ số lẻ), không phụ thuộc culture của máy. Tham số: <paramref name="value"/>. Trả về: chuỗi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="value">Số.</param>
    /// <returns>Chuỗi.</returns>
    public static string FormatQuantity(decimal value) => value.ToString("#,##0.###", _sentenceNumbers);

    /// <summary>Hàm làm gì: hiện ngày trong câu thông báo. Tham số: <paramref name="day"/>. Trả về: <c>dd/MM/yyyy</c>. Tác dụng phụ: không.</summary>
    /// <param name="day">Ngày.</param>
    /// <returns>Chuỗi ngày.</returns>
    public static string FormatDate(DateTime day) => day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: câu «tồn kho nguồn không đủ» (R-12-07-10). Tham số: tồn hiện có, đơn vị tính, số chuyển. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="stock">Tồn kho nguồn.</param>
    /// <param name="unitName">Đơn vị tính.</param>
    /// <param name="quantity">Số lượng chuyển.</param>
    /// <returns>Câu thông báo.</returns>
    public static string InsufficientMessage(decimal stock, string unitName, decimal quantity)
    {
        var remaining = unitName.Length == 0 ? FormatQuantity(stock) : $"{FormatQuantity(stock)} {unitName}";
        return $"Kho nguồn chỉ còn {remaining}; không chuyển được {FormatQuantity(quantity)}.";
    }

    /// <summary>Hàm làm gì: câu <c>ERR-STATE</c> (R-12-07-18). Tham số: tên sản phẩm, tên kho nguồn, tồn hộp đã hiện, tồn lúc ghi. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="productName">Sản phẩm.</param>
    /// <param name="warehouseName">Kho nguồn.</param>
    /// <param name="expected">Tồn đã hiện.</param>
    /// <param name="actual">Tồn lúc ghi.</param>
    /// <returns>Câu thông báo.</returns>
    public static string StockChangedMessage(string productName, string warehouseName, decimal expected, decimal actual)
        => $"Tồn của {productName} ở {warehouseName} đã đổi từ {FormatQuantity(expected)} sang {FormatQuantity(actual)} kể từ lúc bạn xem; kiểm tra lại số lượng rồi xác nhận.";

    /// <summary>Hàm làm gì: câu <c>ERR-DAY</c> (R-12-07-16). Tham số: ngày hộp đã đọc, ngày đọc lại dưới khoá. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="expected">Ngày cũ.</param>
    /// <param name="actual">Ngày mới.</param>
    /// <returns>Câu thông báo.</returns>
    public static string DayChangedMessage(DateTime expected, DateTime actual)
        => $"Ngày hệ thống đã đổi từ {FormatDate(expected)} sang {FormatDate(actual)}, vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại.";
}
