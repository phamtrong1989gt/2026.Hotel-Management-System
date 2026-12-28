using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>
/// Mọi «hình» sửa được của báo cáo hệ thống (<see cref="PmsReportPrintSlots.ReportLayouts"/>): mẫu khai hợp lệ, dữ liệu mẫu ĐỦ HÌNH (đủ cột của <c>export.json</c>, đủ ghi chú, trong trần của bố cục riêng),
/// và chứng từ thật THƯA nhất (cột trống bị bỏ) vẫn khớp mẫu nhờ vị trí gốc của cột. Mỗi nhánh của <see cref="PmsReportLayoutFit"/> hoặc của bộ điền mẫu bị bỏ thì ít nhất một bài dưới đây phải đỏ.
/// </summary>
public sealed class PmsReportLayoutsTests
{
    private static readonly string[] Pairs = ["Chỉ tiêu", "Giá trị"];

    private static string[] Titles(string folder) => [.. PmsReportSampleData.Fields(folder).Select(x => x.Title)];

    // Hai bảng dưới đây không có export.json (tệp Excel của màn chỉ có trang tính đầu / tự dựng hai trang tính) nên cột viết thẳng.
    private static readonly string[] InternalStock = ["Người lập phiếu", "Người duyệt", "Tuần từ", "Số dòng giảm tồn", "Giá trị giảm tồn", "Số dòng tăng tồn", "Giá trị tăng tồn"];
    private static readonly string[] ReconciliationColumns =
        ["Nhóm thuế suất", "Ghi sổ: trước thuế", "Ghi sổ: thuế", "Ghi sổ: tổng cộng", "Hoá đơn: trước thuế", "Hoá đơn: thuế", "Hoá đơn: tổng cộng", "Chênh lệch: trước thuế", "Chênh lệch: thuế", "Chênh lệch: tổng cộng"];
    private static readonly string[] Unbilled = ["STT", "Mã đặt phòng", "Đối tác", "Ngày hoàn tất đơn", "Folio", "Trang", "Số giao dịch hiệu lực", "Tổng Revenue"];

    /// <summary>Hình → cột từng bảng (theo <c>export.json</c>) và SỐ GHI CHÚ tối đa báo cáo thật có thể ghi (bố cục riêng chỉ chừa đúng chừng đó dòng).</summary>
    private static Dictionary<string, (string[][] Tables, int Notes)> Expected() => new()
    {
        ["doanh-thu-adr"] = ([Titles("RevenueReport/Adr")], 4),
        ["cong-suat-phong-theo-ngay"] = ([Titles("RevenueReport/Occupancy")], 4),
        ["cong-suat-phong-theo-loai-phong"] = ([Titles("RevenueReport/OccupancyByType")], 5),
        ["doanh-thu-revpar"] = ([Titles("RevenueReport/Revpar")], 4),
        ["doanh-thu-theo-nhom-dich-vu"] = ([Titles("RevenueReport/ServiceRevenue")], 4),
        ["doanh-thu-theo-nguon-khach"] = ([Titles("RevenueReport/RevenueBySource")], 4),
        ["doi-chieu-doanh-thu-hoa-don"] = ([ReconciliationColumns, Unbilled], 2),
        ["guest-ledger"] = ([Titles("OperationsReport/GuestLedger")], 0),
        ["city-ledger"] = ([Titles("OperationsReport/CityLedger")], 1),
        ["tien-coc-nhan-truoc"] = ([Titles("OperationsReport/Deposit")], 1),
        ["khach-den-va-di"] = ([Titles("OperationsReport/ArrivalDeparture")], 0),
        ["khach-den-va-di-gom-theo-don"] = ([Titles("OperationsReport/ArrivalDepartureGroup")], 0),
        ["nhanh-cuoi-ngay"] = ([Pairs], 0),
        ["ton-kho"] = ([Titles("OperationsReport/Stock")], 1),
        ["kiem-soat-noi-bo"] = ([Titles("OperationsReport/InternalControl"), InternalStock], 2),
        ["khach-theo-quoc-tich"] = ([Titles("GuestReport/GuestsByNationality"), Pairs], 1),
        ["khach-theo-hang-khach"] = ([Titles("GuestReport/GuestsByClass"), Pairs], 1),
        ["ty-le-huy-va-noshow"] = ([Titles("GuestReport/CancelNoShow")], 3),
        ["so-dem-luu-tru-trung-binh"] = ([Titles("GuestReport/StayLength")], 2),
        ["dich-vu-su-dung"] = ([Titles("GuestReport/ServiceUsage")], 2),
        ["theo-don"] = ([Titles("GuestReport/Orders")], 1),
    };

