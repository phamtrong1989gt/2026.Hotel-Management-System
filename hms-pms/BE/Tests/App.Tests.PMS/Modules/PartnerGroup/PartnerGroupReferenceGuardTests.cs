using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// ĐẾM THAM CHIẾU DC-12 + CHẶN XOÁ (R-03-01-13/14) và NGỪNG SỬ DỤNG KHÔNG CHẶN (R-03-01-12): xoá đếm ĐỦ NĂM bảng (<c>Partner</c>, <c>Reservation</c>, <c>TicketPriceForDay</c>, <c>TicketPriceForHour</c>, <c>TicketPriceEALCheckIn</c>) và chặn khi tổng &gt; 0 với câu
/// «Không thể xoá vì đã có N bản ghi khác sử dụng»; Xoá hàng loạt đếm từng dòng (IN_USE) và dòng khác vẫn xoá; Ngừng sử dụng đơn lẻ VÀ hàng loạt KHÔNG bị chặn, KHÔNG đếm dù còn tham chiếu. Đối tác / đơn / bảng giá nạp bằng SQL thô / EF thường.
/// </summary>
public sealed class PartnerGroupReferenceGuardTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SeedOne(string table, int hotelId, int groupId)
    {
        switch (table)
        {
            case "Partner": _rig.SeedPartner(hotelId, groupId, "P" + groupId + "-" + Guid.NewGuid().ToString("N")[..6]); break;
            case "Reservation": _rig.SeedReservation(hotelId, groupId, "R" + Guid.NewGuid().ToString("N")[..10]); break;
            case "TicketPriceForDay": _rig.SeedTicketPriceForDay(hotelId, groupId); break;
            case "TicketPriceForHour": _rig.SeedTicketPriceForHour(hotelId, groupId); break;
            case "TicketPriceEALCheckIn": _rig.SeedTicketPriceEALCheckIn(hotelId, groupId); break;
            default: throw new ArgumentOutOfRangeException(nameof(table), table, "bảng lạ");
        }
    }

    /// <summary>Mỗi trong NĂM bảng tham chiếu, chỉ MỘT dòng, đã đủ chặn xoá: «Không thể xoá vì đã có 1 bản ghi khác sử dụng», nhóm còn nguyên, <c>CountReferences</c> nêu đúng bảng; xoá được sau khi hết tham chiếu.</summary>
    [Theory]
    [InlineData("Partner")]
    [InlineData("Reservation")]
    [InlineData("TicketPriceForDay")]
    [InlineData("TicketPriceForHour")]
    [InlineData("TicketPriceEALCheckIn")]
    public async Task XoaBiChan_MoiBangThamChieuDeuDuocDem(string table)
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        SeedOne(table, 1, id);

        var counted = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.CountReferences(id);
        counted.Data!.Select(x => (x.TableName, x.Count)).Should().Equal([(table, 1)]);

        var blocked = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Delete(id);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"PartnerGroup\" WHERE Id = {id}").Should().Be(1, "bị chặn ⇒ giữ nguyên");

        _rig.Execute($"DELETE FROM \"{table}\"");
        var removed = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Delete(id);
        removed.Status.Should().BeTrue(removed.Message);
        _rig.Count($"SELECT COUNT(*) FROM \"PartnerGroup\" WHERE Id = {id}").Should().Be(0, "xoá THẬT khi không còn tham chiếu");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Xóa nhóm đối tác: %'").Should().Be(1, "nhật ký xoá cùng giao dịch");
    }

    /// <summary>Tổng N cộng cả năm bảng; tham chiếu của NHÓM KHÁC (cùng khách sạn hoặc khách sạn khác) không tính; <c>CountReferences</c> liệt kê đúng bảng + số; Id không còn ⇒ danh sách rỗng.</summary>
    [Fact]
    public async Task Xoa_TongNCongNamBang_ThamChieuCuaNhomKhacKhongTinh()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var other = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHAC", "Nhom khac");
        var foreign = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "OTA", "Khach OTA");
        _rig.SeedPartner(1, id, "P1");
        _rig.SeedPartner(1, id, "P2");
        _rig.SeedReservation(1, id, "R1");
        _rig.SeedTicketPriceForDay(1, id);
        _rig.SeedTicketPriceForHour(1, id);
        _rig.SeedTicketPriceEALCheckIn(1, id);
        _rig.SeedPartner(1, other, "P3");
        _rig.SeedPartner(2, foreign, "P4");
        _rig.SeedTicketPriceForDay(2, foreign);

        var counted = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.CountReferences(id);
        counted.Data!.Select(x => (x.TableName, x.Count)).Should().Equal([("Partner", 2), ("Reservation", 1), ("TicketPriceForDay", 1), ("TicketPriceForHour", 1), ("TicketPriceEALCheckIn", 1)]);

        var blocked = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Delete(id);
        blocked.Message.Should().Be("Không thể xoá vì đã có 6 bản ghi khác sử dụng");

        (await _rig.Request(PartnerGroupServiceRig.Dept1).Service.CountReferences(9999)).Data.Should().BeEmpty("Id không còn ⇒ rỗng, không lỗi");
    }

    /// <summary>NGỪNG SỬ DỤNG không bị chặn / không đếm dù còn tham chiếu — đơn lẻ (Edit) và hàng loạt (BatchDeactivate); bật lại (BatchActivate) cũng không điều kiện; MỘT dòng nhật ký «Trạng thái: Sử dụng → Ngừng sử dụng» cho thao tác đơn.</summary>
    [Fact]
    public async Task NgungSuDung_KhongChan_KhongDem_DonVaHangLoat()
    {
        var single = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var bulk = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "DAI_LY", "Dai ly");
        foreach (var table in new[] { "Partner", "Reservation", "TicketPriceForDay", "TicketPriceForHour", "TicketPriceEALCheckIn" })
        {
            SeedOne(table, 1, single);
            SeedOne(table, 1, bulk);
        }

        var edit = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = single, ExpectedUpdatedDate = _rig.StampOf(single), Code = "OTA", Name = "Khach OTA", IsOta = false, Status = false });
        edit.Status.Should().BeTrue("Ngừng sử dụng KHÔNG bị chặn dù còn tham chiếu (R-03-01-12): " + edit.Message);
        _rig.Rows($"SELECT Status FROM \"PartnerGroup\" WHERE Id = {single}").Should().Equal("0");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Trạng thái: Sử dụng → Ngừng sử dụng'").Should().Be(1);

        var batch = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [single, bulk] });
        batch.Data!.SuccessIds.Should().BeEquivalentTo([single, bulk], "dòng đã Ngừng cũng tính xong (idempotent); không dòng nào bị CHILD_ACTIVE / IN_USE");
        batch.Data.Failed.Should().BeEmpty();
        _rig.Rows("SELECT Status FROM \"PartnerGroup\" ORDER BY Id").Should().Equal("0", "0");

        var activate = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [single, bulk] });
        activate.Data!.SuccessIds.Should().BeEquivalentTo([single, bulk]);
        _rig.Rows("SELECT Status FROM \"PartnerGroup\" ORDER BY Id").Should().Equal("1", "1");
    }

    /// <summary>Xoá hàng loạt: dòng còn tham chiếu ⇒ IN_USE đúng câu + số, GIỮ nguyên; dòng sạch vẫn xoá; Id không có / khách sạn khác ⇒ NOT_FOUND.</summary>
    [Fact]
    public async Task BatchDelete_DongConThamChieuInUse_DongSachVanXoa_DongKhachSanKhacNotFound()
    {
        var used = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var usedTwice = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "DAI_LY", "Dai ly");
        var clean = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "SACH", "Nhom sach");
        var foreign = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "SACH", "Nhom sach");
        _rig.SeedPartner(1, used, "P1");
        _rig.SeedReservation(1, usedTwice, "R1");
        _rig.SeedTicketPriceForDay(1, usedTwice);

        var result = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, usedTwice, clean, foreign, 9999], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(clean);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(used, "IN_USE"), (usedTwice, "IN_USE"), (foreign, "NOT_FOUND"), (9999, "NOT_FOUND")]);
        result.Data.Failed.Single(f => f.Id == used).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        result.Data.Failed.Single(f => f.Id == usedTwice).Message.Should().Be("Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        _rig.Rows("SELECT Code, HotelId FROM \"PartnerGroup\" ORDER BY Id").Should().Equal("OTA|1", "DAI_LY|1", "SACH|2");
    }

    /// <summary>Đếm theo lô: trả MỌI dòng đã chọn có tổng &gt; 0 (kể cả nhóm đã Ngừng sử dụng — khác Zone), sắp theo Id; rỗng / quá 100 ⇒ từ chối.</summary>
    [Fact]
    public async Task CountReferencesBatch_MoiTrangThai_ChiDongCoThamChieu_RongHoacQuaTranBiTuChoi()
    {
        var a = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var b = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "DAI_LY", "Dai ly");
        var c = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "SACH", "Nhom sach");
        _rig.SeedPartner(1, a, "P1");
        _rig.SeedPartner(1, b, "P2");
        _rig.SeedPartner(1, b, "P3");
        var stop = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = b, ExpectedUpdatedDate = _rig.StampOf(b), Code = "DAI_LY", Name = "Dai ly", IsOta = false, Status = false });
        stop.Status.Should().BeTrue();

        var result = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [c, b, a] });
        result.Data!.Select(x => (x.Id, x.Code, x.Count)).Should().Equal([(a, "OTA", 1), (b, "DAI_LY", 2)]);

        (await _rig.Request(PartnerGroupServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [] })).Status.Should().BeFalse();
        var tooMany = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)] });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
    }
}
