using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// HÀNH VI K65 một phòng (Update / QuickUpdate — F-05-03 R-05-03-3, -7…14, -35…37; A-117 mục 6): chuyển trạng thái, ghi chú không đổi mốc thời gian, KHÔNG ĐỔI trước ERR-STATE, ERR-BUSY, phòng ngừng sử dụng,
/// IDOR khách sạn khác, không ghi UpdatedDate / UpdatedUser của Room.
/// </summary>
public sealed class HousekeepingUpdateTests : IDisposable
{
    private readonly HousekeepingRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test.</summary>
    public void Dispose() => _rig.Dispose();

    private static HousekeepingUpdateCommand Cmd(int room, EHousekeepingStatus? status, string? note, EHousekeepingStatus? expected)
        => new() { RoomId = room, HousekeepingStatus = status, HousekeepingNote = note, ExpectedHousekeepingStatus = expected };

    [Fact]
    public async Task DoiTrangThai_GhiBaCot_MocThoiGian_NhatKyTungTruong_EV16_KhongGhiUpdatedDateUser()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var req = _rig.Request(HousekeepingRig.Dept1);

        var res = await req.Service.Update(Cmd(room, EHousekeepingStatus.Clean, "  Thay ga  ", EHousekeepingStatus.Dirty));

        res.Status.Should().BeTrue(req.Errors);
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeOk);
        var row = _rig.Housekeeping(room).Split('|');
        row[0].Should().Be("2");
        row[1].Should().Be("Thay ga", "ghi chú cắt khoảng trắng đầu cuối (R-05-03-7)");
        row[2].Should().NotBeEmpty("trạng thái đổi ⇒ ghi HousekeepingUpdatedAt (R-05-03-12)");
        row[3].Should().BeEmpty("KHÔNG ghi Room.UpdatedDate (R-05-03-3)");
        row[4].Should().BeEmpty("KHÔNG ghi Room.UpdatedUser (R-05-03-3)");
        _rig.Logs("UpdateHousekeeping: phòng 101: Trạng thái buồng phòng:%").Should().Be(1);
        _rig.Logs("UpdateHousekeeping: phòng 101: Ghi chú buồng phòng:%").Should().Be(1, "mỗi trường đổi một dòng (R-05-03-35)");
        req.Events.StatusChanges.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.Events.HousekeepingStatusChangedEvent>(e =>
            e.RoomId == room && e.OldStatus == EHousekeepingStatus.Dirty && e.NewStatus == EHousekeepingStatus.Clean && e.BatchId == null);
        req.Lock.Calls.Should().ContainSingle().Which.Timeout.Should().Be(TimeSpan.FromSeconds(65), "chờ khoá CF-31 + 5 giây (R-05-03-10)");
    }

    [Fact]
    public async Task ChiDoiGhiChu_KhongDoiMocThoiGian_KhongEV16_KhongXetMongDoi()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var at = new DateTime(2026, 11, 30, 8, 0, 0);
        _rig.SetHousekeeping(room, 2, "cũ", at);
        var req = _rig.Request(HousekeepingRig.Dept1);

        // Mong đợi SAI (Dirty) nhưng trạng thái chọn = đang lưu ⇒ chỉ đổi ghi chú, không có xung đột (R-05-03-8).
        var res = await req.Service.Update(Cmd(room, EHousekeepingStatus.Clean, "mới", EHousekeepingStatus.Dirty));

        res.Status.Should().BeTrue(req.Errors);
        _rig.Housekeeping(room).Should().StartWith("2|mới|2026-11-30 08:00:00", "đổi riêng ghi chú KHÔNG đổi HousekeepingUpdatedAt (OQ-M05-024)");
        req.Events.StatusChanges.Should().BeEmpty("chỉ đổi ghi chú thì KHÔNG phát EV-16 (R-05-03-11)");
        _rig.Logs("UpdateHousekeeping:%Trạng thái buồng phòng:%").Should().Be(0);
        _rig.Logs("UpdateHousekeeping:%Ghi chú buồng phòng:%").Should().Be(1);
    }

    [Fact]
    public async Task TrungCaHai_KhongCoThayDoi_KhongGhi_TruocCaErrState()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, 2, "Thay ga");
        var before = _rig.Housekeeping(room);
        var req = _rig.Request(HousekeepingRig.Dept1);

        // Bấm lại sau khi mất phản hồi: đang lưu = Clean (chính người đó đã lưu), mong đợi vẫn Dirty ⇒ NO_CHANGE, KHÔNG ERR-STATE (R-05-03-9).
        var res = await req.Service.Update(Cmd(room, EHousekeepingStatus.Clean, " Thay ga\n", EHousekeepingStatus.Dirty));

        res.Status.Should().BeTrue();
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeNoChange);
        res.Message.Should().Be(HousekeepingRules.MsgNoChange);
        _rig.Housekeeping(room).Should().Be(before);
        req.Events.Events.Should().BeEmpty();
        _rig.Logs("UpdateHousekeeping:%").Should().Be(0);
    }

    [Fact]
    public async Task NguoiKhacDaDoi_ErrState_KhongGhi_TraGiaTriMoi()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, 1);   // người khác đã đặt Cleaning
        var req = _rig.Request(HousekeepingRig.Dept1);

        var res = await req.Service.Update(Cmd(room, EHousekeepingStatus.Inspected, null, EHousekeepingStatus.Dirty));

        res.Status.Should().BeFalse();
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeErrState);
        res.Message.Should().Be(HousekeepingRules.MsgErrState);
        res.Data.HousekeepingStatus.Should().Be(EHousekeepingStatus.Cleaning, "trả giá trị mới để hàng / hộp nạp lại");
        _rig.Status(room).Should().Be(1);
        req.Events.Events.Should().BeEmpty();
    }

    [Theory]
    [InlineData(EHousekeepingStatus.Dirty, EHousekeepingStatus.DoNotDisturb)]
    [InlineData(EHousekeepingStatus.Inspected, EHousekeepingStatus.Dirty)]
    [InlineData(EHousekeepingStatus.DoNotDisturb, EHousekeepingStatus.Cleaning)]
    public async Task ChuyenTuDoMoiHuong(EHousekeepingStatus from, EHousekeepingStatus to)
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, (byte)from);
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.QuickUpdate(new HousekeepingQuickUpdateCommand { RoomId = room, HousekeepingStatus = to, ExpectedHousekeepingStatus = from });
        res.Status.Should().BeTrue();
        _rig.Status(room).Should().Be((long)to, "chuyển tự do giữa năm giá trị (R-05-03-5)");
    }

    [Fact]
    public async Task DoiNhanh_GiuNguyenGhiChu_BamGiaTriDangHien_KhongCoThayDoi()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, 0, "giữ tôi");
        var req = _rig.Request(HousekeepingRig.Dept1);

        (await req.Service.QuickUpdate(new HousekeepingQuickUpdateCommand { RoomId = room, HousekeepingStatus = EHousekeepingStatus.Cleaning, ExpectedHousekeepingStatus = EHousekeepingStatus.Dirty }))
            .Status.Should().BeTrue();
        _rig.Housekeeping(room).Should().StartWith("1|giữ tôi|", "đổi nhanh KHÔNG đổi ghi chú (R-05-03-14)");

        var same = await _rig.Request(HousekeepingRig.Dept1).Service.QuickUpdate(new HousekeepingQuickUpdateCommand { RoomId = room, HousekeepingStatus = EHousekeepingStatus.Cleaning, ExpectedHousekeepingStatus = EHousekeepingStatus.Cleaning });
        same.Data.ResultCode.Should().Be(HousekeepingRules.CodeNoChange);
    }

    [Fact]
    public async Task DongNgayGiuKhoa_ErrBusy_KhongGhi()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var rowLock = new ScriptedHousekeepingRowLock();
        rowLock.Busy.Add(room);
        var req = _rig.Request(HousekeepingRig.Dept1, rowLock);

        var res = await req.Service.Update(Cmd(room, EHousekeepingStatus.Clean, "x", EHousekeepingStatus.Dirty));

        res.Status.Should().BeFalse();
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeErrBusy);
        res.Message.Should().Be(HousekeepingRules.MsgErrBusy);
        _rig.Housekeeping(room).Should().StartWith("0||");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Be(0, "ERR-BUSY không lưu theo RequestId");
    }

    [Fact]
    public async Task PhongNgungSuDung_RoomInactive_KhongGhi()
    {
        var sample = _rig.SeedRoom(1, "A", "101");
        var room = _rig.SeedSibling(1, sample, "102", active: false);
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.Update(Cmd(room, EHousekeepingStatus.Clean, null, EHousekeepingStatus.Dirty));
        res.Status.Should().BeFalse();
        res.Data.ResultCode.Should().Be(HousekeepingRules.CodeRoomInactive);
        res.Message.Should().Be(HousekeepingRules.MsgRoomInactive);
        _rig.Status(room).Should().Be(0);
    }

    [Fact]
    public async Task IDOR_PhongKhachSanKhac_403_KhongGhi_KhongXinKhoa()
    {
        var roomB = _rig.SeedRoom(2, "B", "201");
        var req = _rig.Request(HousekeepingRig.Dept1);

        var res = await req.Service.Update(Cmd(roomB, EHousekeepingStatus.Clean, "x", EHousekeepingStatus.Dirty));

        res.Status.Should().BeFalse();
        req.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("phòng khách sạn khác ⇒ 403 (R-05-03-2)");
        req.Lock.Calls.Should().BeEmpty();
        _rig.Housekeeping(roomB).Should().StartWith("0||");

        var read = _rig.Request(HousekeepingRig.Dept1);
        (await read.Service.GetById(roomB)).Status.Should().BeFalse();
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task GhiChu500SauKhiCat_Dat_501_TuChoi()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var ok = await _rig.Request(HousekeepingRig.Dept1).Service.Update(Cmd(room, EHousekeepingStatus.Dirty, "  " + new string('a', 500) + "\n", EHousekeepingStatus.Dirty));
        ok.Status.Should().BeTrue("500 ký tự sau khi cắt đầu cuối là hợp lệ");

        var tooLong = await _rig.Request(HousekeepingRig.Dept1).Service.Update(Cmd(room, EHousekeepingStatus.Dirty, new string('b', 501), EHousekeepingStatus.Dirty));
        tooLong.Status.Should().BeFalse();
        tooLong.Message.Should().Be(HousekeepingRules.MsgNoteTooLong);
        _rig.Housekeeping(room).Split('|')[1].Should().HaveLength(500);
    }

    [Fact]
    public async Task ThieuTrangThai_TuChoi_KhongLangLeThanhDirty()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, 3);
        var res = await _rig.Request(HousekeepingRig.Dept1).Service.Update(Cmd(room, null, null, EHousekeepingStatus.Inspected));
        res.Status.Should().BeFalse();
        res.Message.Should().Be(HousekeepingRules.MsgStatusRequired);
        _rig.Status(room).Should().Be(3, "lessons #13 — bỏ trường không được lặng lẽ thành Dirty");

        var outOfRange = await _rig.Request(HousekeepingRig.Dept1).Service.Update(Cmd(room, (EHousekeepingStatus)9, null, EHousekeepingStatus.Inspected));
        outOfRange.Message.Should().Be(HousekeepingRules.MsgStatusInvalid);
    }
}
