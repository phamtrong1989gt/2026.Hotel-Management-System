using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Folio / sổ giao dịch của đơn (<see cref="Transaction"/>; MOD-08 · F-08-01, 02, 03, 04, 10, module #31 ĐỢT 1 — A-110) — route <c>api/main/Folio</c>, 29 endpoint (16 đợt 1 + 7 đợt 2 + 4 đợt 3 ở tệp partial <c>FolioController.Ops.cs</c> + xem trước tiền + phần Folio của danh sách đơn): đọc ×12 (Index / Detail / ReceiptView / CheckoutCondition / xem trước PostRoomCharge) · ghi ×17 (quyền RIÊNG theo tệp luồng §3 và A-110 mục 8:
/// SavePageInfo · ClearPageInfo · PostService · AdjustPartial · PostCompensation · PostDiscount · PostPayment · CancelTransaction · Edit = lưu cấu hình số trang F-08-10).
/// KHÔNG Xuất / Nhập Excel, KHÔNG Delete (sổ cái chỉ ghi thêm; huỷ = ghi giao dịch đảo dấu). Mọi lệnh ghi tiền mang <c>ExpectedDate</c> và <c>RequestId</c> (DC-08). Hành động nhạy cảm (<c>CancelTransaction</c>, <c>PostDiscount</c>, <c>PostCompensation</c>) khai <c>default: deny</c> ở script SSO.
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public partial class FolioController : BaseController<Transaction, IFolioService>
{
    /// <summary>Khởi tạo controller với dịch vụ Folio.</summary>
    /// <param name="service">Dịch vụ Folio.</param>
    public FolioController(IFolioService service) : base(service)
    {
    }

    // ── READ ──

    /// <summary>Màn Folio của một đơn (M1): tiêu đề, tổng hợp, thẻ Folio, thẻ Trang.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetFolio")]
    public async Task<APIResponse<FolioOverviewDTO>> GetFolio([FromQuery] FolioOverviewQuery model, CancellationToken ct)
        => await Service.GetFolio(model, ct);

    /// <summary>Bảng giao dịch của Folio và trang đang chọn (M1; phân trang, lọc, nhóm ở máy chủ).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchTransactions")]
    public async Task<APIResponse<FolioTransactionPageDTO>> SearchTransactions([FromQuery] FolioTransactionSearchCommand model, CancellationToken ct)
        => await Service.SearchTransactions(model, ct);

    /// <summary>Bảng bill của đơn (M1, VW-22).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchBills")]
    public async Task<APIResponse<List<FolioBillDTO>>> SearchBills([FromQuery] FolioBillSearchCommand model, CancellationToken ct)
        => await Service.SearchBills(model, ct);

    /// <summary>Mã phòng và Folio còn nợ của các đơn đang hiện ở danh sách chọn đơn.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetOrderSummaries")]
    public async Task<APIResponse<List<FolioOrderSummaryDTO>>> GetOrderSummaries([FromQuery] FolioOrderSummaryQuery model, CancellationToken ct)
        => await Service.GetOrderSummaries(model, ct);

    /// <summary>Ngữ cảnh các hộp ghi (M5, M8, M9, M10).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetPostContext")]
    public async Task<APIResponse<FolioPostContextDTO>> GetPostContext([FromQuery] FolioPostContextQuery model, CancellationToken ct)
        => await Service.GetPostContext(model, ct);

    /// <summary>Thông tin khách của một bill (M3).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetPageInfo")]
    public async Task<APIResponse<FolioPageInfoDTO>> GetPageInfo([FromQuery] FolioPageInfoQuery model, CancellationToken ct)
        => await Service.GetPageInfo(model, ct);

    /// <summary>Cấu hình Folio của khách sạn (M25).</summary>
    [AuthorizePermission("Index")]
    [HttpGet("GetSetting")]
    public async Task<APIResponse<FolioSettingDTO>> GetSetting(CancellationToken ct)
        => await Service.GetSetting(ct);

    /// <summary>Chi tiết một giao dịch, chỉ đọc (M2) — quyền RIÊNG Detail.</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetTransaction/{id}")]
    public async Task<APIResponse<FolioTransactionDetailDTO>> GetTransaction(int id, CancellationToken ct)
        => await Service.GetTransaction(id, ct);

    // ── WRITE ──

    /// <summary>Lưu thông tin khách của một bill (M3; TX-26).</summary>
    [AuthorizePermission("SavePageInfo")]
    [HttpPost("SavePageInfo")]
    public async Task<APIResponse<FolioPageInfoSaveResultDTO>> SavePageInfo([FromBody] SaveFolioPageInfoCommand value, CancellationToken ct)
        => await Service.SavePageInfo(value, ct);

    /// <summary>Xoá thông tin khách của mọi bill của đơn (M4; XF-24, TX-27) — hành động nhạy cảm.</summary>
    [AuthorizePermission("ClearPageInfo")]
    [HttpPost("ClearPageInfo")]
    public async Task<APIResponse<FolioClearResultDTO>> ClearPageInfo([FromBody] ClearFolioPageInfoCommand value, CancellationToken ct)
        => await Service.ClearPageInfo(value, ct);

    /// <summary>Thêm giao dịch dịch vụ / bán theo sản phẩm (M5; K13, TX-05).</summary>
    [AuthorizePermission("PostService")]
    [HttpPost("PostService")]
    public async Task<APIResponse<FolioPostResultDTO>> PostService([FromBody] PostFolioServiceCommand value, CancellationToken ct)
        => await Service.PostService(value, ct);

    /// <summary>Điều chỉnh một phần (M6; K13).</summary>
    [AuthorizePermission("AdjustPartial")]
    [HttpPost("AdjustPartial")]
    public async Task<APIResponse<FolioPostResultDTO>> AdjustPartial([FromBody] AdjustFolioPartialCommand value, CancellationToken ct)
        => await Service.AdjustPartial(value, ct);

    /// <summary>Ghi đền bù thẳng ở Folio (M8; K13) — hành động nhạy cảm.</summary>
    [AuthorizePermission("PostCompensation")]
    [HttpPost("PostCompensation")]
    public async Task<APIResponse<FolioPostResultDTO>> PostCompensation([FromBody] PostFolioCompensationCommand value, CancellationToken ct)
        => await Service.PostCompensation(value, ct);

    /// <summary>Ghi giảm giá toàn đơn (M9; K13) — hành động nhạy cảm.</summary>
    [AuthorizePermission("PostDiscount")]
    [HttpPost("PostDiscount")]
    public async Task<APIResponse<FolioPostResultDTO>> PostDiscount([FromBody] PostFolioDiscountCommand value, CancellationToken ct)
        => await Service.PostDiscount(value, ct);

    /// <summary>Ghi thanh toán / đặt cọc / hoàn tiền / công nợ đối tác (M10; K15, TX-05).</summary>
    [AuthorizePermission("PostPayment")]
    [HttpPost("PostPayment")]
    public async Task<APIResponse<FolioPostResultDTO>> PostPayment([FromBody] PostFolioPaymentCommand value, CancellationToken ct)
        => await Service.PostPayment(value, ct);

    /// <summary>Huỷ giao dịch — ghi giao dịch đảo dấu, không xoá gốc (M13; K16, TX-07) — hành động nhạy cảm.</summary>
    [AuthorizePermission("CancelTransaction")]
    [HttpPost("CancelTransaction")]
    public async Task<APIResponse<FolioPostResultDTO>> CancelTransaction([FromBody] CancelFolioTransactionCommand value, CancellationToken ct)
        => await Service.CancelTransaction(value, ct);

    /// <summary>Lưu cấu hình Folio (M25; F-08-10) — quyền Edit (Create và Edit chung Edit, R67).</summary>
    [AuthorizePermission("Edit")]
    [HttpPost("SaveSetting")]
    public async Task<APIResponse<FolioSettingSaveResultDTO>> SaveSetting([FromBody] SaveFolioSettingCommand value, CancellationToken ct)
        => await Service.SaveSetting(value, ct);

    // ── ĐỢT 2 (A-111): quyền RIÊNG, nhạy cảm khai default: deny ở script SSO ──

    /// <summary>Chuyển trang / chuyển Folio 1..200 giao dịch (M15 / M16; K17, F-08-05). Hành động nhạy cảm.</summary>
    [AuthorizePermission("MoveTransaction")]
    [HttpPost("MoveTransaction")]
    public async Task<APIResponse<FolioPostResultDTO>> MoveTransaction([FromBody] MoveFolioTransactionCommand value, CancellationToken ct)
        => await Service.MoveTransaction(value, ct);

    /// <summary>«Chia cho các phòng»: tách một phiếu Thanh toán / Đặt cọc sang các bill khác (F-08-05). Dùng chung quyền chuyển giao dịch.</summary>
    [AuthorizePermission("MoveTransaction")]
    [HttpPost("SplitPayment")]
    public async Task<APIResponse<FolioPostResultDTO>> SplitPayment([FromBody] SplitFolioPaymentCommand value, CancellationToken ct)
        => await Service.SplitPayment(value, ct);

    /// <summary>Phiếu thanh toán Folio xem trước (M20; F-08-07): danh sách Folio kèm trang có giao dịch và nội dung phiếu. Chỉ đọc.</summary>
    [AuthorizePermission("ReceiptView")]
    [HttpGet("ReceiptView")]
    public async Task<APIResponse<FolioReceiptDTO>> ReceiptView([FromQuery] FolioReceiptQuery model, CancellationToken ct)
        => await Service.ReceiptView(model, ct);

    /// <summary>Ghi nhận lần IN phiếu (M20; F-08-07): MỘT dòng nhật ký, không dữ liệu cá nhân.</summary>
    [AuthorizePermission("ReceiptPrint")]
    [HttpPost("ReceiptPrint")]
    public async Task<APIResponse<FolioPrintResultDTO>> ReceiptPrint([FromBody] LogFolioReceiptPrintCommand value, CancellationToken ct)
        => await Service.ReceiptPrint(value, ct);

    /// <summary>
    /// Phiếu thanh toán ra PDF (M20; F-08-07): dựng nội dung, GHI NHẬN lần in như <c>ReceiptPrint</c> rồi mới tạo tệp; không ghi nhận được thì không trả tệp (R-08-07-14).
    /// Cần CẢ quyền xem phiếu vì tệp chứa nội dung phiếu. Trả tệp trong JSON để phản hồi được mã hoá như xem trước.
    /// </summary>
    [AuthorizePermission("ReceiptPrint")]
    [RequireAlsoPermission("ReceiptView")]
    [HttpPost("ReceiptPdf")]
    public async Task<APIResponse<ExportFileDto>> ReceiptPdf([FromBody] LogFolioReceiptPrintCommand value, [FromServices] IPmsReportPrinter printer, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var view = await Service.ReceiptView(new FolioReceiptQuery { ReservationId = value.ReservationId.GetValueOrDefault(), FolioKey = value.FolioKey, Page = value.Page }, ct);
        if (!view.Status || view.Data?.Body is not { } body)
            return APIResponseWith<ExportFileDto>.WithMessage(false, view.Message ?? FolioRules.MsgReceiptEmpty);
        if (body.IsEmpty)
            return APIResponseWith<ExportFileDto>.WithMessage(false, body.EmptyMessage ?? FolioRules.MsgReceiptEmpty);

        var logged = await Service.ReceiptPrint(value, ct);
        if (!logged.Status || logged.Data is not { Logged: true })
            return APIResponseWith<ExportFileDto>.WithMessage(false, logged.Message ?? FolioRules.MsgPrintLogFailed);
        return await printer.RenderAsync(PmsReportPrintSlots.ReceiptSlot, () => PmsReportDocuments.Receipt(body), "PhieuThanhToan", ct);   // đi qua vị trí in: khách sạn có bản riêng đang dùng thì in bản đó
    }

    /// <summary>Khối «Điều kiện trả phòng» của Folio phòng (M24; F-08-09): kiểm GATE-03 / GATE-04 xem trước. Chỉ đọc.</summary>
    [AuthorizePermission("CheckoutCondition")]
    [HttpGet("CheckoutCondition")]
    public async Task<APIResponse<FolioCheckoutConditionDTO>> CheckoutCondition([FromQuery] FolioCheckoutConditionQuery model, CancellationToken ct)
        => await Service.CheckoutCondition(model, ct);

    /// <summary>Thanh toán thay khách bỏ đi (M11; K15 PAY_ON_BEHALF, F-08-03). Hành động nhạy cảm.</summary>
    [AuthorizePermission("PostPaymentOnBehalf")]
    [HttpPost("PostPaymentOnBehalf")]
    public async Task<APIResponse<FolioPostResultDTO>> PostPaymentOnBehalf([FromBody] PostFolioPaymentOnBehalfCommand value, CancellationToken ct)
        => await Service.PostPaymentOnBehalf(value, ct);

    /// <summary>Thanh toán các bill còn số dư của đơn (M12; K15 PAY_ALL_BILLS, F-08-03). Hành động nhạy cảm.</summary>
    [AuthorizePermission("PostPaymentAllBills")]
    [HttpPost("PostPaymentAllBills")]
    public async Task<APIResponse<FolioPostResultDTO>> PostPaymentAllBills([FromBody] PostFolioPaymentAllBillsCommand value, CancellationToken ct)
        => await Service.PostPaymentAllBills(value, ct);
}
