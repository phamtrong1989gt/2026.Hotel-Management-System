using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.Service;

/// <summary>Gán dịch vụ cấu hình (R-02-12-1…20): bảy dòng cố định (DEPOSIT thêm cuối 2026-12-03, luật dịch vụ riêng R-02-12-20), điều kiện dịch vụ đủ điều kiện (R-02-12-4…8), Đổi giải phóng dịch vụ cũ, chọn lại chính dịch vụ ⇒ không đổi, Bỏ gán, <c>hotelId</c> chỉ là lựa chọn (A-88 ⇒ 403).</summary>
public sealed class HotelServiceBindingTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _roomType;

    public HotelServiceBindingTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _roomType = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
    }

    public void Dispose() => _rig.Dispose();

    private ServiceRequest Request(int dept = ServiceServiceRig.Dept1) => _rig.Request(dept);

    /// <summary>Lệnh Gán / Đổi; <paramref name="expected"/> = dịch vụ giao diện ĐANG THẤY ở dòng (null = «Chưa gán» — A-142, decisions #5).</summary>
    private static SaveHotelServiceBindingCommand Bind(string code, int serviceId, int? hotelId = null, int? expected = null) => new() { BindingCode = code, ServiceId = serviceId, HotelId = hotelId, ExpectedServiceId = expected };

    /// <summary>Tham số Bỏ gán: dịch vụ đang thấy ở dòng + khách sạn (lựa chọn).</summary>
    private static DeleteHotelServiceBindingCommand Unbind(int? expected, int? hotelId = null) => new() { ExpectedServiceId = expected, HotelId = hotelId };

    [Fact]
    public async Task Bang_LuonBayDongCoDinhTheoThuTu_DongChuaGanTrong()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomHour, service);

        var board = (await Request().Binding.GetBindings(new())).Data!;

        board.Select(r => r.BindingCode).Should().Equal("ROOM_DAY", "ROOM_HOUR", "EAL_IN", "EAL_OUT", "CANCEL_FEE", "COMPENSATION", "DEPOSIT");   // mã mới chỉ thêm CUỐI (CR-02)
        board.Select(r => r.IsAssigned).Should().Equal(false, true, false, false, false, false, false);
        var row = board[1];
        (row.ServiceId, row.ServiceCode, row.Price, row.TaxRate, row.ServiceCharge, row.IsNET).Should().Be((service, "TP", 100000m, 10m, 5m, true));
    }

    [Fact]
    public async Task Gan_ThanhCong_GhiDongVaNhatKy_ChonLaiChinNoKhongDoiGi()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);

        var first = await Request().Binding.SaveBinding(Bind("ROOM_DAY", service));
        _rig.Execute("DELETE FROM \"Log\"");
        var again = await Request().Binding.SaveBinding(Bind("ROOM_DAY", service, expected: service));

        first.Status.Should().BeTrue(first.Message);
        again.Status.Should().BeTrue();
        _rig.Rows("SELECT HotelId, BindingCode, ServiceId, CreatedUser, IFNULL(UpdatedUser, '') FROM \"HotelServiceBinding\"").Should().Equal($"1|ROOM_DAY|{service}|7|");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0, "chọn lại chính dịch vụ đang gán ⇒ không đổi gì, không nhật ký");
    }

    [Fact]
    public async Task Doi_GiaiPhongDichVuCu_DienUpdated_NhatKyMotDong()
    {
        var oldService = _rig.SeedService(1, _roomType, "CU", _unit);
        var newService = _rig.SeedService(1, _roomType, "MOI", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, oldService);

        var response = await Request().Binding.SaveBinding(Bind("ROOM_DAY", newService, expected: oldService));
        var reuse = await Request().Binding.SaveBinding(Bind("ROOM_HOUR", oldService));   // dịch vụ cũ đã được giải phóng ⇒ gán cho mã khác được

        response.Status.Should().BeTrue(response.Message);
        reuse.Status.Should().BeTrue(reuse.Message);
        _rig.Rows("SELECT BindingCode, ServiceId, IFNULL(UpdatedUser, '') FROM \"HotelServiceBinding\" ORDER BY BindingCode").Should().Equal($"ROOM_DAY|{newService}|7", $"ROOM_HOUR|{oldService}|");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Đổi dịch vụ ROOM_DAY: ''CU'' → ''MOI'''").Should().Be(1);
    }

    [Fact]
    public async Task DichVuKhongDuDieuKien_BiTuChoiVoiDungCauNoi_KhongGhi()
    {
        var notRoom = _rig.SeedType(1, "MINIBAR", 0, requireRoom: false);
        var payment = _rig.SeedType(1, "TIEN", 1, paymentKind: 0);
        var inactiveType = _rig.SeedType(1, "CU", 0, requireRoom: true, active: false);
        var ok = _rig.SeedService(1, _roomType, "OK", _unit);
        var notRoomService = _rig.SeedService(1, notRoom, "KHONG_PHONG", _unit);
        var paymentService = _rig.SeedService(1, payment, "THANH_TOAN", null, isNet: false);
        var stopped = _rig.SeedService(1, _roomType, "NGUNG", _unit, active: false);
        var items = _rig.SeedService(1, _roomType, "SAN_PHAM", _unit, billType: 1);
        var discount = _rig.SeedService(1, _roomType, "GIAM_GIA", _unit, isDiscount: true);
        var noNet = _rig.SeedService(1, _roomType, "KHONG_NET", _unit, isNet: false);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomHour, ok);
        const string notEligible = "Dịch vụ phải thuộc khách sạn này, thuộc loại dịch vụ Revenue và loại đó phải có yêu cầu gắn phòng";

        async Task<string> MessageOf(string code, int id) => (await Request().Binding.SaveBinding(Bind(code, id))).Message;

        (await MessageOf("ROOM_DAY", notRoomService)).Should().Be(notEligible);
        (await MessageOf("ROOM_DAY", paymentService)).Should().Be(notEligible);
        (await MessageOf("ROOM_DAY", stopped)).Should().Be(notEligible);
        (await MessageOf("ROOM_DAY", items)).Should().Be("Dịch vụ gắn sản phẩm không gán được cho cấu hình ROOM_DAY");
        (await MessageOf("EAL_IN", discount)).Should().Be("Dịch vụ giảm giá toàn đơn không gán được cho cấu hình EAL_IN");
        (await MessageOf("CANCEL_FEE", noNet)).Should().Be("Dịch vụ gán cho CANCEL_FEE hoặc COMPENSATION phải bật IsNET để số tiền nhập bằng tổng tiền");
        (await MessageOf("COMPENSATION", noNet)).Should().Contain("IsNET");
        (await MessageOf("ROOM_DAY", ok)).Should().Be("Dịch vụ đang được gán cho cấu hình ROOM_HOUR");
        (await Request().Binding.SaveBinding(Bind("ROOM_DAY", noNet))).Status.Should().BeTrue("ROOM_DAY không đòi IsNET");
        inactiveType.Should().BeGreaterThan(0);

        _rig.Count("SELECT COUNT(*) FROM \"HotelServiceBinding\"").Should().Be(2, "chỉ ROOM_HOUR (có sẵn) và ROOM_DAY ← KHONG_NET");
    }

    /// <summary>R-02-12-20 (dev chốt 2026-12-03): DEPOSIT nhận dịch vụ loại Payment + PaymentKind Deposit đang Sử dụng; từ chối Revenue, Payment thường, loại / dịch vụ Ngừng; sáu mã cũ KHÔNG nhận dịch vụ đặt cọc (luật cũ không nới).</summary>
    [Fact]
    public async Task Deposit_ChiNhanDichVuDatCoc_SauMaCuKhongDoiLuat()
    {
        var depositType = _rig.SeedType(1, "COC", 1, paymentKind: 1);
        var payType = _rig.SeedType(1, "TT", 1, paymentKind: 0);
        var stoppedDepositType = _rig.SeedType(1, "COC_NG", 1, paymentKind: 1, active: false);
        var deposit = _rig.SeedService(1, depositType, "A_COC", null, isNet: false);
        var otherDeposit = _rig.SeedService(1, depositType, "B_COC", null, isNet: false);
        var payment = _rig.SeedService(1, payType, "C_TT", null, isNet: false);
        var revenue = _rig.SeedService(1, _roomType, "D_PHONG", _unit);
        var stopped = _rig.SeedService(1, depositType, "E_NG", null, isNet: false, active: false);
        var stoppedType = _rig.SeedService(1, stoppedDepositType, "F_LOAI_NG", null, isNet: false);
        const string notEligibleDeposit = "Dịch vụ phải thuộc khách sạn này, đang sử dụng và thuộc loại dịch vụ Payment có loại thanh toán Đặt cọc";
        const string notEligible = "Dịch vụ phải thuộc khách sạn này, thuộc loại dịch vụ Revenue và loại đó phải có yêu cầu gắn phòng";

        async Task<string> MessageOf(string code, int id) => (await Request().Binding.SaveBinding(Bind(code, id))).Message;

        (await MessageOf("DEPOSIT", revenue)).Should().Be(notEligibleDeposit);
        (await MessageOf("DEPOSIT", payment)).Should().Be(notEligibleDeposit);
        (await MessageOf("DEPOSIT", stopped)).Should().Be(notEligibleDeposit);
        (await MessageOf("DEPOSIT", stoppedType)).Should().Be(notEligibleDeposit);
        (await MessageOf("ROOM_DAY", deposit)).Should().Be(notEligible, "sáu mã cũ giữ R-02-12-4 — không nhận dịch vụ đặt cọc");
        (await MessageOf("CANCEL_FEE", deposit)).Should().Be(notEligible);
        var forDeposit = (await Request().Binding.SearchEligibleServices(new HotelServiceBindingServiceLookupCommand { BindingCode = "DEPOSIT" })).Data!;
        var forRoomDay = (await Request().Binding.SearchEligibleServices(new HotelServiceBindingServiceLookupCommand { BindingCode = "ROOM_DAY" })).Data!;
        var saved = await Request().Binding.SaveBinding(Bind("DEPOSIT", deposit));

        forDeposit.Select(s => s.Code).Should().Equal("A_COC", "B_COC");
        forRoomDay.Select(s => s.Code).Should().Equal("D_PHONG");
        saved.Status.Should().BeTrue(saved.Message);
        _rig.Rows("SELECT BindingCode, ServiceId FROM \"HotelServiceBinding\"").Should().Equal($"DEPOSIT|{deposit}");
        otherDeposit.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task MaNgoaiSauMa_VaThieuDichVu_BiTuChoi()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);

        var badCode = await Request().Binding.SaveBinding(Bind("ROOM_NIGHT", service));
        var noService = await Request().Binding.SaveBinding(new SaveHotelServiceBindingCommand { BindingCode = "ROOM_DAY" });

        (badCode.Status, badCode.Field).Should().Be((false, "BindingCode"));
        (noService.Status, noService.Field, noService.Message).Should().Be((false, "ServiceId", "Dịch vụ không được để trống"));
        _rig.Count("SELECT COUNT(*) FROM \"HotelServiceBinding\"").Should().Be(0);
    }

    [Fact]
    public async Task BoGan_XoaDong_DichVuNguyenVen_LanHaiNotFound()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, service);

        var first = await Request().Binding.DeleteBinding("ROOM_DAY", Unbind(service));
        var second = await Request().Binding.DeleteBinding("ROOM_DAY", Unbind(service));

        first.Status.Should().BeTrue(first.Message);
        first.Data!.IsAssigned.Should().BeFalse("dòng trở về «Chưa gán»");
        (second.Status, second.Message).Should().Be((false, "Dữ liệu không tồn tại"));
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(1, "bỏ gán không đụng dịch vụ");
    }

    [Fact]
    public async Task HotelIdLaLuaChon_NgoaiTapDuocPhep_403_KhongGhi_DichVuKhachSanKhac_403()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);
        var typeB = _rig.SeedType(2, "PHONG", 0, requireRoom: true);
        var serviceB = _rig.SeedService(2, typeB, "TP_B", _unit);

        var foreignHotel = Request();
        (await foreignHotel.Binding.SaveBinding(Bind("ROOM_DAY", service, hotelId: 2))).Status.Should().BeFalse();
        foreignHotel.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("hotelId ngoài tập được phép ⇒ 403 (A-88)");

        var foreignBoard = Request();
        (await foreignBoard.Binding.GetBindings(new HotelServiceBindingBoardCommand { HotelId = 2 })).Data.Should().BeNull();
        foreignBoard.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var foreignDelete = Request();
        (await foreignDelete.Binding.DeleteBinding("ROOM_DAY", Unbind(service, hotelId: 2))).Status.Should().BeFalse();
        foreignDelete.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var foreignService = Request();
        (await foreignService.Binding.SaveBinding(Bind("ROOM_DAY", serviceB))).Status.Should().BeFalse();
        foreignService.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("dịch vụ của khách sạn khác ⇒ 403 (RequireSameHotelAsync)");

        var own = await Request().Binding.SaveBinding(Bind("ROOM_DAY", service, hotelId: 1));
        own.Status.Should().BeTrue("hotelId = khách sạn của vai trò vẫn hợp lệ");
        _rig.Count("SELECT COUNT(*) FROM \"HotelServiceBinding\"").Should().Be(1);
    }

    [Fact]
    public async Task SearchEligibleServices_HotelIdNgoaiTapDuocPhep_403_KhongTraDichVu()
    {
        _rig.SeedService(1, _roomType, "TP", _unit);
        var typeB = _rig.SeedType(2, "PHONG", 0, requireRoom: true);
        _rig.SeedService(2, typeB, "TP_B", _unit);

        var foreign = Request();
        var response = await foreign.Binding.SearchEligibleServices(new HotelServiceBindingServiceLookupCommand { BindingCode = "ROOM_DAY", HotelId = 2 });
        var own = await Request().Binding.SearchEligibleServices(new HotelServiceBindingServiceLookupCommand { BindingCode = "ROOM_DAY", HotelId = 1 });

        response.Status.Should().BeFalse();
        response.Data.Should().BeNull("không trả dịch vụ của khách sạn khác");
        foreign.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("hotelId ngoài tập được phép ⇒ 403 (A-88)");
        own.Data!.Select(s => s.Code).Should().Equal("TP");
    }

    [Fact]
    public async Task Doi_HangBiBoGanXenGiua_TraDuLieuKhongTonTai_KhongLoiHeThong()
    {
        var oldService = _rig.SeedService(1, _roomType, "CU", _unit);
        var newService = _rig.SeedService(1, _roomType, "MOI", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, oldService);
        // Giữa «đã nạp dòng gán» và «lưu» người khác bỏ gán dòng đó (hook chạy ở lần đầu dịch vụ đọc UserId = điền UpdatedUser).
        var request = _rig.Request(ServiceServiceRig.Dept1, onUserIdRead: () => _rig.Execute("DELETE FROM \"HotelServiceBinding\" WHERE BindingCode = 'ROOM_DAY'"));

        var response = await request.Binding.SaveBinding(Bind("ROOM_DAY", newService, expected: oldService));

        (response.Status, response.Message).Should().Be((false, "Dữ liệu không tồn tại"), request.Errors);
        // (Không đếm lại dòng: hook xoá cùng kết nối / cùng giao dịch SQLite nên bị rollback cùng giao dịch ghi — chỉ phản hồi + nhật ký lỗi là thứ kiểm được.)
        request.BindingLog.Entries.Should().NotContain(e => e.Level >= Microsoft.Extensions.Logging.LogLevel.Error, "đi nhánh «không còn», không phải lỗi hệ thống");
    }

    [Fact]
    public async Task BoGan_HangBiBoGanXenGiua_TraDuLieuKhongTonTai_KhongLoiHeThong()
    {
        var service = _rig.SeedService(1, _roomType, "TP", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, service);
        // Hook chạy ở lần đầu LogService đọc UserId = ngay trước khi lưu: người khác bỏ gán trước ⇒ DELETE chạm 0 dòng.
        var request = _rig.Request(ServiceServiceRig.Dept1, onUserIdRead: () => _rig.Execute("DELETE FROM \"HotelServiceBinding\" WHERE BindingCode = 'ROOM_DAY'"));

        var response = await request.Binding.DeleteBinding("ROOM_DAY", Unbind(service));

        (response.Status, response.Message).Should().Be((false, "Dữ liệu không tồn tại"), request.Errors);
    }

    [Fact]
    public async Task SearchHotels_ChiKhachSanCuaVaiTro_VaSearchEligible_LocDungDieuKien()
    {
        var plain = _rig.SeedService(1, _roomType, "A_THUONG", _unit, isNet: false);
        var net = _rig.SeedService(1, _roomType, "B_NET", _unit);
        var boundElsewhere = _rig.SeedService(1, _roomType, "C_DA_GAN", _unit);
        var boundHere = _rig.SeedService(1, _roomType, "D_MA_NAY", _unit);
        _rig.SeedService(1, _roomType, "E_GIAM_GIA", _unit, isDiscount: true);
        _rig.SeedService(1, _roomType, "F_SAN_PHAM", _unit, billType: 1);
        _rig.SeedService(1, _roomType, "G_NGUNG", _unit, active: false);
        _rig.SeedService(1, _rig.SeedType(1, "KHONG_PHONG", 0), "H_KHONG_PHONG", _unit);
        _rig.SeedService(2, _rig.SeedType(2, "PHONG", 0, requireRoom: true), "I_KHACH_SAN_KHAC", _unit);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomHour, boundElsewhere);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, boundHere);

        var hotels = (await Request().Binding.SearchHotels()).Data!;
        var forRoomDay = (await Request().Binding.SearchEligibleServices(new HotelServiceBindingServiceLookupCommand { BindingCode = "ROOM_DAY" })).Data!;
        var forCancelFee = (await Request().Binding.SearchEligibleServices(new HotelServiceBindingServiceLookupCommand { BindingCode = "CANCEL_FEE" })).Data!;
        var searched = (await Request().Binding.SearchEligibleServices(new HotelServiceBindingServiceLookupCommand { BindingCode = "ROOM_DAY", Key = "net" })).Data!;

        hotels.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.HotelServiceBindingHotelOptionDTO>(h => h.Id == 1 && h.Code == "KS01" && h.IsCurrent);
        forRoomDay.Select(s => s.Code).Should().Equal("A_THUONG", "B_NET", "D_MA_NAY");   // thấy dịch vụ đang gán cho CHÍNH mã này; không thấy dịch vụ gán mã khác / Discount / BillType 1 / ngừng / loại không gắn phòng / khách sạn khác
        forCancelFee.Select(s => s.Code).Should().Equal("B_NET");                          // CANCEL_FEE: chỉ IsNET, và D_MA_NAY đang giữ ROOM_DAY nên không hiện
        searched.Select(s => s.Code).Should().Equal("B_NET");
        plain.Should().BeGreaterThan(0);
        net.Should().BeGreaterThan(0);
    }
}
