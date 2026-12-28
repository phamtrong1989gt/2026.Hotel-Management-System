using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.Zone;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>
/// (A-140 C2, A-141) Khoá lạc quan của Sửa đối tác: thiếu / lệch mốc ⇒ ERR-STATE (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi — hộp mở trước một lượt «Đặt Ngừng sử dụng» hàng loạt không còn bật lại im lặng.
/// Nhật ký Sửa một dòng «trường: cũ → mới» mỗi trường đổi (R-03-02-30). (A-140 C3, PRD §9.7) Xoá đơn / Xoá lô đếm tham chiếu TRONG giao dịch SERIALIZABLE; bế tắc ⇒ CONCURRENT_WRITE.
/// Đọc chéo khách sạn có trần <see cref="PartnerService.MaxCrossHotelRows"/> (như PartnerGroup).
/// </summary>
public sealed class PartnerStampAndIsolationTests : IDisposable
{
    private readonly PartnerServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> CreateAsync(string code, string? name = null)
    {
        var request = _rig.Request(PartnerServiceRig.Dept1);
        var response = await request.Service.Create(PartnerServiceRig.NewPartner(10, code, name));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data!.Id;
    }

    private DateTime? StampOf(int id) => EditStampReader.Of<App.Modules.PMS.Domain.Partner>(_rig.Request(PartnerServiceRig.Dept1).Db, id);

    private static EditPartnerCommand Edit(int id, string code, string name, bool status, DateTime? stamp, int groupId = 10) => new()
    {
        Id = id, PartnerGroupId = groupId, Code = code, Name = name, Status = status, ConfirmWarnings = true, ExpectedUpdatedDate = stamp,
    };

    private List<string> LogsOf(int id) => _rig.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");

    /// <summary>Thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc của bản vừa lưu ⇒ lưu tiếp; Ngừng hàng loạt đổi mốc ⇒ hộp mở trước bị ERR-STATE, đối tác KHÔNG bị bật lại.</summary>
    [Fact]
    public async Task MocLech_ERR_STATE_KhongGhi_HopCuSauNgungHangLoat_KhongBatLaiImLang()
    {
        var id = await CreateAsync("P01");
        var stamp0 = StampOf(id);

        var missing = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten 1", true, null));
        (missing.Status, missing.Field, missing.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.ExpectedRequiredMessage));

        var saved = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten 1", true, stamp0));
        saved.Status.Should().BeTrue(saved.Message);
        saved.Data!.UpdatedDate.Should().BeAfter(stamp0!.Value, "mốc mới luôn lớn hơn mốc cũ (CatalogEditStamp.Next)");

