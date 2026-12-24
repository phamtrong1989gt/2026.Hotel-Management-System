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
/// Ca làm việc (<see cref="Shift"/>; MOD-10 · F-10-01…06, module #26) — route <c>api/main/Shift</c>, 20 endpoint (≤ 25): đọc ×10 (Index / Detail) · ghi ×10 (quyền RIÊNG theo tệp luồng §3: Open · Close · WithdrawClose · Approve · Reject · ForceClose; Edit cho tham số F-10-06).
/// KHÔNG Xuất / Nhập Excel, KHÔNG Delete (SRS «không xuất file»; ca Closed bất biến). Mọi lệnh ghi mang <c>RequestId</c> (DC-08).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ShiftController : BaseController<Shift, IShiftService>
{
    // Phụ lục của bản in: cùng cỡ trang và trần số trang với hộp báo cáo.
    private const int AppendixPageSize = 50;
    private const int MaxAppendixPages = 200;

    /// <summary>Khởi tạo controller với dịch vụ ca.</summary>
    /// <param name="service">Dịch vụ ca làm việc.</param>
    public ShiftController(IShiftService service) : base(service)
    {
    }

    // ── READ ──

    /// <summary>«Ca của tôi» (M1 / M4 / M5; R-10-01-29; không kèm số tiền mặt phải có trong két).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetCurrent")]
    public async Task<APIResponse<ShiftCurrentDTO>> GetCurrent(CancellationToken ct)
        => await Service.GetCurrent(ct);

    /// <summary>Phiếu đóng ca của ca đang mở của người đăng nhập (M4 / M5; R-10-02-8) — cùng quyền với đóng ca.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phiếu đóng ca.</returns>
    [AuthorizePermission("Close")]
    [HttpGet("GetCloseSheet")]
    public async Task<APIResponse<ShiftCloseSheetDTO>> GetCloseSheet(CancellationToken ct)
        => await Service.GetCloseSheet(ct);

    /// <summary>Chi tiết một khoản của «Tiền trong ca» (thu / hoàn / nộp két / chi) của ca đang mở của người đăng nhập (decisions #41) — cùng quyền với phiếu đóng ca.</summary>
    /// <param name="model">Loại khoản + phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng chi tiết.</returns>
    [AuthorizePermission("Close")]
    [HttpGet("GetCashLines")]
    public async Task<APIResponse<ShiftCashLinesPageDTO>> GetCashLines([FromQuery] ShiftCashLinesCommand model, CancellationToken ct)
        => await Service.GetCashLines(model, ct);

    /// <summary>Ngữ cảnh hộp Mở ca (M2; số bàn giao, ca chọn sẵn, lý do chặn).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetOpenContext")]
    public async Task<APIResponse<ShiftOpenContextDTO>> GetOpenContext(CancellationToken ct)
        => await Service.GetOpenContext(ct);

    /// <summary>Danh sách ca (M14) và ca chưa đóng (M12).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ShiftDTO>>> SearchPaged([FromQuery] ShiftSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Số ca theo từng trạng thái cho hàng chip của «Tất cả ca» (cùng quyền và bộ lọc với SearchPaged, trừ trạng thái).</summary>
    /// <param name="model">Bộ lọc (bỏ qua trạng thái).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EShiftStatus>>>> Count([FromQuery] ShiftSearchPagedCommand model, CancellationToken ct)
        => await Service.Count(model, ct);

    /// <summary>Báo cáo bàn giao ca (M15) — quyền RIÊNG Detail.</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ShiftReportDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    /// <summary>Bảng giao dịch của ca (phụ lục báo cáo).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("SearchTransactions")]
    public async Task<APIResponse<List<ShiftTransactionDTO>>> SearchTransactions([FromQuery] ShiftTransactionSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchTransactionsAsync(model, ct);

    /// <summary>
    /// Báo cáo bàn giao ca ra PDF (M15): cùng dữ liệu và cùng quyền Detail với hộp báo cáo (chủ ca của ca chưa đóng vẫn không thấy số tiền kỳ vọng). KHÔNG nhật ký (R-10-05-31).
    /// </summary>
    [AuthorizePermission("Detail")]
    [HttpPost("ReportPdf")]
    public async Task<APIResponse<ExportFileDto>> ReportPdf([FromBody] ShiftReportPdfCommand model, [FromServices] IPmsReportPrinter printer, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var report = await Service.GetById(model.Id, ct);
        if (!report.Status || report.Data is not { } data)
            return APIResponseWith<ExportFileDto>.WithMessage(false, report.Message);

        var appendix = new List<ShiftTransactionDTO>();
        if (model.WithAppendix && !data.NumbersHidden)
        {
            for (var page = 1; page <= MaxAppendixPages; page++)
            {
                var part = await Service.SearchTransactionsAsync(new ShiftTransactionSearchPagedCommand { ShiftId = model.Id, PageIndex = page, PageSize = AppendixPageSize }, ct);
                if (!part.Status)
                    return APIResponseWith<ExportFileDto>.WithMessage(false, "Không nạp đủ danh sách giao dịch, hãy thử lại");
                appendix.AddRange(part.Data ?? []);
                if ((part.Data?.Count ?? 0) < AppendixPageSize)
                    break;
            }
        }

        return await printer.RenderAsync(() => PmsReportDocuments.Shift(data, appendix), $"BaoCaoBanGiaoCa_{model.Id}", ct);
    }

    /// <summary>Người có ca ở khách sạn đang làm việc (ô lọc «Người dùng» / «Chủ ca»).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchUsers")]
    public async Task<APIResponse<List<ShiftUserLookupDTO>>> SearchUsers([FromQuery] string? key, CancellationToken ct)
        => await Service.SearchUsersAsync(key, ct);

    /// <summary>Danh sách yêu cầu đóng ca (M8).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchCloseRequests")]
    public async Task<APIResponse<List<ShiftCloseRequestDTO>>> SearchCloseRequests([FromQuery] ShiftCloseRequestSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchCloseRequestsAsync(model, ct);

    /// <summary>Số yêu cầu đóng ca theo trạng thái (hàng chip hộp «Chờ duyệt»).</summary>
    /// <param name="model">Bộ lọc (bỏ qua trạng thái).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("CountCloseRequests")]
    public async Task<APIResponse<List<StatusCountDTO<EShiftCloseRequestStatus>>>> CountCloseRequests([FromQuery] ShiftCloseRequestSearchPagedCommand model, CancellationToken ct)
        => await Service.CountCloseRequestsAsync(model, ct);

    /// <summary>Xem một yêu cầu đóng ca (M11).</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetCloseRequestById/{id}")]
    public async Task<APIResponse<ShiftCloseRequestDTO>> GetCloseRequestById(int id, CancellationToken ct)
        => await Service.GetCloseRequestById(id, ct);

    /// <summary>Sáu tham số kiểm soát ca (M16).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetSetting")]
    public async Task<APIResponse<ShiftSettingDTO>> GetSetting(CancellationToken ct)
        => await Service.GetSetting(ct);

    // ── WRITE ──

    /// <summary>K26 Mở ca.</summary>
    [AuthorizePermission("Open")]
    [HttpPost("Open")]
    public async Task<APIResponse<ShiftSaveResultDTO>> Open([FromBody] OpenShiftCommand value, CancellationToken ct)
        => await Service.Open(value, ct);

    /// <summary>Sửa tiền đầu ca (không là key; chung quyền Open — bài học #28).</summary>
    [AuthorizePermission("Open")]
    [HttpPost("EditOpening")]
    public async Task<APIResponse<ShiftSaveResultDTO>> EditOpening([FromBody] EditShiftOpeningCommand value, CancellationToken ct)
        => await Service.EditOpening(value, ct);

    /// <summary>Xem chênh lệch của chủ ca (bước một của K27).</summary>
    [AuthorizePermission("Close")]
    [HttpPost("ViewDifference")]
    public async Task<APIResponse<ShiftDifferenceResultDTO>> ViewDifference([FromBody] ShiftViewDifferenceCommand value, CancellationToken ct)
        => await Service.ViewDifference(value, ct);

    /// <summary>K27 Đóng ca.</summary>
    [AuthorizePermission("Close")]
    [HttpPost("Close")]
    public async Task<APIResponse<ShiftSaveResultDTO>> Close([FromBody] CloseShiftCommand value, CancellationToken ct)
        => await Service.Close(value, ct);

    /// <summary>K28 Rút yêu cầu đóng ca.</summary>
    [AuthorizePermission("WithdrawClose")]
    [HttpPost("WithdrawClose")]
    public async Task<APIResponse<ShiftSaveResultDTO>> WithdrawClose([FromBody] WithdrawShiftCloseCommand value, CancellationToken ct)
        => await Service.WithdrawClose(value, ct);

    /// <summary>K29 Duyệt yêu cầu đóng ca.</summary>
    [AuthorizePermission("Approve")]
    [HttpPost("Approve")]
    public async Task<APIResponse<ShiftSaveResultDTO>> Approve([FromBody] DecideShiftCloseRequestCommand value, CancellationToken ct)
        => await Service.Approve(value, ct);

    /// <summary>K30 Từ chối yêu cầu đóng ca.</summary>
    [AuthorizePermission("Reject")]
    [HttpPost("Reject")]
    public async Task<APIResponse<ShiftSaveResultDTO>> Reject([FromBody] DecideShiftCloseRequestCommand value, CancellationToken ct)
        => await Service.Reject(value, ct);

    /// <summary>Xem chênh lệch của quản lý (bước một của K31).</summary>
    [AuthorizePermission("ForceClose")]
    [HttpPost("ForceViewDifference")]
    public async Task<APIResponse<ShiftDifferenceResultDTO>> ForceViewDifference([FromBody] ShiftViewDifferenceCommand value, CancellationToken ct)
        => await Service.ForceViewDifference(value, ct);

    /// <summary>K31 Đóng cưỡng bức.</summary>
    [AuthorizePermission("ForceClose")]
    [HttpPost("ForceClose")]
    public async Task<APIResponse<ShiftSaveResultDTO>> ForceClose([FromBody] ForceCloseShiftCommand value, CancellationToken ct)
        => await Service.ForceClose(value, ct);

    /// <summary>Lưu sáu tham số kiểm soát ca (F-10-06; quyền sửa chuẩn Edit — R67).</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("SaveSetting")]
    public async Task<APIResponse<ShiftSettingSaveResultDTO>> SaveSetting([FromBody] SaveShiftSettingCommand value, CancellationToken ct)
        => await Service.SaveSetting(value, ct);
}
