using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Loại phòng — Ngừng sử dụng làm GIẢM chỗ bán nên lấy khoá tồn của khách sạn TRONG giao dịch ghi rồi chặn khi loại phòng còn phòng-đơn Booked / Checkin (STAY_ACTIVE; F-02-04 R-02-04-11, đề bài «tồn phòng» 2026-12-26):
/// Sửa ⇒ lỗi dưới ô Trạng thái, không ghi; Ngừng sử dụng hàng loạt ⇒ dòng Lỗi STAY_ACTIVE; chờ khoá quá hạn ⇒ ERR-BUSY.
/// </summary>
public sealed class RoomTypeStockLockTests : IDisposable
{
    private const int Booked = 1;
    private const int Checkin = 3;
    private const int Checkout = 4;

    private readonly RoomTypeServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static EditRoomTypeCommand Deactivate(int id, string code, string name, int order) => new() { Id = id, Code = code, Name = name, GuestNumber = 2, Order = order, Status = false };

    [Fact]
    public async Task Sua_NgungSuDung_ConPhongDonBookedHoacCheckin_ChanDuoiOTrangThai_DungCau_KhongGhi()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        _rig.SeedReservationRoom(1, type, Booked);
        _rig.SeedReservationRoom(1, type, Booked);
        _rig.SeedReservationRoom(1, type, Checkin);
        _rig.SeedReservationRoom(1, type, Checkout);   // đã Check-out ⇒ không tính
        var request = _rig.Request(RoomTypeServiceRig.Dept1);

        var response = await request.EditStamped(Deactivate(type, "HP01", "Hang A", 1));

        (response.Status, response.Field, response.Message).Should().Be((false, "Status", "Không ngừng sử dụng được: loại phòng đang có 3 phòng đã đặt hoặc đang ở"));
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {type}").Should().Equal(["1"], "không ghi gì");
        _rig.Journal.Should().Equal(["lock::tx=True"], "khoá tồn lấy TRONG giao dịch ghi, TRƯỚC khi đếm");
    }

    [Fact]
    public async Task Sua_NgungSuDung_KhongConPhongDonDangGiu_Ghi_DaGoiKhoa()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        _rig.SeedReservationRoom(1, type, Checkout);   // chỉ còn lịch sử
        var request = _rig.Request(RoomTypeServiceRig.Dept1);

        var response = await request.EditStamped(Deactivate(type, "HP01", "Hang A", 1));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {type}").Should().Equal("0");
        request.Locks.Calls.Should().ContainSingle().Which.Should().BeEmpty("khoá tồn khách sạn, không khoá hàng phòng");
    }

    [Fact]
    public async Task Sua_PhongDangSuDungDungTruoc_ChildActiveVanLaCauDauTien_ChoPhongDon()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        _rig.SeedRoom(1, type, "101", active: true);
        _rig.SeedReservationRoom(1, type, Booked);
        var request = _rig.Request(RoomTypeServiceRig.Dept1);

        var response = await request.EditStamped(Deactivate(type, "HP01", "Hang A", 1));

        response.Message.Should().Be("Loại phòng còn 1 phòng đang Sử dụng, không thể ngừng sử dụng", "thứ tự: CHILD_ACTIVE như cũ rồi mới tới phòng-đơn");
    }

    [Fact]
    public async Task Sua_KhongNgungSuDung_KhongLayKhoa()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        _rig.SeedReservationRoom(1, type, Booked);
        var request = _rig.Request(RoomTypeServiceRig.Dept1);

        var response = await request.EditStamped(new() { Id = type, Code = "HP01", Name = "Hang A moi", GuestNumber = 3, Order = 1, Status = true });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        request.Locks.Calls.Should().BeEmpty("không làm giảm chỗ bán ⇒ không khoá");
    }

    [Fact]
    public async Task Sua_ChoKhoaQuaHan_ErrBusy_KhongGhi()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        var request = _rig.Request(RoomTypeServiceRig.Dept1);
        request.Locks.Timeout = true;

        var response = await request.EditStamped(Deactivate(type, "HP01", "Hang A", 1));

        (response.Status, response.Message).Should().Be((false, ReservationRules.MsgBusy));
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {type}").Should().Equal("1");
    }

    [Fact]
    public async Task Sua_GiaoDichBiCsdlHuyKhiLayKhoa_NhuBeTac_GhiCungLuc()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        var request = _rig.Request(RoomTypeServiceRig.Dept1);
        request.Locks.AbortNext = true;

        var response = await request.EditStamped(Deactivate(type, "HP01", "Hang A", 1));

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {type}").Should().Equal("1");
    }

    [Fact]
    public async Task NgungSuDungHangLoat_DongConPhongDon_STAY_ACTIVE_DongSachXong_MoiDongMotLanKhoa()
    {
        var withStay = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A", order: 1);
        var clean = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP02", "Hang B", order: 2);
        var withRoom = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP03", "Hang C", order: 3);
        _rig.SeedReservationRoom(1, withStay, Booked);
        _rig.SeedReservationRoom(1, withStay, Checkin);
        _rig.SeedRoom(1, withRoom, "101", active: true);
        _rig.SeedReservationRoom(1, withRoom, Booked);
        var request = _rig.Request(RoomTypeServiceRig.Dept1);

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [withStay, clean, withRoom] });

        result.Data!.SuccessIds.Should().Equal(clean);
        result.Data.Failed.Should().ContainSingle(f => f.Id == withStay).Which.Should().BeEquivalentTo(
            new BatchActionFailure { Id = withStay, Code = "STAY_ACTIVE", Message = "Không ngừng sử dụng được: loại phòng đang có 2 phòng đã đặt hoặc đang ở" });
        result.Data.Failed.Should().ContainSingle(f => f.Id == withRoom && f.Code == "CHILD_ACTIVE", "CHILD_ACTIVE vẫn đứng trước STAY_ACTIVE");
        _rig.Rows("SELECT Code, Status FROM \"RoomType\" ORDER BY Code").Should().Equal("HP01|1", "HP02|0", "HP03|1");
        request.Locks.Calls.Should().HaveCount(2, "mỗi dòng đã qua bước kiểm cả lô (CHILD_ACTIVE) là một giao dịch riêng ⇒ một lần khoá tồn; dòng HP03 bị loại từ bước kiểm nên chưa vào giao dịch");
        _rig.Journal.Should().OnlyContain(line => line == "lock::tx=True");
    }

    [Fact]
    public async Task NgungSuDungHangLoat_ChoKhoaQuaHan_MoiDongErrBusy_KhongGhi()
    {
        var a = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A", order: 1);
        var b = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP02", "Hang B", order: 2);
        var request = _rig.Request(RoomTypeServiceRig.Dept1);
        request.Locks.Timeout = true;

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [a, b] });

        result.Data!.Failed.Select(f => (f.Id, f.Code, f.Message)).Should().BeEquivalentTo([(a, "ERR-BUSY", ReservationRules.MsgBusy), (b, "ERR-BUSY", ReservationRules.MsgBusy)]);
        _rig.Rows("SELECT Status FROM \"RoomType\" ORDER BY Code").Should().Equal("1", "1");
    }

    [Fact]
    public async Task BatDungSuDungHangLoat_KhongKhoa()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        _rig.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {type}");
        var request = _rig.Request(RoomTypeServiceRig.Dept1);

        var result = await request.Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [type] });

        result.Data!.SuccessIds.Should().Equal(type);
        request.Locks.Calls.Should().BeEmpty("bật lại làm TĂNG chỗ bán ⇒ không khoá");
    }
}
