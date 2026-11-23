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
/// REST controller của KHÁCH SẠN (<see cref="Hotel"/>, MOD-02 · F-02-01) — route <c>api/main/Hotel</c> (khoá cấu hình logic <c>Main</c>, FE <c>features/main/hotel</c>); tên controller = tên module = tên entity gốc.
/// 10 endpoint: SearchPaged · Count · GetById · CreateHotel (K77) · Edit · ChannelSync · CountReferences · SearchDepartments · GetDefaultRateOptions · Export. KHÔNG Delete / Import / hàng loạt (R-02-01-36). Controller KHÔNG lọc theo khách sạn của vai trò:
/// <c>Hotel</c> là dữ liệu CHUNG, ai có quyền <c>Hotel/Edit</c> sửa được MỌI khách sạn (R-02-01-48, D12); chạy bình thường khi đơn vị của vai trò CHƯA ánh xạ khách sạn nào (khách sạn đầu tiên) — không cần đánh dấu action (README H1).
/// Quyền = TÊN HÀNH ĐỘNG (R67 / R73; <c>HashRole = MD5("hotel/&lt;action&gt;")</c> đăng ký ở SSO): đọc / đếm / tìm đơn vị → <c>Index</c>; GetById · GetDefaultRateOptions → <c>Detail</c>; Edit → <c>Edit</c>; Export → <c>Export</c> (RIÊNG);
/// <c>CreateHotel</c> → <c>Create</c> (quyền RIÊNG khai tường minh — GAP G1: bảng R67 ép action tên <c>Create</c> về <c>Edit</c>, nên action đặt tên <c>CreateHotel</c>; quyền SSO vẫn là <c>Hotel/Create</c>; đường ghi hẹp H1b KHÔNG tự kiểm quyền người gọi);
/// <c>ChannelSync</c> → <c>ChannelSync</c> (nhạy cảm, tách người làm — R-02-01-44; <c>default: deny</c> CHƯA biểu diễn được — GAP G3, dev chấp nhận, ghi nợ). Cấu hình xuất ở <c>App.Api.PMS/Export/Hotel/export.json</c> (thư mục theo TÊN CONTROLLER).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class HotelController : BaseController<Hotel, IHotelService>
{
    /// <summary>Tên module cho Xuất Excel = thư mục cấu hình <c>Export/Hotel/</c>; theo TÊN CONTROLLER (khớp tên entity).</summary>
    private const string ExportKey = "Hotel";

    private readonly IExportService _exportService;

    /// <summary>
    /// Hàm làm gì: khởi tạo controller với dịch vụ khách sạn (giữ trong <c>Service</c> của lớp nền) và dịch vụ xuất Excel của lõi. Tham số: <paramref name="service"/> — dịch vụ khách sạn; <paramref name="exportService"/> — dịch vụ xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="service">Dịch vụ khách sạn.</param>
    /// <param name="exportService">Dịch vụ xuất Excel theo cấu hình (<c>Export/Hotel/export.json</c>).</param>
    public HotelController(IHotelService service, IExportService exportService) : base(service)
    {
        _exportService = exportService;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang khách sạn (mặc định 50 dòng, tối đa 100, Code tăng dần) — MỌI khách sạn kể cả Ngừng sử dụng.</summary>
    /// <param name="model">Bộ lọc Mã / Tên / MST / Điện thoại / Email / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang khách sạn.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<HotelDTO>>> SearchPaged([FromQuery] HotelSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (theo bộ lọc Mã / Tên / MST / Điện thoại / Email).</summary>
    /// <param name="model">Bộ lọc như SearchPaged (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count([FromQuery] HotelCountCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Nạp khách sạn mới nhất theo Id (trước khi mở hộp khách sạn) — kèm kết nối kênh bán + người sửa cuối.</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<HotelDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Đếm số bản ghi đang tham chiếu khách sạn theo từng bảng (DC-12) — giao diện gọi TRƯỚC khi hiện hộp cảnh báo Ngừng sử dụng M5. Quyền <c>Index</c> (đọc nông, chỉ số đếm — dev xác nhận Q4).</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountReferences/{id}")]
    public async Task<APIResponse<List<HotelReferenceCountDTO>>> CountReferences(int id, CancellationToken ct)
        => await Service.CountReferences(id, ct);

    /// <summary>Tìm đơn vị cho ô «Đơn vị / Mã» (mã khác rỗng, Status true, chưa gắn khách sạn — trừ khách sạn đang sửa). Quyền <c>Index</c> (danh bạ đơn vị đọc nông — dev xác nhận Q4).</summary>
    /// <param name="model">Từ khoá + khách sạn đang sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 20 đơn vị (Code, Name, Id đơn vị).</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchDepartments")]
    public async Task<APIResponse<List<HotelDepartmentOptionDTO>>> SearchDepartments([FromQuery] HotelDepartmentLookupCommand model, CancellationToken ct)
        => await Service.SearchDepartments(model, ct);

    /// <summary>Hai danh sách mức mặc định chọn được (phí dịch vụ, thuế) của MỘT khách sạn đang mở. Quyền <c>Detail</c> (cùng nhịp mở hộp với GetById — dev xác nhận Q4).</summary>
    /// <param name="id">Id khách sạn ĐANG MỞ (không phải khách sạn của vai trò).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hai danh sách mức; hoặc «Dữ liệu không tồn tại».</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetDefaultRateOptions/{id}")]
    public async Task<APIResponse<HotelDefaultRateOptionsDTO>> GetDefaultRateOptions(int id, CancellationToken ct)
        => await Service.GetDefaultRateOptions(id, ct);

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>
    /// THÊM khách sạn — K77: MỘT giao dịch (Hotel + 3 mức thuế phí + Kho chính + EV-18 + nhật ký <c>CreateHotel</c>). Quyền RIÊNG <c>Create</c> (CHECKLIST H1b điều 2 — đường ghi hẹp không tự kiểm quyền).
    /// </summary>
    /// <param name="value">Dữ liệu thêm (kèm ngày hệ thống bắt đầu + cờ xác nhận cảnh báo mềm).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn vừa tạo, hoặc lỗi dưới đúng ô / danh sách cảnh báo mềm cần xác nhận.</returns>
    [AuthorizePermission("Create")]
    [HttpPost("CreateHotel")]
    public async Task<APIResponse<HotelDTO>> CreateHotel([FromBody] CreateHotelCommand value, CancellationToken ct)
        => await Service.CreateHotel(value, ct);

    /// <summary>Sửa khách sạn (kể cả Ngừng sử dụng / bật lại) — không ghi kết nối kênh bán; đổi Code, MST / email / điện thoại sai dạng và Ngừng sử dụng còn tham chiếu cần cờ xác nhận.</summary>
    /// <param name="value">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn đã lưu, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("Edit")]
    [HttpPut("Edit")]
    public async Task<APIResponse<HotelDTO>> Edit([FromBody] EditHotelCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    /// <summary>Bật / tắt KẾT NỐI KÊNH BÁN kèm lý do bắt buộc (1–500 ký tự). Quyền RIÊNG <c>ChannelSync</c> (nhạy cảm — R-02-01-44).</summary>
    /// <param name="value">Id, giá trị mới, lý do.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn mới nhất, hoặc lý do bị từ chối.</returns>
    [AuthorizePermission("ChannelSync")]
    [HttpPost("ChannelSync")]
    public async Task<APIResponse<HotelDTO>> ChannelSync([FromBody] HotelChannelSyncCommand value, CancellationToken ct)
        => await Service.ChannelSync(value, ct);

    // ──────────────────────────────────────────
    // ── EXPORT (R-02-01-51 + prep-prompt)
    // ──────────────────────────────────────────

    /// <summary>Xuất Excel danh sách khách sạn — 2 chế độ: bộ lọc đang áp (toàn bộ kết quả khớp) | <c>SelectedIds</c> («Xuất đã chọn»). Cột từ <c>Export/Hotel/export.json</c>. KHÔNG có <c>ExportDetail</c> (dev chọn không thêm).</summary>
    /// <param name="request">Thân xuất chuẩn <see cref="ExportRequest{T}"/> với bộ lọc <see cref="HotelSearchPagedCommand"/>.</param>
    /// <param name="ct">Mã thông báo huỷ — dừng giữa các trang khi người dùng đóng trang.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]   // R67 — quyền RIÊNG, KHÔNG dùng Index
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<HotelSearchPagedCommand> request, CancellationToken ct = default)
        => ExportResultHelper.ToFileOrBadRequest(
            await _exportService.ExportAsync<Hotel, HotelDTO, HotelSearchPagedCommand>(
                request, Service, module: ExportKey, action: "export", ct: ct));
}
