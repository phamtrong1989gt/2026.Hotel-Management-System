using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API Báo cáo khách (MOD-15 · F-15-14 Khách theo quốc tịch và hạng, F-15-15 Tỷ lệ huỷ và NoShow, F-15-16 Số đêm trung bình và số khách, F-15-17 Dịch vụ sử dụng, F-15-18 Thanh toán của khách, F-15-19 Báo cáo
/// theo đơn — module #48, A-133) — route <c>api/main/GuestReport</c>, 12 endpoint. Quyền theo <c>Controller/Action</c> ở SSO (A-09, DEV CHỐT 7): xem ⇒ <c>Index</c>; hộp chi tiết đơn ⇒ <c>Detail</c>; <c>Export</c>;
/// <c>Print</c>. KHÔNG Thêm / Sửa / Xoá / Nhập (module chỉ đọc — R-15-14-1). <c>HotelId</c> KHÔNG do client gửi (suy từ vai trò — A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class GuestReportController : BaseController<ReservationRoom, IGuestReportService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ Báo cáo khách. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ Báo cáo khách.</param>
    public GuestReportController(IGuestReportService service) : base(service)
    {
    }

    // ── READ (Index) ──

    /// <summary>Ngữ cảnh: D, mặc định ngày, trần, ô lọc.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<GuestReportContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>Ô lọc Đối tác (M6) — tìm qua máy chủ.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetPartners")]
    public async Task<APIResponse<List<GuestReportOptionDTO>>> GetPartners([FromQuery] GuestReportPartnerQuery model, CancellationToken ct)
        => await Service.GetPartners(model, ct);

    /// <summary>F-15-14 Khách theo quốc tịch và hạng khách (M1).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetGuestsByNationality")]
    public async Task<APIResponse<GuestReportGuestPageDTO>> GetGuestsByNationality([FromQuery] GuestReportRangeQuery model, CancellationToken ct)
        => await Service.GetGuestsByNationality(model, ct);

    /// <summary>F-15-15 Tỷ lệ huỷ và NoShow (M2).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetCancelNoShow")]
    public async Task<APIResponse<GuestReportCancelPageDTO>> GetCancelNoShow([FromQuery] GuestReportCancelQuery model, CancellationToken ct)
        => await Service.GetCancelNoShow(model, ct);

    /// <summary>F-15-16 Số đêm lưu trú trung bình và số khách (M3).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetStayLength")]
    public async Task<APIResponse<GuestReportStayPageDTO>> GetStayLength([FromQuery] GuestReportStayQuery model, CancellationToken ct)
        => await Service.GetStayLength(model, ct);

    /// <summary>F-15-17 Danh sách dịch vụ sử dụng (M4).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetServiceUsage")]
    public async Task<APIResponse<GuestReportServiceUsagePageDTO>> GetServiceUsage([FromQuery] GuestReportServiceUsageQuery model, CancellationToken ct)
        => await Service.GetServiceUsage(model, ct);

    /// <summary>F-15-18 Báo cáo thanh toán của khách (M5).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetGuestPayments")]
    public async Task<APIResponse<GuestReportPaymentPageDTO>> GetGuestPayments([FromQuery] GuestReportPaymentQuery model, CancellationToken ct)
        => await Service.GetGuestPayments(model, ct);

    /// <summary>F-15-19 Báo cáo theo đơn (M6) — lần gọi đầu.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetOrders")]
    public async Task<APIResponse<GuestReportOrderPageDTO>> GetOrders([FromQuery] GuestReportOrderQuery model, CancellationToken ct)
        => await Service.GetOrders(model, ct);

    /// <summary>F-15-19 lật trang (mã đơn của trang + mốc đọc).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetOrderRows")]
    public async Task<APIResponse<List<GuestReportOrderRowDTO>>> GetOrderRows([FromQuery] GuestReportOrderRowsQuery model, CancellationToken ct)
        => await Service.GetOrderRows(model, ct);

    // ── DETAIL ──

    /// <summary>F-15-19 hộp chi tiết một đơn (M7).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetOrderDetail")]
    public async Task<APIResponse<GuestReportOrderDetailDTO>> GetOrderDetail([FromQuery] GuestReportOrderDetailQuery model, CancellationToken ct)
        => await Service.GetOrderDetail(model, ct);

    // ── EXPORT / PRINT ──

    /// <summary>Xuất Excel báo cáo đang xem (LF-M15-02).</summary>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] GuestReportOutputCommand model, CancellationToken ct)
    {
        var result = await Service.Export(model, ct);
        return result.Status && result.Data is { } file
            ? File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName)
            : Ok(result);
    }

    /// <summary>In báo cáo đang xem (LF-M15-02): đầu báo cáo + mọi dòng.</summary>
    [AuthorizePermission("Print")]
    [HttpPost("Print")]
    public async Task<APIResponse<GuestReportPrintDTO>> Print([FromBody] GuestReportOutputCommand model, CancellationToken ct)
        => await Service.Print(model, ct);

    /// <summary>In báo cáo đang xem ra PDF (Report Service). Cùng quyền, trần dòng và nhật ký với <see cref="Print"/>. Tệp nằm trong phản hồi JSON để đi qua lớp mã hoá (không trả tệp thô).</summary>
    [AuthorizePermission("Print")]
    [HttpPost("PrintPdf")]
    public async Task<APIResponse<ExportFileDto>> PrintPdf([FromBody] GuestReportOutputCommand model, [FromServices] IPmsReportPrinter printer, CancellationToken ct)
    {
        var print = await Service.Print(model, ct);
        if (!print.Status || print.Data is not { } data) return APIResponseWith<ExportFileDto>.WithMessage(false, print.Message);
        return await printer.RenderAsync(() => PmsReportDocuments.Guest(data, model.ViewMode, printer.Fields), "BaoCaoKhach", ct);
    }
}
