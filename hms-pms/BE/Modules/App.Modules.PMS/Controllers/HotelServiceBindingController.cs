using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Gán dịch vụ cấu hình (MOD-02 · F-02-12, module HotelServiceBinding) — route <c>api/main/HotelServiceBinding</c>, màn riêng «Gán dịch vụ cấu hình» (menu «Thiết lập ▸ Dịch vụ và sản phẩm» — sso-096). Năm action; mỗi action ĐÚNG MỘT quyền (R67 / R73):
/// <c>Index</c> (xem bảng sáu dòng, danh sách khách sạn được phép, dịch vụ đủ điều kiện) · <c>Edit</c> (Gán / Đổi) · <c>Delete</c> (Bỏ gán). <c>hotelId</c> client gửi chỉ là LỰA CHỌN — máy chủ kiểm thuộc tập được phép, khác ⇒ 403 (A-88).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class HotelServiceBindingController : BaseController<HotelServiceBinding, IHotelServiceBindingService>
{
    /// <summary>Hàm làm gì: khởi tạo controller với dịch vụ nghiệp vụ gán cấu hình. Tham số: <paramref name="service"/> — dịch vụ gán. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ nghiệp vụ gán dịch vụ cấu hình.</param>
    public HotelServiceBindingController(IHotelServiceBindingService service) : base(service)
    {
    }

    /// <summary>Bảng SÁU dòng cố định của khách sạn đã chọn.</summary>
    /// <param name="model">Khách sạn đã chọn (tuỳ chọn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Sáu dòng theo thứ tự danh mục.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetBindings")]
    public async Task<APIResponse<List<HotelServiceBindingDTO>>> GetBindings([FromQuery] HotelServiceBindingBoardCommand model, CancellationToken ct)
        => await Service.GetBindings(model, ct);

    /// <summary>Danh sách khách sạn được phép của người dùng (do máy chủ quyết định).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hiện CHỈ khách sạn của vai trò.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchHotels")]
    public async Task<APIResponse<List<HotelServiceBindingHotelOptionDTO>>> SearchHotels(CancellationToken ct)
        => await Service.SearchHotels(ct);

    /// <summary>Dịch vụ đủ điều kiện gán cho một mã (R-02-12-10).</summary>
    /// <param name="model">Mã cấu hình + khách sạn + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 dịch vụ.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchEligibleServices")]
    public async Task<APIResponse<List<HotelServiceBindingServiceOptionDTO>>> SearchEligibleServices([FromQuery] HotelServiceBindingServiceLookupCommand model, CancellationToken ct)
        => await Service.SearchEligibleServices(model, ct);

    /// <summary>Gán hoặc Đổi dịch vụ cho một mã cấu hình.</summary>
    /// <param name="value">Khách sạn (lựa chọn) + mã + dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng sau khi lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("SaveBinding")]
    public async Task<APIResponse<HotelServiceBindingDTO>> SaveBinding([FromBody] SaveHotelServiceBindingCommand value, CancellationToken ct)
        => await Service.SaveBinding(value, ct);

    /// <summary>Bỏ gán một mã cấu hình.</summary>
    /// <param name="bindingCode">Mã cấu hình.</param>
    /// <param name="model">Khách sạn đã chọn (tuỳ chọn) + dịch vụ đang thấy ở dòng (<c>ExpectedServiceId</c>, lệch ⇒ ERR-STATE).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa bỏ gán.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("DeleteBinding/{bindingCode}")]
    public async Task<APIResponse<HotelServiceBindingDTO>> DeleteBinding(string bindingCode, [FromQuery] DeleteHotelServiceBindingCommand model, CancellationToken ct)
        => await Service.DeleteBinding(bindingCode, model, ct);
}
