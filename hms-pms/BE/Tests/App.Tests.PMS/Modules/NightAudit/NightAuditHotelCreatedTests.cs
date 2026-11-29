using System.Globalization;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.HotelScope;
using PmsDomain = App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Bên nhận EV-18 (F-11-01 R-11-01-1…11; ghi cho khách sạn MỚI qua H1b — rủi ro cao, BẮT BUỘC test hành vi): chạy <c>HotelService.CreateHotel</c> THẬT với bộ phát + bên nhận đăng ký thật — dòng <c>TimeSystem</c> ra đúng khách sạn mới trong CÙNG giao dịch,
/// bên nhận từ chối / lỗi ⇒ không còn gì; và đường ghi hẹp không dùng được ngoài giao dịch hay cho khách sạn có sẵn.
/// </summary>
public sealed class NightAuditHotelCreatedTests : IDisposable
{
    private readonly NightAuditRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static DateTime Today => NightAuditDateRules.ClockDate();

    private static string Row(int hotelId, DateTime date) => $"{hotelId}|{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} 00:00:00";

    private void AssertNoHotelData()
    {
        _rig.Rows("Hotel").Should().Be(0, "không tạo khách sạn");
        _rig.Rows("TaxAndServiceCharge").Should().Be(0, "không sao mức thuế phí");
        _rig.Rows("Warehouse").Should().Be(0, "không tạo kho");
        _rig.Rows("Log").Should().Be(0, "không còn nhật ký (cùng giao dịch)");
    }

    [Fact]
    public async Task KhachSanDauTien_NguCanhRong_TaoDungMotDongMangKhachSanMoi_NgayBatDau()
    {
        using var request = _rig.Request();

        var response = await request.CreateHotelAsync(startDate: Today.AddDays(-40));

        // Lùi 40 ngày là cảnh báo mềm của form (R-02-01-29) — bên nhận KHÔNG từ chối (R-11-01-8): xác nhận rồi mới ghi.
        response.Field.Should().Be("ConfirmWarnings");
        _rig.TimeSystemRows().Should().BeEmpty();

        var ok = await request.CreateHotelAsync(code: "KS02", departmentId: 22, startDate: Today.AddDays(-1));

        ok.Status.Should().BeTrue(ok.Message);
        _rig.TimeSystemRows().Should().Equal(Row(ok.Data!.Id, Today.AddDays(-1)));
        _rig.Rows("Log").Should().Be(1, "K22 không có nhật ký riêng (R-11-01-22): chỉ dòng CreateHotel");
    }

    [Fact]
    public async Task QuanTriDangOKhachSanKhac_DongMangKhachSanVuaTao_KhongPhaiKhachSanCuaVaiTro()
    {
        int first;
        using (var request = _rig.Request())
            first = (await request.CreateHotelAsync("KS01", 21)).Data!.Id;

        using var admin = _rig.Request(departmentId: 21, map: new() { [21] = first });
        var second = await admin.CreateHotelAsync("KS02", 22, Today.AddDays(1));   // đúng cận trên: chấp nhận (R-11-01-6)

        second.Status.Should().BeTrue(second.Message);
        _rig.TimeSystemRows().Should().Equal(Row(first, Today), Row(second.Data!.Id, Today.AddDays(1)));
        admin.HotelContext.Violation.Should().BeNull("đường ghi hẹp không phải vi phạm phạm vi");
    }

    [Fact]
    public async Task KhachSanDaCoDong_TuChoiDungCau_RollbackToanBo_DongCuGiuNguyen()
    {
        _rig.Execute("INSERT INTO \"TimeSystem\" (HotelId, Date) VALUES (1, '2020-01-01 00:00:00')");   // dòng có sẵn trùng Id khách sạn sắp cấp
        using var request = _rig.Request();

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Không tạo được khách sạn: khách sạn đã có ngày hệ thống", "R-11-01-10 — KHÔNG rơi vào câu trùng Mã / Tên của K77");
        AssertNoHotelData();
        _rig.TimeSystemRows().Should().Equal("1|2020-01-01 00:00:00");
    }

