using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// «Việc hôm nay» của một đơn (GET GetTodayWork, F-06-01 R-06-01-30, dev chốt 2026-12-28): từng loại việc, thứ tự, tiền, mốc quá hạn, và ĐÚNG CÙNG kết quả với kiểm Đóng ngày NA-02, NA-03, NA-04, NA-06 (khai báo lưu trú NA-05, NA-31: tệp <c>.Declaration</c>).
/// Folio THẬT trên cùng SQLite (lessons #3). Đồng hồ thật đã qua ngày hệ thống của giàn (21/11) ⇒ giờ nghiệp vụ = cuối ngày 21/11.
/// </summary>
public sealed partial class ReservationTodayWorkTests : IDisposable
{
    private const int Booked = 1;
    private const int Checkin = 3;
    private const int Checkout = 4;
    private const int Cancel = 2;
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<ReservationTodayWorkDTO> WorkAsync(int reservation)
    {
        var result = await ReservationDetailFactory.Detail(_rig.Request()).GetTodayWork(reservation);
        result.Status.Should().BeTrue(result.Message);
        return result.Data!;
    }

    /// <summary>Đơn chỉ có đúng một phòng ở trạng thái / kỳ ở đã cho.</summary>
    private (int Reservation, int Room) Order(string reference, int status, DateTime checkIn, int days, int? roomId = null, int typeId = 0, int rental = 0, int guests = 1, bool declared = true)
    {
        var (reservation, first) = _rig.SeedBooking(reference);
        _rig.Base.Execute($"DELETE FROM \"ReservationRoom\" WHERE Id = {first}");
        return (reservation, Stay(reservation, status, checkIn, days, roomId, typeId, rental, guests, declared));
    }

    /// <summary>Khách của phòng đang ở / đã trả mặc định ĐÃ khai báo lưu trú, để các ca không nói về khai báo không có thêm việc đó.</summary>
    private int Stay(int reservation, int status, DateTime checkIn, int days, int? roomId = null, int typeId = 0, int rental = 0, int guests = 1, bool declared = true)
    {
        var room = _rig.SeedRoom(reservation, status, roomId, checkIn, days, typeId, rental: rental);
        for (var i = 0; i < guests; i++)
        {
            _rig.SeedGuest(room, 1 + i);
            if (declared && status is Checkin or Checkout)
                Declaration(reservation, room, 1 + i, Declared);
        }

        return room;
    }

    private void Charge(int reservation, int room) => _rig.SeedTransaction(reservation, room, room, 500_000m, "ROOM_DAY", D);

    /// <summary>Ghi ngày hệ thống lúc phòng vào trạng thái cuối, và đưa đơn về cùng trạng thái khi cả đơn đã đóng.</summary>
    private void Closed(int reservation, int room, DateTime day, bool wholeOrder = true)
    {
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET StatusDateSystem = '{day:yyyy-MM-dd}' WHERE Id = {room}");
        if (wholeOrder)
            _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = (SELECT Status FROM \"ReservationRoom\" WHERE Id = {room}) WHERE Id = {reservation}");
    }

    private void Pay(int reservation, int? folio, decimal amount, DateTime day) => _rig.SeedTransaction(reservation, folio, folio, -amount, dateSystem: day, nature: 1, paymentKind: 0);

    /// <summary>Các việc trả phòng: loại, số tiền, có sổ quỹ chung không, tiền đơn đang giữ.</summary>
    private async Task<List<(EReservationTodayWork Kind, decimal? Amount, bool Shared, decimal? Held)>> CheckoutsAsync(int reservation)
        => (await WorkAsync(reservation)).Items.Where(x => x.Kind is EReservationTodayWork.Overdue or EReservationTodayWork.CheckOut).Select(x => (x.Kind, x.Amount, x.SharedFolio, x.Held)).ToList();

    /// <summary>Từng việc trả phòng: hoàn thẳng số dư được không.</summary>
    private async Task<List<bool>> RefundableAsync(int reservation)
        => (await WorkAsync(reservation)).Items.Where(x => x.Kind is EReservationTodayWork.Overdue or EReservationTodayWork.CheckOut).Select(x => x.Refundable).ToList();

    private void Hold(int reservation, DateTime until) => _rig.Base.Execute($"UPDATE \"Reservation\" SET IsHold = 1, HoldUntil = '{ReservationRig.Text(until)}' WHERE Id = {reservation}");

    [Fact]
    public async Task PhongChuaDen_ChiHienBuocKeTiep()
    {
        var today = D.AddHours(14);
        var (reservation, unassigned) = Order("BK-2026-00001", Booked, today, 2, roomId: null, guests: 0);
        var noGuest = Stay(reservation, Booked, today, 2, _rig.Room101, guests: 0);
        var ready = Stay(reservation, Booked, today, 2, _rig.Room102);
        var late = Stay(reservation, Booked, D.AddDays(-1).AddHours(14), 3, guests: 0);
        Stay(reservation, Booked, D.AddDays(1).AddHours(14), 2, guests: 0);   // ngày mai mới đến

        var work = await WorkAsync(reservation);

        work.SystemDate.Should().Be(D);
        work.IsRelevant.Should().BeTrue();
        work.Items.Select(x => (x.Kind, x.Rooms.Single().ReservationRoomId)).Should().Equal(
            (EReservationTodayWork.NotArrived, late), (EReservationTodayWork.Assign, unassigned), (EReservationTodayWork.GuestArriving, noGuest), (EReservationTodayWork.CheckIn, ready));
        work.Items.Should().OnlyContain(x => x.Required && x.Amount == null, "NA-03 chặn Đóng ngày; các việc này không có tiền");
        work.Items[0].Since.Should().Be(D.AddDays(-1).AddHours(14));
        work.Items.Skip(1).Should().OnlyContain(x => x.Since == null);
        work.Items[2].Rooms.Single().RoomCode.Should().Be("101");
        work.Items[1].Rooms.Single().RoomCode.Should().BeNull("chưa xếp phòng");
        work.Items[1].Rooms.Single().RoomTypeName.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task PhongDangO_DenHan_QuaHan_ThieuTienDem_ChuaCoKhach()
    {
        var (reservation, overdue) = Order("BK-2026-00001", Checkin, D.AddDays(-3).AddHours(14), 2);
        var dueToday = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1, _rig.Room101);
        var staying = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 4, _rig.Room102, guests: 0);
        Stay(reservation, Checkout, D.AddDays(-3).AddHours(14), 3, guests: 0);   // đã trả: không còn việc
        _rig.SeedPrice(staying, D, 700_000m);
        _rig.SeedTransaction(reservation, overdue, overdue, 1_200_000m, "ROOM_DAY", D.AddDays(-2));
        _rig.SeedTransaction(reservation, dueToday, dueToday, -300_000m, dateSystem: D.AddDays(-1), nature: 1, paymentKind: 0);   // Folio dư tiền: không trừ vào phòng khác, không hiện số âm

        var work = await WorkAsync(reservation);

