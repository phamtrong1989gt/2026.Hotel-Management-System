using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Microsoft.EntityFrameworkCore;
using ItemEntity = App.Modules.PMS.Domain.TicketPriceForHourItem;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Mốc giờ: giá trị, trùng giờ, cờ NET, nhật ký theo tiêu đề cha, khoá khách sạn qua cha (R-04-02-14…23, 26, 41, 42).</summary>
public sealed class TicketPriceForHourItemTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-02-19/41/42: thêm mốc đặt NET, nhật ký mỗi trường dưới Id tiêu đề, một EV-22 theo cặp của cha.</summary>
    [Fact]
    public async Task Them_NetTrue_NhatKyDuoiCha_SuKien()
    {
        var header = await _rig.CreateHeaderAsync("A", Rig.Suite, Rig.Ota);
        var before = _rig.Logs().Count;
        var request = _rig.Request();

        var response = await request.Items.Create(Rig.NewItem(header, 2, 100000));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Rows("SELECT TicketPriceForHourId, Hour, CAST(PriceMonday AS INTEGER), CAST(PriceSunday AS INTEGER), IsNET FROM \"TicketPriceForHourItem\"").Should().Equal($"{header}|2|100001|100007|1");
        var lines = _rig.Logs(before);
        lines.Should().HaveCount(9).And.OnlyContain(x => x.StartsWith($"TicketPriceForHour|{header}|Mốc 2 giờ · "));
        lines.Should().Contain($"TicketPriceForHour|{header}|Mốc 2 giờ · Giá Thứ hai: (trống) → 100,001").And.Contain($"TicketPriceForHour|{header}|Mốc 2 giờ · Giá NET: (trống) → Có");
        var raised = request.Events.Events.Should().ContainSingle().Subject;
        (raised.PriceSet, raised.PartnerGroupId).Should().Be(("Hour", (int?)Rig.Ota));
        raised.RoomTypeIds.Should().Equal(Rig.Suite);
    }

    /// <summary>R-04-02-14/16/17: giờ 0..24, đủ bảy giá nguyên đồng 0..9999999999999; giá 0 và trần hợp lệ.</summary>
    [Theory]
    [InlineData(-1, 1, "Số giờ phải là số nguyên từ 0 đến 24")]
    [InlineData(25, 1, "Số giờ phải là số nguyên từ 0 đến 24")]
    [InlineData(1, -1, "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999")]
    [InlineData(1, 10.5, "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999")]
    [InlineData(1, 10000000000000, "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999")]
    public async Task GiaTriSai_KhongGhi(int hour, double price, string message)
    {
        var header = await _rig.CreateHeaderAsync("A");
        var command = Rig.NewItem(header, 1);
        command.Hour = hour;
        command.PriceFriday = (decimal)price;

        var response = await _rig.Request().Items.Create(command);

        (response.Status, response.Message).Should().Be((false, message));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(0);
    }

    /// <summary>R-04-02-14/16/17: biên hợp lệ (giờ 0 và 24, giá 0 và trần); thiếu một giá báo thiếu đúng ô.</summary>
    [Fact]
    public async Task BienHopLe_VaThieuGia()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var zero = Rig.NewItem(header, 0);
        zero.PriceMonday = 0;
        var max = Rig.NewItem(header, 24);
        max.PriceMonday = 9_999_999_999_999m;

        (await _rig.Request().Items.Create(zero)).Status.Should().BeTrue();
        (await _rig.Request().Items.Create(max)).Status.Should().BeTrue();

        var missing = Rig.NewItem(header, 1);
        missing.PriceWednesday = null;
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(missing, new(missing), results, validateAllProperties: true);
        results.Select(x => x.ErrorMessage).Should().Equal("Giá Thứ tư không được để trống");
        (await _rig.Request().Items.Create(missing)).Status.Should().BeFalse("đường gọi trực tiếp dịch vụ cũng không ghi 0");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(2);
    }

    /// <summary>R-04-02-15: không trùng giờ trong tiêu đề (thêm và sửa), loại trừ chính mốc; tiêu đề khác dùng lại; mốc đã xoá dùng lại.</summary>
    [Fact]
    public async Task TrungGio_BiChan_LoaiTruChinhNo_DungLaiSauXoa()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var other = await _rig.CreateHeaderAsync("B", Rig.Suite);
        var one = await _rig.CreateItemAsync(header, 1);
        var two = await _rig.CreateItemAsync(header, 2);

        var duplicate = await _rig.Request().Items.Create(Rig.NewItem(header, 1));
        (duplicate.Status, duplicate.Message).Should().Be((false, "Mốc giờ đã tồn tại"));
        (await _rig.Request().Items.Edit(_rig.EditOf(two, Rig.NewItem(header, 1)))).Message.Should().Be("Mốc giờ đã tồn tại");
        (await _rig.Request().Items.Edit(_rig.EditOf(two, Rig.NewItem(header, 2, 5)))).Status.Should().BeTrue("loại trừ chính mốc");
        (await _rig.Request().Items.Create(Rig.NewItem(other, 1))).Status.Should().BeTrue("tiêu đề khác");
        await _rig.Request().Items.Delete(one);
        (await _rig.Request().Items.Create(Rig.NewItem(header, 1))).Status.Should().BeTrue("giờ của mốc đã xoá dùng lại được");
    }

    /// <summary>R-04-02-19/42: sửa ghi dòng trường đổi; không đổi ⇒ không ghi; mốc nạp ngoài NET trống được đặt true ở lần lưu.</summary>
    [Fact]
    public async Task Sua_ChiTruongDoi_KhongDoiThiKhongGhi_NetTrongThanhTrue()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var id = await _rig.CreateItemAsync(header, 1, 100);
        var before = _rig.Logs().Count;

        var same = _rig.Request();
        (await same.Items.Edit(_rig.EditOf(id, Rig.NewItem(header, 1, 100)))).Status.Should().BeTrue(same.Errors);
        same.Events.Events.Should().BeEmpty();
        _rig.Logs(before).Should().BeEmpty();

        var changed = Rig.NewItem(header, 1, 100);
        changed.PriceSunday = 900;
        var request = _rig.Request();
        (await request.Items.Edit(_rig.EditOf(id, changed))).Status.Should().BeTrue(request.Errors);
        _rig.Logs(before).Should().Equal($"TicketPriceForHour|{header}|Mốc 1 giờ · Giá Chủ nhật: 107 → 900");
        request.Events.Events.Should().ContainSingle();

        _rig.Execute("UPDATE \"TicketPriceForHourItem\" SET IsNET = NULL");
        var restamp = _rig.Request();
        (await restamp.Items.Edit(_rig.EditOf(id, changed))).Data!.IsNET.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\" WHERE IsNET = 1").Should().Be(1);
        restamp.Events.Events.Should().ContainSingle();
    }

    /// <summary>R-04-02-22/23: xoá mốc cuối của tiêu đề đang bật được; hàm đếm DC-12 &gt; 0 thì chặn nêu bảng và số lượng.</summary>
    [Fact]
    public async Task Xoa_KhongChanBoiGia_ChanKhiConThamChieu()
    {
        var header = await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
        var id = (int)_rig.Count("SELECT Id FROM \"TicketPriceForHourItem\"");
        var counter = new Mock<ITicketPriceForHourReferenceCounter>();
        counter.Setup(x => x.CountItemAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync([new TicketPriceForHourReferenceCount("BangKhac", 2)]);

        (await _rig.Request(counter: counter.Object).Items.Delete(id)).Message.Should().Be("Không thể xoá vì còn 2 bản ghi tham chiếu (BangKhac: 2)");
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(1);

        var before = _rig.Logs().Count;
        var request = _rig.Request();
        (await request.Items.Delete(id)).Status.Should().BeTrue(request.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"TicketPriceForHour\" WHERE Id = {header} AND IsActive = 1").Should().Be(1);
        _rig.Logs(before).Should().HaveCount(9).And.OnlyContain(x => x.EndsWith("→ (trống)"));
        request.Events.Events.Should().ContainSingle();
        (await _rig.Request().Items.Delete(id)).Message.Should().Be("Dữ liệu không tồn tại");
    }

    /// <summary>R-04-02-20: tiêu đề của khách sạn khác, hoặc mốc không thuộc tiêu đề đã nêu, coi như không tìm thấy — cả đọc lẫn ghi.</summary>
    [Fact]
    public async Task KhachSanKhac_VaMocKhacCha_CoiNhuKhongTimThay()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var other = await _rig.CreateHeaderAsync("B", Rig.Suite);
        var id = await _rig.CreateItemAsync(header, 1);
        const string notFound = "Dữ liệu không tồn tại";

        var foreign = _rig.Request(Rig.Dept2).Items;
        (await foreign.SearchPagedAsync(new TicketPriceForHourItemSearchPagedCommand { TicketPriceForHourId = header })).Message.Should().Be(notFound);
        (await _rig.Request(Rig.Dept2).Items.GetById(id)).Message.Should().Be(notFound);
        (await _rig.Request(Rig.Dept2).Items.Create(Rig.NewItem(header, 3))).Message.Should().Be(notFound);
        (await _rig.Request(Rig.Dept2).Items.Edit(_rig.EditOf(id, Rig.NewItem(header, 3)))).Message.Should().Be(notFound);
        (await _rig.Request(Rig.Dept2).Items.Delete(id)).Message.Should().Be(notFound);
        (await _rig.Request().Items.Edit(_rig.EditOf(id, Rig.NewItem(other, 3)))).Message.Should().Be(notFound, "mốc không thuộc tiêu đề đã nêu");
        _rig.Rows("SELECT TicketPriceForHourId, Hour FROM \"TicketPriceForHourItem\"").Should().Equal($"{header}|1");
    }

    /// <summary>R-04-02-26: mốc của đúng tiêu đề, giờ tăng dần, một trang đủ 25 mốc.</summary>
    [Fact]
    public async Task DanhSachMoc_TheoGioTangDan_DungTieuDe()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var other = await _rig.CreateHeaderAsync("B", Rig.Suite);
        foreach (var hour in new[] { 5, 0, 24, 2 })
            await _rig.CreateItemAsync(header, hour);
        await _rig.CreateItemAsync(other, 1);

        var response = await _rig.Request().Items.SearchPagedAsync(new TicketPriceForHourItemSearchPagedCommand { TicketPriceForHourId = header });

        response.Data!.Select(x => x.Hour).Should().Equal(0, 2, 5, 24);
    }

    /// <summary>Tiêu đề cha bị người khác xoá đúng lúc thêm mốc ⇒ huỷ giao dịch, không để mốc mồ côi (không có khoá ngoại vật lý).</summary>
    [Fact]
    public async Task ChaBiXoaKhiDangThemMoc_HuyGiaoDich_KhongMocMoCoi()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var before = _rig.Logs().Count;
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<ItemEntity>().Any(e => e.State == EntityState.Added),
            Competitor = $"DELETE FROM \"TicketPriceForHour\" WHERE Id = {header}",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Items.Create(Rig.NewItem(header, 1));

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message).Should().Be((false, "Dữ liệu không tồn tại"), request.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(0);
        _rig.Logs(before).Should().BeEmpty();
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>R-04-02-41: bên nhận từ chối ⇒ rollback mốc và nhật ký.</summary>
    [Fact]
    public async Task PhatSuKienLoi_RollbackMoc()
    {
        var header = await _rig.CreateHeaderAsync("A");
        var before = _rig.Logs().Count;
        var request = _rig.Request();
        request.Events.Fail = true;

        (await request.Items.Create(Rig.NewItem(header, 1))).Status.Should().BeFalse();

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceForHourItem\"").Should().Be(0);
        _rig.Logs(before).Should().BeEmpty();
    }
}
