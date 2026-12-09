using System.Data;
using App.Modules.PMS.Application;
using PTCore.Application;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Xoá tiêu đề (đơn + hàng loạt) và Ngừng hoạt động hàng loạt (R-04-03-22/23/45/46) cùng cô lập khách sạn trên đường theo Id và theo lô (R-04-03-1).</summary>
public sealed class TicketPriceEarlyLateDeleteAndBatchTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-03-22/23: còn mốc ở bất kỳ loại nào ⇒ chặn đúng câu với tổng hai loại; hết mốc nhưng DC-12 &gt; 0 ⇒ chặn; ngược lại xoá thật, bốn dòng «→ (trống)», một EV-22 và dùng lại được tên.</summary>
    [Fact]
    public async Task XoaDon_ChanKhiConMocHoacThamChieu_XoaThatKhiSach()
    {
        var id = await _rig.CreateHeaderAsync("A");
        var early = await _rig.CreateItemAsync(id, 1);
        var late = await _rig.CreateItemAsync(id, 1, App.Modules.PMS.Domain.ETicketPriceEALCheckInItemType.CheckOutMuon);

        (await _rig.Request().Service.Delete(id)).Message.Should().Be("Không thể xoá vì còn 2 mốc giờ");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(1);

        await _rig.Request().Items.Delete(early);
        await _rig.Request().Items.Delete(late);
        var counter = new Mock<ITicketPriceEALReferenceCounter>();
        counter.Setup(x => x.CountHeaderAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceEALReferenceCount("BangKhac", 1)]);
        (await _rig.Request(counter: counter.Object).Service.Delete(id)).Message.Should().Be("Không thể xoá vì còn 1 bản ghi tham chiếu (BangKhac: 1)");

        var before = _rig.Logs().Count;
        var remove = _rig.Request();
        (await remove.Service.Delete(id)).Status.Should().BeTrue(remove.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(0);
        _rig.Logs(before).Should().HaveCount(4).And.OnlyContain(x => x.EndsWith("→ (trống)"));
        remove.Events.Events.Should().ContainSingle();
        await _rig.CreateHeaderAsync("A");
        (await _rig.Request().Service.Delete(id)).Message.Should().Be("Dữ liệu không tồn tại");
    }

    /// <summary>R-04-03-22/46: đếm và xoá trong CÙNG giao dịch, mã YÊU CẦU mức Serializable — cả xoá đơn và từng dòng của lô.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Xoa_DemVaXoa_TrongGiaoDichSerializable(bool batch)
    {
        var id = await _rig.CreateHeaderAsync("A");
        var isolation = new TicketPriceEarlyLateIsolationRecorder();
        (IsolationLevel? Requested, bool InTransaction) seen = (null, false);
        var counter = new Mock<ITicketPriceEALReferenceCounter>();
        TicketPriceEarlyLateRequest? request = null;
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

    /// <summary>R-04-03-46: xoá hàng loạt — dòng còn mốc bị từ chối HAS_ITEMS, dòng sạch vẫn xoá, dòng khách sạn khác không chạm; thiếu xác nhận không xoá gì.</summary>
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
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\"").Should().Be(3);

        var request = _rig.Request();
        var response = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [withItems, clean, foreign], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().Equal(clean);
        response.Data.Failed.Select(x => (x.Id, x.Code)).Should().BeEquivalentTo([(withItems, "HAS_ITEMS"), (foreign, "NOT_FOUND")]);
        response.Data.Failed.Single(x => x.Id == withItems).Message.Should().Be("Không thể xoá vì còn 2 mốc giờ");
        _rig.Rows("SELECT Id FROM \"TicketPriceEALCheckIn\" ORDER BY Id").Should().Equal($"{withItems}", $"{foreign}");
        request.Events.Events.Should().ContainSingle();
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{clean}' AND Action LIKE '%→ (trống)'").Should().Be(4);
    }

    /// <summary>R-04-03-46: mốc chen vào SAU bước kiểm gom, TRƯỚC khi xoá ⇒ bước đếm lại trong giao dịch của dòng chặn đúng câu / mã, không xoá, không nhật ký, không EV-22; dòng khác vẫn xoá.</summary>
    [Fact]
    public async Task XoaHangLoat_MocChenVaoGiuaChung_DongDoBiChanDungCau()
    {
        var raced = await _rig.CreateHeaderAsync("Dua");
        var clean = await _rig.CreateHeaderAsync("Sach", Rig.Suite);
        var request = _rig.Request(itemRepository: inner => TicketPriceEarlyLateRacingItemRepository.Wrap(inner, () => _rig.Execute(
            $"INSERT INTO \"TicketPriceEALCheckInItem\" (TicketPriceEALCheckInId, Type, Hour, PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday, IsNET) VALUES ({raced}, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1)")));

        var response = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [raced, clean], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().Equal(clean);
        var failure = response.Data.Failed.Should().ContainSingle().Subject;
        (failure.Id, failure.Code, failure.Message).Should().Be((raced, "HAS_ITEMS", "Không thể xoá vì còn 1 mốc giờ"));
        _rig.Rows("SELECT Id FROM \"TicketPriceEALCheckIn\"").Should().Equal($"{raced}");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{raced}' AND Action LIKE '%→ (trống)'").Should().Be(0);
        request.Events.Events.Should().ContainSingle();
        _rig.ExecutorErrors.Should().Be(0, "từ chối nghiệp vụ trong PerRow là BatchRowException — không LogError giả (A-145)");
    }

    /// <summary>R-04-03-45: ngừng hàng loạt — dòng đang bật bị tắt kèm nhật ký trường + EV-22; dòng đã tắt không đổi; dòng khách sạn khác NOT_FOUND.</summary>
    [Fact]
    public async Task NgungHangLoat_TatDongDangBat_BoQuaDongDaTat_KhongChamKhachSanKhac()
    {
        var on = await _rig.CreateHeaderAsync("Bat");
        await _rig.CreateItemAsync(on, 1);
        await _rig.ActivateAsync(on, "Bat");
        var off = await _rig.CreateHeaderAsync("Tat", Rig.Suite);
        var foreign = await _rig.CreateHeaderAsync("Khach san B", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {foreign}");
        var before = _rig.Logs().Count;

        var request = _rig.Request();
        var response = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [on, off, foreign] });

        response.Data!.SuccessIds.Should().BeEquivalentTo([on, off]);
        response.Data.Failed.Select(x => (x.Id, x.Code)).Should().Equal((foreign, "NOT_FOUND"));
        _rig.Rows("SELECT Id, IsActive, IFNULL(UpdatedUser, '') FROM \"TicketPriceEALCheckIn\" ORDER BY Id").Should().Equal($"{on}|0|{Rig.ActorId}", $"{off}|0|", $"{foreign}|1|");
        _rig.Logs(before).Should().Contain(x => x.Contains($"|{on}|Hoạt động: Hoạt động → Ngừng")).And.NotContain(x => x.Contains($"|{off}|"));
        request.Events.Events.Should().ContainSingle().Which.RoomTypeIds.Should().Equal(Rig.Deluxe);
    }

    /// <summary>R-04-03-45: một dòng lỗi (bên nhận sự kiện từ chối) rollback TRỌN dòng đó, dòng khác không bị ảnh hưởng về kết quả báo.</summary>
    [Fact]
    public async Task NgungHangLoat_DongLoi_RollbackTronDong()
    {
        var on = await _rig.CreateHeaderAsync("Bat");
        await _rig.CreateItemAsync(on, 1);
        await _rig.ActivateAsync(on, "Bat");
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.Fail = true;

        var response = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [on] });

        response.Data!.Failed.Should().ContainSingle().Which.Id.Should().Be(on);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckIn\" WHERE Id = {on} AND IsActive = 1").Should().Be(1, "cả dòng rollback");
        _rig.Logs(before).Should().NotContain(x => x.Contains("Hoạt động: Hoạt động → Ngừng"));
    }

    /// <summary>R-04-03-1: khách sạn B không đọc / sửa / xoá được tiêu đề của khách sạn A theo Id (403), danh sách và hàng chip chỉ lọc.</summary>
    [Fact]
    public async Task KhachSanKhac_KhongDocSuaXoaTieuDe()
    {
        var a = await _rig.CreateHeaderAsync("A");

        var read = _rig.Request(Rig.Dept2);
        (await read.Service.GetById(a)).Data.Should().BeNull();
        read.Hotel.Violation.Should().NotBeNull();
        var edit = _rig.Request(Rig.Dept2);
        (await edit.Service.Edit(new() { Id = a, ExpectedUpdatedDate = _rig.Stamp(a), Name = "Doi", IsActive = false })).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().NotBeNull();
        var remove = _rig.Request(Rig.Dept2);
        (await remove.Service.Delete(a)).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().NotBeNull();
        _rig.Rows("SELECT Name, HotelId FROM \"TicketPriceEALCheckIn\"").Should().Equal("A|1");

        (await _rig.Request(Rig.Dept2).Service.SearchPagedAsync(new())).Data.Should().BeEmpty();
        (await _rig.Request(Rig.Dept2).Service.Count(new())).Data!.Single(x => x.Status is null).Count.Should().Be(0);
    }
}