    public static TheoryData<string> Keys => [.. PmsReportPrintSlots.ReportLayouts.Select(x => x.TemplateCode)];

    private static PmsReportLayout Layout(string key) => PmsReportPrintSlots.ReportLayouts.Single(x => x.TemplateCode == key);

    private static ReportPrintCatalog Catalog()
    {
        var services = new ServiceCollection().AddPmsReportPrintSlots();
        return new ReportPrintCatalog(
            [.. services.Where(x => x.ImplementationInstance is ReportTemplateDefinition).Select(x => (ReportTemplateDefinition)x.ImplementationInstance!)],
            [.. services.Where(x => x.ImplementationInstance is ReportPrintSlotDefinition).Select(x => (ReportPrintSlotDefinition)x.ImplementationInstance!)]);
    }

    // ---------------------------------------------------------------- Khai báo

    [Fact]
    public void Co_dung_hai_muoi_mot_hinh_va_bai_kiem_biet_het_moi_hinh()
    {
        PmsReportPrintSlots.ReportLayouts.Select(x => x.TemplateCode).Should().BeEquivalentTo(Expected().Keys,
            "khai thêm / bớt một hình mà không khai kỳ vọng ở bài kiểm này thì không hình nào được kiểm đủ cột và đủ ghi chú");
        PmsReportPrintSlots.ReportLayouts.Should().HaveCount(21);
    }

    [Fact]
    public void Catalog_nhan_moi_mau_va_vi_tri_moi_hinh_mot_mau_mot_vi_tri_va_mau_sua_duoc()
    {
        var catalog = Catalog();   // chính hàm khởi tạo của lõi kiểm mã, trùng mã và mẫu khai thiếu

        foreach (var layout in PmsReportPrintSlots.ReportLayouts)
        {
            var slot = catalog.FindSlot(layout.SlotCode);
            slot.Should().NotBeNull(layout.SlotCode);
            slot!.TemplateCodes.Should().Equal([layout.TemplateCode], "một mẫu duy nhất ⇒ cũng là mẫu mặc định: khách sạn không phải chọn mẫu");
            slot.Module.Should().Be(PmsReportPrintSlots.ReportModule);
            var template = catalog.FindTemplate(layout.TemplateCode)!;
            template.Editable.Should().BeTrue();
            template.Engine.Should().Be(ReportDocument.TemplateCode);
            catalog.ShapeHash(template).Should().NotBeNullOrEmpty(layout.TemplateCode);
        }
    }

    [Fact]
    public void Ten_mau_va_vi_tri_la_chu_nguoi_dung_doc_duoc_khong_phai_ma_ky_thuat()
    {
        foreach (var layout in PmsReportPrintSlots.ReportLayouts)
        {
            layout.TemplateName.Should().NotMatchRegex("^[a-z0-9-]+$", "tên mẫu hiện trên màn «Thiết kế mẫu», không phải mã");
            layout.SlotName.Should().StartWith("Báo cáo").And.Contain(layout.TemplateName.Replace("Báo cáo ", string.Empty));
        }
    }

    // ---------------------------------------------------------------- Dữ liệu mẫu đủ hình

