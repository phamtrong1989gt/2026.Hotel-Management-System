using PTCore.Domain.Core;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>In báo cáo ra PDF qua Report Service (mẫu chung <c>chung-tu</c>). Quyền, phạm vi khách sạn, trần dòng và nhật ký do đường <c>Print</c> của từng báo cáo làm TRƯỚC khi tới đây.</summary>
public interface IPmsReportPrinter
{
    /// <summary>Cột của một báo cáo, đọc từ <c>Export/{folder}/export.json</c> (cùng nguồn với Xuất Excel).</summary>
    /// <param name="folder">Thư mục cấu hình, vd <c>RevenueReport/Occupancy</c>.</param>
    /// <returns>Cột theo thứ tự.</returns>
    IReadOnlyList<ReportField> Fields(string folder);

    /// <summary>Dựng tệp PDF.</summary>
    /// <param name="build">Dựng nội dung chứng từ.</param>
    /// <param name="fileName">Tên tệp, không đuôi.</param>
    /// <param name="ct">Huỷ.</param>
    /// <returns>Tệp; không dựng được thì <c>Status = false</c> kèm câu cho người dùng.</returns>
    Task<APIResponse<ExportFileDto>> RenderAsync(Func<ReportDocument> build, string fileName, CancellationToken ct = default);

    /// <summary>Mở phiên xem trên trình duyệt (viewer DevExpress) cho CHÍNH người đang đăng nhập; phiên hết hạn ở Report Service.</summary>
    /// <param name="build">Dựng nội dung chứng từ.</param>
    /// <param name="fileName">Tên báo cáo, chỉ để ghi log.</param>
    /// <param name="officeDownload">Cho tải Excel / Word từ viewer — chỉ khi người xem có quyền «Xuất» của màn; không thì chỉ PDF.</param>
    /// <param name="ct">Huỷ.</param>
    /// <returns>Mã phiên; không mở được thì <c>Status = false</c> kèm câu cho người dùng.</returns>
    Task<APIResponse<ReportViewSession>> ViewAsync(Func<ReportDocument> build, string fileName, bool officeDownload = false, CancellationToken ct = default);

    /// <summary>Như <see cref="RenderAsync(Func{ReportDocument}, string, CancellationToken)"/> nhưng cho một VỊ TRÍ IN đã khai (<see cref="PmsReportPrintSlots"/>): khách sạn có bản riêng đang dùng thì in bằng bản đó, không thì mẫu gốc.</summary>
    /// <param name="slotCode">Mã vị trí in đã khai ở <see cref="PmsReportPrintSlots"/>.</param>
    /// <param name="build">Dựng nội dung chứng từ (cùng hình với mẫu đã khai).</param>
    /// <param name="fileName">Tên tệp, không đuôi.</param>
    /// <param name="ct">Huỷ.</param>
    /// <returns>Tệp; không dựng được thì <c>Status = false</c> kèm câu cho người dùng.</returns>
    Task<APIResponse<ExportFileDto>> RenderAsync(string slotCode, Func<ReportDocument> build, string fileName, CancellationToken ct = default);

    /// <summary>Như <see cref="ViewAsync(Func{ReportDocument}, string, bool, CancellationToken)"/> nhưng cho một vị trí in đã khai.</summary>
    /// <param name="slotCode">Mã vị trí in đã khai ở <see cref="PmsReportPrintSlots"/>.</param>
    /// <param name="build">Dựng nội dung chứng từ.</param>
    /// <param name="fileName">Tên báo cáo, chỉ để ghi log.</param>
    /// <param name="officeDownload">Cho tải Excel / Word từ viewer.</param>
    /// <param name="ct">Huỷ.</param>
    /// <returns>Mã phiên; không mở được thì <c>Status = false</c> kèm câu cho người dùng.</returns>
    Task<APIResponse<ReportViewSession>> ViewAsync(string slotCode, Func<ReportDocument> build, string fileName, bool officeDownload = false, CancellationToken ct = default);
}
