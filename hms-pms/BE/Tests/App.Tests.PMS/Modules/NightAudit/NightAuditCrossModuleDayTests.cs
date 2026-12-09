using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// LIÊN MODULE (A-114 mục 5): sau Đóng ngày, lệnh ghi của module khác còn mang <c>ExpectedDate</c> cũ nhận <c>ERR-DAY</c> và KHÔNG ghi (R-11-02-34, R-11-02-50) — Folio K16 (ghi thanh toán) trên CÙNG CSDL SQLite.
/// Cầu nối «khoá chia sẻ TimeSystem đọc ngày dưới khoá» là câu SQL Server (không chạy trên SQLite): giàn Folio nhận ngày ĐỌC TỪ CSDL sau Đóng ngày, như khoá thật trả.
/// </summary>
public sealed class NightAuditCrossModuleDayTests : IDisposable
{
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task SauDongNgay_FolioGhiVoiNgayCu_ERRDAY_KhongGhi()
    {
        var before = _rig.Count("SELECT COUNT(*) FROM \"Transaction\"");
        var closed = await _rig.Request().Service.CloseDay(_rig.Close());
        closed.Status.Should().BeTrue(closed.Message);

        var folio = _rig.Folio.Request(systemDate: _rig.BusinessDate());
        var response = await folio.Service.PostPayment(_rig.Folio.Payment(_rig.Folio.CardService, 100_000m, requestId: "pay-after-close"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-DAY");
        _rig.Count("SELECT COUNT(*) FROM \"Transaction\"").Should().Be(before);
    }
}
