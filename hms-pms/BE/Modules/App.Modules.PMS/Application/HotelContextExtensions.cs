using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm dùng chung của MODULE cho dịch vụ cần «khách sạn của vai trò»: lấy Id khách sạn theo kiểu fail-closed, và hai luật «khách sạn KHÁC» (xem chéo CHỈ ĐỌC · lệnh ghi bị chặn — A-88, K1-15).
/// Mỗi luật MỘT bản; câu báo do nơi gọi đưa vào. Không đụng lõi / module khác.
/// </summary>
public static class HotelContextExtensions
{
    /// <summary>
    /// Hàm làm gì: lấy khách sạn của vai trò từ ngữ cảnh request; đơn vị chưa gán khách sạn ⇒ fail-closed.
    /// Tham số: <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request; <paramref name="ct"/> — token huỷ. Trả về: Id khách sạn.
    /// Tác dụng phụ: không phân giải được ⇒ ghi <see cref="IHotelContext.Violation"/> rồi ném <see cref="HotelContextRequiredException"/> (⇒ 400 qua bộ lọc phạm vi).
    /// </summary>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id khách sạn của vai trò.</returns>
    public static async Task<int> RequireHotelIdAsync(this IHotelContext hotelContext, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(hotelContext);
        var current = await hotelContext.GetHotelIdAsync(ct);
        if (current is not null)
            return current.Value;
        var missing = new HotelContextRequiredException();
        hotelContext.RecordViolation(missing);
        throw missing;
    }

    /// <summary>
    /// Hàm làm gì: khách sạn cần ĐỌC — của vai trò (trống / ≤ 0 / trùng) hay khách sạn KHÁC (đọc chéo CHỈ ĐỌC; phải tồn tại và đang Sử dụng).
    /// Trả về: (Id khách sạn xem, có đọc chéo không, <paramref name="invalidMessage"/> khi khách sạn khác không được xem, ngược lại null). Tác dụng phụ: một truy vấn khách sạn khi đọc chéo.
    /// </summary>
    public static async Task<(int HotelId, bool IsCrossHotel, string? Error)> ResolveViewHotelAsync(
        this IHotelContext hotelContext, IHotelRepository hotels, int? requested, string invalidMessage, CancellationToken ct = default)
    {
        var current = await hotelContext.RequireHotelIdAsync(ct);
        if (requested is not { } id || id <= 0 || id == current)
            return (current, false, null);

        var hotel = await hotels.GetByIdAsync(id, cancellationToken: ct);
        // [Guard] Khách sạn không tồn tại / Ngừng sử dụng không được xem.
        return hotel == null || !hotel.Status ? (id, true, invalidMessage) : (id, true, null);
    }

    /// <summary>
    /// Hàm làm gì: đối chiếu <c>HotelId</c> của LỆNH GHI với khách sạn của vai trò. Trả về: khách sạn của vai trò.
    /// Tác dụng phụ: khác ⇒ <see cref="IHotelContext.RecordViolation"/> rồi ném <see cref="HotelAccessDeniedException"/> (403) với câu của <paramref name="denialMessage"/>.
    /// </summary>
    public static async Task<int> EnsureWriteHotelAsync(this IHotelContext hotelContext, int? requested, Func<int, string> denialMessage, CancellationToken ct = default)
    {
        var current = await hotelContext.RequireHotelIdAsync(ct);
        if (requested is { } hotelId && hotelId != current)
        {
            var denied = new HotelAccessDeniedException(denialMessage(hotelId));
            hotelContext.RecordViolation(denied);
            throw denied;
        }
        return current;
    }
}
