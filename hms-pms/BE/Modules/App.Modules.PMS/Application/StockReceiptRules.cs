using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN và câu thông báo của PHIẾU NHẬP KHO (F-12-03, A-197; K57 <c>ReceiveStock</c> · K81 <c>CancelStockReceipt</c>) — không đọc CSDL, không trạng thái; câu giữ NGUYÊN VĂN bảng «Ngoại lệ &amp; mã lỗi».
/// Phần dùng chung với chuyển kho / nhập một sản phẩm cũ (số lượng, ngày, <c>ERR-*</c>, định dạng số kiểu Việt) gọi thẳng <see cref="StockRules"/> / <see cref="StockTransferRules"/> — không chép lại.
/// Lỗi THEO DÒNG luôn nêu TÊN SẢN PHẨM: «Bia Heineken: Số lượng nhập phải lớn hơn 0».
/// </summary>
public static class StockReceiptRules
{
    /// <summary>Số dòng tối đa của một phiếu (R-12-03-20).</summary>
    public const int MaxLines = 200;

    /// <summary>Số kho tối đa trong bộ lọc Kho của danh sách [AI-PROPOSED].</summary>
    public const int MaxWarehouseFilter = 100;

    /// <summary>Độ dài tối đa của nhà cung cấp (R-12-03-19).</summary>
    public const int SupplierMaxLength = 200;

    /// <summary>Độ dài tối đa của ghi chú phiếu (R-12-03-8).</summary>
    public const int NoteMaxLength = StockTransferRules.NoteMaxLength;

    /// <summary>Độ dài tối đa của lý do huỷ (R-12-03-26).</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Số sản phẩm nêu tên trong một dòng nhật ký (cột nhật ký có trần 1.000 ký tự).</summary>
    public const int LogProductLimit = 6;

    /// <summary>Số sản phẩm đầu của phiếu hiện ở cột «Sản phẩm» của danh sách (FE ghép «A, B +N»).</summary>
    public const int ListProductNames = 2;

    /// <summary>Tên trường của lỗi theo dòng (FE chỉ hiện thông điệp ở đầu hộp, không ánh xạ từng ô).</summary>
    public const string FieldLines = "Lines";

    /// <summary>Câu: phiếu rỗng (R-12-03-20).</summary>
    public const string MsgNoLines = "Phiếu cần có ít nhất một sản phẩm";

    /// <summary>Câu: quá 200 dòng (R-12-03-20).</summary>
    public const string MsgTooManyLines = "Một phiếu tối đa 200 sản phẩm";

    /// <summary>Câu: nhà cung cấp quá dài (R-12-03-19).</summary>
    public const string MsgSupplierTooLong = "Nhà cung cấp tối đa 200 ký tự.";

    /// <summary>Câu: thiếu lý do huỷ (R-12-03-26).</summary>
    public const string MsgReasonRequired = "Vui lòng nhập lý do huỷ.";

    /// <summary>Câu: lý do huỷ quá dài (R-12-03-26).</summary>
    public const string MsgReasonTooLong = "Lý do huỷ tối đa 500 ký tự.";

    /// <summary>Câu <c>ERR-STATE</c>: phiếu đã huỷ trước đó (R-12-03-26).</summary>
    public const string MsgAlreadyCancelled = "Phiếu này đã được huỷ";

    /// <summary>Câu: phiếu không có hoặc thuộc khách sạn khác (R-12-03-26).</summary>
    public const string MsgNotFound = "Không tìm thấy phiếu nhập";

    /// <summary>Câu: sản phẩm của dòng không còn (gọi thẳng API với Id không có).</summary>
    public const string MsgProductMissing = "Sản phẩm không tồn tại";

    /// <summary>
    /// Hàm làm gì: chuẩn hoá chữ gõ tay (nhà cung cấp, lý do) — bỏ khoảng trắng đầu / cuối, rỗng ⇒ <c>null</c>. Tham số: <paramref name="text"/>. Trả về: chữ đã chuẩn hoá. Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Chữ thô.</param>
    /// <returns>Chữ hoặc null.</returns>
    public static string? Clean(string? text) => StockTransferRules.CleanNote(text);

    /// <summary>
    /// Hàm làm gì: gắn TÊN SẢN PHẨM vào đầu một câu lỗi của dòng (R-12-03-3 / 5, «Ngoại lệ &amp; mã lỗi»). Tham số: tên sản phẩm và câu lỗi. Trả về: «Tên: câu lỗi». Tác dụng phụ: không.
    /// </summary>
    /// <param name="productName">Tên sản phẩm.</param>
    /// <param name="message">Câu lỗi gốc.</param>
    /// <returns>Câu lỗi kèm tên.</returns>
    public static string LineMessage(string productName, string message) => $"{productName}: {message}";

    /// <summary>Hàm làm gì: câu lỗi của dòng chưa chọn sản phẩm, nêu số dòng (chưa có tên để nêu). Tham số: số dòng bắt đầu từ 1. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="lineNumber">Số dòng (từ 1).</param>
    /// <returns>Câu lỗi.</returns>
    public static string MissingProductMessage(int lineNumber)
        => $"Dòng {StockTransferRules.FormatQuantity(lineNumber)}: {StockTransferRules.MsgProductRequired}";

