using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// Review Room 2026-12-02 (lessons #26, A-140 C2 / C3, decisions #28): khoá lạc quan của Sửa phòng (thiếu / lệch mốc ⇒ ERR-STATE, mốc luôn tăng, ghi chen sau bước so mốc ⇒ ERR-STATE),
/// mức cô lập SERIALIZABLE của Thêm / Sửa / Xoá / từng phòng của Tạo theo dải, bản đọc lại Status cha TRONG giao dịch, CODE_LOCKED đếm trong giao dịch, bế tắc 1205 ⇒ ConcurrentWrite, MapFailure ở 3 lô,
/// Thêm không nhận Status (decisions #29), phòng thông nhau chặn phòng chủ ngừng (decisions #10), ô lọc ActiveOnly=false.
/// </summary>
public sealed class RoomStampAndIsolationTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static void Deadlock(ProbeOperationalContext _) => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();

    private static RoomRangeCommand Range(int zone, int floor, int type, int count = 3)
        => new() { ZoneId = zone, FloorId = floor, RoomTypeId = type, Prefix = "A", StartNumber = 1, Count = count, Step = 1, Digits = 3 };

    /// <summary>Thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc bản vừa lưu ⇒ lưu tiếp; Ngừng sử dụng hàng loạt đổi mốc ⇒ hộp cũ bị ERR-STATE.</summary>
    [Fact]
    public async Task Sua_ThieuHoacLechMoc_ERR_STATE_KhongGhi_LuuHaiLanDungMocMoi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101", 1);
        var opened = (await _rig.Request(RoomServiceRig.Dept1).Service.GetById(room)).Data!;
        var stamp0 = CatalogEditStamp.Of(opened.UpdatedDate, opened.CreatedDate);

        var missing = await _rig.Request(RoomServiceRig.Dept1).Service.Edit(new EditRoomCommand { Id = room, ZoneId = zone, FloorId = floor, RoomTypeId = type, Code = "101", Order = 5, Status = true });
        (missing.Status, missing.Field, missing.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.ExpectedRequiredMessage));

        var first = RoomServiceRig.Edit(room, zone, floor, type, "101", 5, true);
        first.ExpectedUpdatedDate = stamp0;
        var saved = await _rig.Request(RoomServiceRig.Dept1).Service.Edit(first);
        saved.Status.Should().BeTrue(saved.Message);
        CatalogEditStamp.Of(saved.Data!.UpdatedDate, saved.Data.CreatedDate).Should().BeAfter(stamp0, "mốc luôn TĂNG sau mỗi lần sửa");

        var stale = RoomServiceRig.Edit(room, zone, floor, type, "101", 9, true);
        stale.ExpectedUpdatedDate = stamp0;
        var rejected = await _rig.Request(RoomServiceRig.Dept1).Service.Edit(stale);
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT \"Order\" FROM \"Room\" WHERE Id = {room}").Should().Equal("5");

        var again = RoomServiceRig.Edit(room, zone, floor, type, "101", 6, true);
        again.ExpectedUpdatedDate = saved.Data.UpdatedDate;
        var second = await _rig.Request(RoomServiceRig.Dept1).Service.Edit(again);
        second.Status.Should().BeTrue(second.Message);

        (await _rig.Request(RoomServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [room] })).Data!.SuccessIds.Should().Equal(room);
        var reopen = RoomServiceRig.Edit(room, zone, floor, type, "101", 6, true);
        reopen.ExpectedUpdatedDate = second.Data!.UpdatedDate;
        (await _rig.Request(RoomServiceRig.Dept1).Service.Edit(reopen)).Field.Should().Be(CatalogEditStamp.Field, "ngừng sử dụng hàng loạt đã đổi mốc ⇒ hộp cũ bị ERR-STATE");
        _rig.Rows($"SELECT Status FROM \"Room\" WHERE Id = {room}").Should().Equal("0");
    }

    /// <summary>Mốc luôn tăng dù đồng hồ máy chủ lùi (mốc đang lưu ở tương lai): Sửa đơn và cả 3 lô — hộp cũ không «trùng mốc» để ghi đè lặng lẽ.</summary>
    [Fact]
    public async Task Moc_LuonTang_DuDongHoLui_SuaDonVaBaLo()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var note = _rig.SeedNote("GC", "Ghi chu");
        var edit = _rig.SeedRoom(1, zone, floor, type, "101");
        var change = _rig.SeedRoom(1, zone, floor, type, "102");
        var stop = _rig.SeedRoom(1, zone, floor, type, "103");
        var future = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        _rig.Execute($"UPDATE \"Room\" SET UpdatedDate = '2099-01-01 00:00:00'");

        var single = RoomServiceRig.Edit(edit, zone, floor, type, "101", 8, true);
        single.ExpectedUpdatedDate = future;
        var saved = await _rig.Request(RoomServiceRig.Dept1).Service.Edit(single);
        saved.Status.Should().BeTrue(saved.Message);
        saved.Data!.UpdatedDate.Should().BeAfter(future, "Next luôn lớn hơn mốc cũ dù AppClock.Now nhỏ hơn");

        (await _rig.Request(RoomServiceRig.Dept1).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [change], RoomTypeId = type2 })).Data!.SuccessIds.Should().Equal(change);
        (await _rig.Request(RoomServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [stop] })).Data!.SuccessIds.Should().Equal(stop);
        (await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [change], AdvancedNoteId = note })).Data!.SuccessIds.Should().Equal(change);
        foreach (var id in new[] { change, stop })
            _rig.Rows($"SELECT UpdatedDate > '2099-01-01 00:00:00' FROM \"Room\" WHERE Id = {id}").Should().Equal(["1"], "lô đặt mốc bằng Next(…, ctx.Now) — luôn tăng");
    }

    /// <summary>Người khác ghi chen SAU bước so mốc ⇒ concurrency token ⇒ ERR-STATE (hàng còn) ở Sửa VÀ Xoá; không ghi gì. (Nhánh «hàng mất ⇒ NotFound» không dựng được trên SQLite: bản xoá chen nằm trong giao dịch bị hoàn lại.)</summary>
    [Fact]
    public async Task GhiChenSauKhiSoMoc_HangCon_ERR_STATE_ChoSuaVaXoa()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101", 1);
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Room\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {room}");
        var raced = await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(room, zone, floor, type, "101", 7, true));
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT \"Order\" FROM \"Room\" WHERE Id = {room}").Should().Equal("1");

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Room\" SET UpdatedDate = '2031-01-01 00:00:00' WHERE Id = {room}");
        var delRaced = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(room);
        (delRaced.Status, delRaced.Field, delRaced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage), "Xoá gặp bản ghi vừa bị sửa chen ⇒ ERR-STATE (hàng còn), không báo «không còn»");
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(1);
    }

    /// <summary>Thêm / Sửa / Xoá đơn và từng phòng của Tạo theo dải xin SERIALIZABLE (đột biến: đổi về mặc định ⇒ đỏ).</summary>
    [Fact]
    public async Task ThemSuaXoa_VaTaoTheoDai_GiaoDichSerializable()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        _rig.Isolations.Clear();
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zone, floor, type, "101", 1);
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "Thêm: đọc lại cha + ghi trong giao dịch SERIALIZABLE");

        _rig.Isolations.Clear();
        (await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(room, zone, floor, type, "101", 4, true))).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "Sửa");

        _rig.Isolations.Clear();
        (await _rig.Request(RoomServiceRig.Dept1).Service.CreateRange(Range(zone, floor, type, count: 2))).Data!.ValidCount.Should().Be(2);
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "Tạo theo dải: MỖI phòng một giao dịch SERIALIZABLE");

        _rig.Isolations.Clear();
        (await _rig.Request(RoomServiceRig.Dept1).Service.Delete(room)).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "Xoá: 7 phép đếm + xoá trong giao dịch SERIALIZABLE");
    }

    /// <summary>Xoá: tham chiếu chen vào ĐẦU giao dịch xoá vẫn bị phép đếm TRONG giao dịch bắt ⇒ IN_USE, không xoá.</summary>
    [Fact]
    public async Task Xoa_ThamChieuChenDauGiaoDich_BiDemTrongGiaoDichBat()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"RoomBlock\" (HotelId, RoomId, Type, Reason, StartDate, CreatedDate, CreatedUser) VALUES (1, {room}, 1, 'Hong', '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");
        var refused = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(room);
        (refused.Status, refused.Message).Should().Be((false, "Không thể xoá vì đã có 1 bản ghi khác sử dụng"));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(1);
    }

    /// <summary>Mã phòng KHÔNG đổi được sau khi tạo (R-02-05-13): đổi Mã bị chặn ngay cả khi phòng CHƯA có tham chiếu nào (không còn phép đếm CODE_LOCKED); không ghi, không mở giao dịch.</summary>
    [Fact]
    public async Task Sua_DoiMa_LuonBiKhoa_KeCaKhiChuaCoThamChieu_KhongGhi_KhongMoGiaoDich()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"RoomBlock\" (HotelId, RoomId, Type, Reason, StartDate, CreatedDate, CreatedUser) VALUES (1, {room}, 1, 'Hong', '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");
        var locked = await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(room, zone, floor, type, "101X", 1, true));
        (locked.Status, locked.Field, locked.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows($"SELECT Code FROM \"Room\" WHERE Id = {room}").Should().Equal("101");
        _rig.Count("SELECT COUNT(*) FROM \"RoomBlock\"").Should().Be(0, "chặn Mã trước mọi giao dịch ⇒ móc InsideNextTransaction chưa chạy");
    }

    /// <summary>Thêm: khu vực / tầng / loại phòng ngừng NGAY ĐẦU giao dịch ghi ⇒ bản đọc lại trong giao dịch chặn, không ghi.</summary>
    [Fact]
    public async Task Them_ChaNgungDauGiaoDich_BiBanDocLaiTrongGiaoDichChan()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Zone\" SET Status = 0 WHERE Id = {zone}");
        var byZone = await _rig.Request(RoomServiceRig.Dept1).Service.Create(RoomServiceRig.NewRoom(zone, floor, type, "101"));
        (byZone.Status, byZone.Field, byZone.Message).Should().Be((false, "ZoneId", "Khu vực KVA đã ngừng sử dụng"));

        _rig.Execute($"UPDATE \"Zone\" SET Status = 1 WHERE Id = {zone}");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Floor\" SET Status = 0 WHERE Id = {floor}");
        var byFloor = await _rig.Request(RoomServiceRig.Dept1).Service.Create(RoomServiceRig.NewRoom(zone, floor, type, "101"));
        (byFloor.Field, byFloor.Message).Should().Be(("FloorId", "Tầng TA đã ngừng sử dụng"));

        _rig.Execute($"UPDATE \"Floor\" SET Status = 1 WHERE Id = {floor}");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {type}");
        var byType = await _rig.Request(RoomServiceRig.Dept1).Service.Create(RoomServiceRig.NewRoom(zone, floor, type, "101"));
        (byType.Field, byType.Message).Should().Be(("RoomTypeId", "Loại phòng LPA đã ngừng sử dụng"));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(0);
    }

    /// <summary>Sửa: bật lại phòng khi tầng ngừng chen vào đầu giao dịch ⇒ chặn; đổi sang loại phòng bị ngừng chen vào ⇒ chặn; không ghi.</summary>
    [Fact]
    public async Task Sua_BatLaiVaDoiLoai_ChaNgungDauGiaoDich_BiBanDocLaiChan()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var stopped = _rig.SeedRoom(1, zone, floor, type, "101", active: false);
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Floor\" SET Status = 0 WHERE Id = {floor}");
        var reenable = await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(stopped, zone, floor, type, "101", 1, status: true));
        (reenable.Status, reenable.Field, reenable.Message).Should().Be((false, "Status", "Hãy dùng lại tầng TA trước"));
        _rig.Rows($"SELECT Status FROM \"Room\" WHERE Id = {stopped}").Should().Equal("0");

        _rig.Execute($"UPDATE \"Floor\" SET Status = 1 WHERE Id = {floor}");
        var active = _rig.SeedRoom(1, zone, floor, type, "102");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {type2}");
        var changeType = await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(active, zone, floor, type2, "102", 1, status: true));
        (changeType.Status, changeType.Field, changeType.Message).Should().Be((false, "RoomTypeId", "Loại phòng LP2 đã ngừng sử dụng"));
        _rig.Rows($"SELECT RoomTypeId FROM \"Room\" WHERE Id = {active}").Should().Equal(type.ToString());
    }

    /// <summary>Tạo theo dải: khu vực ngừng NGAY ĐẦU giao dịch của phòng đầu ⇒ mọi dòng Lỗi «cha đã ngừng», không phòng nào được ghi; lô con không hoàn lại phòng khác.</summary>
    [Fact]
    public async Task TaoTheoDai_ChaNgungGiuaLo_TungPhongDocLaiCha_DongLoi_KhongGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Zone\" SET Status = 0 WHERE Id = {zone}");
        var result = await _rig.Request(RoomServiceRig.Dept1).Service.CreateRange(Range(zone, floor, type, count: 3));
        result.Status.Should().BeTrue(result.Message);
        result.Data!.Items.Should().OnlyContain(x => x.Result == "FAILED" && x.Reason == "Khu vực KVA đã ngừng sử dụng");
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(0);
    }

    /// <summary>Bế tắc 1205 ở Thêm / Sửa / Xoá ⇒ «ghi cùng lúc» (ConcurrentWrite); ở Tạo theo dải ⇒ dòng Lỗi mang câu đó; không ghi.</summary>
    [Fact]
    public async Task Deadlock_ThemSuaXoaVaTaoTheoDai_ConcurrentWrite_KhongGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");

        _rig.InsideNextTransaction = Deadlock;
        (await _rig.Request(RoomServiceRig.Dept1).Service.Create(RoomServiceRig.NewRoom(zone, floor, type, "102"))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = Deadlock;
        (await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(room, zone, floor, type, "101", 9, true))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = Deadlock;
        (await _rig.Request(RoomServiceRig.Dept1).Service.Delete(room)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = Deadlock;
        var range = await _rig.Request(RoomServiceRig.Dept1).Service.CreateRange(Range(zone, floor, type, count: 2));
        range.Data!.Items.Select(x => (x.Result, x.Reason)).Should().Equal([("FAILED", ResponseMessages.ConcurrentWrite), ("CREATED", string.Empty)], "phòng nạn nhân báo «thử lại», phòng sau vẫn được tạo");
        _rig.Rows("SELECT Code, \"Order\" FROM \"Room\" ORDER BY Id").Should().Equal(["101|1", "A002|3"]);
    }

    /// <summary>MapFailure ở 3 lô: bế tắc ⇒ CONCURRENT_WRITE (Đổi loại, Gán ghi chú, Ngừng sử dụng); concurrency token chạm 0 dòng ⇒ ERR-STATE.</summary>
    [Fact]
    public async Task BaLo_MapFailure_DeadlockConcurrentWrite_VaTokenErrState()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var note = _rig.SeedNote("GC", "Ghi chu");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        var r3 = _rig.SeedRoom(1, zone, floor, type, "103");

        _rig.InsideNextTransaction = Deadlock;
        var change = await _rig.Request(RoomServiceRig.Dept1).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1], RoomTypeId = type2 });
        change.Data!.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);

        _rig.OnNextNoteAdd = Deadlock;
        var assign = await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r2], AdvancedNoteId = note });
        assign.Data!.Failed.Should().ContainSingle(f => f.Id == r2 && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);

        _rig.OnNextPublish = Deadlock;
        var stop = await _rig.Request(RoomServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r3] });
        stop.Data!.Failed.Should().ContainSingle(f => f.Id == r3 && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows("SELECT Id, RoomTypeId, Status FROM \"Room\" ORDER BY Id").Should().Equal([$"{r1}|{type}|1", $"{r2}|{type}|1", $"{r3}|{type}|1"], "bế tắc ⇒ không ghi");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);

        // Người khác sửa chen NGAY SAU khi dòng lấy được khoá tồn và TRƯỚC lần lưu của dòng (từ đề bài «tồn phòng» 2026-12-26 PerRow của Ngừng sử dụng tự bọc giao dịch + lưu bên trong ⇒ khe đua nằm sau khoá, không còn sau PerRow).
        var racing = _rig.Request(RoomServiceRig.Dept1);
        racing.Locks.OnLock = _ =>
        {
            racing.Db.Database.ExecuteSqlRaw($"UPDATE \"Room\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {r3}");
            return Task.CompletedTask;
        };
        var raced = await racing.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r3] });
        raced.Data!.Failed.Should().ContainSingle(f => f.Id == r3 && f.Code == HotelCatalogWriteErrors.CodeErrState, "người khác sửa chen ⇒ token chạm 0 dòng ⇒ ERR-STATE, không phải lỗi hệ thống");
        _rig.Rows($"SELECT Status FROM \"Room\" WHERE Id = {r3}").Should().Equal("1");
    }

    /// <summary>Đổi loại hàng loạt: loại phòng đích ngừng NGAY ĐẦU giao dịch từng phòng ⇒ dòng PARENT_INACTIVE, không ghi (đọc lại cha trong giao dịch từng phòng; chưa Serializable cả lô — dev chốt).</summary>
    [Fact]
    public async Task DoiLoaiHangLoat_LoaiDichNgungGiuaLo_TungPhongDocLai_DongLoi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {type2}");
        var result = await _rig.Request(RoomServiceRig.Dept1).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1, r2], RoomTypeId = type2 });
        // Việc «ngừng loại phòng» nằm TRONG giao dịch của phòng đầu nên bị hoàn lại cùng giao dịch lỗi ⇒ chỉ kiểm phòng ĐẦU (r1): bản đọc lại trong giao dịch thấy Ngừng ⇒ dòng lỗi, không ghi.
        result.Data!.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == "PARENT_INACTIVE" && f.Message == "Loại phòng LP2 đã ngừng sử dụng");
        _rig.Rows($"SELECT RoomTypeId FROM \"Room\" WHERE Id = {r1}").Should().Equal([type.ToString()], "phòng bị từ chối không bị đổi loại");
    }

    /// <summary>
    /// Gán ghi chú hàng loạt (review lại đợt 2 Lô 5, decisions #32, khuôn A-141 (2)): MỖI phòng một giao dịch SERIALIZABLE; nhãn bị Ngừng / bị xoá / cặp đã gắn chen vào ĐẦU giao dịch của phòng ⇒ bản đọc lại
    /// trong giao dịch thấy ⇒ dòng lỗi, KHÔNG có dòng nối mồ côi (đột biến: bỏ bản đọc lại hoặc bỏ Serializable ⇒ đỏ). Việc chen nằm trong giao dịch bị hoàn lại ⇒ mỗi ca chỉ một phòng.
    /// </summary>
    [Fact]
    public async Task GanGhiChuHangLoat_NhanNgungXoaHoacTrungChenVao_DongLoi_KhongNoiMoCoi_Serializable()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var note = _rig.SeedNote("GC", "Ghi chu");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");

        _rig.Isolations.Clear();
        var ok = await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1, r2], AdvancedNoteId = note });
        ok.Data!.SuccessIds.Should().BeEquivalentTo([r1, r2]);
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "Gán ghi chú hàng loạt: MỖI phòng một giao dịch SERIALIZABLE");
        _rig.Execute("DELETE FROM \"RoomAdvancedNote\"");

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"AdvancedNote\" SET Status = 0 WHERE Id = {note}");
        var stopped = await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1], AdvancedNoteId = note });
        stopped.Data!.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == "NOTE_INACTIVE" && f.Message == "Chỉ gắn được ghi chú đang sử dụng", "nhãn Ngừng chen vào ⇒ dòng lỗi");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"DELETE FROM \"AdvancedNote\" WHERE Id = {note}");
        var deleted = await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1], AdvancedNoteId = note });
        deleted.Data!.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == "NOTE_INACTIVE", "nhãn bị xoá chen vào ⇒ dòng lỗi, không dòng nối mồ côi");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"RoomAdvancedNote\" (RoomId, AdvancedNoteId) VALUES ({r1}, {note})");
        var duplicate = await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1], AdvancedNoteId = note });
        duplicate.Data!.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == "ALREADY_ATTACHED" && f.Message == "Đã gắn ghi chú này", "cặp đã gắn chen vào ⇒ bản đọc lại bắt trùng");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);
    }

    /// <summary>Thêm KHÔNG nhận Status (decisions #29): phòng mới luôn Sử dụng và phát THEM_PHONG; phòng Ngừng chỉ có qua Sửa.</summary>
    [Fact]
    public async Task Them_LuonSuDung_PhatSuKienThemPhong()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var request = _rig.Request(RoomServiceRig.Dept1);
        var created = await request.Service.Create(RoomServiceRig.NewRoom(zone, floor, type, "101"));
        created.Status.Should().BeTrue(created.Message + request.Errors);
        created.Data!.Status.Should().BeTrue();
        _rig.Rows("SELECT Status FROM \"Room\"").Should().Equal("1");
        request.Events.Events.Select(e => e.ChangeType).Should().Equal("THEM_PHONG");
    }

    /// <summary>Phòng thông nhau: phòng CHỦ ngừng sử dụng bị chặn như phòng kia (cùng câu, gắn ô RoomId); không ghi (decisions #10).</summary>
    [Fact]
    public async Task PhongThongNhau_PhongChuNgung_BiChan_CungCauVoiPhongKia()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var host = _rig.SeedRoom(1, zone, floor, type, "101", active: false);
        var other = _rig.SeedRoom(1, zone, floor, type, "102");
        var blocked = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = host, ConnectedRoomId = other });
        (blocked.Status, blocked.Field, blocked.Message).Should().Be((false, "RoomId", "Chỉ chọn được phòng đang sử dụng"));
        _rig.Count("SELECT COUNT(*) FROM \"RoomConnection\"").Should().Be(0);
    }

    /// <summary>Ô lọc: ActiveOnly=false ⇒ thấy cả khu vực / loại phòng / tầng đã Ngừng; mặc định (hộp Thêm / Sửa) chỉ mục đang Sử dụng; khu vực không phải Hotel vẫn bị loại.</summary>
    [Fact]
    public async Task OLoc_ActiveOnlyFalse_ThayCaMucNgung_MacDinhChiMucSuDung()
    {
        var zone = _rig.SeedZone(1, "KV1", "Khu 1");
        var stoppedZone = _rig.SeedZone(1, "KV2", "Khu ngung", active: false);
        _rig.SeedZone(1, "KV3", "Khu khac loai", type: 1);
        var type = _rig.SeedRoomType(1, "LP1", "Loai 1");
        var stoppedType = _rig.SeedRoomType(1, "LP2", "Loai ngung", active: false);
        var service = _rig.Request(RoomServiceRig.Dept1).Service;

        (await service.SearchZones(new RoomLookupCommand())).Data!.Select(x => x.Id).Should().Equal(zone);
        (await service.SearchZones(new RoomLookupCommand { ActiveOnly = false })).Data!.Select(x => x.Id).Should().BeEquivalentTo([zone, stoppedZone]);
        (await service.SearchRoomTypes(new RoomLookupCommand())).Data!.Select(x => x.Id).Should().Equal(type);
        (await service.SearchRoomTypes(new RoomLookupCommand { ActiveOnly = false })).Data!.Select(x => x.Id).Should().BeEquivalentTo([type, stoppedType]);

        // Tầng (SearchFloors, RoomService.Read.cs `!activeOnly || x.Status` — review Room 2026-12-02 mục 4): mặc định KHÔNG trả tầng Ngừng; ActiveOnly=false CÓ trả.
        var floor = _rig.SeedFloor(1, zone, "T1", "Tang 1");
        var stoppedFloor = _rig.SeedFloor(1, zone, "T2", "Tang ngung", active: false);
        (await service.SearchFloors(new RoomFloorLookupCommand { ZoneId = zone })).Data!.Select(x => x.Id).Should().Equal(floor);
        (await service.SearchFloors(new RoomFloorLookupCommand { ZoneId = zone, ActiveOnly = false })).Data!.Select(x => x.Id).Should().BeEquivalentTo([floor, stoppedFloor]);
    }
}
