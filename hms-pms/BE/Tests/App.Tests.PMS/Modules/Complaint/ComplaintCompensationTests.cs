using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Folio;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Hành vi K55 «Ghi đền bù từ khiếu nại» QUA Folio (F-13-02 R-13-02-3…19; A-116 DEV CHỐT 2 / 8; lessons #29: mỗi nhánh tiền một test): số dư bill giảm đúng, trần số khách còn nợ, đơn đã hết phòng Giữ chỗ / Đang ở, Folio đóng sổ,
/// CF-29 KHÔNG chặn, ERR-DAY / ERR-INPUT / ERR-BUSY không lưu, ERR-STATE sau khi Folio đã ghi ⇒ hoàn lại cả dòng sổ cái, thứ tự khoá TimeSystem → Reservation → Complaint.
/// </summary>
public sealed class ComplaintCompensationTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GhiDenBu_QuaFolio_GiaoDichAm_SoDuBillGiam_GanVaoKhieuNai_ThuTuKhoa()
    {
        var (id, stamp) = await _rig.CreateAsync("k0");
        var request = _rig.Request();

        var response = await request.Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 200_000m, "k1"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var tx = response.Data.TransactionId!.Value;
        _rig.Base.Rows($"SELECT HotelId, ReservationId, BindingCode, CAST(Price AS REAL), CAST(Quantity AS REAL), CAST(Total AS REAL), Note, PostMode, Page FROM \"Transaction\" WHERE Id = {tx}")
            .Should().Equal($"1|{_rig.Reservation}|COMPENSATION|200000|-1|-200000|Phòng ồn, giảm giá|0|1");
        response.Data.BillBalance.Should().Be(ComplaintRig.Owed - 200_000m);
        (await _rig.Folio.Request().BalanceView.GetBillsAsync(new App.Modules.PMS.Application.FolioBillQuery([_rig.Reservation])))
            .Items.Single(x => x.FolioReservationRoomId == _rig.ReservationRoom && x.Page == 1).Balance.Should().Be(300_000m);
        (await _rig.StateAsync(id)).Transaction.Should().Be(tx);
        _rig.Requests("OK").Should().Be(2, "một dòng của Ghi + một dòng của Đền bù — Folio KHÔNG lưu riêng");
        request.Journal.Where(x => !x.StartsWith("shift")).Should().Equal(
            request.Journal.First(x => x.StartsWith("time:")), $"reservation:{_rig.Reservation}:X:tx=True", $"complaint:{id}:tx=True");
        _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id").Should().Contain(x => x.StartsWith("CompensateComplaint")).And.Contain($"TransactionId: trống → {tx}");
    }

    [Fact]
    public async Task GhiDenBu_GuiLaiCungRequestId_ErrDup_MotDongSoCai()
    {
        var (id, stamp) = await _rig.CreateAsync("dd0");
        var first = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 40_000m, "dd1"));
        first.Status.Should().BeTrue(first.Message);

        // Mất phản hồi rồi bấm lại: CÙNG RequestId, mốc cũ (giao diện chưa nạp lại) — phải trả kết quả lần đầu, KHÔNG ghi dòng sổ cái thứ hai (R-13-02-17).
        var again = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 40_000m, "dd1"));

        again.Status.Should().BeTrue(again.Message);
        again.Data.IsDuplicate.Should().BeTrue();
        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Data.TransactionId.Should().Be(first.Data.TransactionId);
        _rig.CompensationRows().Should().Be(1, "gửi lại cùng mã KHÔNG ghi lần hai");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'dd1'").Should().Be(1);
    }

    [Fact]
    public async Task GhiDenBu_VuotSoKhachConNo_CompensationCap_KhongGhi()
    {
        var (id, stamp) = await _rig.CreateAsync("c0");
        var response = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, ComplaintRig.Owed + 1, "c1"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("COMPENSATION_CAP");
        response.Message.Should().Be("Đền bù vượt số khách còn nợ 500,000; phần vượt xử lý ngoài hệ thống");
        _rig.CompensationRows().Should().Be(0);
        (await _rig.StateAsync(id)).Transaction.Should().BeNull();
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'c1'").Should().Be(0, "từ chối khác ERR-STATE không lưu");

        var exact = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, ComplaintRig.Owed, "c2"));
        exact.Status.Should().BeTrue("bằng số khách còn nợ thì được");
        exact.Data.BillBalance.Should().Be(0m);
    }

    [Fact]
    public async Task GhiDenBu_SoTienKhongNguyen_KhongDuong_LyDoTrong_TuChoiTruocKhoa()
    {
        var (id, stamp) = await _rig.CreateAsync("v0");
        var request = _rig.Request();
        var fraction = await request.Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 1000.5m, "v1"));
        fraction.Field.Should().Be("Amount");
        var zero = await request.Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 0m, "v2"));
        zero.Field.Should().Be("Amount");
        var noReason = _rig.Compensate(id, EComplaintStatus.Open, stamp, 1000m, "v3");
        noReason.Reason = "  ";
        (await request.Service.Compensate(noReason)).Field.Should().Be("Reason");
        request.Journal.Should().BeEmpty("kiểm hình dạng TRƯỚC mọi khoá");
        _rig.CompensationRows().Should().Be(0);
    }

    [Fact]
    public async Task GhiDenBu_CF29Bat_VanGhiDuoc()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET CompensationRequiresComplaint = 1 WHERE Id = 1");
        var (id, stamp) = await _rig.CreateAsync("cf0");
        var response = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "cf1"));
        response.Status.Should().BeTrue("R-13-02-29: đường từ khiếu nại KHÔNG đọc CF-29 — " + response.Message);
    }

    [Fact]
    public async Task GhiDenBu_DonHetPhongGiuChoDangO_ErrState_LuuRequestId_KhongGhi()
    {
        var (id, stamp) = await _rig.CreateAsync("e0");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4 WHERE ReservationId = {_rig.Reservation}");
        var response = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "e1"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        response.Message.Should().StartWith("Đơn không còn phòng đang giữ chỗ hoặc đang ở");
        _rig.Base.Rows("SELECT ResultCode, ReasonCode FROM \"CommandRequest\" WHERE RequestId = 'e1'").Should().Equal("ERR-STATE|RESERVATION_ENDED");
        _rig.CompensationRows().Should().Be(0);
    }

    [Fact]
    public async Task GhiDenBu_ChuaGanDichVu_BindingMissing()
    {
        _rig.Base.Execute("DELETE FROM \"HotelServiceBinding\" WHERE BindingCode = 'COMPENSATION'");
        var (id, stamp) = await _rig.CreateAsync("b0");
        var response = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "b1"));
        response.Data.ResultCode.Should().Be("BINDING_MISSING");
        response.Message.Should().Be("Khách sạn chưa cấu hình dịch vụ đền bù");
        _rig.CompensationRows().Should().Be(0);
    }

    [Fact]
    public async Task GhiDenBu_NgayMongDoiLech_ErrDay_ThieuNgay_ErrInput_KhoaQuaHan_ErrBusy_KhongLuu()
    {
        var (id, stamp) = await _rig.CreateAsync("d0");
        var day = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "d1", expectedDate: FolioRig.Today.AddDays(-1)));
        day.Data.ResultCode.Should().Be("ERR-DAY");

        var noDate = _rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "d2");
        noDate.ExpectedDate = null;
        (await _rig.Request().Service.Compensate(noDate)).Data.ResultCode.Should().Be("ERR-INPUT");

        var busy = _rig.Request();
        busy.Folio.Locks.TimeoutOnSystemDate = true;
        (await busy.Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "d3"))).Data.ResultCode.Should().Be("ERR-BUSY");

        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId IN ('d1','d2','d3')").Should().Be(0);
        _rig.CompensationRows().Should().Be(0);
        var retry = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "d1"));
        retry.Status.Should().BeTrue("ERR-DAY không lưu nên bấm lại cùng RequestId vẫn chạy — " + retry.Message);
    }

    [Fact]
    public async Task GhiDenBu_KhieuNaiDoiSauKhiFolioDaGhi_ErrState_HoanLaiCaDongSoCai()
    {
        var (id, stamp) = await _rig.CreateAsync("r0");
        var request = _rig.Request();
        request.Lock.BeforeLock = () => request.Folio.Db.Database.ExecuteSqlRawAsync("UPDATE \"Complaint\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {0}", id);

        var response = await request.Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 50_000m, "r1"));

        response.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.CompensationRows().Should().Be(0, "R-13-02-18: lệch ở bước gắn ⇒ huỷ cả dòng sổ cái");
        _rig.Base.Rows("SELECT ResultCode FROM \"CommandRequest\" WHERE RequestId = 'r1'").Should().Equal("ERR-STATE");
        (await _rig.StateAsync(id)).Transaction.Should().BeNull();
    }

    [Fact]
    public async Task GhiDenBu_DaCoDenBuHieuLuc_Chan_DaHuy_ChoGhiLai()
    {
        var (id, stamp) = await _rig.CreateAsync("h0");
        var first = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "h1"));
        var again = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, first.Data.UpdatedDate!.Value, 10_000m, "h2", expectedTransaction: first.Data.TransactionId));
        again.Data.ResultCode.Should().Be("COMPENSATION_EXISTS");

        // Huỷ giao dịch ở Folio (trang 100 + dòng đảo dấu) ⇒ khiếu nại coi như chưa có đền bù hiệu lực (R-13-02-20).
        var tx = first.Data.TransactionId!.Value;
        _rig.Base.Execute($"UPDATE \"Transaction\" SET Page = 100 WHERE Id = {tx}");
        _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, 10_000m, page: 100, referentId: tx, referentType: 1);
        var replaced = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, first.Data.UpdatedDate!.Value, 10_000m, "h3", expectedTransaction: tx));
        replaced.Status.Should().BeTrue(replaced.Message);
        replaced.Data.TransactionId.Should().NotBe(tx);
    }

    [Fact]
    public async Task GhiDenBu_KhieuNaiDaXong_ComplaintClosed()
    {
        var (id, stamp) = await _rig.CreateAsync("z0");
        var resolved = await _rig.Request().Service.Resolve(new() { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, ResolvedNote = "Xong", RequestId = "z1" });
        var response = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Resolved, resolved.Data.UpdatedDate!.Value, 10_000m, "z2"));
        response.Data.ResultCode.Should().Be("COMPLAINT_CLOSED");
        response.Message.Should().Be("Khiếu nại đã xử lý xong, hãy mở lại khiếu nại trước khi ghi đền bù");
        _rig.CompensationRows().Should().Be(0);
    }

    [Fact]
    public async Task NguCanhDenBu_MacDinhPhongFolioTrang_VaMaChan()
    {
        var (id, _) = await _rig.CreateAsync("g0", reservationRoom: _rig.ReservationRoom);
        var context = await _rig.Request().Service.GetCompensationContext(id);

        context.Status.Should().BeTrue(context.Message);
        context.Data.BlockCode.Should().BeNull();
        context.Data.ServiceConfigured.Should().BeTrue();
        context.Data.DefaultUseReservationRoomId.Should().Be(_rig.ReservationRoom);
        context.Data.DefaultFolioReservationRoomId.Should().Be(_rig.ReservationRoom);
        context.Data.DefaultPage.Should().Be(1);
        context.Data.Bills.Should().ContainSingle(x => x.FolioReservationRoomId == _rig.ReservationRoom && x.Page == 1 && x.Balance == ComplaintRig.Owed);
        context.Data.SystemDate.Should().Be(FolioRig.Today);

        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4 WHERE ReservationId = {_rig.Reservation}");
        (await _rig.Request().Service.GetCompensationContext(id)).Data.BlockCode.Should().Be("RESERVATION_ENDED");
    }
}