    /// <summary>Hàm làm gì: câu lỗi hai dòng cùng một sản phẩm (R-12-03-20). Tham số: tên sản phẩm. Trả về: «Sản phẩm [tên] bị nhập hai dòng». Tác dụng phụ: không.</summary>
    /// <param name="productName">Tên sản phẩm.</param>
    /// <returns>Câu lỗi.</returns>
    public static string DuplicateMessage(string productName) => $"Sản phẩm {productName} bị nhập hai dòng";

    /// <summary>
    /// Hàm làm gì: ghi chú của MỘT dòng Xuất đối ứng khi huỷ phiếu (R-12-03-26): «Huỷ phiếu nhập số N», số viết kiểu Việt («1.234»). Tham số: số phiếu. Trả về: chuỗi ≤ 500. Tác dụng phụ: không.
    /// </summary>
    /// <param name="receiptId">Số phiếu.</param>
    /// <returns>Ghi chú dòng kho.</returns>
    public static string CancelMovementNote(int receiptId) => $"Huỷ phiếu nhập số {StockTransferRules.FormatQuantity(receiptId)}";

    /// <summary>
    /// Hàm làm gì: dòng nhật ký thao tác <c>ReceiveStock</c> (R-12-03-21): MỘT dòng cho cả phiếu — số phiếu, kho, ngày, nhà cung cấp, số dòng và tên (tối đa <see cref="LogProductLimit"/>) sản phẩm kèm số lượng; số viết kiểu Việt qua <see cref="StockTransferRules.FormatQuantity"/>.
    /// Tham số: số phiếu, tên kho, ngày hệ thống, nhà cung cấp (hoặc null), các dòng (tên, số lượng). Trả về: chuỗi (≤ 1.000 ký tự nhờ giới hạn tên sản phẩm). Tác dụng phụ: không. Không chép ghi chú (có thể dài).
    /// </summary>
    /// <param name="receiptId">Số phiếu.</param>
    /// <param name="warehouseName">Tên kho.</param>
    /// <param name="day">Ngày hệ thống.</param>
    /// <param name="supplier">Nhà cung cấp hoặc null.</param>
    /// <param name="lines">Các dòng (tên sản phẩm, số lượng).</param>
    /// <returns>Chuỗi nhật ký.</returns>
    public static string ReceiveLogText(int receiptId, string warehouseName, DateTime day, string? supplier, IReadOnlyList<(string Name, decimal Quantity)> lines)
    {
        var vendor = supplier is null ? string.Empty : $", nhà cung cấp {ChangeLogText.Quote(supplier, 60)}";
        return CapLog($"ReceiveStock: lập phiếu nhập kho số {StockTransferRules.FormatQuantity(receiptId)} vào kho {ChangeLogText.Quote(warehouseName, 60)}, ngày {StockTransferRules.FormatDate(day)}{vendor}; {LinesText(lines)}");
    }

    /// <summary>
    /// Hàm làm gì: dòng nhật ký thao tác <c>CancelStockReceipt</c> (R-12-03-21, R-12-03-26): MỘT dòng — số phiếu, ngày lập, kho, các dòng và lý do huỷ (cắt còn 200 ký tự). Tham số: số phiếu, tên kho, ngày lập, các dòng, lý do. Trả về: chuỗi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="receiptId">Số phiếu.</param>
    /// <param name="warehouseName">Tên kho.</param>
    /// <param name="receiptDate">Ngày lập phiếu.</param>
    /// <param name="lines">Các dòng (tên sản phẩm, số lượng).</param>
    /// <param name="reason">Lý do huỷ.</param>
    /// <returns>Chuỗi nhật ký.</returns>
    public static string CancelLogText(int receiptId, string warehouseName, DateTime receiptDate, IReadOnlyList<(string Name, decimal Quantity)> lines, string reason)
        => CapLog($"CancelStockReceipt: huỷ phiếu nhập kho số {StockTransferRules.FormatQuantity(receiptId)} (kho {ChangeLogText.Quote(warehouseName, 60)}, lập ngày {StockTransferRules.FormatDate(receiptDate)}); {LinesText(lines)}; lý do: {ChangeLogText.Quote(reason, 200)}");

    /// <summary>Giới hạn cột <c>adm.Log.Action</c> (nvarchar 1000): chuỗi dài hơn bị cắt, không để SQL từ chối cả lệnh ghi kho.</summary>
    private const int LogMaxLength = 1000;

    private static string CapLog(string text) => text.Length <= LogMaxLength ? text : string.Concat(text.AsSpan(0, LogMaxLength - 1), "…");

    private static string LinesText(IReadOnlyList<(string Name, decimal Quantity)> lines)
    {
        var shown = string.Join(", ", lines.Take(LogProductLimit).Select(x => $"{ChangeLogText.Quote(x.Name, 60)} {StockTransferRules.FormatQuantity(x.Quantity)}"));
        var more = lines.Count - LogProductLimit;
        var tail = more > 0 ? $", … và {StockTransferRules.FormatQuantity(more)} sản phẩm khác" : string.Empty;
        return $"{StockTransferRules.FormatQuantity(lines.Count)} sản phẩm: {shown}{tail}";
    }
}
