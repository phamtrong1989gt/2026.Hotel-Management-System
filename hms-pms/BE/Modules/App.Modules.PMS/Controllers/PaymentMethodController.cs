using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// REST controller của hình thức thanh toán (<see cref="Payment"/>) — route <c>api/main/PaymentMethod</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/payment-method</c>); tên controller = tên module <c>PaymentMethod</c> ≠ entity gốc <c>Payment</c> (D-02, cùng kiểu <c>MeasureUnit</c> / <c>Unit</c>).
/// 14 endpoint: SearchPaged · Count · GetById · CountReferences · CountReferencesBatch · Create · Edit · Delete · BatchDelete · BatchActivate · BatchDeactivate · Export · ImportTemplate · Import.
/// Quyền = TÊN HÀNH ĐỘNG (R67): đọc / đếm → <c>Index</c>; Create / Edit / BatchActivate / BatchDeactivate / ImportTemplate / Import → <c>Edit</c>; Delete / BatchDelete → <c>Delete</c>; Export → <c>Export</c>;
/// <c>HashRole = MD5("paymentmethod/&lt;action&gt;")</c> đăng ký ở SSO (theo TÊN CONTROLLER, không theo entity).
/// Khoá Xuất / Nhập theo TÊN CONTROLLER <c>PaymentMethod</c> (thư mục <c>Export/PaymentMethod/</c>, keyed <c>"PaymentMethod"</c>) — như <c>UsersController</c> (<c>module: "Users"</c>) ở lõi; xem GAP G2 ở báo cáo bàn giao.
/// Phạm vi dữ liệu (A-97): mọi action chỉ làm việc trên bản ghi của khách sạn của vai trò; vi phạm khách sạn ⇒ 403, đơn vị chưa gán khách sạn ⇒ 400 (<c>HotelScopeViolationFilter</c>).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class PaymentMethodController : BaseController<Payment, IPaymentService>
{
    /// <summary>Tên module cho Xuất / Nhập Excel = thư mục cấu hình <c>Export/PaymentMethod/</c> và khoá keyed của bộ nhập; theo TÊN CONTROLLER, không theo entity <c>Payment</c> (GAP G2).</summary>
    private const string ExportImportKey = "PaymentMethod";

    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ hình thức thanh toán (giữ trong <c>Service</c> của lớp nền) và dịch vụ xuất Excel của lõi. Tham số: <paramref name="service"/> — dịch vụ hình thức thanh toán; <paramref name="exportService"/> — dịch vụ xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ hình thức thanh toán.</param>
    /// <param name="exportService">Dịch vụ xuất Excel theo cấu hình (<c>Export/PaymentMethod/export.json</c>).</param>
    public PaymentMethodController(IPaymentService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang hình thức thanh toán (mặc định 50 dòng, tối đa 100, Id giảm dần).</summary>
    /// <param name="model">Bộ lọc Mã / Tên / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang hình thức thanh toán.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<PaymentDTO>>> SearchPaged([FromQuery] PaymentSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Mã / Tên).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] PaymentCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp hình thức thanh toán mới nhất theo Id (trước khi mở hộp sửa).</summary>
    /// <param name="id">Id hình thức thanh toán.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<PaymentDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>
    /// Đếm số bản ghi đang tham chiếu một hình thức thanh toán theo từng bảng (Reservation) — giao diện gọi TRƯỚC khi hiện hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4).
    /// Quyền <c>Index</c> (đọc nông, chỉ số đếm — Q2: mặc định (A-81), chờ dev xác nhận; [NEEDS CONFIRMATION: Index hay Edit]).
    /// </summary>
    /// <param name="id">Id hình thức thanh toán.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<PaymentReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>
    /// Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-07-23) — giao diện gọi TRƯỚC <c>BatchDeactivate</c>; rỗng ⇒ ngừng thẳng không cần hộp.
    /// Quyền <c>Index</c> (đọc nông — Q2: mặc định (A-81), chờ dev xác nhận; [NEEDS CONFIRMATION: Index hay Edit]). POST vì danh sách Id dài.
    /// </summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng đang Sử dụng có số đếm &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpPost("CountReferencesBatch")]
    public async Task<APIResponse<List<PaymentBatchReferenceCountDTO>>> CountReferencesBatch([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.CountReferencesBatch(req, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm hình thức thanh toán.</summary>
    /// <param name="value">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Create")]
    public async Task<APIResponse<PaymentDTO>> Create([FromBody] CreatePaymentCommand value, CancellationToken ct)
        => await Service.Create(value, ct);

    /// <summary>Sửa hình thức thanh toán (không có luật xác nhận đổi tên).</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<PaymentDTO>> Edit([FromBody] EditPaymentCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Xoá thật hình thức thanh toán khi không còn đơn đặt phòng tham chiếu.</summary>
    /// <param name="id">Id hình thức thanh toán.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    [AuthorizePermission("Delete")]
    [HttpDelete("Delete/{id}")]
    public async Task<APIResponse<PaymentDTO>> Delete(int id, CancellationToken ct)
        => await Service.Delete(id, ct);

    // ──────────────────────────────────────────
    // ── BATCH (R-01-07-21…23) — quyền theo hành động đơn
    // ──────────────────────────────────────────

    /// <summary>Xoá thật hàng loạt — cần <c>ConfirmIrreversible = true</c> (ô «Tôi hiểu…»); dòng còn đơn đặt phòng tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Delete")]
    [HttpPost("BatchDelete")]
    public async Task<APIResponse<BatchActionResult>> BatchDelete([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeleteAsync(req, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> (non-atomic, bỏ qua dòng đã Sử dụng); quyền Edit như bản đơn (R67).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchActivate")]
    public async Task<APIResponse<BatchActionResult>> BatchActivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchActivateAsync(req, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> (non-atomic, bỏ qua dòng đã Ngừng); bước cảnh báo M6 là của giao diện; quyền Edit.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("BatchDeactivate")]
    public async Task<APIResponse<BatchActionResult>> BatchDeactivate([FromBody] BatchActionRequest req, CancellationToken ct)
        => await Service.BatchDeactivateAsync(req, ct);

    // ──────────────────────────────────────────
    // ── EXPORT / IMPORT (R-01-07-19, R-01-07-20)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách hình thức thanh toán — 2 chế độ: bộ lọc đang áp (toàn bộ kết quả khớp) | <c>SelectedIds</c> («Xuất đã chọn»). Cột từ <c>Export/PaymentMethod/export.json</c>.</summary>
    /// <param name="request">Thân xuất chuẩn <see cref="ExportRequest{T}"/> với bộ lọc <see cref="PaymentSearchPagedCommand"/>.</param>
    /// <param name="ct">Mã thông báo huỷ — dừng giữa các trang khi người dùng đóng trang.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index (R-01-07-19)
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<PaymentSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<Payment, PaymentDTO, PaymentSearchPagedCommand>(
                request, Service, module: ExportImportKey, action: "export", ct: ct));

    /// <summary>Tệp mẫu .xlsx (ghi chú + tiêu đề + dòng ví dụ) sinh từ <c>ImportSpec</c> — ba cột Mã · Tên · Trạng thái. Quyền Edit (nhập = thêm dòng).</summary>
    /// <param name="excel">Dịch vụ Excel nhập của lõi.</param>
    /// <param name="import">Bộ nhập keyed <c>"PaymentMethod"</c>.</param>
    /// <returns>Tệp mẫu .xlsx.</returns>
    [AuthorizePermission("Edit")]
    [HttpGet("ImportTemplate")]
    public IActionResult ImportTemplate([FromServices] IExcelImportService excel, [FromKeyedServices(ExportImportKey)] IImportService import)
        => ImportResultHelper.Template(excel, import);

    /// <summary>Nhập từ tệp .xlsx (multipart <c>file</c>); <c>dryRun=true</c> chỉ kiểm tra toàn tệp, không ghi; <c>dryRun=false</c> ghi từng dòng hợp lệ qua Create, bỏ qua dòng lỗi. Quyền Edit.</summary>
    /// <param name="file">Tệp .xlsx.</param>
    /// <param name="dryRun">true = chỉ kiểm tra.</param>
    /// <param name="import">Bộ nhập keyed <c>"PaymentMethod"</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả nhập theo số dòng.</returns>
    [AuthorizePermission("Edit")]
    [HttpPost("Import")]
    [RequestSizeLimit(ImportResultHelper.MaxFileBytes)]
    public async Task<APIResponse<ImportResultDTO>> Import(IFormFile? file, [FromQuery] bool dryRun, [FromKeyedServices(ExportImportKey)] IImportService import, CancellationToken ct)
        => await ImportResultHelper.Import(import, file, dryRun, ct);
}
