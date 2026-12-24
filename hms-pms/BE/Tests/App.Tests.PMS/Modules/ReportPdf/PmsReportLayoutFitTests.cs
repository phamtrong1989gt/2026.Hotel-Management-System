using App.Modules.PMS.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>
/// Cổng «chứng từ thật có khớp hình mẫu không» trước khi xem bằng bản riêng: bố cục riêng gắn số liệu theo VỊ TRÍ nên lệch hình là số liệu nằm dưới nhãn / tiêu đề khác mà không báo lỗi.
/// Mỗi bài dưới đây là một cách lệch có thật; bỏ nhánh tương ứng trong <c>PmsReportLayoutFit</c> thì bài đó phải đỏ.
/// </summary>
public sealed class PmsReportLayoutFitTests
{
    /// <param name="slots">Vị trí gốc của từng cột (như <c>ReportTableBuilder</c> ghi); <c>null</c> = cột không mang vị trí (so theo thứ tự).</param>
    private static ReportDocument Doc(
        string[]? info = null, string[]? columns = null, string? tableTitle = null, int notes = 1, string[]? totals = null, string[]? signatures = null, decimal? words = null, int tables = 1, int[]? slots = null)
    {
        var columnTitles = columns ?? ["A", "B", "C"];
        var document = new ReportDocument(new ReportDocumentHeader("Khách sạn Sen"), "BÁO CÁO")
        {
            Info = [.. (info ?? ["Điều kiện lọc", "Số liệu lúc"]).Select(label => new ReportInfo(label, "x"))],
            Tables = [.. Enumerable.Range(0, tables).Select(_ => new ReportTable([.. columnTitles.Select((title, i) => new ReportTableColumn(title, 1) { Slot = slots?[i] })], [new ReportTableRow([.. columnTitles.Select(_ => "1")])], tableTitle))],
            Notes = [.. Enumerable.Range(1, notes).Select(i => $"Ghi chú {i}")],
            Totals = [.. (totals ?? []).Select(label => new ReportTotal(label, "1"))],
            Signatures = [.. signatures ?? []],
            AmountInWords = words,
        };
        return document;
    }

    [Fact]
    public void Chung_tu_giong_het_mau_thi_khop()
    {
        PmsReportLayoutFit.Mismatch(Doc(), Doc()).Should().BeNull();
        PmsReportLayoutFit.Fits(Doc(), Doc()).Should().BeTrue();
    }

    [Fact]
    public void Khong_mang_vi_tri_cot_thi_chi_duoc_thieu_cot_cuoi_vi_cac_cot_truoc_khong_lui()
    {
        PmsReportLayoutFit.Fits(Doc(columns: ["A", "B", "C"]), Doc(columns: ["A", "B"])).Should().BeTrue();
        PmsReportLayoutFit.Fits(Doc(columns: ["A", "B", "C"]), Doc(columns: ["A"])).Should().BeTrue();
    }

    [Fact]
    public void Khong_mang_vi_tri_cot_ma_thieu_cot_giua_thi_khong_khop_vi_so_lieu_troi_sang_tieu_de_khac()
    {
        PmsReportLayoutFit.Mismatch(Doc(columns: ["A", "B", "C"]), Doc(columns: ["A", "C"])).Should().Contain("Cột của bảng 1 lệch");
    }

    [Fact]
    public void Co_vi_tri_cot_thi_bo_cot_giua_van_khop_vi_o_cua_cac_cot_sau_giu_dung_cot_cua_no()
    {
        // Bộ dựng bảng của lõi bỏ cột trống ở mọi dòng và ghi vị trí gốc cho cột giữ lại; lõi đặt ô vào C{Slot+1} ⇒ cột bỏ chỉ thành ô trắng, «C» vẫn nằm dưới tiêu đề «C».
        var sample = Doc(columns: ["A", "B", "C", "D"], slots: [0, 1, 2, 3]);

        PmsReportLayoutFit.Mismatch(sample, Doc(columns: ["A", "C"], slots: [0, 2])).Should().BeNull();
        PmsReportLayoutFit.Mismatch(sample, Doc(columns: ["B", "D"], slots: [1, 3])).Should().BeNull("bỏ cả cột đầu cũng không làm cột nào trôi");
        PmsReportLayoutFit.Mismatch(sample, Doc(columns: ["D"], slots: [3])).Should().BeNull();
    }

    [Fact]
    public void Co_vi_tri_cot_nhung_tieu_de_khac_tieu_de_mau_o_cung_vi_tri_thi_khong_khop()
    {
        var sample = Doc(columns: ["A", "B", "C"], slots: [0, 1, 2]);

        PmsReportLayoutFit.Fits(sample, Doc(columns: ["A", "C"], slots: [0, 1])).Should().BeFalse("«C» đứng ở vị trí 1 là vị trí của «B» — số liệu hiện dưới tiêu đề sai");
        PmsReportLayoutFit.Fits(sample, Doc(columns: ["A", "B2", "C"], slots: [0, 1, 2])).Should().BeFalse("đổi tên cột");
    }

