using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Báo cáo hệ thống xem được bằng BẢN RIÊNG của khách sạn (D-CORE-205 đợt 4): bố cục riêng sinh MỘT lần từ dữ liệu MẪU rồi gắn dữ liệu thật theo VỊ TRÍ — nhãn thông tin, tiêu đề bảng, tiêu đề cột,
/// nhãn tổng và chức danh ký là CHỮ CỐ ĐỊNH của bố cục, còn giá trị đi theo thứ tự (<c>Info1Value</c>, <c>C1…C20</c>, <c>Note1…</c>). Hình của chứng từ THẬT mà khác hình của mẫu thì số liệu trôi sang
/// nhãn / tiêu đề khác MÀ KHÔNG BÁO LỖI. Chỗ hay gặp: dòng thông tin đổi chỗ khi một dòng bị bỏ (PMS luôn giữ dòng «Điều kiện lọc», xem <c>PmsReportDocuments.Start</c>), đổi cách xem làm đổi cột / bảng,
/// và ghi chú nhiều hơn chỗ bố cục chừa. Cột bị bỏ vì trống ở mọi dòng (ADR kỳ không bán phòng nào ⇒ cột «ADR» biến mất) KHÔNG còn làm lệch từ khi lõi gắn <see cref="ReportTableColumn.Slot"/> cho cột giữ lại.
/// Lớp này là cổng chặn: chỉ khi chứng từ khớp mẫu mới xem bằng bản riêng, không khớp thì báo cáo ra bằng mẫu gốc (đúng và đủ, chỉ chưa mang bố cục riêng).
/// <para>
/// «Khớp» cho phép bảng thật NGẮN HƠN mẫu ở BẤT KỲ cột nào, miễn mỗi cột thật còn lại đúng tiêu đề của cột mẫu ở CÙNG VỊ TRÍ GỐC (<see cref="ReportTableColumn.Slot"/>, bộ dựng bảng của lõi ghi):
/// cột trống ở mọi dòng bị bỏ khỏi bảng thật nhưng lõi đặt ô của các cột sau vào đúng cột dữ liệu của chúng (<c>C{Slot+1}</c>), nên cột bỏ chỉ thành ô trắng dưới tiêu đề của nó và không cột nào trôi.
/// Bảng không có <c>Slot</c> (tự dựng như «Tổng hợp», báo cáo nhanh) so theo thứ tự cột: chỉ được thiếu cột CUỐI. Tiêu đề lệch, cột thừa, hai cột cùng vị trí ⇒ mẫu gốc.
/// </para>
/// </summary>
public static class PmsReportLayoutFit
{
    /// <summary>Chứng từ thật có xem được bằng bố cục dựng từ mẫu không.</summary>
    /// <param name="sample">Dữ liệu mẫu của mẫu in (cùng hàm dựng với báo cáo thật, đủ cột và đủ ghi chú).</param>
    /// <param name="actual">Chứng từ thật vừa dựng.</param>
    /// <returns><c>true</c> khi khớp.</returns>
    public static bool Fits(ReportDocument sample, ReportDocument actual) => Mismatch(sample, actual) is null;

    /// <summary>Chỗ đầu tiên chứng từ thật lệch mẫu, <c>null</c> khi khớp — để bài kiểm và nhật ký nói rõ vì sao rơi về mẫu gốc.</summary>
    /// <param name="sample">Dữ liệu mẫu của mẫu in.</param>
    /// <param name="actual">Chứng từ thật vừa dựng.</param>
    /// <returns>Câu mô tả chỗ lệch, hoặc <c>null</c>.</returns>
    public static string? Mismatch(ReportDocument sample, ReportDocument actual)
    {
        ArgumentNullException.ThrowIfNull(sample);
        ArgumentNullException.ThrowIfNull(actual);

        if (!sample.Info.Select(x => x.Label).SequenceEqual(actual.Info.Select(x => x.Label)))
            return $"Nhãn thông tin lệch: mẫu [{string.Join("; ", sample.Info.Select(x => x.Label))}], thật [{string.Join("; ", actual.Info.Select(x => x.Label))}].";

        if (sample.Tables.Count != actual.Tables.Count)
            return $"Số bảng lệch: mẫu {sample.Tables.Count}, thật {actual.Tables.Count}.";

        for (var i = 0; i < sample.Tables.Count; i++)
        {
            var (expected, real) = (sample.Tables[i], actual.Tables[i]);
            if (!string.Equals(expected.Title ?? string.Empty, real.Title ?? string.Empty, StringComparison.Ordinal))
                return $"Tên bảng {i + 1} lệch: mẫu «{expected.Title}», thật «{real.Title}».";
            if (!ColumnsFit(expected, real))
                return $"Cột của bảng {i + 1} lệch: mẫu [{string.Join("; ", expected.Columns.Select(x => x.Title))}], thật [{string.Join("; ", real.Columns.Select(x => x.Title))}].";
        }

        if (!sample.Totals.Select(x => x.Label).SequenceEqual(actual.Totals.Select(x => x.Label))) return "Nhãn các dòng tổng lệch.";
        if (!sample.Signatures.SequenceEqual(actual.Signatures)) return "Chức danh ô ký lệch.";
        if ((sample.AmountInWords is null) != (actual.AmountInWords is null)) return "Dòng «Bằng chữ» có ở một bên, không có ở bên kia.";

        // Ghi chú đi theo thứ tự và bố cục chỉ chừa đúng số dòng của mẫu: thật nhiều hơn thì ghi chú thừa mất lặng lẽ (có cả cảnh báo «chưa cấu hình»), ít hơn thì chỉ để trống.
        return actual.Notes.Count > sample.Notes.Count ? $"Ghi chú thật nhiều hơn mẫu ({actual.Notes.Count} so với {sample.Notes.Count})." : null;
    }

    /// <summary>
    /// Mỗi cột thật phải có cột mẫu CÙNG VỊ TRÍ GỐC với CÙNG tiêu đề. Vị trí gốc là <see cref="ReportTableColumn.Slot"/>; không có thì là thứ tự cột (đúng như
    /// <c>DocumentDataSet</c> của lõi đặt ô), nên thiếu cột giữa của bảng không có <c>Slot</c> làm các cột sau đổi vị trí ⇒ không khớp.
    /// </summary>
    private static bool ColumnsFit(ReportTable expected, ReportTable real)
    {
        if (real.Columns.Count == 0) return false;

        var titleAt = new Dictionary<int, string>();
        for (var i = 0; i < expected.Columns.Count; i++) titleAt[expected.Columns[i].Slot ?? i] = expected.Columns[i].Title;

        var used = new HashSet<int>();
        for (var i = 0; i < real.Columns.Count; i++)
        {
            var slot = real.Columns[i].Slot ?? i;
            if (!titleAt.TryGetValue(slot, out var title) || !string.Equals(title, real.Columns[i].Title, StringComparison.Ordinal) || !used.Add(slot)) return false;
        }

        return true;
    }
}
