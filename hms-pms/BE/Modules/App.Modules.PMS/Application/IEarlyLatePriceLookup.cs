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

    /// <summary>
    /// Hàm làm gì: tra phụ phí của NHIỀU lời gọi trong một lượt; số truy vấn KHÔNG tăng theo số lời gọi (xem trước tiền phòng của cả khách sạn). Mỗi lời gọi cho đúng kết quả như <see cref="LookupAsync"/>; lời gọi sai chỉ hỏng kết quả của chính nó.
    /// Tham số: <paramref name="requests"/>, <paramref name="ct"/>. Trả về: kết quả theo ĐÚNG thứ tự lời gọi. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="requests">Các đầu vào (được trùng nhau, được rỗng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả thứ i là của lời gọi thứ i.</returns>
    Task<IReadOnlyList<EarlyLatePriceResult>> LookupManyAsync(IReadOnlyList<EarlyLatePriceRequest> requests, CancellationToken ct = default);
}
