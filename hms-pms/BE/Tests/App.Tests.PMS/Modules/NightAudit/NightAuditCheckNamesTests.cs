using App.Modules.PMS.Application;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Danh mục TÊN KIỂM <see cref="NightAuditCheckNames"/> (báo cáo Night Audit) khớp bộ kiểm bắt buộc của GATE-05: dev 2026-12-13 chốt hoá đơn điện tử KHÔNG liên quan đóng ngày
/// ⇒ không có NA-30 ở <see cref="NightAuditRules.RequiredClosePairs"/> (decisions #49) nên cũng không có tên «Hoá đơn điện tử còn tồn». Phía FE do <c>night-audit-check-names.test.mjs</c> canh (BE = FE).
/// Đột biến đã chạy (2026-12-23, tạm sửa rồi khôi phục): thêm lại dòng <c>["NA-30"]</c> vào <see cref="NightAuditCheckNames"/> ⇒ ca «KhongCoNA30» đỏ.
/// </summary>
public sealed class NightAuditCheckNamesTests
{
    [Fact]
    public void KhongCoNA30_HoaDonDienTuKhongLienQuanDongNgay()
    {
        NightAuditRules.RequiredClosePairs.Should().NotContain(x => x.CheckCode == "NA-30");
        NightAuditCheckNames.All.Should().NotContainKey("NA-30");
        NightAuditCheckNames.All.Values.Should().NotContain(x => x.Contains("điện tử", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void MoiMaKiemBatBuocCoTenDocDuoc_KhongHienMaTho()
    {
        foreach (var code in NightAuditRules.RequiredClosePairs.Select(x => x.CheckCode).Distinct())
            NightAuditCheckNames.Name(code).Should().NotBe(code, $"{code} phải có tên đọc được (báo cáo không hiện mã NA-nn)");
    }
}