    [Theory]
    [MemberData(nameof(Keys))]
    public void Du_lieu_mau_du_cot_cua_export_json_du_ghi_chu_va_dong_thong_tin_cua_bao_cao_that(string key)
    {
        var (tables, notes) = Expected()[key];

        var sample = Layout(key).Sample();

        ReportPdfFields.AssertWellFormed(sample);
        sample.Info.Select(x => x.Label).Should().Equal("Điều kiện lọc", "Số liệu lúc", "Người thực hiện");
        sample.Tables.Select(x => x.Columns.Select(c => c.Title).ToArray()).Should().Equal(tables, (a, b) => a.SequenceEqual(b),
            "mẫu thiếu cột nào thì bố cục riêng thiếu cột đó vĩnh viễn (cột trống ở mọi dòng bị bộ dựng bảng bỏ)");
        sample.Notes.Should().HaveCount(notes, "bố cục riêng chỉ chừa đúng số dòng ghi chú của mẫu; ít hơn số ghi chú tối đa thì cảnh báo thật mất lặng lẽ");
        sample.Tables.Should().OnlyContain(t => t.Rows.Count > 0);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Du_lieu_mau_nam_trong_tran_cua_bo_cuc_rieng(string key)
    {
        var sample = Layout(key).Sample();

        // Trần của DocumentDataSet (Report Service): vượt thì lõi từ chối dựng, bản riêng bị đánh dấu lỗi và rơi về mẫu gốc.
        sample.Tables.Count.Should().BeInRange(1, 4);
        sample.Tables.Should().OnlyContain(t => t.Columns.Count >= 1 && t.Columns.Count <= 20);
        sample.Info.Count.Should().BeLessThanOrEqualTo(12);
        sample.Notes.Count.Should().BeLessThanOrEqualTo(8);
        sample.Totals.Count.Should().BeLessThanOrEqualTo(8);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Du_lieu_mau_khop_chinh_no_va_moi_cot_mang_vi_tri_goc_dung_thu_tu(string key)
    {
        var sample = Layout(key).Sample();

        PmsReportLayoutFit.Mismatch(sample, sample).Should().BeNull();
        foreach (var table in sample.Tables.Where(t => t.Columns.All(c => c.Slot is not null)))
            table.Columns.Select(c => c.Slot).Should().Equal(Enumerable.Range(0, table.Columns.Count).Select(i => (int?)i), "mẫu đủ cột ⇒ vị trí gốc = thứ tự cột");
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Dong_Tong_cua_mau_in_dam_nhu_bao_cao_that(string key)
    {
        var sample = Layout(key).Sample();

        // Tồn kho và Khách đến và đi (cả hai cách xem) không có dòng Tổng nên không có dòng in đậm nào; báo cáo nhanh in đậm tên khối nên chỉ kiểm không có dòng «Tổng».
        if (key is "ton-kho" or "khach-den-va-di" or "khach-den-va-di-gom-theo-don")
            sample.Tables[0].Rows.Should().NotContain(r => r.Bold, "báo cáo này không có dòng Tổng");
        else if (key == "nhanh-cuoi-ngay")
            sample.Tables[0].Rows.Should().NotContain(r => r.Bold && r.Cells.Contains("Tổng"));
        else
            sample.Tables[0].Rows[^1].Should().Match<ReportTableRow>(r => r.Bold && r.Cells.Contains("Tổng"), "dòng Tổng in đậm đứng cuối bảng đầu");
    }

    // ---------------------------------------------------------------- Chứng từ thật thưa nhất vẫn khớp

    [Theory]
    [MemberData(nameof(Keys))]
    public void Chung_tu_that_thua_nhat_cot_trong_o_moi_dong_bi_bo_van_khop_mau_va_cot_con_lai_giu_vi_tri_goc(string key)
    {
        var layout = Layout(key);
        var sample = layout.Sample();

        ReportDocument sparse;
        using (PmsReportSampleData.Sparse()) sparse = layout.Sample();

        PmsReportLayoutFit.Mismatch(sample, sparse).Should().BeNull("cột bỏ vì trống chỉ thành ô trắng, không cột nào trôi sang tiêu đề khác");
        for (var i = 0; i < sparse.Tables.Count; i++)
            foreach (var column in sparse.Tables[i].Columns.Where(c => c.Slot is not null))
                sample.Tables[i].Columns[column.Slot!.Value].Title.Should().Be(column.Title);
    }

    [Fact]
    public void Phan_lon_hinh_that_su_mat_cot_khi_du_lieu_thua_de_bai_kiem_thua_co_nghia()
    {
        var dropped = 0;
        foreach (var layout in PmsReportPrintSlots.ReportLayouts)
        {
            var full = layout.Sample().Tables.Sum(t => t.Columns.Count);
            ReportDocument sparse;
            using (PmsReportSampleData.Sparse()) sparse = layout.Sample();
            if (sparse.Tables.Sum(t => t.Columns.Count) < full) dropped++;
        }

        dropped.Should().BeGreaterThanOrEqualTo(12, "nếu dòng thưa vẫn đủ cột thì bài «thưa nhất vẫn khớp» không chứng minh được gì");
    }

    [Theory]
    [InlineData("cong-suat-phong-theo-ngay", "cong-suat-phong-theo-loai-phong")]
    [InlineData("khach-den-va-di", "khach-den-va-di-gom-theo-don")]
    [InlineData("khach-theo-quoc-tich", "khach-theo-hang-khach")]
    public void Hai_cach_xem_cua_mot_bao_cao_la_hai_hinh_khong_dung_chung_mot_mau(string first, string second)
    {
        PmsReportLayoutFit.Fits(Layout(first).Sample(), Layout(second).Sample()).Should().BeFalse("khác bộ cột ⇒ chứng từ của cách xem này không được xem bằng mẫu của cách xem kia");
        PmsReportLayoutFit.Fits(Layout(second).Sample(), Layout(first).Sample()).Should().BeFalse();
    }

    // ---------------------------------------------------------------- Dòng «Điều kiện lọc» luôn có

    [Fact]
    public void Bao_cao_khong_loc_gi_van_co_dong_Dieu_kien_loc_la_Tat_ca_nen_khop_mau()
    {
        // Tiền cọc nhận trước khi để trống ô tìm là báo cáo duy nhất có bộ lọc trống: trước đây mất dòng «Điều kiện lọc» ⇒ «Số liệu lúc» nằm dưới nhãn sai.
        var header = new OperationsReportHeaderDTO { HotelName = "Khách sạn Sen", ReportName = "Sổ công nợ đang mở — Tiền cọc nhận trước", FilterText = string.Empty, UserId = 1 };
        var print = new OperationsReportPrintDTO
        {
            Header = header,
            Deposits = new OperationsReportPageDTO<OperationsReportDepositRowDTO>
            {
                Header = header, Rows = [new OperationsReportDepositRowDTO { BookingReference = "DP-1", Deposit = 1m }], Total = new OperationsReportDepositRowDTO { Label = "Tổng", Deposit = 1m }, Notes = [OperationsReportRules.MsgDepositNote],
            },
        };

        var real = PmsReportDocuments.Operations(print, new OperationsReportOutputCommand { Report = EOperationsReportKind.Deposit }, ReportPdfFields.Load);

        real.Info.Select(x => x.Label).Should().Equal("Điều kiện lọc", "Số liệu lúc", "Người thực hiện");
        real.Info[0].Value.Should().Be("Tất cả");
        PmsReportLayoutFit.Mismatch(PmsReportPrintSlots.ReportLayouts.Single(x => x.TemplateCode == "tien-coc-nhan-truoc").Sample(), real).Should().BeNull();
    }
}