    [Fact]
    public async Task BenNhanLoiHaTang_RollbackToanBo()
    {
        _rig.Execute("DROP TABLE \"TimeSystem\"");
        using var request = _rig.Request();

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeFalse("bên nhận lỗi ⇒ K77 không thành công (R-11-01-4)");
        AssertNoHotelData();
    }

    [Fact]
    public async Task LoiSauBuocPhatSuKien_RollbackCaDongNgayHeThong_CungMotGiaoDich()
    {
        using var request = _rig.Request();
        request.Log.Fail = true;   // nhật ký chạy SAU bên nhận, trong cùng giao dịch

        var response = await request.CreateHotelAsync();

        response.Status.Should().BeFalse();
        AssertNoHotelData();
        _rig.TimeSystemRows().Should().BeEmpty("dòng ngày hệ thống nằm trong giao dịch K77");
    }

    [Theory]
    [InlineData(2, NightAuditDateRules.StartDateTooLateCode)]
    [InlineData(40, NightAuditDateRules.StartDateTooLateCode)]
    public async Task BenNhanKiemLaiCanTren_TuChoiKhiGoiThang(int daysAfterToday, string code)
    {
        using var request = _rig.Request();

        var thrown = await Record.ExceptionAsync(() => request.Handler.HandleAsync(new HotelCreatedEvent(1, Today.AddDays(daysAfterToday))));

        var rejection = thrown.Should().BeOfType<EventRejectedException>().Subject;
        rejection.Code.Should().Be(code);
        rejection.Message.Should().Be($"Không tạo được khách sạn: ngày hệ thống bắt đầu {Today.AddDays(daysAfterToday):dd'/'MM'/'yyyy} lớn hơn ngày hiện tại cộng một ngày {Today.AddDays(1):dd'/'MM'/'yyyy}.");
        _rig.TimeSystemRows().Should().BeEmpty();
    }

    [Fact]
    public async Task BenNhanKiemLaiThieuNgayVaCanDuoi()
    {
        using var request = _rig.Request();

        var missing = await Record.ExceptionAsync(() => request.Handler.HandleAsync(new HotelCreatedEvent(1, default)));
        var early = await Record.ExceptionAsync(() => request.Handler.HandleAsync(new HotelCreatedEvent(1, new DateTime(1999, 12, 31, 23, 59, 0))));

        missing.Should().BeOfType<EventRejectedException>().Which.Message.Should().Be("Không tạo được khách sạn: thiếu ngày hệ thống bắt đầu hoặc ngày không hợp lệ");
        early.Should().BeOfType<EventRejectedException>().Which.Message.Should().Be("Không tạo được khách sạn: ngày hệ thống bắt đầu 31/12/1999 trước 2000-01-01.");
        _rig.TimeSystemRows().Should().BeEmpty();
    }

    [Theory]
    [InlineData("2000-01-01T00:00:00", DateTimeKind.Unspecified, "2000-01-01")]   // đúng cận dưới (R-11-01-7)
    [InlineData("2020-03-04T23:59:59", DateTimeKind.Unspecified, "2020-03-04")]   // không múi giờ = đã là UTC+7, bỏ phần giờ
    [InlineData("2020-03-04T17:00:00", DateTimeKind.Utc, "2020-03-05")]           // UTC 17:00 = 00:00 hôm sau ở Việt Nam (R-11-01-9)
    [InlineData("1999-12-31T18:00:00", DateTimeKind.Utc, "2000-01-01")]           // hai cận kiểm trên ngày SAU khi đổi múi giờ
    public async Task BenNhanChuanHoaNgay_RoiGhiTrongGiaoDichCuaNoiPhat(string value, DateTimeKind kind, string expected)
    {
        using var request = _rig.Request();
        var date = DateTime.SpecifyKind(DateTime.Parse(value, CultureInfo.InvariantCulture), kind);

        await request.Transaction.ExecuteInTransactionAsync(async () =>
        {
            var hotel = new PmsDomain.Hotel { Code = "KS01", Name = "Khach san 01", TaxCode = "0312345678", DepartmentMappingId = 21, Status = true };
            await request.Hotels.AddAsync(hotel);
            await request.Hotels.SaveChangesAsync();
            await request.Handler.HandleAsync(new HotelCreatedEvent(hotel.Id, date));
        });

        _rig.TimeSystemRows().Should().Equal($"1|{expected} 00:00:00");
    }

