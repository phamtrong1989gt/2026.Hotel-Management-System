using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của GÁN DỊCH VỤ CẤU HÌNH (MOD-02 · F-02-12, module HotelServiceBinding) — bảng cố định SÁU dòng theo mã. Không dùng <c>ICrudServiceSplit</c> (khoá chính tổ hợp, không phân trang, không Excel, không hàng loạt):
/// chỉ năm hàm của màn Gán. <c>hotelId</c> mà client gửi chỉ là LỰA CHỌN — máy chủ kiểm thuộc tập khách sạn được phép, khác ⇒ 403 (A-88).
/// </summary>
public interface IHotelServiceBindingService : IService<HotelServiceBinding>
{
    /// <summary>Bảng SÁU dòng cố định theo thứ tự ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT, CANCEL_FEE, COMPENSATION (R-02-12-19).</summary>
    /// <param name="command">Khách sạn đã chọn (tuỳ chọn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Sáu dòng, dòng chưa gán có <c>ServiceId</c> null.</returns>
    Task<APIResponse<List<HotelServiceBindingDTO>>> GetBindings(HotelServiceBindingBoardCommand command, CancellationToken ct = default);

    /// <summary>Danh sách khách sạn ĐƯỢC PHÉP của người dùng (A-88): hiện CHỈ khách sạn của vai trò.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các khách sạn được phép; mục của vai trò có <c>IsCurrent</c> = true.</returns>
    Task<APIResponse<List<HotelServiceBindingHotelOptionDTO>>> SearchHotels(CancellationToken ct = default);

    /// <summary>Dịch vụ đủ điều kiện gán cho một mã (R-02-12-10).</summary>
    /// <param name="command">Mã cấu hình + khách sạn + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 dịch vụ theo Mã tăng dần.</returns>
    Task<APIResponse<List<HotelServiceBindingServiceOptionDTO>>> SearchEligibleServices(HotelServiceBindingServiceLookupCommand command, CancellationToken ct = default);

    /// <summary>Gán (dòng chưa gán) hoặc Đổi (dòng đã gán) dịch vụ cho một mã (R-02-12-2…9).</summary>
    /// <param name="command">Khách sạn (lựa chọn) + mã + dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng sau khi lưu; hoặc lỗi dưới ô Dịch vụ.</returns>
    Task<APIResponse<HotelServiceBindingDTO>> SaveBinding(SaveHotelServiceBindingCommand command, CancellationToken ct = default);

    /// <summary>Bỏ gán một mã (R-02-12-16).</summary>
    /// <param name="bindingCode">Mã cấu hình.</param>
    /// <param name="command">Khách sạn (lựa chọn) + dịch vụ đang thấy ở dòng (<c>ExpectedServiceId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa bỏ gán; "Dữ liệu không tồn tại"; hoặc ERR-STATE khi dịch vụ đang gán đã đổi.</returns>
    Task<APIResponse<HotelServiceBindingDTO>> DeleteBinding(string bindingCode, DeleteHotelServiceBindingCommand command, CancellationToken ct = default);
}
