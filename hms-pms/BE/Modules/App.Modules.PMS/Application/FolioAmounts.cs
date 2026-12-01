namespace App.Modules.PMS.Application;

/// <summary>Kết quả MỘT hàm tính thuế phí (R-08-02-15, DC-04): bốn thành phần đã làm tròn nửa lên về đồng; <c>Total = TotalFirstTax + TotalService + TotalTax</c> (CK_Transaction_Total). Mang dấu của Giá × Số lượng.</summary>
/// <param name="TotalDiscount">Chiết khấu thực áp dụng, mang dấu của Giá × Số lượng.</param>
/// <param name="TotalFirstTax">Giá gốc thuần sau chiết khấu, trước thuế và phí.</param>
/// <param name="TotalService">Phí phục vụ.</param>
/// <param name="TotalTax">Thuế.</param>
/// <param name="Total">Tổng ba thành phần.</param>
public sealed record FolioAmounts(decimal TotalDiscount, decimal TotalFirstTax, decimal TotalService, decimal TotalTax, decimal Total);
