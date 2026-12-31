using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cổng do module Khách sạn công bố để màn khác bật / tắt «Kết nối kênh bán» (<c>Hotel.ChannelSyncEnabled</c>) theo ĐÚNG luật của <c>Hotel/ChannelSync</c> (R-02-01-40…44).
/// </summary>
public interface IHotelChannelSwitch
{
    /// <summary>
    /// Đổi công tắc của khách sạn <paramref name="hotelId"/> (nơi gọi lấy từ vai trò, KHÔNG từ client). Trùng giá trị ⇒ thành công, không ghi.
    /// Bị từ chối ⇒ chưa ghi gì. Lỗi CSDL KHÔNG bị nuốt để giao dịch bọc ngoài huỷ được cả lượt.
    /// </summary>
    Task<APIResponse<HotelDTO>> SetAsync(int hotelId, bool enabled, string reason, CancellationToken ct = default);
}
