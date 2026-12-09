using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Luật của MỐC giờ lệch (R-04-03-14…21, 24, 27, 31, 40, 41): loại / giờ / giá, trùng theo (tiêu đề, loại, giờ), cờ NET, nhật ký theo cha, nối qua tiêu đề cha, cảnh báo thiếu mốc.</summary>
public sealed class TicketPriceEarlyLateItemTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-03-20/41: thêm ghi IsNET = true, mười dòng nhật ký dưới Id tiêu đề với tên đối tượng của module, một EV-22 của cặp; sửa một giá chỉ ghi đúng một dòng; không đổi gì thì không ghi; mốc nạp ngoài (NET trống) thành true khi ghi lại.</summary>
    [Fact]
    public async Task ThemSua_IsNet_NhatKyTheoCha_VaSuKien()
    {
        var header = await _rig.CreateHeaderAsync("A", Rig.Suite, Rig.Ota);
        var before = _rig.Logs().Count;
        var create = _rig.Request();
        var added = await create.Items.Create(Rig.NewItem(header, 1, ETicketPriceEALCheckInItemType.CheckOutMuon, 80000));

        added.Status.Should().BeTrue(added.Message + create.Errors);
        added.Data!.IsNET.Should().BeTrue();
        var lines = _rig.Logs(before);
        lines.Should().HaveCount(10).And.OnlyContain(x => x.StartsWith($"TicketPriceEarlyLate|{header}|Mốc CheckOut muộn 1 giờ · "));
        lines.Should().Contain($"TicketPriceEarlyLate|{header}|Mốc CheckOut muộn 1 giờ · Giá Thứ hai: (trống) → 80,001");
        var raised = create.Events.Events.Should().ContainSingle().Subject;
        raised.RoomTypeIds.Should().Equal(Rig.Suite);
        raised.PartnerGroupId.Should().Be(Rig.Ota);

        before = _rig.Logs().Count;
        var change = _rig.EditOf(added.Data.Id, Rig.NewItem(header, 1, ETicketPriceEALCheckInItemType.CheckOutMuon, 80000));
        change.PriceSunday = 0;
        var edit = _rig.Request();
        (await edit.Items.Edit(change)).Status.Should().BeTrue(edit.Errors);
        _rig.Logs(before).Should().Equal($"TicketPriceEarlyLate|{header}|Mốc CheckOut muộn 1 giờ · Giá Chủ nhật: 80,007 → 0");
        edit.Events.Events.Should().ContainSingle();
        change.Expected = _rig.ExpectedOf(added.Data.Id);   // hộp mở lại sau lần lưu ⇒ bản chụp mới (A-142)

        var noop = _rig.Request();
        (await noop.Items.Edit(change)).Status.Should().BeTrue();
        noop.Events.Events.Should().BeEmpty();
        _rig.Logs(before).Should().HaveCount(1);

        _rig.Execute($"UPDATE \"TicketPriceEALCheckInItem\" SET IsNET = NULL WHERE Id = {added.Data.Id}");
        (await _rig.Request().Items.Edit(change)).Data!.IsNET.Should().BeTrue("mọi lần ghi mốc đặt NET");
        _rig.Logs(before).Last().Should().EndWith("Giá NET: (trống) → Có");
    }

    /// <summary>R-04-03-15/17/18: giờ ngoài 0..24, loại ngoài 0 / 1, giá âm / lẻ / quá trần / thiếu bị từ chối dưới đúng ô; giờ 0 và 24, giá 0 và giá trần được nhận.</summary>
    [Fact]
    public async Task KiemGiaTri_GioLoaiGia()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var cases = new (Action<App.Modules.PMS.Application.Command.CreateTicketPriceEALCheckInItemCommand> Break, string Field, string Message)[]
        {
            (c => c.Hour = -1, "Hour", TicketPriceEALRules.MsgHourInvalid),
            (c => c.Hour = 25, "Hour", TicketPriceEALRules.MsgHourInvalid),
            (c => c.Hour = null, "Hour", TicketPriceEALRules.MsgHourInvalid),
            (c => c.Type = (ETicketPriceEALCheckInItemType)2, "Type", TicketPriceEALRules.MsgTypeInvalid),
            (c => c.PriceMonday = -1, "PriceMonday", TicketPriceEALRules.MsgPriceInvalid),
            (c => c.PriceWednesday = 1.5m, "PriceWednesday", TicketPriceEALRules.MsgPriceInvalid),
            (c => c.PriceSaturday = 10_000_000_000_000m, "PriceSaturday", TicketPriceEALRules.MsgPriceInvalid),
            (c => c.PriceSunday = null, "PriceSunday", TicketPriceEALRules.MsgPriceInvalid),
        };
        foreach (var (apply, field, message) in cases)
        {
            var command = Rig.NewItem(header, 3);
            apply(command);
            var response = await _rig.Request().Items.Create(command);
            (response.Status, response.Message).Should().Be((false, message), field);
        }

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(0);

        var edge = Rig.NewItem(header, 0);
        edge.PriceMonday = 0;
        edge.PriceTuesday = RatePriceRules.MaxPrice;
        (await _rig.Request().Items.Create(edge)).Status.Should().BeTrue();
        (await _rig.Request().Items.Create(Rig.NewItem(header, 24))).Status.Should().BeTrue();
    }

    /// <summary>R-04-03-14/16: trùng giờ trong CÙNG loại bị chặn (thêm lẫn sửa, loại trừ chính mốc), trùng giữa hai loại hợp lệ; không đổi được loại của mốc đã lưu.</summary>
    [Fact]
    public async Task TrungGio_TheoTieuDeVaLoai_VaKhongDoiLoai()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var other = await _rig.CreateHeaderAsync("B", Rig.Suite);
        var first = await _rig.CreateItemAsync(header, 1);
        var second = await _rig.CreateItemAsync(header, 2);
        await _rig.CreateItemAsync(header, 1, ETicketPriceEALCheckInItemType.CheckOutMuon);
        await _rig.CreateItemAsync(other, 1);

        (await _rig.Request().Items.Create(Rig.NewItem(header, 1))).Message.Should().Be("Mốc giờ đã tồn tại");
        (await _rig.Request().Items.Edit(_rig.EditOf(second, Rig.NewItem(header, 1)))).Message.Should().Be("Mốc giờ đã tồn tại");
        (await _rig.Request().Items.Edit(_rig.EditOf(first, Rig.NewItem(header, 1, price: 5)))).Status.Should().BeTrue("giữ nguyên giờ của chính nó");
        (await _rig.Request().Items.Edit(_rig.EditOf(first, Rig.NewItem(header, 1, ETicketPriceEALCheckInItemType.CheckOutMuon)))).Message.Should().Be(TicketPriceEALRules.MsgTypeImmutable);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\" WHERE Id = {first} AND Type = 0 AND Hour = 1").Should().Be(1);
    }

    /// <summary>R-04-03-1/21: khách sạn B không đọc / thêm / sửa / xoá được mốc của khách sạn A (coi như không tồn tại); mã mốc không thuộc tiêu đề đã nêu cũng vậy.</summary>
    [Fact]
    public async Task Moc_NoiQuaTieuDeCha_KhachSanKhacVaSaiCha_KhongTimThay()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var item = await _rig.CreateItemAsync(header, 1);
        var mineB = await _rig.CreateHeaderAsync("B", Rig.OtherHotelRoomType, Rig.OtherHotelGroup, Rig.Dept2);
        const string notFound = "Dữ liệu không tồn tại";

        var b = _rig.Request(Rig.Dept2);
        (await b.Items.GetById(item)).Message.Should().Be(notFound);
        (await b.Items.SearchPagedAsync(new() { TicketPriceEALCheckInId = header, Type = ETicketPriceEALCheckInItemType.CheckInSom })).Message.Should().Be(notFound);
        (await b.Items.Create(Rig.NewItem(header, 5))).Message.Should().Be(notFound);
        (await b.Items.Edit(_rig.EditOf(item, Rig.NewItem(header, 6)))).Message.Should().Be(notFound);
        (await b.Items.Edit(_rig.EditOf(item, Rig.NewItem(mineB, 6)))).Message.Should().Be(notFound, "mốc không thuộc tiêu đề đã nêu");
        (await b.Items.Delete(item)).Message.Should().Be(notFound);
        b.Events.Events.Should().BeEmpty();

        _rig.Rows("SELECT TicketPriceEALCheckInId, Hour, PriceMonday FROM \"TicketPriceEALCheckInItem\"").Should().Equal($"{header}|1|100001.0");
    }

    /// <summary>R-04-03-27: danh sách mốc chỉ gồm đúng tiêu đề + loại, sắp Giờ tăng dần, đủ 25 mốc trong một trang mặc định.</summary>
    [Fact]
    public async Task DanhSachMoc_DungLoai_SapGioTangDan()
    {
        var header = await _rig.CreateHeaderAsync("A");
        foreach (var hour in Enumerable.Range(0, 25).Reverse())
            await _rig.CreateItemAsync(header, hour);
        await _rig.CreateItemAsync(header, 3, ETicketPriceEALCheckInItemType.CheckOutMuon);

        var page = await _rig.Request().Items.SearchPagedAsync(new() { TicketPriceEALCheckInId = header, Type = ETicketPriceEALCheckInItemType.CheckInSom });

        page.Data!.Select(x => x.Hour).Should().Equal(Enumerable.Range(0, 25));
        page.Data!.Should().OnlyContain(x => x.Type == ETicketPriceEALCheckInItemType.CheckInSom && x.TicketPriceEALCheckInId == header);
    }

    /// <summary>R-04-03-24: xoá mốc không bị chặn bởi giá (kể cả mốc cuối của tiêu đề đang bật), ghi mười dòng «→ (trống)», một EV-22; DC-12 &gt; 0 thì chặn nêu bảng và số lượng (R-04-03-23).</summary>
    [Fact]
    public async Task XoaMoc_KhongChanBoiGia_ChanKhiConThamChieu()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var item = await _rig.CreateItemAsync(header, 1);
        await _rig.ActivateAsync(header, "A");

        var counter = new Mock<ITicketPriceEALReferenceCounter>();
        counter.Setup(x => x.CountItemAsync(item, It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceEALReferenceCount("BangKhac", 2)]);
        var blocked = await _rig.Request(counter: counter.Object).Items.Delete(item);
        blocked.Message.Should().Be("Không thể xoá vì còn 2 bản ghi tham chiếu (BangKhac: 2)");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(1);

        var before = _rig.Logs().Count;
        var remove = _rig.Request();
        (await remove.Items.Delete(item)).Status.Should().BeTrue(remove.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(0);
        _rig.Logs(before).Should().HaveCount(10).And.OnlyContain(x => x.EndsWith("→ (trống)"));
        remove.Events.Events.Should().ContainSingle();
        (await _rig.Request().Items.Delete(item)).Message.Should().Be("Dữ liệu không tồn tại");
    }

    /// <summary>R-04-03-31/32: cảnh báo thiếu mốc chỉ khi tiêu đề đang bật, cách chọn 1, mốc nhỏ nhất &gt; 1; chưa có tham số ⇒ mặc định 0 và không cảnh báo; loại không có mốc không cảnh báo.</summary>
    [Fact]
    public async Task GetById_SoMocVaCanhBaoThieuMoc()
    {
        var header = await _rig.CreateHeaderAsync("A");
        await _rig.CreateItemAsync(header, 3);
        await _rig.ActivateAsync(header, "A");

        var defaults = (await _rig.Request().Service.GetById(header)).Data!;
        (defaults.HourTierMode, defaults.CheckInSomItemCount, defaults.CheckOutMuonItemCount, defaults.CheckInSomMissingToHour).Should().Be((EHourTierMode.SmallestNotBelow, 1, 0, null));
        (defaults.RoomTypeName, defaults.PartnerGroupName).Should().Be(("Deluxe", "Khach le"));

        _rig.SetHourTierMode(EHourTierMode.LargestNotAbove);
        var warned = (await _rig.Request().Service.GetById(header)).Data!;
        (warned.HourTierMode, warned.CheckInSomMissingToHour, warned.CheckOutMuonMissingToHour).Should().Be((EHourTierMode.LargestNotAbove, 2, null));

        // Số đếm + giờ nhỏ nhất gom theo TỪNG loại (mốc 7 giờ thêm sau không đổi giờ nhỏ nhất 3), bằng câu gom — không nạp dòng mốc nào (R88).
        await _rig.CreateItemAsync(header, 7);
        await _rig.CreateItemAsync(header, 5, ETicketPriceEALCheckInItemType.CheckOutMuon);
        var recorder = new CommandRecorder();
        var both = (await _rig.Request(interceptors: recorder).Service.GetById(header)).Data!;
        (both.CheckInSomItemCount, both.CheckOutMuonItemCount, both.CheckInSomMissingToHour, both.CheckOutMuonMissingToHour).Should().Be((2, 1, 2, 4));
        var itemQueries = recorder.Commands.Where(x => x.Contains("TicketPriceEALCheckInItem")).ToList();
        itemQueries.Should().ContainSingle().Which.Should().Contain("GROUP BY").And.Contain("COUNT(").And.Contain("MIN(").And.NotContain("PriceMonday");

        RatePriceRules.MissingToHour(false, EHourTierMode.LargestNotAbove, 3).Should().BeNull("tiêu đề tắt");
        RatePriceRules.MissingToHour(true, EHourTierMode.LargestNotAbove, 1).Should().BeNull("mốc nhỏ nhất 1");
        RatePriceRules.MissingToHour(true, EHourTierMode.LargestNotAbove, 0).Should().BeNull();
    }

    /// <summary>Ghi lại mọi câu SQL đọc của một request.</summary>
    private sealed class CommandRecorder : Microsoft.EntityFrameworkCore.Diagnostics.DbCommandInterceptor
    {
        /// <summary>Câu SQL đã chạy.</summary>
        public List<string> Commands { get; } = [];

        /// <inheritdoc />
        public override ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command, Microsoft.EntityFrameworkCore.Diagnostics.CommandEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<System.Data.Common.DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
