using App.Modules.PMS.Application;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Ca biên của hai lô (R-04-03-45/46): một dòng lỗi không hỏng dòng khác, vượt trần, chạy thử, khoá chống chạy lặp, còn bản ghi tham chiếu qua lô.</summary>
public sealed class TicketPriceEarlyLateBatchEdgeTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Ngừng hàng loạt ba dòng, dòng GIỮA lỗi: dòng đó rollback trọn (vẫn bật, không nhật ký), dòng trước và sau vẫn tắt kèm nhật ký.</summary>
    [Fact]
    public async Task NgungHangLoat_DongGiuaLoi_DongKhacVanTat()
    {
        var (first, middle, last) = await ThreeActiveAsync();
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.FailWhen = e => e.RoomTypeIds[0] == Rig.Suite;

        var response = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [first, middle, last] });

        response.Data!.SuccessIds.Should().BeEquivalentTo([first, last]);
        response.Data.Failed.Should().ContainSingle().Which.Id.Should().Be(middle);
        response.Data.Outcome.Should().Be(BatchOutcome.PartialSuccess);
        _rig.Rows("SELECT Id, IsActive FROM \"TicketPriceEALCheckIn\" ORDER BY Id").Should().Equal($"{first}|0", $"{middle}|1", $"{last}|0");
        var lines = _rig.Logs(before).Where(x => x.Contains("Hoạt động: Hoạt động → Ngừng")).Select(x => x.Split('|')[1]).ToList();
        lines.Should().BeEquivalentTo([$"{first}", $"{last}"]);
    }

    /// <summary>Xoá hàng loạt ba dòng sạch, dòng GIỮA lỗi khi phát sự kiện: dòng đó còn nguyên, hai dòng kia bị xoá.</summary>
    [Fact]
    public async Task XoaHangLoat_DongGiuaLoi_DongKhacVanXoa()
    {
        var first = await _rig.CreateHeaderAsync("A");
        var middle = await _rig.CreateHeaderAsync("B", Rig.Suite);
        var last = await _rig.CreateHeaderAsync("C", Rig.Deluxe, Rig.Ota);
        var request = _rig.Request();
        request.Events.FailWhen = e => e.RoomTypeIds[0] == Rig.Suite;

        var response = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [first, middle, last], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().BeEquivalentTo([first, last]);
        response.Data.Failed.Should().ContainSingle().Which.Id.Should().Be(middle);
        _rig.Rows("SELECT Id FROM \"TicketPriceEALCheckIn\"").Should().Equal($"{middle}");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{middle}' AND Action LIKE '%→ (trống)'").Should().Be(0);
    }

    /// <summary>Hơn 100 dòng một lô ⇒ từ chối cả lô, không đổi gì, không sự kiện.</summary>
    [Fact]
    public async Task VuotTran100Dong_TuChoiCaLo()
    {
        var (first, _, _) = await ThreeActiveAsync();
        var ids = Enumerable.Range(1000, 100).Append(first).ToList();
        var request = _rig.Request();

        (await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = ids })).Status.Should().BeFalse();
        (await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = ids, ConfirmIrreversible = true })).Status.Should().BeFalse();

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE IsActive = 1").Should().Be(3);
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>Chạy thử (<c>DryRun</c>): báo trước dòng bị chặn và dòng sẽ đổi mà không ghi, không sự kiện, không dòng nhật ký trường.</summary>
    [Fact]
    public async Task ChayThu_KhongGhi()
    {
        var (first, middle, _) = await ThreeActiveAsync();
        var clean = await _rig.CreateHeaderAsync("Sach", Rig.Suite, Rig.Ota);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var off = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [first, middle], DryRun = true });
        var delete = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [first, clean], ConfirmIrreversible = true, DryRun = true });

        off.Data!.Outcome.Should().Be(BatchOutcome.DryRun);
        off.Data.SuccessIds.Should().BeEquivalentTo([first, middle]);
        delete.Data!.Outcome.Should().Be(BatchOutcome.DryRun);
        delete.Data.SuccessIds.Should().Equal(clean);
        delete.Data.Failed.Select(x => (x.Id, x.Code)).Should().Equal((first, "HAS_ITEMS"));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE IsActive = 1").Should().Be(3);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(4);
        _rig.Logs(before).Should().BeEmpty();
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>Gửi lại CÙNG khoá chống chạy lặp và cùng tập dòng ⇒ trả kết quả cũ, không ghi lần hai; khoá khác ⇒ chạy thật.</summary>
    [Fact]
    public async Task KhoaChongChayLap_CungKhoaKhongGhiLanHai()
    {
        var (first, _, _) = await ThreeActiveAsync();

        var firstRun = await _rig.Request().Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [first], IdempotencyKey = "khoa-1" });
        firstRun.Data!.SuccessIds.Should().Equal(first);
        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {first}");

        var replay = _rig.Request();
        var second = await replay.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [first], IdempotencyKey = "khoa-1" });
        second.Data!.SuccessIds.Should().Equal(first);
        replay.Events.Events.Should().BeEmpty("kết quả phát lại, không chạy dòng nào");
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE Id = {first} AND IsActive = 1").Should().Be(1);

        var fresh = _rig.Request();
        await fresh.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [first], IdempotencyKey = "khoa-2" });
        fresh.Events.Events.Should().ContainSingle();
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE Id = {first} AND IsActive = 1").Should().Be(0);
    }

    /// <summary>R-04-03-23 qua lô: dòng còn bản ghi tham chiếu bị từ chối IN_USE nêu bảng và số lượng, giữ nguyên; dòng khác vẫn xoá.</summary>
    [Fact]
    public async Task XoaHangLoat_ConThamChieu_IN_USE_DongKhacVanXoa()
    {
        var used = await _rig.CreateHeaderAsync("Dang dung");
        var clean = await _rig.CreateHeaderAsync("Sach", Rig.Suite);
        var counter = new Mock<ITicketPriceEALReferenceCounter>();
        counter.Setup(x => x.CountHeaderAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        counter.Setup(x => x.CountHeaderAsync(used, It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceEALReferenceCount("BangKhac", 3)]);
        var request = _rig.Request(counter: counter.Object);

        var response = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, clean], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().Equal(clean);
        var failure = response.Data.Failed.Should().ContainSingle().Subject;
        (failure.Id, failure.Code, failure.Message).Should().Be((used, "IN_USE", "Không thể xoá vì còn 3 bản ghi tham chiếu (BangKhac: 3)"));
        _rig.Rows("SELECT Id FROM \"TicketPriceEALCheckIn\"").Should().Equal($"{used}");
        request.Events.Events.Should().ContainSingle();
    }

    /// <summary>Ba tiêu đề đang bật của khách sạn 1, mỗi tiêu đề một cặp (loại phòng, nhóm) khác nhau; dòng giữa là loại Suite.</summary>
    private async Task<(int First, int Middle, int Last)> ThreeActiveAsync()
    {
        var first = await _rig.CreateHeaderAsync("A");
        var middle = await _rig.CreateHeaderAsync("B", Rig.Suite);
        var last = await _rig.CreateHeaderAsync("C", Rig.Deluxe, Rig.Ota);
        foreach (var (id, name) in new[] { (first, "A"), (middle, "B"), (last, "C") })
        {
            await _rig.CreateItemAsync(id, 1);
            await _rig.ActivateAsync(id, name);
        }

        return (first, middle, last);
    }
}