    [Fact]
    public void Vi_tri_cot_ngoai_mau_hoac_hai_cot_cung_vi_tri_thi_khong_khop()
    {
        var sample = Doc(columns: ["A", "B", "C"], slots: [0, 1, 2]);

        PmsReportLayoutFit.Fits(sample, Doc(columns: ["A", "X"], slots: [0, 3])).Should().BeFalse("bố cục không có cột ở vị trí 3");
        PmsReportLayoutFit.Fits(sample, Doc(columns: ["A", "A"], slots: [0, 0])).Should().BeFalse("hai cột cùng vị trí thì lõi từ chối dựng");
    }

    [Fact]
    public void Thieu_cot_dau_doi_ten_hoac_doi_thu_tu_cot_thi_khong_khop_khi_khong_co_vi_tri()
    {
        PmsReportLayoutFit.Fits(Doc(columns: ["A", "B", "C"]), Doc(columns: ["B", "C"])).Should().BeFalse();
        PmsReportLayoutFit.Fits(Doc(columns: ["A", "B", "C"]), Doc(columns: ["A", "B2", "C"])).Should().BeFalse();
        PmsReportLayoutFit.Fits(Doc(columns: ["A", "B", "C"]), Doc(columns: ["B", "A", "C"])).Should().BeFalse();
    }

    [Fact]
    public void Nhieu_cot_hon_mau_thi_khong_khop()
    {
        PmsReportLayoutFit.Fits(Doc(columns: ["A", "B"]), Doc(columns: ["A", "B", "C"])).Should().BeFalse("bố cục không có chỗ cho cột thừa");
        PmsReportLayoutFit.Fits(Doc(columns: ["A", "B"], slots: [0, 1]), Doc(columns: ["A", "B", "C"], slots: [0, 1, 2])).Should().BeFalse();
    }

    [Fact]
    public void Mat_hoac_doi_nhan_thong_tin_thi_khong_khop_vi_nhan_la_chu_co_dinh()
    {
        PmsReportLayoutFit.Mismatch(Doc(info: ["Điều kiện lọc", "Số liệu lúc"]), Doc(info: ["Số liệu lúc"])).Should().Contain("Nhãn thông tin lệch");
        PmsReportLayoutFit.Fits(Doc(info: ["Điều kiện lọc", "Số liệu lúc"]), Doc(info: ["Số liệu lúc", "Điều kiện lọc"])).Should().BeFalse();
        PmsReportLayoutFit.Fits(Doc(info: ["Điều kiện lọc"]), Doc(info: ["Điều kiện lọc", "Số liệu lúc"])).Should().BeFalse();
    }

    [Fact]
    public void So_bang_hoac_ten_bang_lech_thi_khong_khop()
    {
        PmsReportLayoutFit.Mismatch(Doc(tables: 2), Doc(tables: 1)).Should().Contain("Số bảng lệch");
        PmsReportLayoutFit.Mismatch(Doc(tables: 1), Doc(tables: 2)).Should().Contain("Số bảng lệch");
        PmsReportLayoutFit.Mismatch(Doc(tableTitle: "Hình thức"), Doc(tableTitle: "Ca")).Should().Contain("Tên bảng 1 lệch");
        PmsReportLayoutFit.Fits(Doc(tableTitle: null), Doc(tableTitle: string.Empty)).Should().BeTrue("không tên và tên rỗng là một");
    }

    [Fact]
    public void Ghi_chu_nhieu_hon_mau_thi_khong_khop_it_hon_thi_khop()
    {
        PmsReportLayoutFit.Mismatch(Doc(notes: 2), Doc(notes: 3)).Should().Contain("Ghi chú thật nhiều hơn mẫu");
        PmsReportLayoutFit.Fits(Doc(notes: 2), Doc(notes: 2)).Should().BeTrue();
        PmsReportLayoutFit.Fits(Doc(notes: 2), Doc(notes: 0)).Should().BeTrue("ít ghi chú hơn mẫu chỉ để trống dòng");
    }

    [Fact]
    public void Dong_tong_o_ky_va_bang_chu_lech_thi_khong_khop()
    {
        PmsReportLayoutFit.Mismatch(Doc(totals: ["Tổng"]), Doc(totals: [])).Should().Contain("dòng tổng");
        PmsReportLayoutFit.Mismatch(Doc(signatures: ["Kế toán"]), Doc(signatures: ["Thu ngân"])).Should().Contain("ô ký");
        PmsReportLayoutFit.Mismatch(Doc(words: 1m), Doc(words: null)).Should().Contain("Bằng chữ");
        PmsReportLayoutFit.Mismatch(Doc(words: null), Doc(words: 1m)).Should().Contain("Bằng chữ");
    }
}