        var rejected = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Khac", true, stamp0));
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Partner\" WHERE Id = {id}").Should().Equal("Ten 1");

        var second = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten 2", true, saved.Data.UpdatedDate));
        second.Status.Should().BeTrue(second.Message);

        // Hộp mở trước (mốc của «second») — người khác Ngừng hàng loạt — hộp Lưu với Trạng thái = Sử dụng cũ ⇒ ERR-STATE, đối tác VẪN Ngừng.
        (await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);
        var stale = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten 3", true, second.Data!.UpdatedDate));
        stale.Field.Should().Be(CatalogEditStamp.Field);
        _rig.Rows($"SELECT Name, Status FROM \"Partner\" WHERE Id = {id}").Should().Equal("Ten 2|0");
    }

    /// <summary>R-03-02-30: Sửa ghi MỘT dòng nhật ký cho MỖI trường đổi (Nhóm theo tên, trống → giá trị, Trạng thái theo chữ); không trường nào đổi ⇒ không ghi, mốc không đổi.</summary>
    [Fact]
    public async Task Sua_NhatKyMotDongMoiTruongDoi_KhongDoiGiKhongGhi()
    {
        _rig.Execute("INSERT INTO \"PartnerGroup\" (Id, HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser) VALUES (12, 1, 'OTA', 'Nhom OTA 1', 1, 0, '2026-01-01 00:00:00', 0)");
        var id = await CreateAsync("P01", "Ten cu");
        var before = LogsOf(id).Count;

        var command = Edit(id, "P01", "Ten moi", false, StampOf(id), groupId: 12);   // Mã KHÔNG đổi được sau khi tạo (R-03-02-37)
        command.TaxCode = "0101";
        command.Phone = "0909";
        command.Email = "a@b.vn";
        command.Address = "Ha Noi";
        var edited = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(command);
        edited.Status.Should().BeTrue(edited.Message);

        var lines = LogsOf(id).Skip(before).ToList();
        lines.Should().HaveCount(7, "7 trường đổi ⇒ 7 dòng (Mã khoá): " + string.Join(" | ", lines));
        lines.Should().Contain("Nhóm đối tác: 'Nhom DAI_LY 1' → 'Nhom OTA 1'");
        lines.Should().NotContain(l => l.StartsWith("Mã: "), "Mã không đổi được");
        lines.Should().Contain("Tên: 'Ten cu' → 'Ten moi'");
        lines.Should().Contain("Trạng thái: Sử dụng → Không sử dụng");
        foreach (var (label, value) in new[] { ("Mã số thuế", "'0101'"), ("Điện thoại", "'0909'"), ("Email", "'a@b.vn'"), ("Địa chỉ", "'Ha Noi'") })
            lines.Should().Contain(l => l.StartsWith(label + ": ") && l.EndsWith("→ " + value), label);

        var stamp = StampOf(id);
        var same = Edit(id, "P01", "Ten moi", false, stamp, groupId: 12);
        same.TaxCode = "0101";
        same.Phone = "0909";
        same.Email = "a@b.vn";
        same.Address = "Ha Noi";
        (await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(same)).Status.Should().BeTrue();
        LogsOf(id).Skip(before).Should().HaveCount(7, "không trường nào đổi ⇒ không ghi nhật ký");
        StampOf(id).Should().Be(stamp, "không ghi CSDL");
    }

    /// <summary>Xoá đơn: nạp + đếm + xoá trong MỘT giao dịch SERIALIZABLE — đơn đặt phòng chen vào NGAY ĐẦU giao dịch bị phép đếm bắt (PRD §9.7 bỏ «khe chấp nhận»). Xoá lô: đếm TRONG giao dịch lô SERIALIZABLE.</summary>
    [Fact]
    public async Task XoaDon_XoaLo_DemThamChieuTrongGiaoDichSerializable()
    {
        var single = await CreateAsync("DON");
        var inBatch = await CreateAsync("LO");
        var free = await CreateAsync("TRONG");

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(ReservationSql(single, "R1"));
        (await _rig.Request(PartnerServiceRig.Dept1).Service.Delete(single)).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);
        _rig.Rows($"SELECT COUNT(*) FROM \"Partner\" WHERE Id = {single}").Should().Equal("1");

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(ReservationSql(inBatch, "R2"));
        var batch = await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [inBatch, free], ConfirmIrreversible = true });
        batch.Data!.Failed.Should().Contain(f => f.Id == inBatch && f.Code == "IN_USE", "đơn chen vào giữa bị phép đếm TRONG giao dịch lô bắt (lessons #26)");
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
        _rig.Rows($"SELECT COUNT(*) FROM \"Partner\" WHERE Id = {inBatch}").Should().Equal("1");
        batch.Data.SuccessIds.Should().Equal([free], "dòng không còn tham chiếu vẫn xoá (dòng bị loại không làm hỏng lô)");
        _rig.Rows($"SELECT COUNT(*) FROM \"Partner\" WHERE Id = {free}").Should().Equal("0");
    }

    /// <summary>Người khác ghi chen SAU bước so mốc ⇒ concurrency token ⇒ ERR-STATE, không ghi. Deadlock 1205 ở Sửa / Xoá / Xoá lô ⇒ «ghi cùng lúc», không ghi.</summary>
    [Fact]
    public async Task GhiChenSauKhiSoMoc_ERR_STATE_VaDeadlock_ConcurrentWrite()
    {
        var id = await CreateAsync("P01", "Goc");

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Partner\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");
        var raced = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Chen", true, StampOf(id)));
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Partner\" WHERE Id = {id}").Should().Equal("Goc");

        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Deadlock", true, StampOf(id)))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(PartnerServiceRig.Dept1).Service.Delete(id)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var batch = await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });
        batch.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows($"SELECT Name, Status FROM \"Partner\" WHERE Id = {id}").Should().Equal("Goc|1");
    }

    /// <summary>Bật / Ngừng hàng loạt dùng <c>CatalogEditStamp.Next(…, ctx.Now)</c>: mốc đang lưu Ở TƯƠNG LAI ⇒ mốc mới VẪN tăng đúng 1 tick, hộp Sửa mở trước bị ERR-STATE.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BatchActivateVaDeactivate_MocCuTuongLai_MocMoiVanTang_HopSuaCuBiERR_STATE(bool activate)
    {
        var id = await CreateAsync("P01");
        _rig.Execute($"UPDATE \"Partner\" SET Status = {(activate ? 0 : 1)}, UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}");
        var opened = StampOf(id)!.Value;

        var request = new BatchActionRequest { SelectedIds = [id] };
        var batch = activate
            ? await _rig.Request(PartnerServiceRig.Dept1).Service.BatchActivateAsync(request)
            : await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeactivateAsync(request);
        batch.Data!.SuccessIds.Should().Equal(id);
        StampOf(id).Should().Be(opened.AddTicks(1), "mốc cũ ≥ ctx.Now ⇒ Next cộng đúng 1 tick, không lùi");

        var rejected = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, "P01", "Ten 2", !activate, opened));
        (rejected.Status, rejected.Field).Should().Be((false, CatalogEditStamp.Field));
    }

    /// <summary>Đọc chéo khách sạn khác vượt <see cref="PartnerService.MaxCrossHotelRows"/> dòng khớp bộ lọc ⇒ lỗi rõ «lọc hẹp hơn» (field HotelId) ở SearchPaged + Count; lọc hẹp lại ⇒ đọc được.</summary>
    [Fact]
    public async Task DocCheo_QuaTran_BaoLocHepHon_LocHepThiDocDuoc()
    {
        var total = PartnerService.MaxCrossHotelRows + 1;
        _rig.Execute("WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < " + total + ") " +
                     "INSERT INTO \"Partner\" (HotelId, PartnerGroupId, Code, Name, IsDefault, Status, CreatedDate, CreatedUser) " +
                     "SELECT 2, 20, 'X' || i, 'Doi tac ' || i, 0, 1, '2026-01-01 00:00:00', 0 FROM n");

        var page = await _rig.Request(PartnerServiceRig.Dept1).Service.SearchPagedAsync(new PartnerSearchPagedCommand { HotelId = 2 });
        (page.Status, page.Field).Should().Be((false, nameof(PartnerSearchPagedCommand.HotelId)));
        page.Message.Should().Contain("lọc hẹp hơn");

        var count = await _rig.Request(PartnerServiceRig.Dept1).Service.Count(new PartnerCountCommand { HotelId = 2 });
        (count.Status, count.Field).Should().Be((false, nameof(PartnerCountCommand.HotelId)));

        var narrow = await _rig.Request(PartnerServiceRig.Dept1).Service.SearchPagedAsync(new PartnerSearchPagedCommand { HotelId = 2, Code = "X100" });
        narrow.Status.Should().BeTrue(narrow.Message);
        narrow.Data.Should().NotBeEmpty();
    }

    /// <summary>A-243: người dùng KHÔNG có vai trò ở khách sạn 2 ⇒ không đọc được đối tác / trạng thái mặc định của nó và không thấy nó ở ô chọn.</summary>
    [Fact]
    public async Task DocCheo_KhongCoVaiTroOKhachSanKia_BiTuChoi_CaBaDuongDoc()
    {
        _rig.Execute("INSERT INTO \"Partner\" (HotelId, PartnerGroupId, Code, Name, IsDefault, Status, CreatedDate, CreatedUser) VALUES (2, 20, 'X1', 'Doi tac 2', 1, 1, '2026-01-01 00:00:00', 0)");
        (await _rig.Request(PartnerServiceRig.Dept1).Service.SearchPagedAsync(new PartnerSearchPagedCommand { HotelId = 2 })).Data.Should().ContainSingle("đối chứng: có vai trò thì đọc được");

        _rig.RoleDepartments.Remove(PartnerServiceRig.Dept2);
        var request = _rig.Request(PartnerServiceRig.Dept1);
        var page = await request.Service.SearchPagedAsync(new PartnerSearchPagedCommand { HotelId = 2 });
        (page.Status, page.Field, page.Data?.Count ?? 0).Should().Be((false, nameof(PartnerSearchPagedCommand.HotelId), 0));
        (await request.Service.Count(new PartnerCountCommand { HotelId = 2 })).Status.Should().BeFalse();
        (await request.Service.GetDefaultStatus(2)).Status.Should().BeFalse();
        (await request.Service.SearchHotels(null)).Data!.Select(x => x.Id).Should().Equal(1);
        page.Message.Should().Be((await request.Service.SearchPagedAsync(new PartnerSearchPagedCommand { HotelId = 99 })).Message, "không lộ khách sạn nào có thật");
    }

    private static string ReservationSql(int partnerId, string reference)
        => "INSERT INTO \"Reservation\" (HotelId, BookingReference, Status, PartnerId, PartnerGroupId, OrdererFullName, IsVisitors, RentalType, AutoMoveToMain, IsHold, IsBreakfast, CreatedDate, CreatedUser) " +
           $"VALUES (1, '{reference}', 1, {partnerId}, 10, 'Khach', 0, 0, 0, 0, 0, '2026-01-01 00:00:00', 0)";
}