        work.Items.Select(x => (x.Kind, x.Rooms.Single().ReservationRoomId, x.Required, x.Amount)).Should().Equal(
            (EReservationTodayWork.Overdue, overdue, true, (decimal?)1_200_000m), (EReservationTodayWork.CheckOut, dueToday, true, null),
            (EReservationTodayWork.RoomCharge, staying, true, 700_000m), (EReservationTodayWork.GuestStaying, staying, false, null));
        work.Items[0].Since.Should().Be(D.AddDays(-1).AddHours(12), "ngày trả của phòng quá hạn");
    }

    [Fact]
    public async Task GhiTienPhong_CongGiaDemNay_ThieuGiaMotPhongThiDeTrong()
    {
        var (reservation, a) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3);
        var b = Stay(reservation, Checkin, D.AddHours(14), 2);
        var paid = Stay(reservation, Checkin, D.AddHours(14), 2);
        var free = Stay(reservation, Checkin, D.AddHours(14), 2);
        _rig.SeedPrice(a, D.AddDays(-1), 111_000m);
        _rig.SeedPrice(a, D, 999_000m, effective: false);
        _rig.SeedPrice(a, D, 500_000m);
        _rig.SeedPrice(a, D.AddDays(1), 222_000m);
        _rig.SeedPrice(b, D, 600_000m);
        _rig.SeedPrice(paid, D, 500_000m);
        _rig.SeedPrice(free, D);   // giá 0: đêm miễn tiền phòng (NA-06)
        Charge(reservation, paid);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        item.Kind.Should().Be(EReservationTodayWork.RoomCharge);
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(a, b);
        item.Amount.Should().Be(1_100_000m, "chỉ giá đang hiệu lực của đêm nay, đúng hai phòng còn thiếu");

        _rig.Base.Execute($"DELETE FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {b}");
        (await WorkAsync(reservation)).Items.Single().Amount.Should().BeNull("một phòng chưa có giá: không hiện tổng thiếu");
    }

    [Fact]
    public async Task TraPhong_TienChiCongPhongConNo_PhongDuTienKhongBuTru()
    {
        var (reservation, owes) = Order("BK-2026-00001", Checkin, D.AddDays(-2).AddHours(14), 2);
        var prepaid = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, owes, owes, 1_200_000m, "ROOM_DAY", D.AddDays(-2));
        _rig.SeedTransaction(reservation, prepaid, prepaid, -300_000m, dateSystem: D.AddDays(-1), nature: 1, paymentKind: 0);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(owes, prepaid);
        item.Amount.Should().Be(1_200_000m, "mỗi phòng trả ở Folio của nó, tiền dư phòng này không trả nợ phòng kia");
        item.Rooms.Select(x => x.Due).Should().Equal(1_200_000m, 0m);
        item.Held.Should().BeNull("tiền dư của phòng kia có thể là của khách khác, không gợi ý chuyển");
        (item.ClosesOrder, item.SharedFolio).Should().Be((true, false), "hai phòng cuối cùng của đơn, sổ quỹ chung không nợ");
    }

    /// <summary>R-06-07-14: chỉ khi trả hết các phòng còn mở thì Check-out mới đòi sổ quỹ chung về 0. Còn phòng ở lại hoặc phòng chưa đến ⇒ nợ của sổ quỹ chung chưa phải việc hôm nay.</summary>
    [Fact]
    public async Task TraPhong_LaCacPhongCuoiCungThiTinhCaSoQuyChung()
    {
        var (reservation, late) = Order("BK-2026-00001", Checkin, D.AddDays(-3).AddHours(14), 2);
        var due = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1);
        var booked = Stay(reservation, Booked, D.AddDays(3).AddHours(14), 2);
        _rig.SeedTransaction(reservation, due, due, 200_000m, "ROOM_DAY", D.AddDays(-1));
        _rig.SeedTransaction(reservation, null, null, 5_000_000m, dateSystem: D);

        var open = (await WorkAsync(reservation)).Items;
        open.Select(x => (x.Kind, x.Amount, x.SharedFolio, x.ClosesOrder)).Should().Equal(
            (EReservationTodayWork.Overdue, null, false, false), (EReservationTodayWork.CheckOut, 200_000m, false, false));

        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {Cancel} WHERE Id = {booked}");
        var last = (await WorkAsync(reservation)).Items.Where(x => x.Kind is EReservationTodayWork.Overdue or EReservationTodayWork.CheckOut).ToList();
        last.Select(x => (x.Kind, x.Amount, x.SharedFolio, x.ClosesOrder)).Should().Equal(
            (EReservationTodayWork.Overdue, 5_000_000m, true, true), (EReservationTodayWork.CheckOut, 200_000m, false, true));
        last.SelectMany(x => x.Rooms).Select(x => (x.ReservationRoomId, x.Due)).Should().Equal((late, 0m), (due, 200_000m));
        last.Should().OnlyContain(x => x.Held == null);

        Pay(reservation, null, 6_000_000m, D);
        (await WorkAsync(reservation)).Items.Where(x => x.ClosesOrder).Select(x => (x.Amount, x.SharedFolio, x.Held, x.HeldFolioReservationRoomId)).Should().Equal(
            [(null, false, null, null), (200_000m, false, 1_000_000m, null)], "sổ quỹ chung dư tiền không trả nợ phòng, nhưng phải nêu để khỏi thu hai lần");
    }

    /// <summary>Cổng Check-out chặn cả khi khách còn DƯ: hết nợ thì việc trả phòng nêu số phải hoàn (âm), gồm sổ quỹ chung khi là các phòng cuối; còn nơi nợ thì tiền ở sổ quỹ chung chuyển sang đó trước.</summary>
    [Fact]
    public async Task TraPhong_HetNoConDuTienKhach_NeuSoPhaiHoan()
    {
        var (reservation, late) = Order("BK-2026-00001", Checkin, D.AddDays(-2).AddHours(14), 1);
        var due = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, late, late, 500_000m, "ROOM_DAY", D.AddDays(-2));
        Pay(reservation, late, 500_000m, D);
        _rig.SeedTransaction(reservation, due, due, 500_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, due, 800_000m, D);

        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.Overdue, null, false, null), (EReservationTodayWork.CheckOut, -300_000m, false, null));
        (await WorkAsync(reservation)).Items.SelectMany(x => x.Rooms).Select(x => (x.ReservationRoomId, x.Due)).Should().Equal((late, 0m), (due, -300_000m));
        (await RefundableAsync(reservation)).Should().Equal(false, true);

        Pay(reservation, null, 200_000m, D);
        (await CheckoutsAsync(reservation)).Should().Equal([(EReservationTodayWork.Overdue, -200_000m, true, null), (EReservationTodayWork.CheckOut, -300_000m, false, null)], "sổ quỹ chung tính một lần, ở việc đứng trước");
        (await RefundableAsync(reservation)).Should().Equal([false, true], "phòng quá hạn phải gia hạn trước, tiền dư có thể là của đêm ở thêm");

        _rig.SeedTransaction(reservation, due, due, 50_000m, dateSystem: D, page: 2);
        (await CheckoutsAsync(reservation)).Should().Equal([(EReservationTodayWork.Overdue, null, false, null), (EReservationTodayWork.CheckOut, 50_000m, false, 500_000m)], "còn nơi nợ: chuyển tiền đang giữ sang đó trước, chưa hoàn");
    }

    /// <summary>Cổng trả phòng đòi cả tiền ĐÍNH phòng khớp nhau: tiền phòng ghi ở sổ quỹ chung, tiền thu nằm ở Folio phòng ⇒ hoàn ở Folio phòng là hoàn rồi phải thu lại.</summary>
    [Fact]
    public async Task TraPhong_DuOFolioMaTienDinhPhongDaDu_KhongHoanThang()
    {
        var (reservation, due) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        Stay(reservation, Booked, D.AddDays(3).AddHours(14), 2);
        _rig.SeedTransaction(reservation, null, due, 500_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, due, 500_000m, D);

        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -500_000m, false, null));
        (await RefundableAsync(reservation)).Should().Equal(false);

        Pay(reservation, due, 100_000m, D);
        (await RefundableAsync(reservation)).Should().Equal([false], "chỉ thừa 100.000 trong 600.000");
    }

    /// <summary>Trần hoàn là tiền thật đã thu: phần dư do ghi công nợ đối tác thì hộp Hoàn tiền không cho hoàn.</summary>
    [Fact]
    public async Task TraPhong_DuDoCongNoDoiTac_KhongHoanThang()
    {
        var (reservation, due) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, due, due, 500_000m, "ROOM_DAY", D.AddDays(-1));
        _rig.SeedTransaction(reservation, due, due, -700_000m, dateSystem: D, nature: 1, paymentKind: 3);

        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -200_000m, false, null));
        (await RefundableAsync(reservation)).Should().Equal(false);
    }

    /// <summary>Đơn sắp hết, sổ quỹ chung còn dư: hoàn thẳng chỉ khi mọi phòng phải trả đã đủ tiền đính phòng; phòng còn thiếu thì chia khoản thu cho phòng trước.</summary>
    [Fact]
    public async Task TraPhong_SoQuyChungDu_HoanThangKhiCacPhongDaDuTienDinhPhong()
    {
        var (reservation, due) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, null, due, 500_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, null, 600_000m, D);

        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -100_000m, true, null));
        (await RefundableAsync(reservation)).Should().Equal([false], "khoản thu chưa đính phòng nào");

        _rig.Base.Execute($"UPDATE \"Transaction\" SET UseReservationRoomId = {due} WHERE ReservationId = {reservation} AND Nature = 1");
        (await RefundableAsync(reservation)).Should().Equal(true);

        _rig.Base.Execute($"UPDATE \"Transaction\" SET PaymentKind = 3 WHERE ReservationId = {reservation} AND Nature = 1");
        (await RefundableAsync(reservation)).Should().Equal([false], "công nợ đối tác ở sổ quỹ chung");
    }

    /// <summary>Phòng còn thu thừa nhiều hơn số dư ở Folio của nó (phần kia nằm ở sổ quỹ chung): hoàn đúng số dư của Folio xong cổng vẫn chặn, nên không hứa «hoàn là xong».</summary>
    [Fact]
    public async Task TraPhong_PhongThuThuaNhieuHonSoDuFolio_KhongHoanThang()
    {
        var (reservation, due) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        Stay(reservation, Booked, D.AddDays(3).AddHours(14), 2);
        _rig.SeedTransaction(reservation, due, due, 500_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, due, 600_000m, D);
        (await RefundableAsync(reservation)).Should().Equal(true);

        _rig.SeedTransaction(reservation, null, due, -200_000m, dateSystem: D, nature: 1, paymentKind: 0);
        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -100_000m, false, null));
        (await RefundableAsync(reservation)).Should().Equal(false);
    }

    /// <summary>Hoàn ở sổ quỹ chung: hộp Hoàn tiền tự chọn phòng được tính (R-08-03-41). Chọn sẵn sai phòng hoặc phải chia cho nhiều phòng thì không hoàn thẳng được.</summary>
    [Fact]
    public async Task TraPhong_SoQuyChungDu_HoanThangTheoPhongHopChonSan()
    {
        var (reservation, first) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        var second = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1);
        foreach (var room in new[] { first, second })
        {
            _rig.SeedTransaction(reservation, room, room, 500_000m, "ROOM_DAY", D.AddDays(-1));
            Pay(reservation, room, 500_000m, D);
        }

        Pay(reservation, null, 300_000m, D);
        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -300_000m, true, null));
        (await RefundableAsync(reservation)).Should().Equal([true], "cọc không gắn phòng, còn hai phòng: hộp chọn sẵn «Không gắn phòng»");

        void Attach(int amount, int room) => _rig.SeedTransaction(reservation, null, room, -amount, dateSystem: D, nature: 1, paymentKind: 0);
        _rig.Base.Execute($"DELETE FROM \"Transaction\" WHERE ReservationId = {reservation} AND UseReservationRoomId IS NULL");
        Attach(100_000, first);
        (await RefundableAsync(reservation)).Should().Equal([true], "một phòng thu thừa đúng bằng số hoàn");
        Pay(reservation, first, 40_000m, D);
        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -140_000m, true, null));
        (await RefundableAsync(reservation)).Should().Equal([true], "hoàn ở hai nơi, cùng một phòng thu thừa");
        Pay(reservation, second, 30_000m, D);
        (await RefundableAsync(reservation)).Should().Equal([false], "phòng kia thừa ngay ở Folio của nó: hộp ở sổ quỹ chung thấy hai phòng thừa nên không gắn phòng");
        Attach(200_000, second);
        (await RefundableAsync(reservation)).Should().Equal([false], "hai phòng cùng thu thừa: phải chia khoản hoàn");
    }

    /// <summary>Phòng cuối của đoàn đã cân, cọc còn thừa không gắn phòng: hộp chọn sẵn «Không gắn phòng» (dev 2026-12-29), hoàn xong là trả phòng được; gắn vào phòng đang cân thì cổng trả phòng lại chặn.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TraPhong_PhongCuoiDaCan_CocThuaKhongGanPhong_HoanKhongGanPhongThiTraDuoc(bool toRoom)
    {
        var (reservation, last) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, last, last, 500_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, last, 500_000m, D);
        Pay(reservation, null, 300_000m, D);

        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -300_000m, true, null));
        (await RefundableAsync(reservation)).Should().Equal(true);

        _rig.SeedTransaction(reservation, null, toRoom ? last : null, 300_000m, dateSystem: D, nature: 1, paymentKind: 2);
        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, null, false, null));
        var blocks = await _rig.Request().Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(reservation, last));
        blocks.Select(x => x.Code).Should().Equal(toRoom ? ["LECH_THANH_TOAN_PHONG"] : []);
    }

    /// <summary>Việc «tiền thu chưa khớp theo phòng»: phòng và số lệch, trả xong có hết đơn không, Folio nên mở. Không có việc đó ⇒ null.</summary>
    private async Task<(List<(int Room, decimal? Due)> Rooms, bool ClosesOrder, int? Folio)?> RoomMoneyAsync(int reservation)
    {
        var item = (await WorkAsync(reservation)).Items.SingleOrDefault(x => x.Kind == EReservationTodayWork.RoomMoney);
        return item is null ? null : (item.Rooms.ConvertAll(x => (x.ReservationRoomId, x.Due)), item.ClosesOrder, item.FolioReservationRoomId);
    }

    /// <summary>Đơn bật «Tự chuyển ghi sang sổ quỹ chung», còn phòng ở lại: Folio phòng trống nên không có gì phải thu / hoàn, mà cổng trả phòng vẫn chặn vì tiền ĐÍNH phòng lệch ⇒ phải nêu, đúng những phòng cổng chặn.</summary>
    [Fact]
    public async Task TienDinhPhongLech_MoiBillDaCan_NeuDungPhongCongChan()
    {
        var (reservation, a) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1, _rig.Room101);
        var b = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1);
        var staying = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 3);
        _rig.SeedPrice(staying, D, 700_000m);
        void Main(int room, decimal total, string? binding = null) => _rig.SeedTransaction(reservation, null, room, total, binding, D.AddDays(-1), nature: (byte)(total < 0 ? 1 : 0), paymentKind: total < 0 ? 0 : null);
        async Task SameAsGateAsync()
        {
            var off = (await RoomMoneyAsync(reservation))?.Rooms.ConvertAll(x => x.Room) ?? [];
            foreach (var room in new[] { a, b })
                (await _rig.Request().Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(reservation, room))).Select(x => x.Code).Should().Equal(off.Contains(room) ? ["LECH_THANH_TOAN_PHONG"] : [], $"phòng {room}");
        }

        foreach (var room in new[] { a, b, staying })
            Main(room, 500_000m, "ROOM_DAY");
        var items = (await WorkAsync(reservation)).Items;
        items.Select(x => (x.Kind, x.Required, x.Amount)).Should().Equal([(EReservationTodayWork.CheckOut, true, null), (EReservationTodayWork.RoomMoney, true, null), (EReservationTodayWork.RoomCharge, true, (decimal?)700_000m)], "đứng ngay sau việc trả phòng");
        items[1].Rooms.Select(x => (x.ReservationRoomId, x.RoomCode, x.Due)).Should().Equal((a, "101", 500_000m), (b, null, 500_000m));
        items[0].Rooms.Select(x => x.Due).Should().Equal([0m, 0m], "số ở việc trả phòng vẫn là số dư Folio của phòng");
        (items[1].ClosesOrder, items[1].FolioReservationRoomId).Should().Be((false, null), "phí nằm ở sổ quỹ chung");
        await SameAsGateAsync();

        Main(a, -600_000m);
        (await RoomMoneyAsync(reservation))!.Value.Rooms.Should().Equal([(a, -100_000m), (b, 500_000m)], "phòng thừa và phòng thiếu, không bù trừ");
        await SameAsGateAsync();

        Main(b, -500_000m);
        (await RoomMoneyAsync(reservation))!.Value.Rooms.Should().Equal((a, -100_000m));
        await SameAsGateAsync();

        Main(a, 100_000m);
        (await RoomMoneyAsync(reservation)).Should().BeNull("phòng ở lại còn thiếu 500.000 nhưng chưa đến hạn trả");
        await SameAsGateAsync();
    }

    /// <summary>Còn bill khác 0 thì đã có việc thu / hoàn: làm xong mới xét tiền đính phòng, không nêu một khoản hai lần.</summary>
    [Fact]
    public async Task TienDinhPhongLech_ConBillKhacKhong_ChuaNeu()
    {
        var (reservation, last) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, last, last, 500_000m, "ROOM_DAY", D.AddDays(-1));
        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, 500_000m, false, null));
        (await RoomMoneyAsync(reservation)).Should().BeNull("Folio phòng còn nợ: việc là thu tiền");

        _rig.SeedTransaction(reservation, last, null, -500_000m, dateSystem: D, nature: 1, paymentKind: 0);
        Pay(reservation, null, 40_000m, D);
        (await RoomMoneyAsync(reservation)).Should().BeNull("phòng cuối của đơn mà sổ quỹ chung còn dư: việc là hoàn tiền");

        _rig.Base.Execute($"DELETE FROM \"Transaction\" WHERE ReservationId = {reservation} AND FolioReservationRoomId IS NULL");
        var (rooms, closes, folio) = (await RoomMoneyAsync(reservation))!.Value;
        rooms.Should().Equal((last, 500_000m));
        (closes, folio).Should().Be((true, last), "khoản thu ở Folio phòng không gắn phòng nào: mở chính Folio đó");

        var staying = Stay(reservation, Booked, D.AddDays(3).AddHours(14), 2);
        Pay(reservation, null, 40_000m, D);
        (await RoomMoneyAsync(reservation))!.Value.ClosesOrder.Should().BeFalse($"còn phòng {staying}: tiền ở sổ quỹ chung chưa phải việc hôm nay, không che việc này");
    }

    /// <summary>Thu thừa chỉ là thật khi phòng đã ghi đủ tiền phòng và không phải gia hạn; còn THIẾU thì nêu ngay.</summary>
    [Fact]
    public async Task TienDinhPhongThua_ChuaGhiDuTienPhongHoacQuaHan_ChuaNeu()
    {
        var (reservation, hourly) = Order("BK-2026-00001", Checkin, D.AddHours(8), 0, rental: 1);
        var late = Stay(reservation, Checkin, D.AddDays(-2).AddHours(14), 1);
        Stay(reservation, Booked, D.AddDays(3).AddHours(14), 2);
        void Prepay(int room, decimal amount) => _rig.SeedTransaction(reservation, null, room, -amount, dateSystem: D, nature: 1, paymentKind: 0);
        _rig.SeedTransaction(reservation, null, late, 500_000m, "ROOM_DAY", D.AddDays(-2));
        Prepay(late, 600_000m);
        Prepay(hourly, 300_000m);
        (await RoomMoneyAsync(reservation)).Should().BeNull("phòng giờ chưa tính tiền giờ; phòng quá hạn phải gia hạn, khoản thừa có thể là của đêm ở thêm");

        _rig.Base.Execute($"UPDATE \"Transaction\" SET CreatedDate = '{D.AddHours(9):yyyy-MM-dd HH:mm:ss}' WHERE Id = {_rig.SeedTransaction(reservation, null, hourly, 200_000m, "ROOM_HOUR", D)}");
        (await RoomMoneyAsync(reservation))!.Value.Rooms.Should().Equal([(hourly, -100_000m)], "đã tính tiền giờ");

        _rig.SeedTransaction(reservation, null, late, 250_000m, dateSystem: D);
        (await RoomMoneyAsync(reservation))!.Value.Rooms.Should().Equal([(late, 150_000m), (hourly, -100_000m)], "phòng quá hạn còn thiếu thì nêu");
    }

    /// <summary>Phí của phòng này nằm ở Folio phòng khác (phòng trả hộ): mở nơi đang chứa khoản đó, không mở Folio trống của phòng.</summary>
    [Fact]
    public async Task TienDinhPhongLech_PhiNamOFolioPhongKhac_MoFolioDangChua()
    {
        var (reservation, due) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        var payer = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 4);
        _rig.SeedTransaction(reservation, payer, due, 500_000m, "ROOM_DAY", D.AddDays(-1));
        _rig.SeedTransaction(reservation, null, due, 20_000m, dateSystem: D);
        Pay(reservation, payer, 500_000m, D);

        var (rooms, _, folio) = (await RoomMoneyAsync(reservation))!.Value;
        rooms.Should().Equal((due, 520_000m));
        folio.Should().Be(payer);
    }

    /// <summary>Đơn còn phòng ở lại thì tiền ở sổ quỹ chung (cọc của cả đơn) chưa phải khoản phải hoàn.</summary>
    [Fact]
    public async Task TraPhong_ConPhongOLai_KhongMoiHoanSoQuyChung()
    {
        var (reservation, due) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        Stay(reservation, Booked, D.AddDays(3).AddHours(14), 2);
        _rig.SeedTransaction(reservation, due, due, 500_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, due, 500_000m, D);
        Pay(reservation, null, 2_000_000m, D);

        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, null, false, null));
        (await RefundableAsync(reservation)).Should().Equal([false], "không có gì để hoàn");
    }

    /// <summary>Phòng thuê giờ trả trước, tiền giờ chỉ ghi lúc trả phòng; phòng thuê ngày còn đêm chưa ghi: khoản «dư» còn chờ trừ vào tiền phòng nên KHÔNG mời hoàn, kể cả tiền ở sổ quỹ chung.</summary>
    [Fact]
    public async Task TraPhong_ChuaGhiDuTienPhong_KhongMoiHoan()
    {
        var (reservation, hourly) = Order("BK-2026-00001", Checkin, D.AddHours(8), 0, rental: 1);
        var daily = Stay(reservation, Checkin, D.AddDays(-2).AddHours(14), 2);
        Pay(reservation, hourly, 500_000m, D);
        Pay(reservation, daily, 900_000m, D);
        Pay(reservation, null, 100_000m, D);
        _rig.SeedTransaction(reservation, daily, daily, 400_000m, "ROOM_DAY", D.AddDays(-2));

        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, null, false, null));

        _rig.SeedTransaction(reservation, daily, daily, 400_000m, "ROOM_DAY", D.AddDays(-1));
        (await CheckoutsAsync(reservation)).Should().Equal([(EReservationTodayWork.CheckOut, -100_000m, false, null)], "phòng ngày đã đủ đêm; phòng giờ và sổ quỹ chung còn chờ tiền giờ");

        HourFee(reservation, hourly, 450_000m);
        (await CheckoutsAsync(reservation)).Should().Equal([(EReservationTodayWork.CheckOut, -250_000m, true, null)], "đủ tiền phòng: 100.000 + 50.000 + 100.000 ở sổ quỹ chung");
    }

    /// <summary>Tiền trả trước nằm ở sổ quỹ chung, Folio phòng chưa có gì: phòng thuê giờ chưa tính tiền giờ thì khoản đó còn chờ trừ, kể cả khi phòng khác đã đủ tiền phòng và đang dư.</summary>
    [Fact]
    public async Task TraPhong_TraTruocOSoQuyChung_ChuaTinhTienGio_KhongMoiHoan()
    {
        var (reservation, hourly) = Order("BK-2026-00001", Checkin, D.AddHours(8), 0, rental: 1);
        Pay(reservation, null, 500_000m, D);
        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, null, false, null));

        var daily = Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, daily, daily, 400_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, daily, 450_000m, D);
        (await CheckoutsAsync(reservation)).Should().Equal([(EReservationTodayWork.CheckOut, -50_000m, false, null)], "chỉ phòng ngày; sổ quỹ chung còn chờ tiền giờ");

        HourFee(reservation, hourly, 0m);
        (await CheckoutsAsync(reservation)).Should().Equal((EReservationTodayWork.CheckOut, -550_000m, true, null));
    }

    /// <summary>Đơn một phòng: phí ở sổ quỹ chung, tiền ở Folio phòng là của cùng khách ⇒ nêu tiền đơn đang giữ, không mời vừa thu vừa hoàn.</summary>
    [Fact]
    public async Task TraPhong_DonMotPhong_NoOSoQuyChung_NeuTienDangGiuOPhong()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        _rig.SeedTransaction(reservation, room, room, 500_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, room, 700_000m, D);
        _rig.SeedTransaction(reservation, null, null, 200_000m, dateSystem: D);

        var item = (await WorkAsync(reservation)).Items.Single(x => x.Kind == EReservationTodayWork.CheckOut);
        (item.Amount, item.SharedFolio, item.Held, item.HeldFolioReservationRoomId).Should().Be((200_000m, true, 200_000m, room));
    }

    /// <summary>Ghi tiền giờ SAU lúc nhận phòng (dòng gài mặc định có giờ tạo cố định, sớm hơn giờ nhận: cổng trả phòng không tính là đã ghi).</summary>
    private void HourFee(int reservation, int room, decimal total)
        => _rig.Base.Execute($"UPDATE \"Transaction\" SET CreatedDate = '{D.AddHours(9):yyyy-MM-dd HH:mm:ss}' WHERE Id = {_rig.SeedTransaction(reservation, room, room, total, "ROOM_HOUR", D)}");

    /// <summary>Phần đọc theo lô phải ra đúng kết luận của cổng trả phòng cho từng phòng, và chỉ trả phòng của đơn đang hỏi.</summary>
    [Fact]
    public async Task PhongChuaDuTienPhong_DoiChieu_CungKetLuanVoiCongTraPhong()
    {
        var (reservation, missing) = Order("BK-2026-00001", Checkin, D.AddDays(-2).AddHours(14), 2);
        var full = Stay(reservation, Checkin, D.AddDays(-2).AddHours(14), 2);
        var free = Stay(reservation, Checkin, D.AddDays(-2).AddHours(14), 2);
        var hourly = Stay(reservation, Checkin, D.AddHours(8), 0, rental: 1);
        var hourlyPaid = Stay(reservation, Checkin, D.AddHours(8), 0, rental: 1);
        var (_, other) = Order("BK-2026-00002", Checkin, D.AddDays(-2).AddHours(14), 2);
        foreach (var room in new[] { missing, full, free })
            _rig.SeedTransaction(reservation, room, room, 400_000m, "ROOM_DAY", D.AddDays(-2));
        _rig.SeedTransaction(reservation, null, full, 400_000m, "ROOM_DAY", D.AddDays(-1));
        _rig.SeedTransaction(reservation, missing, missing, 400_000m, "ROOM_DAY", D.AddDays(-1), page: FolioRules.CancelledPage);
        _rig.SeedPrice(free, D.AddDays(-1), 0m);
        HourFee(reservation, hourlyPaid, 100_000m);
        _rig.SeedTransaction(reservation, hourly, hourly, 100_000m, "ROOM_HOUR", D);   // ghi trước lần nhận phòng này

        int[] rooms = [missing, full, free, hourly, hourlyPaid];
        var view = _rig.Request().BalanceView;
        var batch = await view.GetRoomsMissingFeeAsync(reservation, [.. rooms, other]);
        batch.Should().BeEquivalentTo([missing, hourly]);
        foreach (var room in rooms)
            batch.Contains(room).Should().Be(!(await view.GetRoomFactsAsync(room))!.RoomFeeEnough, $"phòng {room}");
        (await view.GetRoomsMissingFeeAsync(reservation, [])).Should().BeEmpty();
    }

    /// <summary>R-08-09-34: cổng Check-out xét TỪNG bill. Cọc nằm ở sổ quỹ chung hay tiền thu nhầm trang đều không tự trả nợ, và không được mời thu thêm mà không nói đơn đang giữ tiền.</summary>
    [Fact]
    public async Task TraPhong_TinhTheoTungBill_NeuTienDonDangGiu()
    {
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 1);
        Stay(reservation, Booked, D.AddDays(3).AddHours(14), 2);
        _rig.SeedTransaction(reservation, room, room, 1_500_000m, "ROOM_DAY", D.AddDays(-1));
        _rig.SeedTransaction(reservation, room, room, -1_500_000m, dateSystem: D, page: 2, nature: 1, paymentKind: 0);
        _rig.SeedTransaction(reservation, room, room, 90_000m, dateSystem: D, page: FolioRules.CancelledPage);   // trang đã huỷ không tính

        var own = (await WorkAsync(reservation)).Items.Single(x => x.Kind == EReservationTodayWork.CheckOut);
        (own.Amount, own.Held, own.HeldFolioReservationRoomId).Should().Be((1_500_000m, 1_500_000m, room), "Folio cộng lại bằng 0 nhưng trang 1 còn nợ, Check-out vẫn bị chặn");

        Pay(reservation, null, 2_000_000m, D.AddDays(-1));
        var both = (await WorkAsync(reservation)).Items.Single(x => x.Kind == EReservationTodayWork.CheckOut);
        (both.Amount, both.Held, both.HeldFolioReservationRoomId, both.SharedFolio).Should().Be((1_500_000m, 3_500_000m, null, false), "sổ quỹ chung giữ tiền thì nêu cả khi đơn còn phòng ở lại, và đứng trước");
    }

    [Fact]
    public async Task DaTraHoacHuyPhong_ConNo_LaViecPhaiXong_TraDuThiHetViec()
    {
        var (reservation, left) = Order("BK-2026-00001", Checkout, D.AddDays(-2).AddHours(14), 2);
        var cancelled = Stay(reservation, Cancel, D.AddHours(14), 2);
        Closed(reservation, left, D);
        Closed(reservation, cancelled, D);
        _rig.SeedTransaction(reservation, left, left, 700_000m, "ROOM_DAY", D.AddDays(-1));
        _rig.SeedTransaction(reservation, cancelled, cancelled, 200_000m, "CANCEL_FEE", D);
        _rig.SeedTransaction(reservation, null, null, 50_000m, dateSystem: D);

        var work = await WorkAsync(reservation);
        work.IsRelevant.Should().BeTrue("đơn đã đóng nhưng còn việc");
        var item = work.Items.Should().ContainSingle().Subject;
        (item.Kind, item.Required, item.Amount, item.SharedFolio).Should().Be((EReservationTodayWork.Unsettled, true, 950_000m, true));
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(left, cancelled);

        Pay(reservation, left, 700_000m, D);
        Pay(reservation, cancelled, 200_000m, D);
        Pay(reservation, null, 50_000m, D);
        var done = await WorkAsync(reservation);
        done.Items.Should().BeEmpty();
        done.IsRelevant.Should().BeFalse("đã đóng và hết nợ: không còn gì để theo dõi");
    }

    [Fact]
    public async Task DaTraPhong_ChiConTienDu_SoAm_CoBillNoThiChiNeuPhanNo()
    {
        var (reservation, owes) = Order("BK-2026-00001", Checkout, D.AddDays(-2).AddHours(14), 2);
        var credit = Stay(reservation, Checkout, D.AddDays(-2).AddHours(14), 2);
        Closed(reservation, owes, D);
        Closed(reservation, credit, D);
        _rig.SeedTransaction(reservation, owes, owes, 700_000m, "ROOM_DAY", D.AddDays(-1));
        Pay(reservation, credit, 300_000m, D);

        var debt = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        (debt.Amount, debt.SharedFolio).Should().Be((700_000m, false), "không trừ tiền dư của phòng kia vào số nợ");
        debt.Rooms.Select(x => x.ReservationRoomId).Should().Equal(owes);

        Pay(reservation, owes, 700_000m, D);
        var surplus = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        surplus.Amount.Should().Be(-300_000m);
        surplus.Rooms.Select(x => x.ReservationRoomId).Should().Equal(credit);
    }

    /// <summary>Đường phát sinh thật (F-06-15 R-06-15-6): đã huỷ phòng rồi huỷ giao dịch phí huỷ ở sổ quỹ chung ⇒ dư đúng khoản cân, tới khi hoàn tác phòng. Đóng từ hai phòng thì không đoán phòng nào.</summary>
    [Fact]
    public async Task ChiSoQuyChungChuaVe0_NeuPhongDuyNhatDongHomNay()
    {
        var (reservation, room) = Order("BK-2026-00001", Cancel, D.AddHours(14), 2);
        var before = Stay(reservation, Checkout, D.AddDays(-3).AddHours(14), 2);
        Closed(reservation, before, D.AddDays(-1));
        Closed(reservation, room, D);
        Pay(reservation, null, 150_000m, D);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        (item.Amount, item.SharedFolio).Should().Be((-150_000m, true));
        item.Rooms.Select(x => (x.ReservationRoomId, x.Status)).Should().Equal((room, EReservationRoomStatus.Cancel));

        Closed(reservation, before, D);
        (await WorkAsync(reservation)).Items.Single().Rooms.Should().BeEmpty();
    }

    /// <summary>Đơn còn phòng đang ở: chỉ tính Folio của phòng đã trả hôm nay (NA-19); sổ quỹ chung và phòng trả từ hôm trước không phải việc hôm nay. Hôm nay có giao dịch ở Folio phòng đã trả từ trước thì lại là việc.</summary>
    [Fact]
    public async Task ConPhongDangO_ChiTinhPhongTraHomNay_KhongTinhSoQuyChung()
    {
        var (reservation, staying) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 4);
        var today = Stay(reservation, Checkout, D.AddDays(-2).AddHours(14), 2);
        var yesterday = Stay(reservation, Checkout, D.AddDays(-3).AddHours(14), 2);
        Charge(reservation, staying);
        Closed(reservation, today, D, wholeOrder: false);
        Closed(reservation, yesterday, D.AddDays(-1), wholeOrder: false);
        _rig.SeedTransaction(reservation, today, today, 400_000m, dateSystem: D.AddDays(-1));
        _rig.SeedTransaction(reservation, yesterday, yesterday, 90_000m, dateSystem: D.AddDays(-2));
        _rig.SeedTransaction(reservation, null, null, 50_000m, dateSystem: D);

        var item = (await WorkAsync(reservation)).Items.Should().ContainSingle().Subject;
        (item.Kind, item.Amount, item.SharedFolio).Should().Be((EReservationTodayWork.Unsettled, 400_000m, false));
        item.Rooms.Select(x => x.ReservationRoomId).Should().Equal(today);

        _rig.SeedTransaction(reservation, yesterday, yesterday, 10_000m, dateSystem: D);
        var both = (await WorkAsync(reservation)).Items.Single();
        both.Amount.Should().Be(500_000m, "phòng trả hôm trước có giao dịch hôm nay: Đóng ngày xét lại cả Folio đó");
        both.Rooms.Select(x => (x.ReservationRoomId, x.StatusDateSystem)).Should().Equal((today, DateOnly.FromDateTime(D)), (yesterday, DateOnly.FromDateTime(D.AddDays(-1))));
    }

    /// <summary>VW-06 phải khoanh ngay ở câu đọc về ĐÚNG đơn đang hỏi, không trả phòng của đơn khác.</summary>
    [Fact]
    public async Task PhongThieuTienDem_ChiTraPhongCuaDonDangHoi()
    {
        var (mine, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3);
        var (other, otherRoom) = Order("BK-2026-00002", Checkin, D.AddDays(-1).AddHours(14), 3, _rig.Room101);
        _rig.SeedPrice(room, D, 500_000m);
        _rig.SeedPrice(otherRoom, D, 500_000m);
        var view = _rig.Request().BalanceView;

        (await view.GetRoomsMissingNightAsync(mine, D)).Should().Equal(room);
        (await view.GetRoomsMissingNightAsync(other, D)).Should().Equal(otherRoom);
    }

    [Fact]
    public async Task BillChuaVe0_ChiTraBillCuaDonDangHoi()
    {
        var (mine, room) = Order("BK-2026-00001", Checkout, D.AddDays(-1).AddHours(14), 1);
        var (other, otherRoom) = Order("BK-2026-00002", Checkout, D.AddDays(-1).AddHours(14), 1);
        foreach (var (reservation, stay, amount) in new[] { (mine, room, 100_000m), (other, otherRoom, 200_000m) })
        {
            Closed(reservation, stay, D);
            _rig.SeedTransaction(reservation, stay, stay, amount, dateSystem: D);
        }

        (await _rig.Request().BalanceView.GetUnsettledFinalBillsAsync(mine, D)).Should().ContainSingle().Which.Balance.Should().Be(100_000m);
    }

    [Fact]
    public async Task DaXongHet_VanTheoDoi_ConPhongDangO_DonChuaToiHoacDaKetThucThiKhong()
    {
        var (staying, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3);
        Charge(staying, room);
        var (future, _) = Order("BK-2026-00002", Booked, D.AddDays(5).AddHours(14), 2);
        var (done, _) = Order("BK-2026-00003", Checkout, D.AddDays(-2).AddHours(14), 2);

        var work = await WorkAsync(staying);
        work.Items.Should().BeEmpty();
        work.IsRelevant.Should().BeTrue("còn phòng đang ở: màn hiện «đã xong»");
        (await WorkAsync(future)).IsRelevant.Should().BeFalse();
        (await WorkAsync(done)).IsRelevant.Should().BeFalse();
    }

    [Fact]
    public async Task KhachDaRoi_LaChuaCoKhach_PhongKhongLuuTru_KhongDoiKhach()
    {
        var hall = _rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hội trường"), ("GuestNumber", 20), ("Order", 9), ("Status", 1), ("IsNonLodging", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var hallRoom = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, hall, "HT1");
        var (reservation, room) = Order("BK-2026-00001", Checkin, D.AddDays(-1).AddHours(14), 3, guests: 0);
        Charge(reservation, room);
        _rig.SeedGuest(room, 1, left: D.AddHours(9));
        var arriving = Stay(reservation, Booked, D.AddHours(14), 1, hallRoom, hall, guests: 0);

        (await WorkAsync(reservation)).Items.Select(x => (x.Kind, x.Rooms.Single().ReservationRoomId)).Should().Equal(
            (EReservationTodayWork.CheckIn, arriving), (EReservationTodayWork.GuestStaying, room));
    }

    [Fact]
    public async Task QuaHanGiuPhong_ChiKhiConPhongBooked_LaViecCuaCaDon()
    {
        var (held, _) = Order("BK-2026-00001", Booked, D.AddDays(3).AddHours(14), 2);
        var (inTime, _) = Order("BK-2026-00002", Booked, D.AddDays(3).AddHours(14), 2);
        var (arrived, room) = Order("BK-2026-00003", Checkin, D.AddHours(14), 2);
        Charge(arrived, room);
        Hold(held, D.AddHours(18));
        Hold(inTime, D.AddDays(1).AddHours(8));
        Hold(arrived, D.AddHours(18));
        var (confirmed, _) = Order("BK-2026-00004", Booked, D.AddDays(3).AddHours(14), 2);
        _rig.Base.Execute($"UPDATE \"Reservation\" SET IsHold = 0, HoldUntil = '{ReservationRig.Text(D.AddHours(18))}' WHERE Id = {confirmed}");

        var item = (await WorkAsync(held)).Items.Should().ContainSingle().Subject;
        item.Should().BeEquivalentTo(new ReservationTodayWorkItemDTO { Kind = EReservationTodayWork.HoldExpired, Required = false, Since = D.AddHours(18) });
        (await WorkAsync(inTime)).Items.Should().BeEmpty();
        (await WorkAsync(arrived)).Items.Should().BeEmpty();
        (await WorkAsync(confirmed)).Items.Should().BeEmpty("đã xác nhận đặt phòng: hạn giữ cũ không còn nghĩa");
    }

    /// <summary>Đối chiếu hai đường: mỗi vướng của NA-02, NA-03, NA-04, NA-06 phải có đúng một việc của đơn đó, và ngược lại — kể cả thuê giờ, phòng đã huỷ / No-show / đã trả, và đêm đã ghi tiền.</summary>
    [Fact]
    public async Task DoiChieu_CungKetQuaVoiKiemDongNgay()
    {
        var orders = new List<int>();
        var number = 0;
        foreach (var status in Enum.GetValues<EReservationRoomStatus>().Select(x => (int)x))
            foreach (var start in new[] { -2, -1, 0, 1 })
                foreach (var days in new[] { 1, 2, 4 })
                    foreach (var rental in new[] { 0, 1 })
                    {
                        var (reservation, room) = Order($"BK-2026-{++number:00000}", status, D.AddDays(start).AddHours(14), days, rental: rental, guests: number % 2);
                        orders.Add(reservation);
                        _rig.SeedPrice(room, D, number % 5 == 0 ? 0 : 400_000m);
                        if (number % 3 == 0)
                            Charge(reservation, room);
                        if (status is not (Booked or Checkin))
                            Closed(reservation, room, D.AddDays(number % 2 == 0 ? 0 : -1), wholeOrder: number % 5 != 0);
                        if (number % 7 == 0)
                            _rig.SeedTransaction(reservation, number % 14 == 0 ? null : room, null, number % 3 == 0 ? -80_000m : 80_000m, dateSystem: number % 4 == 0 ? D : D.AddDays(-1));
                        if (number % 4 == 0)
                            Hold(reservation, D.AddHours(number % 8 == 0 ? 6 : 40));
                    }

        var expected = await DayCloseIssuesAsync();
        var detail = ReservationDetailFactory.Detail(_rig.Request());
        var actual = new Dictionary<string, List<string>> { ["NA-02"] = [], ["NA-03"] = [], ["NA-04"] = [], ["NA-06"] = [], ["NA-07 / NA-19"] = [] };
        foreach (var reservation in orders)
            foreach (var item in (await detail.GetTodayWork(reservation)).Data!.Items)
            {
                var check = item.Kind switch
                {
                    EReservationTodayWork.Overdue or EReservationTodayWork.CheckOut => "NA-02",
                    EReservationTodayWork.NotArrived or EReservationTodayWork.Assign or EReservationTodayWork.GuestArriving or EReservationTodayWork.CheckIn => "NA-03",
                    EReservationTodayWork.HoldExpired => "NA-04",
                    EReservationTodayWork.RoomCharge => "NA-06",
                    EReservationTodayWork.Unsettled => "NA-07 / NA-19",
                    _ => null,
                };
                item.Required.Should().Be(check is not (null or "NA-04"));
                if (check is not null)
                    actual[check].Add($"/main/reservation?reservationId={reservation}");
            }

        foreach (var (check, links) in expected)
        {
            links.Should().NotBeEmpty($"{check}: dữ liệu gieo phải tạo được vướng");
            actual[check].Should().BeEquivalentTo(links, check);
        }
    }

    private async Task<Dictionary<string, List<string>>> DayCloseIssuesAsync()
    {
        var r = _rig.Request();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var stays = new ReservationRoomRepository(r.Db, cache, r.Hotel);
        var reservations = new ReservationRepository(r.Db, cache, r.Hotel);
        var rooms = new RoomRepository(r.Db, cache, r.Hotel);
        var context = new NightAuditCheckContext { HotelId = 1, Gate = NightAuditGate.Close, Now = AppClock.Now, BusinessDate = D };
        var result = new Dictionary<string, List<string>>();
        foreach (var check in new INightAuditCheck[]
                 {
                     new ReservationDueCheckoutNightAuditCheck(stays, reservations, rooms), new ReservationNotArrivedNightAuditCheck(stays, reservations, rooms), new ReservationHoldExpiredNightAuditCheck(stays, reservations),
                     new FolioRoomChargeNightAuditCheck(stays, new TransactionRepository(r.Db, cache, r.Hotel), new ReservationRoomPriceRepository(r.Db, cache, r.Hotel), rooms, reservations),
                 })
            result[check.Descriptor.CheckCode] = (await check.RunAsync(context, default)).Issues.Select(x => LinkOf(x.FixLink!)).ToList();
        // Số dư sau khi đóng: NA-07 (cả đơn) và NA-19 (từng phòng) có thể cùng báo một đơn ⇒ gộp theo đơn. Bỏ vướng «thiếu tiền phòng» của NA-19: khác loại việc.
        var transactions = new TransactionRepository(r.Db, cache, r.Hotel);
        var final = new FolioFinalRoomNightAuditCheck(transactions, stays, new ReservationRoomPriceRepository(r.Db, cache, r.Hotel), reservations, rooms, r.BalanceView);
        var closed = new FolioClosedOrderBalanceNightAuditCheck(stays, reservations, r.BalanceView, rooms, transactions);
        var perRoom = (await final.RunAsync(context, default)).Issues.Where(x => x.IssueCode == FolioFinalRoomNightAuditCheck.IssueBalance).Select(x => LinkOf(x.FixLink!)).ToHashSet();
        var perOrder = (await closed.RunAsync(context, default)).Issues.Select(x => LinkOf(x.FixLink!)).ToHashSet();
        perRoom.Except(perOrder).Should().NotBeEmpty("phải có đơn chỉ NA-19 báo");
        perOrder.Except(perRoom).Should().NotBeEmpty("phải có đơn chỉ NA-07 báo (sổ quỹ chung)");
        result["NA-07 / NA-19"] = [.. perRoom.Union(perOrder)];
        return result;
    }

    /// <summary>Chỉ giữ Id đơn của đường dẫn sửa (NA-06 dẫn tới Folio, ba kiểm kia tới đơn).</summary>
    private static string LinkOf(string link) => "/main/reservation?reservationId=" + System.Text.RegularExpressions.Regex.Match(link, @"reservationId=(\d+)").Groups[1].Value;

    [Fact]
    public async Task KhachSanKhac_KhongCoDon_VaChuaCoNgayHeThong()
    {
        var (other, _) = _rig.SeedBooking("BK-2026-00009", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        var (mine, _) = Order("BK-2026-00001", Checkin, D.AddDays(-3).AddHours(14), 2);
        var detail = ReservationDetailFactory.Detail(_rig.Request());

        foreach (var id in new[] { other, 999_999 })
        {
            var result = await detail.GetTodayWork(id);
            result.Status.Should().BeFalse();
            result.Message.Should().Be(ReservationRules.MsgNotFound);
        }

        _rig.Base.Execute("DELETE FROM \"TimeSystem\"");
        (await WorkAsync(mine)).Should().BeEquivalentTo(new ReservationTodayWorkDTO { ReservationId = mine });
    }

    [Fact]
    public async Task SoTruyVan_KhongTangTheoSoPhong()
    {
        async Task<int> CountAsync(string reference, int rooms)
        {
            var (reservation, _) = Order(reference, Checkin, D.AddDays(-3).AddHours(14), 2);
            for (var i = 0; i < rooms; i++)
            {
                var physical = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, _rig.Type, $"{reservation}-{i}");
                _rig.SeedPrice(Stay(reservation, Checkin, D.AddDays(-1).AddHours(14), 3, physical, guests: 0), D, 500_000m);
                Stay(reservation, Booked, D.AddHours(14), 2, guests: 0);
            }
            var counter = new ReservationSqlCounter();
            var detail = ReservationDetailFactory.Detail(_rig.Request(spy: counter));
            counter.Enabled = true;
            (await detail.GetTodayWork(reservation)).Data!.Items.Should().HaveCount(4);
            return counter.Commands.Count;
        }

        var few = await CountAsync("BK-2026-00001", 1);
        (await CountAsync("BK-2026-00002", 12)).Should().Be(few);
    }

    /// <summary>Số dư cả đơn đọc MỘT lần, kể cả khi đơn vừa có phòng quá hạn vừa có phòng đến hạn trả.</summary>
    [Fact]
    public async Task SoTruyVan_VuaQuaHanVuaDenHan_KhongDocSoDuHaiLan()
    {
        async Task<int> CountAsync(int reservation, int kinds)
        {
            var counter = new ReservationSqlCounter();
            var detail = ReservationDetailFactory.Detail(_rig.Request(spy: counter));
            counter.Enabled = true;
            (await detail.GetTodayWork(reservation)).Data!.Items.Should().HaveCount(kinds);
            return counter.Commands.Count;
        }

        var (overdue, _) = Order("BK-2026-00001", Checkin, D.AddDays(-3).AddHours(14), 2);
        var (both, _) = Order("BK-2026-00002", Checkin, D.AddDays(-3).AddHours(14), 2);
        Stay(both, Checkin, D.AddDays(-1).AddHours(14), 1);

        (await CountAsync(both, 2)).Should().Be(await CountAsync(overdue, 1));
    }
}
