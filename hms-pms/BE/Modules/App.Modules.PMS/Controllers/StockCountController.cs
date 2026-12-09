using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Controller KIỂM KÊ (module #39 — MOD-12 F-12-04, F-12-06), route <c>api/main/StockCount</c>. Quyền (A-132; tệp luồng §3): <c>StockCount/Index</c> (danh sách M1 / M4, chip, ngữ cảnh, ô chọn) · <c>Detail</c> (mở phiếu + lưới dòng)
/// · <c>Create</c> (K60) · <c>Edit</c> (thao tác con — DEV CHỐT 5) · <c>Post</c> (K61 + Xác nhận tồn mới) · <c>Delete</c> (K62) · <c>Approve</c> (K63) · <c>Reject</c> (K64) · <c>StockSetting/Edit</c> (CF-21 — DEV CHỐT 6).
/// KHÔNG Export / Import / Batch (UI-12-04-9, UI-12-06-8).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class StockCountController : BaseController<StockCount, IStockCountService>
{
    /// <summary>Khởi tạo controller.</summary>
    /// <param name="service">Dịch vụ kiểm kê.</param>
    public StockCountController(IStockCountService service) : base(service)
    {
    }

    /// <summary>M1 — danh sách phiếu (F-12-04).</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang phiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<StockCountDTO>>> SearchPaged([FromQuery] StockCountSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Chip Trạng thái của M1.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EStockCountStatus>>>> Count([FromQuery] StockCountSearchPagedCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>M4 — phiếu để duyệt (F-12-06).</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang phiếu.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchReview")]
    public async Task<APIResponse<List<StockCountDTO>>> SearchReview([FromQuery] StockCountSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchReview(model, ct);

    /// <summary>Chip Trạng thái của M4.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReview")]
    public async Task<APIResponse<List<StatusCountDTO<EStockCountStatus>>>> CountReview([FromQuery] StockCountSearchPagedCommand model, CancellationToken ct)
        => await Service.CountReview(model, ct);

    /// <summary>M3 / M5 — đầu phiếu.</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đầu phiếu.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<StockCountDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Lưới dòng của M3 / M5.</summary>
    /// <param name="model">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("SearchLines")]
    public async Task<APIResponse<List<StockCountLineDTO>>> SearchLines([FromQuery] StockCountLineSearchCommand model, CancellationToken ct)
        => await Service.SearchLines(model, ct);

    /// <summary>Ngày hệ thống + kho + CF-21 + người xem.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<StockCountFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);

    /// <summary>Ô chọn sản phẩm theo dõi kho.</summary>
    /// <param name="model">Từ khoá + phiếu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách mục.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchProducts")]
    public async Task<APIResponse<List<StockProductOptionDTO>>> SearchProducts([FromQuery] StockCountProductLookupCommand model, CancellationToken ct)
        => await Service.SearchProducts(model, ct);

    /// <summary>K60 Lập phiếu — quyền RIÊNG <c>Create</c>.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("Create")]
    public async Task<APIResponse<StockCountSaveResultDTO>> Create([FromBody] CreateStockCountCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Lưu nháp (thao tác con của K60).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("SaveDraft")]
    public async Task<APIResponse<StockCountSaveResultDTO>> SaveDraft([FromBody] SaveStockCountDraftCommand value, CancellationToken ct)
        => await Service.SaveDraft(value, ct);

    /// <summary>Thêm sản phẩm.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("AddLine")]
    public async Task<APIResponse<StockCountSaveResultDTO>> AddLine([FromBody] AddStockCountLineCommand value, CancellationToken ct)
        => await Service.AddLine(value, ct);

    /// <summary>Thêm mọi sản phẩm theo dõi kho.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("AddAllLines")]
    public async Task<APIResponse<StockCountSaveResultDTO>> AddAllLines([FromBody] StockCountStateCommand value, CancellationToken ct)
        => await Service.AddAllLines(value, ct);

    /// <summary>Bỏ dòng.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("RemoveLine")]
    public async Task<APIResponse<StockCountSaveResultDTO>> RemoveLine([FromBody] RemoveStockCountLineCommand value, CancellationToken ct)
        => await Service.RemoveLine(value, ct);

    /// <summary>Lấy lại tồn.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("RefreshStock")]
    public async Task<APIResponse<StockCountSaveResultDTO>> RefreshStock([FromBody] StockCountStateCommand value, CancellationToken ct)
        => await Service.RefreshStock(value, ct);

    /// <summary>K62 Xoá phiếu nháp — POST có thân lệnh (ExpectedStatus / ExpectedUpdatedDate / RequestId).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("Delete")]
    public async Task<APIResponse<StockCountSaveResultDTO>> Delete([FromBody] StockCountStateCommand value, CancellationToken ct)
        => await Service.Delete(value, ct);

    /// <summary>K61 Ghi phiếu — quyền RIÊNG <c>Post</c>.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Post")]
    [HttpPost("Post")]
    public async Task<APIResponse<StockCountSaveResultDTO>> Post([FromBody] PostStockCountCommand value, CancellationToken ct)
        => await Service.Post(value, ct);

    /// <summary>Xác nhận tồn mới và ghi lại — quyền của Ghi phiếu.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Post")]
    [HttpPost("ConfirmPost")]
    public async Task<APIResponse<StockCountSaveResultDTO>> ConfirmPost([FromBody] PostStockCountCommand value, CancellationToken ct)
        => await Service.ConfirmPost(value, ct);

    /// <summary>K63 Duyệt — quyền RIÊNG <c>Approve</c>.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Approve")]
    [HttpPost("Approve")]
    public async Task<APIResponse<StockCountSaveResultDTO>> Approve([FromBody] ApproveStockCountCommand value, CancellationToken ct)
        => await Service.Approve(value, ct);

    /// <summary>K64 Từ chối — quyền RIÊNG <c>Reject</c>.</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Reject")]
    [HttpPost("Reject")]
    public async Task<APIResponse<StockCountSaveResultDTO>> Reject([FromBody] RejectStockCountCommand value, CancellationToken ct)
        => await Service.Reject(value, ct);

    /// <summary>Đặt ngưỡng CF-21 — quyền <c>StockSetting/Edit</c> (DEV CHỐT 6, A-132; controller ẨN đăng ký ở sso-113).</summary>
    /// <param name="value">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Edit", "StockSetting")]
    [HttpPost("SetThreshold")]
    public async Task<APIResponse<StockCountSettingResultDTO>> SetThreshold([FromBody] SetStockCountThresholdCommand value, CancellationToken ct)
        => await Service.SetThreshold(value, ct);
}
