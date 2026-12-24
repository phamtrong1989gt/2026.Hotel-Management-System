using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.ReportCenter.Application.DTO;
using PTCore.Modules.ReportCenter.Application.Query;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>
/// Thư viện ô lọc của PMS cho «Tạo báo cáo» (2026-12-22_report-parameter-library-pms.sql): đọc CHÍNH tệp script và cho từng ô qua luật ô + cổng kiểm câu truy vấn của lõi — script nạp thẳng bằng SQL
/// nên không có cổng nào chặn ô sai lúc nạp; ô sai chỉ lộ khi quản trị dùng nó ở một báo cáo. Bài kiểm này là cổng thay thế.
/// </summary>
public sealed class PmsReportLibraryTests
{
    private sealed record Entry(string Code, string Label, int Kind, bool Required, string? Default, string? OptionsQuery, int SortOrder);

    private static string Find(params string[] relative)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var file = Path.Combine([dir.FullName, .. relative]);
            if (File.Exists(file)) return File.ReadAllText(file);
        }

        throw new FileNotFoundException(string.Join('/', relative));
    }

    private static List<Entry> Entries()
    {
        var sql = Find("scripts", "sql", "2026-12-22_report-parameter-library-pms.sql");
        var start = sql.IndexOf("INSERT @Lib", StringComparison.Ordinal);
        start.Should().BeGreaterThan(0, "script phải có khối INSERT @Lib");
        var i = sql.IndexOf("VALUES", start, StringComparison.Ordinal) + "VALUES".Length;
        var entries = new List<Entry>();

        while (true)
        {
            while (char.IsWhiteSpace(sql[i]) || sql[i] == ',') i++;
            if (sql[i] == ';') break;
            sql[i].Should().Be('(', "mỗi ô là một bộ giá trị trong ngoặc");
            i++;
            var cells = new List<object?>();
            while (true)
            {
                while (char.IsWhiteSpace(sql[i]) || sql[i] == ',') i++;
                if (sql[i] == ')')
                {
                    i++;
                    break;
                }

                if (sql[i] == 'N' && sql[i + 1] == '\'')
                {
                    i += 2;
                    var text = new StringBuilder();
                    while (true)
                    {
                        if (sql[i] == '\'' && sql[i + 1] == '\'') { text.Append('\''); i += 2; }
                        else if (sql[i] == '\'') { i++; break; }
                        else text.Append(sql[i++]);
                    }

                    cells.Add(text.ToString());
                }
                else if (string.CompareOrdinal(sql, i, "NULL", 0, 4) == 0) { cells.Add(null); i += 4; }
                else
                {
                    var number = Regex.Match(sql[i..], @"^-?\d+").Value;
                    number.Should().NotBeEmpty($"ký tự lạ ở vị trí {i}: «{sql.Substring(i, Math.Min(20, sql.Length - i))}»");
                    cells.Add(int.Parse(number));
                    i += number.Length;
                }
            }

            cells.Should().HaveCount(7);
            entries.Add(new Entry((string)cells[0]!, (string)cells[1]!, (int)cells[2]!, (int)cells[3]! == 1, (string?)cells[4], (string?)cells[5], (int)cells[6]!));
        }

        return entries;
    }

    private static ReportQueryGuard Guard() => new(Options.Create(new ReportQueryOptions()));

    private static ReportAuthorParameterDTO Dto(Entry e) => new()
    {
        Name = e.Code, Label = e.Label, Kind = (ReportParameterKind)e.Kind, Required = e.Required, Default = e.Default, OptionsQuery = e.OptionsQuery,
    };

    [Fact]
    public void Script_nap_12_o_ma_duy_nhat_khong_nap_lai_o_Ky_cua_loi()
    {
        var entries = Entries();

        entries.Should().HaveCount(12);
        entries.Select(x => x.Code.ToLowerInvariant()).Should().OnlyHaveUniqueItems("mã trùng (không phân biệt hoa thường) bị từ chối khi quản trị thêm ô");
        entries.Select(x => x.Code).Should().NotContain("Ky", "ô «Kỳ báo cáo» do script của lõi nạp sẵn");
        entries.Select(x => x.SortOrder).Should().OnlyHaveUniqueItems().And.OnlyContain(order => order > 10, "thứ tự 10 là của «Ky»");
    }

    [Fact]
    public void Moi_o_dung_luat_o_cua_loi()
    {
        foreach (var entry in Entries())
        {
            var errors = ReportDataSetParameters.Validate([Dto(entry)], new ReportQueryOptions().MaxParameters);

            errors.Should().BeEmpty($"ô {entry.Code} phải qua luật ô của lõi (mã, nhãn, mặc định đúng kiểu, ô chọn có câu lấy lựa chọn)");
            entry.Label.Length.Should().BeInRange(1, 100);
        }
    }

    [Fact]
    public void Chi_o_chon_co_cau_lay_lua_chon_va_moi_cau_qua_cong_kiem_cua_loi()
    {
        var guard = Guard();
        foreach (var entry in Entries())
        {
            if (entry.Kind is (int)ReportParameterKind.Select or (int)ReportParameterKind.MultiSelect)
            {
                entry.OptionsQuery.Should().NotBeNullOrWhiteSpace($"ô chọn {entry.Code} bắt buộc có câu lấy lựa chọn");
                var check = guard.Check(entry.OptionsQuery!, Array.Empty<string>());
                check.Ok.Should().BeTrue($"câu của {entry.Code} phải qua cổng kiểm (chỉ SELECT trên rpt.*, không tham số): {string.Join(" | ", check.Errors)}");
            }
            else
            {
                entry.OptionsQuery.Should().BeNull($"ô {entry.Code} không phải ô chọn");
            }
        }
    }

    [Fact]
    public void Cong_kiem_dung_la_cong_that_chan_bang_ngoai_schema_rpt_va_cau_co_tham_so()
    {
        // Ca đối chứng: nếu cổng dùng ở đây không chặn thì bài kiểm trên vô nghĩa.
        var guard = Guard();

        guard.Check("SELECT Id, Name FROM dbo.RoomType", Array.Empty<string>()).Ok.Should().BeFalse("bảng gốc ngoài schema rpt");
        guard.Check("SELECT Id, Name FROM rpt.RoomType WHERE Id = @x", Array.Empty<string>()).Ok.Should().BeFalse("câu lấy lựa chọn không được khai tham số");
    }

    [Fact]
    public void Moi_cau_lay_lua_chon_tra_dung_hai_cot_gia_tri_va_nhan()
    {
        // Cổng kiểm của lõi không đếm cột: câu 1 hoặc 3 cột chỉ bị từ chối khi quản trị mở ô thật. Đếm cột ở danh sách chọn ngoài cùng (trước FROM đầu tiên, bỏ dấu phẩy trong ngoặc).
        foreach (var entry in Entries().Where(x => x.OptionsQuery is not null))
        {
            var query = entry.OptionsQuery!;
            var from = Regex.Match(query, @"\sFROM\s", RegexOptions.IgnoreCase);
            from.Success.Should().BeTrue($"câu của {entry.Code} phải có FROM");
            var list = query[..from.Index].Replace("SELECT", string.Empty, StringComparison.OrdinalIgnoreCase);
            var depth = 0;
            var columns = 1;
            foreach (var ch in list)
            {
                if (ch == '(') depth++;
                else if (ch == ')') depth--;
                else if (ch == ',' && depth == 0) columns++;
            }

            columns.Should().Be(2, $"câu của {entry.Code} phải trả đúng hai cột (giá trị, nhãn): {list.Trim()}");
        }
    }

    [Fact]
    public void Cau_lay_lua_chon_khong_tra_ve_cot_nhay_cam_va_chi_doc_view_danh_muc()
    {
        var views = Entries().Where(x => x.OptionsQuery is not null)
            .SelectMany(x => Regex.Matches(x.OptionsQuery!, @"\brpt\.(\w+)", RegexOptions.IgnoreCase).Select(m => m.Groups[1].Value))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        views.Should().BeSubsetOf(["RoomType", "ServiceType", "Service", "PartnerGroup", "BookingStatus"], "ô lọc chỉ cần danh mục, không đọc dữ liệu giao dịch / khách");
    }

    [Fact]
    public void Moi_ma_o_duoc_ghi_trong_tai_lieu_cach_dung()
    {
        var docs = Find("docs", "bao-cao-tu-tao.md");

        foreach (var entry in Entries())
            docs.Should().Contain($"`@{entry.Code}`", $"quản trị cần biết gõ @{entry.Code} để ô tự dựng từ thư viện, và cách dùng trong câu SELECT");
    }
}
