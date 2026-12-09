using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Cấu hình nhà cung cấp hoá đơn điện tử và thiết lập (<see cref="EInvoiceProviderConfig"/>; MOD-09 · F-09-04, module #33) — route <c>api/main/EInvoiceProvider</c>, 8 endpoint: đọc ×5 (Index) · Create · Edit · EditSetting.
/// KHÔNG Xoá (R-09-04-15), KHÔNG Kiểm tra kết nối (đợt sau, D87), KHÔNG Excel / hàng loạt. <c>HotelId</c> KHÔNG có ở bất kỳ tham số nào (A-83). Không phản hồi nào mang giá trị khoá (R-09-04-38).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class EInvoiceProviderController : BaseController<EInvoiceProviderConfig, IEInvoiceProviderService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ cấu hình. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ cấu hình.</param>
    public EInvoiceProviderController(IEInvoiceProviderService service) : base(service)
    {
    }

    /// <summary>Đầu trang: khách sạn, cấu hình hiệu lực, cảnh báo Thử (R-09-04-20, -42).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tóm tắt.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetOverview")]
    public async Task<APIResponse<EInvoiceProviderOverviewDTO>> GetOverview(CancellationToken ct)
        => await Service.GetOverviewAsync(ct);

    /// <summary>Dòng cấu hình phân trang (R-09-04-40).</summary>
    /// <param name="command">Phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<EInvoiceProviderConfigDTO>>> SearchPaged([FromQuery] EInvoiceProviderSearchPagedCommand command, CancellationToken ct)
        => await Service.SearchPagedAsync(command, ct);

    /// <summary>Một dòng cho hộp sửa kèm trạng thái khoá.</summary>
    /// <param name="id">Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<EInvoiceProviderConfigDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Bốn bộ chuyển đổi đã cài (MINVOICE · FAST · VIETTEL · SIMULATOR giả lập — #34 A-144) và bảng khả năng (chỉ đọc).</summary>
    /// <returns>Khai báo.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetAdapters")]
    public APIResponse<List<EInvoiceProviderAdapterDTO>> GetAdapters()
        => Service.GetAdapters();

    /// <summary>Thiết lập hiện hành hoặc mặc định (R-09-04-27).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thiết lập.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetSetting")]
    public async Task<APIResponse<EInvoiceSettingDTO>> GetSetting(CancellationToken ct)
        => await Service.GetSettingAsync(ct);

    /// <summary>Thêm cấu hình (đổi nhà cung cấp) — quyền Create riêng.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("CreateEInvoiceProvider")]
    public async Task<APIResponse<EInvoiceProviderSaveResultDTO>> CreateEInvoiceProvider([FromBody] CreateEInvoiceProviderCommand value, CancellationToken ct)
        => await Service.CreateEInvoiceProvider(value, ct);

    /// <summary>Sửa cấu hình.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<EInvoiceProviderSaveResultDTO>> Edit([FromBody] EditEInvoiceProviderCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Lưu thiết lập — quyền riêng EditSetting.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("EditSetting")]
    [HttpPut("EditSetting")]
    public async Task<APIResponse<EInvoiceSettingSaveResultDTO>> EditSetting([FromBody] EditEInvoiceSettingCommand value, CancellationToken ct)
        => await Service.EditSetting(value, ct);
}
