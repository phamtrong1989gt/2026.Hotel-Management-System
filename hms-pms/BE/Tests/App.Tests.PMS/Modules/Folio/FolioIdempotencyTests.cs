using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// RequestId gửi lại (DC-08; R-08-02-18, R-08-04-23): cùng RequestId ⇒ kết quả lần đầu (ERR-DUP), KHÔNG ghi lần hai kể cả khi nội dung gửi lại khác; thiếu <c>ExpectedDate</c> ⇒ ERR-INPUT không lưu; từ chối khác không lưu.
/// Đột biến đã chạy: bỏ bước tra RequestId · lưu cả lần bị từ chối.
/// </summary>
public sealed class FolioIdempotencyTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GhiDichVu_GuiLaiCungRequestId_ErrDup_KetQuaLanDau_KhongGhiLanHai()
    {
        var request = _rig.Request(FolioRig.Owner);

        var first = await request.Service.PostService(_rig.Service(_rig.WaterService, 2m, "same"));
        var again = await request.Service.PostService(_rig.Service(_rig.WaterService, 5m, "same"));

        first.Status.Should().BeTrue(first.Message + request.Errors);
        again.Status.Should().BeTrue();
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Data.TransactionIds.Should().Equal(first.Data.TransactionIds);
        _rig.Transactions().Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'PostService'").Should().Be(1, "MỘT bộ nhật ký cho một lần ghi");
    }

    [Fact]
    public async Task Huy_GuiLaiCungRequestId_ErrDup_MotGiaoDichDaoDauDuyNhat()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "svc");

        var first = await request.Service.CancelTransaction(_rig.Cancel("c-same", "Sai", id));
        var again = await request.Service.CancelTransaction(_rig.Cancel("c-same", "Sai", id));

        first.Status.Should().BeTrue(first.Message + request.Errors);
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.CancelledIds.Should().Equal(id);
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task ThieuExpectedDate_ErrInput_VaTuChoiKhongLuuRequestId_SuaRoiGuiLaiVanChay()
    {
        var request = _rig.Request(FolioRig.Owner);
        var missing = _rig.Service(_rig.WaterService, 1m, "r-1");
        missing.ExpectedDate = null;
        var over = _rig.Service(_rig.WaterService, 101m, "r-2");

        var noDate = await request.Service.PostService(missing);
        var rejected = await request.Service.PostService(over);
        over.Quantity = 1m;
        var fixedUp = await request.Service.PostService(over);

        noDate.Status.Should().BeFalse();
        noDate.Data.ResultCode.Should().Be("ERR-INPUT");
        rejected.Status.Should().BeFalse();
        _rig.Requests().Should().Be(1, "chỉ lần Thành công được lưu");
        fixedUp.Status.Should().BeTrue(fixedUp.Message + request.Errors);
        fixedUp.Data.IsDuplicate.Should().BeFalse();
    }
}
