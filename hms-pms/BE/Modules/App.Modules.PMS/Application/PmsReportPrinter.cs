using System.Globalization;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <inheritdoc cref="IPmsReportPrinter"/>
public class PmsReportPrinter(IReportRenderer renderer, IReportViewer viewer, ICurrentUserService user, IExcelExportService excel, IPmsReportHeader header, IReportPrintService printService, ILogger<PmsReportPrinter> logger) : IPmsReportPrinter
{
    public IReadOnlyList<ReportField> Fields(string folder)
    {
        var config = excel.GetExportConfig(folder, "export");
        if (config?.Columns is not { Count: > 0 }) throw new InvalidOperationException($"Thiếu cấu hình cột Export/{folder}/export.json.");
        // Tiêu đề rỗng là CỐ Ý (cột chỉ mang chữ «Tổng»): giữ rỗng như Excel, không in tên thuộc tính.
        return [.. config.Columns.Select(c => new ReportField(c.Header ?? string.Empty, c.PropertyName ?? string.Empty, c.Format))];
    }

    public Task<APIResponse<ExportFileDto>> RenderAsync(Func<ReportDocument> build, string fileName, CancellationToken ct = default) =>
        CallAsync(async () =>
        {
            // Đầu trang của khách sạn ĐANG CHỌN (tên · địa chỉ · MST · điện thoại · email · tên công ty · logo) thay đầu trang do bộ dựng, MỘT chỗ chung cho cả bốn hàm (A-226);
            // chưa xác định được khách sạn ⇒ giữ đầu trang của bộ dựng và chỉ gắn logo như cũ, không ném lỗi.
            var document = await header.ApplyAsync(build(), ct);
            var file = await renderer.RenderAsync(ReportDocument.TemplateCode, document, ReportFormat.Pdf, ct);
            return APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = $"{fileName}_{DateTime.Now:yyyyMMddHHmmss}.{file.Extension}", Content = file.Content });
        }, fileName, "Không dựng được tệp PDF.");

    public Task<APIResponse<ReportViewSession>> ViewAsync(Func<ReportDocument> build, string fileName, bool officeDownload = false, CancellationToken ct = default) =>
        CallAsync(async () =>
        {
            // Chủ phiên lấy từ người đã đăng nhập — trình duyệt không gửi được giá trị này.
            var document = await header.ApplyAsync(build(), ct);
            var session = await viewer.CreateSessionAsync(ReportDocument.TemplateCode, document, user.UserId.ToString(CultureInfo.InvariantCulture), officeDownload, ct);
            return APIResponseWith<ReportViewSession>.StatusOk(session);
        }, fileName, "Không mở được bản xem.");

    public Task<APIResponse<ExportFileDto>> RenderAsync(string slotCode, Func<ReportDocument> build, string fileName, CancellationToken ct = default) =>
        CallAsync(async () =>
        {
            // Cùng đường với bản không vị trí, chỉ khác bước dựng: đi qua dịch vụ in của lõi để khách sạn có bản riêng ĐANG DÙNG thì in bằng bản đó (bản riêng lỗi ⇒ lõi tự in lại mẫu gốc).
            var document = await header.ApplyAsync(build(), ct);
            var printed = await printService.RenderAsync(slotCode, null, document, ReportFormat.Pdf, ct);
            var file = printed.Result;
            if (printed.LayoutVersion is { } version && !PmsReportPrintSlots.FitsOwnLayout(slotCode, document))
            {
                // Bố cục riêng ghi CỨNG nhãn theo dữ liệu mẫu: chứng từ có dòng khác mẫu thì số nằm dưới nhãn sai ⇒ bỏ bản vừa dựng, in lại bằng mẫu gốc.
                logger.LogInformation("Bản riêng v{Version} của {SlotCode} không khớp chứng từ này, in bằng mẫu gốc.", version, slotCode);
                file = await renderer.RenderAsync(ReportDocument.TemplateCode, document, ReportFormat.Pdf, ct);
            }

            return APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = $"{fileName}_{DateTime.Now:yyyyMMddHHmmss}.{file.Extension}", Content = file.Content });
        }, fileName, "Không dựng được tệp PDF.");

    public Task<APIResponse<ReportViewSession>> ViewAsync(string slotCode, Func<ReportDocument> build, string fileName, bool officeDownload = false, CancellationToken ct = default) =>
        CallAsync(async () =>
        {
            var document = await header.ApplyAsync(build(), ct);
            var printed = await printService.ViewAsync(slotCode, null, document, user.UserId.ToString(CultureInfo.InvariantCulture), officeDownload, ct);
            return APIResponseWith<ReportViewSession>.StatusOk(printed.Result);
        }, fileName, "Không mở được bản xem.");

    /// <summary>Đổi lỗi của Report Service thành câu cho người dùng (không lộ chi tiết dịch vụ).</summary>
    private async Task<APIResponse<T>> CallAsync<T>(Func<Task<APIResponse<T>>> call, string fileName, string failed)
    {
        try
        {
            return await call();
        }
        catch (ReportRenderException ex)
        {
            logger.LogWarning(ex, "Không dựng được báo cáo {FileName}: {Reason}", fileName, ex.Reason);
            return APIResponseWith<T>.WithMessage(false, ex.Reason switch
            {
                "not_configured" => "Chưa cấu hình dịch vụ báo cáo.",
                "unreachable" => "Không kết nối được dịch vụ báo cáo.",
                "timeout" => "Dựng báo cáo quá thời gian. Hãy thu hẹp điều kiện lọc.",
                "busy" => "Dịch vụ báo cáo đang bận, thử lại sau.",
                "template_not_allowed" => "Mẫu in này không còn được dùng cho nút in này. Hãy nhờ quản trị kiểm tra lại cấu hình mẫu in.",
                "too_many_rows" or "data_too_large" => "Báo cáo quá lớn. Hãy thu hẹp điều kiện lọc.",
                _ => failed,
            });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Không dựng được nội dung báo cáo {FileName}", fileName);
            return APIResponseWith<T>.WithMessage(false, failed);
        }
    }
}
