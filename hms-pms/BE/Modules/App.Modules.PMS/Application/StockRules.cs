using System.Globalization;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, thông điệp và hàm THUẦN của module Kho (#38 — F-12-01, F-12-02, F-12-03, F-12-05). Không chạm CSDL; test được độc lập.
/// Phần dùng chung với chuyển kho (#40) gọi thẳng <see cref="StockTransferRules"/> (ngày, ghi chú, định dạng số) — không chép lại.
/// </summary>
public static class StockRules
{
    /// <summary>Cỡ trang mặc định (R-12-01-18, R-12-02-13, R-12-05-23, R-12-05-38).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Số kho tối đa trong một lần gọi VW-13 (R-12-01-10).</summary>
    public const int MaxWarehouseFilter = 100;

    /// <summary>Trần mục của ô chọn sản phẩm [AI-PROPOSED].</summary>
    public const int MaxLookupItems = 20;

    /// <summary><c>Transaction.Page</c> của giao dịch đã huỷ (R-12-05-22).</summary>
    public const int CancelledPage = 100;

    /// <summary><c>EReferentType</c> 1 — giao dịch đảo dấu (huỷ).</summary>
    public const byte ReferentCreateCancel = 1;

    /// <summary><c>EReferentType</c> 2 — điều chỉnh một phần (trả hàng).</summary>
    public const byte ReferentEdit = 2;

    /// <summary>Mã nguồn «Thủ công» của bộ lọc sổ (R-12-02-7).</summary>
    public const int SourceManual = 0;

    /// <summary>Mã nguồn «Tự sinh» của bộ lọc sổ (R-12-02-7).</summary>
    public const int SourceAuto = 1;

    /// <summary>Mã từ chối khi bộ lọc / lệnh chạm bản ghi khách sạn khác.</summary>
    public const string CodeHotelMismatch = "HOTEL_MISMATCH";

    /// <summary>Mã lỗi ghi ở bên nhận K59.</summary>
    public const string CodeWriteFailed = "WRITE_FAILED";

    /// <summary>Thông điệp sai số lượng nhập (R-12-03-5).</summary>
    public const string MsgQuantityNotPositive = "Số lượng nhập phải lớn hơn 0";

    /// <summary>Thông điệp số lượng nhập quá trần (R-12-03-5).</summary>
    public const string MsgQuantityTooLarge = "Số lượng nhập tối đa 9.999.999,999";

    /// <summary>Thông điệp quá 3 chữ số thập phân (R-12-03-5).</summary>
    public const string MsgQuantityScale = "Số lượng nhập tối đa 3 chữ số thập phân";

    /// <summary>Thông điệp chưa chọn kho (R-12-03-4).</summary>
    public const string MsgWarehouseRequired = "Vui lòng chọn kho.";

    /// <summary>Thông điệp kho sai (R-12-03-4).</summary>
    public const string MsgWarehouseInvalid = "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng";

    /// <summary>Câu dự phòng khi phát lại <c>ERR-STATE</c> (không xảy ra ở Nhập kho — F-12-03 «Còn mở»).</summary>
    public const string MsgStateFallback = "Dữ liệu đã đổi kể từ lúc bạn xem; tải lại rồi làm lại.";

    /// <summary>Thông điệp giao dịch nguồn khác khách sạn ở bên nhận K59 (R-12-05-3).</summary>
    public const string MsgHotelMismatch = "Sản phẩm hoặc kho không thuộc khách sạn của giao dịch";

    /// <summary>
    /// Hàm làm gì: kiểm số lượng nhập theo ĐÚNG thứ tự R-12-03-5 (trống / ≤ 0 → quá trần → quá 3 số lẻ). Tham số: <paramref name="quantity"/>.
    /// Trả về: thông điệp lỗi hoặc null khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="quantity">Số lượng nhập.</param>
    /// <returns>Thông điệp lỗi hoặc null.</returns>
    public static string? CheckQuantity(decimal? quantity)
    {
        if (quantity is not { } value || value <= 0)
            return MsgQuantityNotPositive;
        if (value > StockTransferRules.MaxQuantity)
            return MsgQuantityTooLarge;
        return decimal.Round(value, StockTransferRules.QuantityScale) != value ? MsgQuantityScale : null;
    }

    /// <summary>
    /// Hàm làm gì: Tình trạng tồn theo R-12-01-13 (xét theo thứ tự). Tham số: cờ theo dõi kho, tồn đang hiện, hai ngưỡng của SẢN PHẨM (R-12-01-14).
    /// Trả về: <see cref="EStockLevel"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="useWarehouse">Cờ theo dõi kho của sản phẩm.</param>
    /// <param name="stock">Tồn đang hiện.</param>
    /// <param name="minimum">Ngưỡng tối thiểu.</param>
    /// <param name="maximum">Ngưỡng tối đa.</param>
    /// <returns>Tình trạng.</returns>
    public static EStockLevel Level(bool useWarehouse, decimal stock, decimal? minimum, decimal? maximum)
    {
        if (!useWarehouse)
            return EStockLevel.Disabled;
        if (stock < 0)
            return EStockLevel.Negative;
        if (minimum is { } min && stock < min)
            return EStockLevel.BelowMinimum;
        if (maximum is { } max && stock > max)
            return EStockLevel.AboveMaximum;
        return EStockLevel.Normal;
    }

    /// <summary>
    /// Hàm làm gì: Nguồn dòng (R-12-05-21) từ loại dòng kho và dấu số lượng dòng chi tiết nguồn. Tham số: <paramref name="type"/>, <paramref name="itemQuantity"/> (null = không tìm thấy dòng chi tiết ⇒ «-»).
    /// Trả về: <see cref="EStockSourceKind"/> hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại dòng kho.</param>
    /// <param name="itemQuantity">Số lượng có dấu của dòng chi tiết nguồn.</param>
    /// <returns>Nguồn dòng hoặc null.</returns>
    public static EStockSourceKind? SourceKind(EStockMovementType type, decimal? itemQuantity) => (type, itemQuantity) switch
    {
        (_, null) => null,
        (EStockMovementType.Export, > 0) => EStockSourceKind.Sale,
        (EStockMovementType.Import, < 0) => EStockSourceKind.PartialReturn,
        (EStockMovementType.Import, > 0) => EStockSourceKind.SaleCancelled,
        (EStockMovementType.Export, < 0) => EStockSourceKind.ReturnCancelled,
        _ => null,
    };

    /// <summary>Tên hiện của người ghi 0 (R-12-02-16).</summary>
    public const string SystemUserName = "Hệ thống";

    /// <summary>
    /// Hàm làm gì: Nghiệp vụ của một dòng sổ (R-12-02-25). Dòng tự sinh suy như «Nguồn dòng» (<see cref="SourceKind"/>); dòng có số phiếu chuyển là Chuyển đi / đến; Điều chỉnh là Kiểm kê; Import còn lại là Nhập hàng.
    /// Tham số: loại dòng, dòng tự sinh hay không, số phiếu chuyển, số lượng có dấu của dòng chi tiết nguồn (dòng tự sinh). Trả về: nghiệp vụ; null khi không suy được. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại dòng kho.</param>
    /// <param name="isAuto">Dòng tự sinh (có mã dòng chi tiết).</param>
    /// <param name="transferId">Số phiếu chuyển kho.</param>
    /// <param name="itemQuantity">Số lượng có dấu của dòng chi tiết nguồn; null khi không tìm thấy.</param>
    /// <returns>Nghiệp vụ hoặc null.</returns>
    public static EStockOperation? Operation(EStockMovementType type, bool isAuto, int? transferId, decimal? itemQuantity)
    {
        if (isAuto)
        {
            return SourceKind(type, itemQuantity) switch
            {
                EStockSourceKind.Sale => EStockOperation.Sale,
                EStockSourceKind.PartialReturn => EStockOperation.Return,
                EStockSourceKind.SaleCancelled => EStockOperation.SaleCancelled,
                EStockSourceKind.ReturnCancelled => EStockOperation.ReturnCancelled,
                _ => null,
            };
        }

        if (transferId != null)
            return type switch { EStockMovementType.Export => EStockOperation.TransferOut, EStockMovementType.Import => EStockOperation.TransferIn, _ => null };
        return type switch { EStockMovementType.Adjustment => EStockOperation.Count, EStockMovementType.Import => EStockOperation.Receive, _ => null };
    }

    /// <summary>
    /// Hàm làm gì: nhóm Nghiệp vụ của một dòng (R-12-02-27) — cùng thứ tự ưu tiên với bộ lọc sổ: tự sinh ⇒ Bán hàng; có phiếu chuyển ⇒ Chuyển kho; Điều chỉnh ⇒ Kiểm kê; Import ⇒ Nhập hàng.
    /// Tham số: tự sinh, có phiếu chuyển, loại dòng. Trả về: nhóm; null khi không nơi ghi nào tạo ra dòng như vậy (Export tay không phiếu). Tác dụng phụ: không.
    /// </summary>
    /// <param name="isAuto">Dòng tự sinh.</param>
    /// <param name="isTransfer">Dòng có số phiếu chuyển.</param>
    /// <param name="type">Loại dòng kho.</param>
    /// <returns>Nhóm hoặc null.</returns>
    public static EStockOperationGroup? OperationGroupOf(bool isAuto, bool isTransfer, EStockMovementType type)
    {
        if (isAuto)
            return EStockOperationGroup.Sale;
        if (isTransfer)
            return EStockOperationGroup.Transfer;
        return type switch { EStockMovementType.Adjustment => EStockOperationGroup.Count, EStockMovementType.Import => EStockOperationGroup.Receive, _ => null };
    }

    /// <summary>Ghi chú của dòng Import trả hàng một phần (R-12-05-6).</summary>
    /// <param name="originalTransactionId">Mã giao dịch gốc.</param>
    /// <returns>Ghi chú.</returns>
    public static string PartialReturnNote(int originalTransactionId)
        => string.Create(CultureInfo.InvariantCulture, $"Trả hàng một phần của giao dịch {originalTransactionId}");

    /// <summary>Ghi chú của dòng đối ứng khi huỷ giao dịch (R-12-05-10: ghi mã giao dịch đảo dấu).</summary>
    /// <param name="reversalTransactionId">Mã giao dịch đảo dấu.</param>
    /// <returns>Ghi chú.</returns>
    public static string CancelNote(int reversalTransactionId)
        => string.Create(CultureInfo.InvariantCulture, $"Huỷ giao dịch, giao dịch đảo dấu {reversalTransactionId}");

    /// <summary>Thông điệp ngày hệ thống khác <c>Date</c> lệnh gửi (R-12-03-7, R-12-05-44).</summary>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>Thông điệp.</returns>
    public static string DateNotSystemMessage(DateTime systemDate) => $"Ngày phải bằng ngày hệ thống {StockTransferRules.FormatDate(systemDate)}";

    /// <summary>Thông điệp ngày của giao dịch tiền khác ngày hệ thống (R-12-05-8 — ERR-DAY ở bên nhận K59).</summary>
    /// <param name="payloadDate">Ngày hệ thống trong giao dịch.</param>
    /// <param name="systemDate">Ngày hệ thống đọc lại.</param>
    /// <returns>Thông điệp.</returns>
    public static string SinkDayMessage(DateTime payloadDate, DateTime systemDate)
        => StockTransferRules.DayChangedMessage(payloadDate, systemDate);

    /// <summary>Dòng nhật ký thao tác <c>ReceiveStock</c> (R-12-03-21) — không chép ghi chú.</summary>
    /// <param name="movementId">Dòng sổ vừa ghi.</param>
    /// <param name="quantity">Số lượng.</param>
    /// <param name="unitName">Đơn vị tính.</param>
    /// <param name="productName">Tên sản phẩm.</param>
    /// <param name="productCode">Mã sản phẩm.</param>
    /// <param name="warehouseName">Tên kho.</param>
    /// <param name="day">Ngày hệ thống.</param>
    /// <returns>Chuỗi nhật ký.</returns>
    public static string ReceiveLogText(int movementId, decimal quantity, string unitName, string productName, string productCode, string warehouseName, DateTime day)
        => $"ReceiveStock: nhập {StockTransferRules.FormatQuantity(quantity)} {unitName} sản phẩm {PTCore.Common.ChangeLogText.Quote(productName)} ({productCode}) vào kho {PTCore.Common.ChangeLogText.Quote(warehouseName)}, ngày {StockTransferRules.FormatDate(day)} (dòng kho {movementId})";
}
