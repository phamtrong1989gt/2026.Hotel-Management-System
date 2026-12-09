using System.Data;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Xoá tiêu đề và hai hành động hàng loạt (R-04-02-21/22/46/47).</summary>
public sealed class TicketPriceForHourDeleteAndBatchTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-02-21/22: còn mốc chặn (chạy trước DC-12); còn tham chiếu chặn; xoá được thì ghi nhật ký, EV-22, tên dùng lại.</summary>
    [Fact]
    public async Task Xoa_ChanKhiConMoc_ConThamChieu_XoaThanhCong()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var first = await _rig.CreateItemAsync(id, 1);
        var second = await _rig.CreateItemAsync(id, 2);
        var counter = new Mock<ITicketPriceForHourReferenceCounter>();
        counter.Setup(x => x.CountHeaderAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceForHourReferenceCount("BangKhac", 1)]);

        (await _rig.Request(counter: counter.Object).Service.Delete(id)).Message.Should().Be("Không thể xoá vì còn 2 mốc giờ");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(1);

        await _rig.Request().Items.Delete(first);
        await _rig.Request().Items.Delete(second);
        (await _rig.Request(counter: counter.Object).Service.Delete(id)).Message.Should().Be("Không thể xoá vì còn 1 bản ghi tham chiếu (BangKhac: 1)");

        var before = _rig.Logs().Count;
        var remove = _rig.Request();
        (await remove.Service.Delete(id)).Status.Should().BeTrue(remove.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(0);
        _rig.Logs(before).Should().HaveCount(4).And.OnlyContain(x => x.EndsWith("→ (trống)"));
        remove.Events.Events.Should().ContainSingle();
        (await _rig.Request().Service.Delete(id)).Message.Should().Be("Dữ liệu không tồn tại");
        await _rig.CreateHeaderAsync("A");
    }

    /// <summary>R-04-02-47: đếm và xoá trong CÙNG giao dịch, yêu cầu mức Serializable — cả xoá đơn và từng dòng của lô.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Xoa_DemVaXoa_TrongGiaoDichSerializable(bool batch)
    {
        var id = await _rig.CreateHeaderAsync("A");
        var isolation = new TicketPriceForHourIsolationRecorder();
        (IsolationLevel? Requested, bool InTransaction) seen = (null, false);
        var counter = new Mock<ITicketPriceForHourReferenceCounter>();
        TicketPriceForHourRequest? request = null;
        counter.Setup(x => x.CountHeaderAsync(id, It.IsAny<CancellationToken>()))
            .Callback(() => seen = (isolation.Last, request!.Db.Database.CurrentTransaction != null))
            .ReturnsAsync([]);
        request = _rig.Request(counter: counter.Object, interceptors: isolation);

        if (batch)
            (await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true })).Data!.SuccessIds.Should().Equal(id);
        else
            (await request.Service.Delete(id)).Status.Should().BeTrue(request.Errors);

        seen.Should().Be(((IsolationLevel?)IsolationLevel.Serializable, true));
    }

    /// <summary>R-04-02-47: bắt buộc xác nhận; dòng còn mốc bị từ chối đúng câu; dòng khách sạn khác NOT_FOUND; dòng còn lại vẫn xoá, có nhật ký và EV-22.</summary>
    [Fact]
    public async Task XoaHangLoat_TungDong_ConMocBiTuChoi_DongKhacVanXoa()
    {
        var withItems = await _rig.CreateHeaderAsync("Co moc");
        await _rig.CreateItemAsync(withItems, 1);
        await _rig.CreateItemAsync(withItems, 2);
        var clean = await _rig.CreateHeaderAsync("Sach", Rig.Suite);
        var foreign = await _rig.CreateHeaderAsync("Khach san B", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);

        var unconfirmed = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [clean] });
        unconfirmed.Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(3);

        var request = _rig.Request();
        var response = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [withItems, clean, foreign], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().Equal(clean);
        response.Data.Failed.Select(x => (x.Id, x.Code)).Should().BeEquivalentTo([(withItems, "HAS_ITEMS"), (foreign, "NOT_FOUND")]);
        response.Data.Failed.Single(x => x.Id == withItems).Message.Should().Be("Không thể xoá vì còn 2 mốc giờ");
        _rig.Rows("SELECT Id FROM \"TicketPriceForHour\" ORDER BY Id").Should().Equal($"{withItems}", $"{foreign}");
        request.Events.Events.Should().ContainSingle();
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{clean}' AND Action LIKE '%→ (trống)'").Should().Be(4);
    }

    /// <summary>R-04-02-47: mốc chen vào giữa bước kiểm gom và giao dịch của dòng ⇒ dòng đó bị chặn đúng câu và mã, dòng khác vẫn xoá.</summary>
    [Fact]
    public async Task XoaHangLoat_MocChenVaoGiuaChung_DongDoBiChanDungCau()
    {
        var raced = await _rig.CreateHeaderAsync("Dua");
        var clean = await _rig.CreateHeaderAsync("Sach", Rig.Suite);
        var request = _rig.Request(itemRepository: inner => TicketPriceForHourRacingItemRepository.Wrap(inner, () => _rig.Execute(
            $"INSERT INTO \"TicketPriceForHourItem\" (TicketPriceForHourId, Hour, PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday, IsNET) VALUES ({raced}, 1, 1, 1, 1, 1, 1, 1, 1, 1)")));

        var response = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [raced, clean], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().Equal(clean);
        var failure = response.Data.Failed.Should().ContainSingle().Subject;
        (failure.Id, failure.Code, failure.Message).Should().Be((raced, "HAS_ITEMS", "Không thể xoá vì còn 1 mốc giờ"));
        _rig.Rows("SELECT Id FROM \"TicketPriceForHour\"").Should().Equal($"{raced}");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{raced}' AND Action LIKE '%→ (trống)'").Should().Be(0);
        request.Events.Events.Should().ContainSingle();
        _rig.ExecutorErrors.Should().Be(0, "từ chối nghiệp vụ trong PerRow là BatchRowException — không LogError giả (A-145)");
    }

    /// <summary>R-04-02-47: dòng còn tham chiếu DC-12 ⇒ IN_USE.</summary>
    [Fact]
    public async Task XoaHangLoat_ConThamChieu_InUse()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var counter = new Mock<ITicketPriceForHourReferenceCounter>();
        counter.Setup(x => x.CountHeaderAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceForHourReferenceCount("BangKhac", 3)]);

        var response = await _rig.Request(counter: counter.Object).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });

        var failure = response.Data!.Failed.Should().ContainSingle().Subject;
        (failure.Code, failure.Message).Should().Be(("IN_USE", "Không thể xoá vì còn 3 bản ghi tham chiếu (BangKhac: 3)"));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(1);
    }

    /// <summary>R-04-02-46: ngừng hàng loạt — dòng đã tắt không đổi, khách sạn khác NOT_FOUND, dòng đổi có nhật ký + EV-22.</summary>
    [Fact]
    public async Task NgungHangLoat_TatDongDangBat_BoQuaDongDaTat_KhongChamKhachSanKhac()
    {
        var on = await _rig.CreateActiveAsync("Bat", Rig.Deluxe, Rig.Walkin, 1);
        var off = await _rig.CreateHeaderAsync("Tat", Rig.Suite);
        var foreign = await _rig.CreateHeaderAsync("Khach san B", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Execute($"UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = {foreign}");
        var before = _rig.Logs().Count;

        var request = _rig.Request();
        var response = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [on, off, foreign] });

        response.Data!.SuccessIds.Should().BeEquivalentTo([on, off]);
        response.Data.Failed.Select(x => (x.Id, x.Code)).Should().Equal((foreign, "NOT_FOUND"));
        _rig.Rows("SELECT Id, IsActive, IFNULL(UpdatedUser, '') FROM \"TicketPriceForHour\" ORDER BY Id").Should().Equal($"{on}|0|{Rig.ActorId}", $"{off}|0|", $"{foreign}|1|");
        _rig.Logs(before).Should().Contain(x => x.Contains($"|{on}|Hoạt động: Hoạt động → Ngừng")).And.NotContain(x => x.Contains($"|{off}|"));
        request.Events.Events.Should().ContainSingle().Which.RoomTypeIds.Should().Equal(Rig.Deluxe);
    }

    /// <summary>R-04-02-46: lỗi giữa dòng ⇒ rollback trọn dòng đó.</summary>
    [Fact]
    public async Task NgungHangLoat_DongLoi_RollbackTronDong()
    {
        var on = await _rig.CreateActiveAsync("Bat", Rig.Deluxe, Rig.Walkin, 1);
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.Fail = true;

        var response = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [on] });

        response.Data!.Failed.Should().ContainSingle().Which.Id.Should().Be(on);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE Id = {on} AND IsActive = 1").Should().Be(1, "cả dòng rollback");
        _rig.Logs(before).Should().NotContain(x => x.Contains("Hoạt động: Hoạt động → Ngừng"));
    }

    /// <summary>R-04-02-46/47: lô vượt trần 100 dòng (= cỡ trang tối đa) bị từ chối CẢ lô — không đổi, không xoá, không nhật ký, không EV-22; đúng 100 dòng thì chạy.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HangLoat_VuotTran100_TuChoiCaLo_DungTranThiChay(bool delete)
    {
        for (var i = 1; i <= 101; i++)
            _rig.Execute($"INSERT INTO \"TicketPriceForHour\" (Id, HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser) VALUES ({i}, 1, {Rig.Walkin}, {Rig.Deluxe}, 'T{i:000}', {(i == 1 ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

        var over = _rig.Request();
        var rejected = await RunAsync(over, Enumerable.Range(1, 101).ToList());

        rejected.Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\"").Should().Be(101);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE IsActive = 1").Should().Be(1);
        _rig.Logs().Should().ContainSingle("chỉ dòng ghi nhận lô bị từ chối của lõi, không dòng đổi dữ liệu").Which.Should().Contain("bị từ chối").And.Contain("100 dòng");
        over.Events.Events.Should().BeEmpty();

        var atCap = await RunAsync(_rig.Request(), Enumerable.Range(1, 100).ToList());
        atCap.Data!.SuccessIds.Should().HaveCount(100);

        Task<APIResponse<BatchActionResult>> RunAsync(TicketPriceForHourRequest request, List<int> ids) => delete
            ? request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = ids, ConfirmIrreversible = true })
            : request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = ids });
    }
}
