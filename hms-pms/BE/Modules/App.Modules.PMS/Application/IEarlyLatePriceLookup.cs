namespace App.Modules.PMS.Application;

/// <summary>
/// Tra phụ phí đến sớm / về muộn — phần phụ phí của khung nhìn VW-08 cho module khác (MOD-08) gọi qua DI; dịch vụ NỘI BỘ, không có API và không đi qua quyền người dùng (dev chốt 2026-11-27; R-04-03-38).
/// Chỉ đọc. Chỉ trả số tiền theo loại mốc; không chọn dịch vụ, không tính thuế phí (R-04-03-39).
/// </summary>
public interface IEarlyLatePriceLookup
{
    /// <summary>
    /// Hàm làm gì: tra giá phụ phí theo R-04-03-33…37. Tham số: <paramref name="request"/> — đầu vào; <paramref name="ct"/> — token huỷ.
    /// Trả về: giá, hoặc mã lý do (<c>INPUT_INVALID</c> / <c>REF_INVALID</c> / <c>THIEU_MOC_GIO</c>) — không ném cho lỗi nghiệp vụ. Tác dụng phụ: chỉ đọc; lỗi hạ tầng nổi lên cho bên gọi.
    /// </summary>
    /// <param name="request">Đầu vào tra cứu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tra.</returns>
    Task<EarlyLatePriceResult> LookupAsync(EarlyLatePriceRequest request, CancellationToken ct = default);
}
