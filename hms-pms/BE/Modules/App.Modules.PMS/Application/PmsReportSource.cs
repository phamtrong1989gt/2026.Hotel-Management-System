using PTCore.Domain.Core;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Một báo cáo có sẵn của PMS đưa vào module «Báo cáo» (D-CORE-206): khai ô lọc và dựng chứng từ. Dữ liệu lấy qua ĐÚNG đường In của màn nghiệp vụ nên
/// phạm vi khách sạn, trần dòng và nhật ký giữ nguyên; quyền bắt buộc là quyền In của màn đó (màn không có quyền In thì quyền riêng của báo cáo, xem <paramref name="viewAction"/>), tải Excel / Word cần thêm quyền Xuất.
/// </summary>
/// <param name="viewAction">Hành động gác xem báo cáo; đổi khi màn nguồn có quyền riêng.</param>
/// <param name="exportAction">Hành động gác tải Excel / Word.</param>
/// <param name="layouts">Các hình khách sạn được sửa mẫu của báo cáo này; <c>null</c> = báo cáo luôn xem bằng mẫu gốc.</param>
public sealed class PmsReportSource(
    string code,
    string name,
    string screen,
    IPmsReportHeader header,
    Func<CancellationToken, Task<IReadOnlyList<ReportParameter>>> parameters,
    Func<PmsReportValues, CancellationToken, Task<APIResponse<ReportDocument>>> build,
    Func<string, CancellationToken, Task<IReadOnlyList<ReportOption>>>? options = null,
    PmsReportLayouts? layouts = null,
    string viewAction = "Print",
    string exportAction = "Export") : IReportDataSource
{
    /// <summary>Các hình khách sạn được sửa mẫu của báo cáo này; <c>null</c> = chưa mở (luôn xem bằng mẫu gốc).</summary>
    public PmsReportLayouts? Layouts => layouts;

    /// <summary>
    /// Vị trí in CHO LẦN CHẠY NÀY (lõi gọi một lần sau khi dựng xong): vị trí của hình mà giá trị ô lọc chọn, NẾU chứng từ vừa dựng KHỚP hình của mẫu (<see cref="PmsReportLayoutFit"/>); không thì <c>null</c> = mẫu gốc.
    /// Bố cục riêng gắn số liệu theo vị trí nên chứng từ lệch hình (đổi bảng, thêm ghi chú, đổi nhãn…) mà vẫn đưa vào bản riêng thì số liệu nằm dưới nhãn khác mà không báo lỗi — nên lệch thì ra mẫu gốc (đúng và đủ).
    /// Hàm thuần theo (chứng từ, giá trị): không giữ trạng thái giữa các lần chạy, đúng hợp đồng của lõi.
    /// </summary>
    /// <param name="document">Chứng từ vừa dựng.</param>
    /// <param name="values">Giá trị ô lọc của lần chạy.</param>
    /// <returns>Mã vị trí in hoặc <c>null</c>.</returns>
    public string? ResolvePrintSlot(ReportDocument document, IReadOnlyDictionary<string, string> values)
    {
        if (layouts is null) return null;
        var layout = layouts.Pick(new PmsReportValues(values));
        return PmsReportLayoutFit.Fits(layout.Sample(), document) ? layout.SlotCode : null;
    }

    /// <summary>
    /// Vị trí in cho màn «Quản lý báo cáo» mở «Thiết kế mẫu» / «Cài đặt in» ngay từ dòng: vị trí của hình ĐẦU của báo cáo (báo cáo một hình ⇒ hình duy nhất; báo cáo nhiều cách xem — vd Công suất phòng — ⇒ cách xem đầu,
    /// các hình còn lại vẫn mở được ở hộp «Thiết kế mẫu»). Báo cáo không mở sửa mẫu (Night Audit, Thanh toán của khách) ⇒ <c>null</c>.
    /// CHỈ dùng cho màn thiết lập: <see cref="IReportDataSource.PrintSlotCode"/> vẫn <c>null</c> và vị trí của từng lần xem vẫn do <see cref="ResolvePrintSlot"/> quyết (hàm thuần theo chứng từ + giá trị ô lọc).
    /// </summary>
    public string? DesignSlotCode => layouts?.All[0].SlotCode;

    /// <inheritdoc />
    public string Code => code;

    /// <inheritdoc />
    public string Name => name;

    /// <inheritdoc />
    public ReportPermission RequiredPermission => new(screen, viewAction);

    /// <inheritdoc />
    public ReportPermission? ExportPermission => new(screen, exportAction);

    /// <inheritdoc />
    public Task<IReadOnlyList<ReportParameter>> GetParametersAsync(CancellationToken ct = default) => parameters(ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<ReportOption>> GetOptionsAsync(string parameter, CancellationToken ct = default)
        => options is null ? Task.FromResult<IReadOnlyList<ReportOption>>([]) : options(parameter, ct);

    /// <inheritdoc />
    public async Task<APIResponse<ReportDocument>> BuildAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default)
    {
        var built = await build(new PmsReportValues(values), ct);
        // Đầu trang của khách sạn đang chọn (tên · địa chỉ · MST · điện thoại · email · tên công ty · logo, A-216 / A-226) thay đầu trang do bộ dựng, MỘT chỗ chung cho mọi báo cáo hệ thống ở trung tâm — cùng đường với bản in từ màn nghiệp vụ
        // (PmsReportPrinter). Lõi chỉ áp IReportHeaderProvider cho báo cáo TỰ TẠO (DataSetReportSource), không áp cho nguồn viết bằng mã nên PMS tự áp ở đây.
        // Áp TRƯỚC khi lõi chọn mẫu nên mẫu gốc lẫn bản riêng (và «Đầu trang dùng chung») đều nhận đủ trường; chưa xác định khách sạn ⇒ giữ đầu trang bộ dựng, chỉ gắn logo như cũ.
        if (!built.Status || built.Data is not { } document) return built;
        return APIResponseWith<ReportDocument>.StatusOk(await header.ApplyAsync(document, ct));
    }
}
