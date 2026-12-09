using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Phần còn lại của lượt sửa A-134 (giao thêm cho đợt 3): <c>BlockCount</c> của xem trước / kết quả GATE_BLOCKED của Mở lại ngày chỉ đếm vướng mức CHẶN — cảnh báo (vd CA_CHUA_NHAN_SU_KIEN của A-126)
/// hiển thị nhưng không cộng vào «còn [n] vướng».
/// </summary>
public sealed class NightAuditReopenBlockCountTests : IDisposable
{
    private readonly NightAuditCloseRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ChanVaCanhBao_BlockCountChiTinhChan_CaXemTruocVaLenhBiChan()
    {
        _rig.ReopenHours(null);
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-for-reopen"));
        closed.Status.Should().BeTrue(closed.Message);
        INightAuditCheck[] checks =
        [
            new StubNightAuditCheck("TEST_CHAN", "MOD-08", NightAuditGate.Reopen, StubNightAuditCheck.One("GIAO_DICH_NGAY_MOI", NightAuditIssueLevel.Block)),
            new StubNightAuditCheck("TEST_CANH_BAO_1", "MOD-10", NightAuditGate.Reopen, StubNightAuditCheck.One("CA_CHUA_NHAN_SU_KIEN", NightAuditIssueLevel.Warning)),
            new StubNightAuditCheck("TEST_CANH_BAO_2", "MOD-12", NightAuditGate.Reopen, StubNightAuditCheck.One("KHO_CANH_BAO", NightAuditIssueLevel.Warning)),
        ];

        var preview = (await _rig.Request(extra: checks).Service.PreviewReopen(new NightAuditIssueQuery())).Data;
        var result = await _rig.Request(extra: checks).Service.ReopenDay(new ReopenDayCommand
        {
            ExpectedDate = preview.BusinessDate, ExpectedLogId = preview.ExpectedLogId, RequestId = "reopen-bc", Note = "nhập nhầm",
        });

        preview.TotalIssueCount.Should().Be(3);
        preview.BlockCount.Should().Be(1);
        preview.CanReopen.Should().BeFalse();
        result.Data.ResultCode.Should().Be(NightAuditRules.CodeGateBlocked);
        result.Data.BlockCount.Should().Be(1);   // trước sửa: Max(TotalIssueCount = 3, …) = 3
    }
}
