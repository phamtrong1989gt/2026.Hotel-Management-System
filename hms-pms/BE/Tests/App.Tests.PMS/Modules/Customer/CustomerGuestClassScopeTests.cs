using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Hạng khách THEO KHÁCH SẠN ở module Khách hàng (A-97, R-03-03-16/63): lưu chỉ nhận hạng CÙNG khách sạn ở mọi đường ghi; ô chọn / tên hiển thị lấy theo khách sạn đang xem (đọc chéo chỉ đọc);
/// Nhập Excel khớp Mã / Tên TRONG khách sạn đang mở. Hai khách sạn có cùng Mã / Tên «VIP» với Id khác nhau.
/// </summary>
public sealed class CustomerGuestClassScopeTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Theory]
    [InlineData(CustomerServiceRig.VipOfHotel2)]
    [InlineData(CustomerServiceRig.OnlyHotel2)]
    public async Task HangCuaKhachSanKhac_403_KhongGhi_OMoiDuongGhi(int foreignClass)
    {
        var own = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot"));

        var create = _rig.Request(CustomerServiceRig.Dept1);
        var command = CustomerServiceRig.NewCustomer("Gan Nham");
        command.GuestClassId = foreignClass;
        (await create.Service.CreateCustomer(command)).Status.Should().BeFalse();
        create.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("hạng của khách sạn khác ⇒ 403");

        var edit = _rig.Request(CustomerServiceRig.Dept1);
        (await edit.Service.Edit(new EditCustomerCommand { Id = own, FullName = "Khach Mot", Sex = App.Modules.PMS.Domain.ESex.Male, NationalityId = 1, GuestClassId = foreignClass, ExpectedUpdatedDate = _rig.Stamp(own) })).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa sang hạng của khách sạn khác ⇒ 403");

        var cmd = _rig.Request(CustomerServiceRig.Dept1);
        var found = await cmd.Commands.FindOrCreateAsync(new FindOrCreateCustomerCommand
        {
            HotelId = 1, RequestId = "gc-1", Mode = ECustomerCommandMode.Apply, FullName = "Lenh", Sex = App.Modules.PMS.Domain.ESex.Male, NationalityId = 1, GuestClassId = foreignClass,
        });
        found.Status.Should().BeFalse();
        cmd.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("CMD-04 không nhận hạng của khách sạn khác");

        _rig.Rows("SELECT FullName, IFNULL(GuestClassId, '') FROM \"Customer\"").Should().Equal(["Khach Mot|"], "không đường nào ghi");
    }

    /// <summary>Hồ sơ đang trỏ hạng của khách sạn khác (dữ liệu lệch) — Sửa mà GIỮ NGUYÊN giá trị đó vẫn bị từ chối: luật cùng khách sạn áp ở mọi đường ghi, không chỉ khi đổi.</summary>
    [Fact]
    public async Task GiuNguyenHangCuaKhachSanKhac_KhiSua_VanBiTuChoi_HangDaNgungCuaMinhVanLuuDuoc()
    {
        var own = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot"));
        EditCustomerCommand Edit(string name, int guestClassId) => new() { Id = own, FullName = name, Sex = App.Modules.PMS.Domain.ESex.Male, NationalityId = 1, GuestClassId = guestClassId };

        Assign(own, CustomerServiceRig.VipOfHotel2);
        var bad = _rig.Request(CustomerServiceRig.Dept1);
        var stored = Stamp(own);
        var command = Edit("Doi ten", CustomerServiceRig.VipOfHotel2);
        command.ExpectedUpdatedDate = stored;
        (await bad.Service.Edit(command)).Status.Should().BeFalse();
        bad.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        Assign(own, CustomerServiceRig.RetiredClass);
        var keep = _rig.Request(CustomerServiceRig.Dept1);
        command = Edit("Doi ten", CustomerServiceRig.RetiredClass);
        command.ExpectedUpdatedDate = Stamp(own);
        var saved = await keep.Service.Edit(command);
        saved.Status.Should().BeTrue(saved.Message + keep.Errors);
        _rig.Rows("SELECT FullName, GuestClassId FROM \"Customer\"").Should().Equal($"Doi ten|{CustomerServiceRig.RetiredClass}");

        void Assign(int customerId, int guestClassId) => _rig.Rows($"UPDATE \"Customer\" SET GuestClassId = {guestClassId} WHERE Id = {customerId}");
        DateTime? Stamp(int customerId) => _rig.Stamp(customerId);   // UpdatedDate ?? CreatedDate (CatalogEditStamp — A-142)
    }

    [Fact]
    public async Task HangKhongTonTai_LoiDuoiO_HangCungKhachSan_LuuDuoc_HangDaNgungChonMoiBiTuChoi()
    {
        var request = _rig.Request(CustomerServiceRig.Dept1);
        var command = CustomerServiceRig.NewCustomer("Khong Co");
        command.GuestClassId = 999;
        var missing = await request.Service.CreateCustomer(command);
        missing.Status.Should().BeFalse();
        missing.Message.Should().Be(CustomerRules.GuestClassInvalidMessage);
        missing.Field.Should().Be(nameof(CreateCustomerCommand.GuestClassId));
        request.Hotel.Violation.Should().BeNull();

        command = CustomerServiceRig.NewCustomer("Da Ngung");
        command.GuestClassId = CustomerServiceRig.RetiredClass;
        (await _rig.Request(CustomerServiceRig.Dept1).Service.CreateCustomer(command)).Message.Should().Be(CustomerRules.GuestClassInvalidMessage);

        command = CustomerServiceRig.NewCustomer("Hop Le");
        command.GuestClassId = CustomerServiceRig.VipOfHotel2;
        await _rig.CreateAsync(CustomerServiceRig.Dept2, command);
        _rig.Rows("SELECT HotelId, GuestClassId FROM \"Customer\"").Should().Equal($"2|{CustomerServiceRig.VipOfHotel2}");
    }

    [Fact]
    public async Task OChon_TheoKhachSanDangXem_SapTheoTen_GomCaHangDaNgung()
    {
        var own = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchGuestClasses(null);
        own.Status.Should().BeTrue(own.Message);
        own.Data!.Select(x => (x.Id, x.Name, x.Status)).Should().Equal((CustomerServiceRig.RetiredClass, "Hang cu", false), (CustomerServiceRig.Vip, "Khach VIP", true));

        var cross = _rig.Request(CustomerServiceRig.Dept1);
        var other = await cross.Service.SearchGuestClasses(2);
        other.Data!.Select(x => x.Id).Should().Equal(CustomerServiceRig.OnlyHotel2, CustomerServiceRig.VipOfHotel2);
        cross.Hotel.Violation.Should().BeNull("đọc chéo đi đường tường minh, chỉ đọc");

        (await _rig.Request(CustomerServiceRig.Dept1).Service.SearchGuestClasses(77)).Status.Should().BeFalse("khách sạn không tồn tại");
        var unmapped = _rig.Request(99);
        (await unmapped.Service.SearchGuestClasses(null)).Status.Should().BeFalse("đơn vị chưa gán khách sạn ⇒ fail-closed");
        unmapped.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
    }

    [Fact]
    public async Task TenHang_TrenLuoi_LayDungKhachSanDangXem()
    {
        var mine = CustomerServiceRig.NewCustomer("Khach Mot");
        mine.GuestClassId = CustomerServiceRig.Vip;
        await _rig.CreateAsync(CustomerServiceRig.Dept1, mine);
        var theirs = CustomerServiceRig.NewCustomer("Khach Hai");
        theirs.GuestClassId = CustomerServiceRig.OnlyHotel2;
        var foreign = await _rig.CreateAsync(CustomerServiceRig.Dept2, theirs);

        var own = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1 });
        own.Data!.Select(x => x.GuestClassName).Should().Equal("Khach VIP");

        var cross = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1, HotelId = 2, GuestClassId = CustomerServiceRig.OnlyHotel2 });
        cross.Data!.Select(x => x.GuestClassName).Should().Equal("Dai su KS2");
        (await _rig.Request(CustomerServiceRig.Dept1).Service.GetById(foreign, 2)).Data!.GuestClassName.Should().Be("Dai su KS2");
    }

    [Fact]
    public async Task NhapExcel_KhopHangTrongKhachSanDangMo()
    {
        // Cột: Họ tên · Giới tính · Quốc tịch · Loại giấy tờ · Số giấy tờ · Điện thoại · Email · Địa chỉ · Ngày sinh · Hạng khách · Ghi chú
        object?[][] file =
        [
            ["Theo ma", "Nam", "VN", null, null, null, null, null, null, "VIP", null],
            ["Chi KS2", "Nam", "VN", null, null, null, null, null, null, "KS2", null],
        ];

        var first = _rig.Request(CustomerServiceRig.Dept1);
        using var firstFile = CustomerServiceRig.ImportFile(first.Import, file);
        var one = await ((IImportService)first.Import).ImportAsync(firstFile, dryRun: false);
        one.Data!.Rows.Select(r => r.Ok).Should().Equal([true, false], string.Join(" ; ", one.Data.Rows.Select(r => r.Message)) + first.Errors);

        var second = _rig.Request(CustomerServiceRig.Dept2);
        using var secondFile = CustomerServiceRig.ImportFile(second.Import, file);
        var two = await ((IImportService)second.Import).ImportAsync(secondFile, dryRun: false);
        two.Data!.Rows.Select(r => r.Ok).Should().Equal([true, true], string.Join(" ; ", two.Data.Rows.Select(r => r.Message)) + second.Errors);

        _rig.Rows("SELECT HotelId, GuestClassId FROM \"Customer\" ORDER BY Id").Should().Equal(
            $"1|{CustomerServiceRig.Vip}", $"2|{CustomerServiceRig.VipOfHotel2}", $"2|{CustomerServiceRig.OnlyHotel2}");
    }
}
