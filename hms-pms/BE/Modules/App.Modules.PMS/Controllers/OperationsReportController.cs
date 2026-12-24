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
/// API Báo cáo vận hành (MOD-15 · F-15-05 Sổ công nợ đang mở, F-15-06 Khách đến và đi, F-15-07 Báo cáo nhanh cuối ngày, F-15-09 Tồn kho, F-15-10 Dashboard, F-15-12 Kiểm soát nội bộ — module #47, A-128) —
/// route <c>api/main/OperationsReport</c>, 17 endpoint. Quyền theo <c>Controller/Action</c> ở SSO (A-09): xem ⇒ <c>Index</c>; hộp chi tiết ⇒ <c>Detail</c>; <c>Export</c>; <c>Print</c>.
/// KHÔNG Thêm / Sửa / Xoá / Nhập (module chỉ đọc — R-15-05-2). <c>HotelId</c> KHÔNG do client gửi (suy từ vai trò — A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class OperationsReportController : BaseController<ReservationRoom, IOperationsReportService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ Báo cáo vận hành. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ Báo cáo vận hành.</param>
    public OperationsReportController(IOperationsReportService service) : base(service)
    {
    }

    // ── READ (Index) ──

    /// <summary>Ngữ cảnh: D, mặc định ngày, trần, ô lọc.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<OperationsReportContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>Ô Đối tác của City Ledger.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetPartners")]
    public async Task<APIResponse<List<OperationsReportOptionDTO>>> GetPartners([FromQuery] OperationsReportPartnerQuery model, CancellationToken ct)
        => await Service.GetPartners(model, ct);

    /// <summary>F-15-05 thẻ Guest Ledger (M1).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetGuestLedger")]
    public async Task<APIResponse<OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>>> GetGuestLedger([FromQuery] OperationsReportGuestLedgerQuery model, CancellationToken ct)
        => await Service.GetGuestLedger(model, ct);

    /// <summary>F-15-05 thẻ Tiền cọc nhận trước (M1).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetDeposits")]
    public async Task<APIResponse<OperationsReportPageDTO<OperationsReportDepositRowDTO>>> GetDeposits([FromQuery] OperationsReportDepositQuery model, CancellationToken ct)
        => await Service.GetDeposits(model, ct);

    /// <summary>F-15-05 thẻ City Ledger (M1).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetCityLedger")]
    public async Task<APIResponse<OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>>> GetCityLedger([FromQuery] OperationsReportCityLedgerQuery model, CancellationToken ct)
        => await Service.GetCityLedger(model, ct);

    /// <summary>F-15-06 Khách đến và đi (M4).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetArrivalDeparture")]
    public async Task<APIResponse<OperationsReportArrivalPageDTO>> GetArrivalDeparture([FromQuery] OperationsReportArrivalQuery model, CancellationToken ct)
        => await Service.GetArrivalDeparture(model, ct);

    /// <summary>F-15-06 phòng-đơn của một đơn khi Gom theo đơn (M5).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetArrivalDepartureRooms")]
    public async Task<APIResponse<List<OperationsReportArrivalRowDTO>>> GetArrivalDepartureRooms([FromQuery] OperationsReportArrivalRoomsQuery model, CancellationToken ct)
        => await Service.GetArrivalDepartureRooms(model, ct);

    /// <summary>F-15-07 Báo cáo nhanh cuối ngày (M6).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetDailyFlash")]
    public async Task<APIResponse<OperationsReportDailyFlashDTO>> GetDailyFlash([FromQuery] OperationsReportDayQuery model, CancellationToken ct)
        => await Service.GetDailyFlash(model, ct);

    /// <summary>F-15-09 Báo cáo tồn kho (M7).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetStock")]
    public async Task<APIResponse<OperationsReportPageDTO<OperationsReportStockRowDTO>>> GetStock([FromQuery] OperationsReportStockQuery model, CancellationToken ct)
        => await Service.GetStock(model, ct);

    /// <summary>F-15-10 Dashboard (M9). Số tiền chỉ cho vai trò giữ <c>RevenueReport/Index</c> — kiểm Ở MÁY CHỦ (R-15-10-29), không đổi quyền của action.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetDashboard")]
    public async Task<APIResponse<OperationsReportDashboardDTO>> GetDashboard([FromQuery] OperationsReportDayQuery model, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.GetDashboard(model, PermissionFilter.Holds(HttpContext, users, OperationsReportRules.RevenueController, "Index"), ct);

    /// <summary>F-15-10 Dashboard (M9, Gói B): Khách đến và đi, Tình trạng phòng, bộ đếm «Cần chú ý». Quyền TỪNG nguồn (<c>Index</c> của Sơ đồ phòng, Đóng ngày, Ca, Đặt phòng, Khiếu nại) kiểm Ở MÁY CHỦ (R-15-10-41).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetOverview")]
    public async Task<APIResponse<OperationsReportOverviewDTO>> GetOverview([FromQuery] OperationsReportDayQuery model, [FromServices] IOperationsReportOverviewService overview,
        [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
    {
        bool Holds(string controller) => PermissionFilter.Holds(HttpContext, users, controller, "Index");
        var rights = new OperationsReportOverviewRights(Holds("RoomPlan"), Holds("NightAudit"), Holds("Shift"), Holds("Reservation"), Holds("Complaint"));
        return await overview.GetOverview(model, rights, ct);
    }

    /// <summary>F-15-12 Kiểm soát nội bộ (M10).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetInternalControl")]
    public async Task<APIResponse<OperationsReportInternalControlDTO>> GetInternalControl([FromQuery] OperationsReportInternalControlQuery model, CancellationToken ct)
        => await Service.GetInternalControl(model, ct);

    // ── DETAIL ──

    /// <summary>Hộp chi tiết tiền cọc (M2).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetDepositDetail")]
    public async Task<APIResponse<List<OperationsReportDepositBillDTO>>> GetDepositDetail([FromQuery] OperationsReportReservationQuery model, CancellationToken ct)
        => await Service.GetDepositDetail(model, ct);

    /// <summary>Hộp chi tiết công nợ đối tác (M3).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetCityLedgerDetail")]
    public async Task<APIResponse<List<OperationsReportCityLedgerDetailRowDTO>>> GetCityLedgerDetail([FromQuery] OperationsReportCityLedgerDetailQuery model, CancellationToken ct)
        => await Service.GetCityLedgerDetail(model, ct);

    /// <summary>Hộp biến động kho (M8).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetStockMovements")]
    public async Task<APIResponse<List<OperationsReportStockMovementRowDTO>>> GetStockMovements([FromQuery] OperationsReportStockMovementQuery model, CancellationToken ct)
        => await Service.GetStockMovements(model, ct);

    // ── EXPORT / PRINT ──

    /// <summary>Xuất Excel (ghi nhật ký TRƯỚC; trả tệp).</summary>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] OperationsReportOutputCommand model, CancellationToken ct)
    {
        var result = await Service.Export(model, ct);
        return result.Status && result.Data is { } file
            ? File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName)
            : Ok(result);
    }

    /// <summary>In (ghi nhật ký TRƯỚC; trả mọi dòng + đầu báo cáo).</summary>
    [AuthorizePermission("Print")]
    [HttpPost("Print")]
    public async Task<APIResponse<OperationsReportPrintDTO>> Print([FromBody] OperationsReportOutputCommand model, CancellationToken ct)
        => await Service.Print(model, ct);

    /// <summary>In báo cáo đang xem ra PDF (Report Service). Cùng quyền, trần dòng và nhật ký với <see cref="Print"/>. Tệp nằm trong phản hồi JSON để đi qua lớp mã hoá (không trả tệp thô).</summary>
    [AuthorizePermission("Print")]
    [HttpPost("PrintPdf")]
    public async Task<APIResponse<ExportFileDto>> PrintPdf([FromBody] OperationsReportOutputCommand model, [FromServices] IPmsReportPrinter printer, CancellationToken ct)
    {
        var print = await Service.Print(model, ct);
        if (!print.Status || print.Data is not { } data) return APIResponseWith<ExportFileDto>.WithMessage(false, print.Message);
        return await printer.RenderAsync(() => PmsReportDocuments.Operations(data, model, printer.Fields), "BaoCaoVanHanh", ct);
    }
}