    [Theory]
    [InlineData(16, "2020-03-04")]   // 16:30 UTC = 23:30 cùng ngày ở Việt Nam
    [InlineData(17, "2020-03-05")]   // 17:30 UTC = 00:30 hôm sau ở Việt Nam
    public async Task BenNhanNhanGioMayChu_Local_DoiVeUtcRoiCongBayGio(int utcHour, string expected)
    {
        using var request = _rig.Request();
        var local = new DateTime(2020, 3, 4, utcHour, 30, 0, DateTimeKind.Utc).ToLocalTime();   // cùng MỘT thời điểm, mang Kind = Local theo múi giờ máy chạy test (R-11-01-9)
        local.Kind.Should().Be(DateTimeKind.Local);

        await request.Transaction.ExecuteInTransactionAsync(async () =>
        {
            var hotel = new PmsDomain.Hotel { Code = "KS01", Name = "Khach san 01", TaxCode = "0312345678", DepartmentMappingId = 21, Status = true };
            await request.Hotels.AddAsync(hotel);
            await request.Hotels.SaveChangesAsync();
            await request.Handler.HandleAsync(new HotelCreatedEvent(hotel.Id, local));
        });

        _rig.TimeSystemRows().Should().Equal($"1|{expected} 00:00:00");
    }

    [Fact]
    public async Task NgoaiGiaoDich_KhongGhiDuoc()
    {
        using (var seed = _rig.Request())
            (await seed.CreateHotelAsync()).Status.Should().BeTrue();
        _rig.Execute("DELETE FROM \"TimeSystem\"");
        using var request = _rig.Request();

        var thrown = await Record.ExceptionAsync(() => request.Handler.HandleAsync(new HotelCreatedEvent(1, Today)));

        thrown.Should().BeOfType<InvalidOperationException>().Which.Message.Should().Contain("giao dịch");
        _rig.TimeSystemRows().Should().BeEmpty();
    }

    [Fact]
    public async Task KhachSanCoSan_KhongPhaiVuaTaoTrongGiaoDich_BiChan403_KhongGhi()
    {
        using (var seed = _rig.Request())
            (await seed.CreateHotelAsync()).Status.Should().BeTrue();
        _rig.Execute("DELETE FROM \"TimeSystem\"");
        using var request = _rig.Request();

        var thrown = await Record.ExceptionAsync(() => request.Transaction.ExecuteInTransactionAsync(() => request.Handler.HandleAsync(new HotelCreatedEvent(1, Today))));

        thrown.Should().BeOfType<HotelAccessDeniedException>("phát lại sự kiện cho khách sạn cũ KHÔNG ghi chéo khách sạn được (không nạp bù — dev chốt 3)");
        _rig.TimeSystemRows().Should().BeEmpty();
    }

    [Fact]
    public void GateH1b_VanBatNguoiGoiThuBaCuaDuongGhiHep()
    {
        var offenders = HotelScopeArchitectureTests.FindNewHotelWriteMisuse(
        [
            ("Application/NightAuditHotelCreatedHandler.cs", "await _r.AddForNewHotelAsync(h, e);"),
            ("Application/NightAuditService.cs", "await _r.AddForNewHotelAsync(h, e);"),
        ]);

        offenders.Should().ContainSingle().Which.Should().StartWith("Application/NightAuditService.cs:1 gọi AddForNewHotelAsync");
    }
}
