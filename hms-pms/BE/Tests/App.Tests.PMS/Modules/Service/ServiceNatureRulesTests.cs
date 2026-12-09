using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Luật Thêm / Sửa theo Nature của loại cha: ô Revenue vs Payment (R-02-10-7/8), miền Giá / Thuế (0–100, ≤ 2 chữ số thập phân — A-87) / Phí, IsCash, RequirePaymentRef, Kho xuất chỉ khi BillType = 1, Giao dịch Discount + ngày hiệu lực, loại cha Ngừng sử dụng.
/// Mỗi ca đọc lại CSDL (không chỉ phản hồi) để chứng minh GIÁ TRỊ ĐƯỢC LƯU.
/// </summary>
public sealed class ServiceNatureRulesTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _revenueType;

    public ServiceNatureRulesTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _revenueType = _rig.SeedType(1, "PHONG", 0);
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Revenue_LuuDungGiaTri_GhiNhatKyMotDongMoiTruong()
    {
        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_revenueType, _unit, "TP_NGAY", "Tien phong ngay", price: 500000, tax: 10.5m, charge: 5.4m));

        response.Status.Should().BeTrue(response.Message);
        _rig.Rows("SELECT HotelId, Code, Price, TaxRate, ServiceCharge, IsNET, BillType, IsCash, RequirePaymentRef, Status, CreatedUser FROM \"Service\"")
            .Should().Equal("1|TP_NGAY|500000|10.5|5.4|1|0|0|0|1|7");   // HotelId do máy chủ gán từ vai trò (R-02-10-1); thuế / phí thập phân giữ nguyên (A-87)
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Thuế suất: (trống) → 10.5'").Should().Be(1, "nhật ký MỘT dòng mỗi trường (A-67)");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Mã:%' OR Action LIKE 'Giá: %' OR Action LIKE 'Phí dịch vụ:%'").Should().Be(3);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(100, true)]
    [InlineData(10.5, true)]
    [InlineData(5.4, true)]
    [InlineData(100.01, false)]
    [InlineData(-1, false)]
    [InlineData(5.555, false)]
    public async Task TaxRate_TuDo0Den100_ToiDaHaiChuSoThapPhan(double value, bool valid)
    {
        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_revenueType, _unit, "T" + value, tax: (decimal)value));

        response.Status.Should().Be(valid, response.Message);
        if (valid) return;
        response.Message.Should().Be("Thuế suất phải từ 0 đến 100");
        response.Field.Should().Be("TaxRate");
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(0, "không ghi");
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(100, null)]
    [InlineData(100.5, "Phí dịch vụ phải từ 0 đến 100")]
    [InlineData(-0.5, "Phí dịch vụ phải từ 0 đến 100")]
    [InlineData(2.555, "Phí dịch vụ tối đa 2 chữ số thập phân")]
    public async Task ServiceCharge_0Den100_ToiDaHaiChuSoThapPhan(double value, string? error)
    {
        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_revenueType, _unit, "C" + value, charge: (decimal)value));

        response.Status.Should().Be(error is null, response.Message);
        if (error is not null) { response.Message.Should().Be(error); response.Field.Should().Be("ServiceCharge"); }
    }

    [Theory]
    [InlineData(100.5)]
    [InlineData(-1)]
    [InlineData(10000000000000.0)]
    public async Task Price_SoLeAmHoacVuotTran_BiTuChoi(double price)
    {
        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_revenueType, _unit, "G", price: (decimal)price));

        response.Status.Should().BeFalse();
        (response.Message, response.Field).Should().Be(("Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999", "Price"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9999999999999.0)]
    public async Task Price_BienHopLe_0VaTran9999999999999_DuocChapNhanVaLuuNguyen(double price)
    {
        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_revenueType, _unit, "G" + price, price: (decimal)price));

        response.Status.Should().BeTrue(response.Message);
        _rig.Rows($"SELECT Price FROM \"Service\" WHERE Code = 'G{price.ToString(System.Globalization.CultureInfo.InvariantCulture)}'").Should().Equal(((decimal)price).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Revenue_ThieuDonViHoacDonViNgungSuDung_BiTuChoi()
    {
        var stopped = _rig.SeedUnit("CU", "Cu", active: false);
        var noUnit = ServiceServiceRig.NewRevenue(_revenueType, _unit, "A");
        noUnit.UnitId = null;

        var missing = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(noUnit);
        var inactive = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_revenueType, stopped, "B"));

        (missing.Status, missing.Field).Should().Be((false, "UnitId"));
        (inactive.Status, inactive.Field).Should().Be((false, "UnitId"));
        inactive.Message.Should().Be("Đơn vị tính không tồn tại hoặc đã ngừng sử dụng");
    }

    [Fact]
    public async Task Payment_BoQuaOChoRevenue_LuuGiaTriCoDinh_BatKeGiaTriGuiLen()
    {
        var paymentType = _rig.SeedType(1, "TIEN", 1, paymentKind: 0);
        var warehouse = _rig.SeedWarehouse(1, "KHO");
        var command = ServiceServiceRig.NewPayment(paymentType, "TIENMAT", isCash: true);
        command.UnitId = _unit; command.Price = 999; command.TaxRate = 10; command.ServiceCharge = 5; command.IsNET = true;
        command.BillType = EBillType.BillItems; command.IsAllowEditPrice = true; command.IsDiscountTrans = true; command.WarehouseId = warehouse;
        command.ValidFrom = new DateOnly(2026, 1, 1); command.RequirePaymentRef = true;

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(command);

        response.Status.Should().BeTrue(response.Message);
        _rig.Rows("SELECT IFNULL(UnitId, 'null'), Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IFNULL(WarehouseId, 'null'), IFNULL(ValidFrom, 'null'), IsCash, RequirePaymentRef FROM \"Service\"")
            .Should().Equal(["null|0|0|0|0|0|0|0|null|null|1|0"], "Payment: ô Revenue ép về giá trị cố định (R-02-10-7); IsCash true ⇒ RequirePaymentRef false bất kể giá trị gửi lên (R-02-10-28)");
    }

    [Fact]
    public async Task Payment_IsCashBatBuocKhiThem_ReceivableCamTrue_RequirePaymentRefSuyTheoDieuKien()
    {
        var paymentType = _rig.SeedType(1, "TIEN", 1, paymentKind: 0);
        var receivable = _rig.SeedType(1, "CONGNO", 1, paymentKind: 3);

        var missing = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewPayment(paymentType, "A", isCash: null));
        (missing.Status, missing.Field, missing.Message).Should().Be((false, "IsCash", "Chọn Có hoặc Không cho ô Vào tiền mặt của ca"));

        var cashOnReceivable = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewPayment(receivable, "B", isCash: true));
        (cashOnReceivable.Status, cashOnReceivable.Field, cashOnReceivable.Message).Should().Be((false, "IsCash", "Dịch vụ công nợ không dùng cờ tiền mặt"));

        (await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewPayment(receivable, "C", isCash: null))).Status.Should().BeTrue("Receivable không có ô tiền mặt");
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewPayment(paymentType, "D", isCash: false))).Status.Should().BeTrue();
        var withRef = ServiceServiceRig.NewPayment(paymentType, "E", isCash: false);
        withRef.RequirePaymentRef = true;
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Create(withRef)).Status.Should().BeTrue();

        _rig.Rows("SELECT Code, IsCash, RequirePaymentRef FROM \"Service\" ORDER BY Code")
            .Should().Equal("C|0|0", "D|0|0", "E|0|1");   // không tiền mặt: không gửi ⇒ KHÔNG bắt mã (R-02-10-28, dev 2026-12-09); bật được
    }

    [Fact]
    public async Task KhoXuat_ChiKhiBillItems_KhoNgungHoacSai_BiTuChoi()
    {
        var active = _rig.SeedWarehouse(1, "KHO");
        var stopped = _rig.SeedWarehouse(1, "KHO_NGUNG", active: false);

        var plain = ServiceServiceRig.NewRevenue(_revenueType, _unit, "DEFAULT");
        plain.WarehouseId = active;   // BillType Default ⇒ kho bị bỏ (R-02-10-30)
        var items = ServiceServiceRig.NewRevenue(_revenueType, _unit, "ITEMS");
        items.BillType = EBillType.BillItems; items.WarehouseId = active;
        var inactive = ServiceServiceRig.NewRevenue(_revenueType, _unit, "STOPPED");
        inactive.BillType = EBillType.BillItems; inactive.WarehouseId = stopped;

        (await _rig.Request(ServiceServiceRig.Dept1).Service.Create(plain)).Status.Should().BeTrue();
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Create(items)).Status.Should().BeTrue();
        var rejected = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(inactive);

        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, "WarehouseId", "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"));
        _rig.Rows("SELECT Code, IFNULL(WarehouseId, 'null') FROM \"Service\" ORDER BY Code").Should().Equal($"DEFAULT|null", $"ITEMS|{active}");
    }

    [Fact]
    public async Task GiaoDichDiscount_KhongDuocGanSanPham_NgayHieuLucChiKhiDiscount_ValidToKhongTruocValidFrom()
    {
        var discountItems = ServiceServiceRig.NewRevenue(_revenueType, _unit, "D1");
        discountItems.IsDiscountTrans = true; discountItems.BillType = EBillType.BillItems;
        var conflict = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(discountItems);
        (conflict.Status, conflict.Message).Should().Be((false, "Dịch vụ gắn sản phẩm không thể là giao dịch giảm giá"));

        var badRange = ServiceServiceRig.NewRevenue(_revenueType, _unit, "D2");
        badRange.IsDiscountTrans = true; badRange.ValidFrom = new DateOnly(2026, 5, 1); badRange.ValidTo = new DateOnly(2026, 4, 1);
        var range = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(badRange);
        (range.Status, range.Field, range.Message).Should().Be((false, "ValidTo", "Ngày hết hiệu lực không được trước ngày bắt đầu hiệu lực"));

        var good = ServiceServiceRig.NewRevenue(_revenueType, _unit, "D3");
        good.IsDiscountTrans = true; good.ValidFrom = new DateOnly(2026, 5, 1);   // chỉ một ngày ⇒ phía kia không giới hạn
        var notDiscount = ServiceServiceRig.NewRevenue(_revenueType, _unit, "D4");
        notDiscount.ValidFrom = new DateOnly(2026, 5, 1); notDiscount.ValidTo = new DateOnly(2026, 6, 1);   // không Discount ⇒ ngày bị bỏ
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Create(good)).Status.Should().BeTrue();
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Create(notDiscount)).Status.Should().BeTrue();

        _rig.Rows("SELECT Code, IFNULL(substr(ValidFrom, 1, 10), 'null'), IFNULL(substr(ValidTo, 1, 10), 'null') FROM \"Service\" ORDER BY Code")
            .Should().Equal("D3|2026-05-01|null", "D4|null|null");
    }

    [Fact]
    public async Task LoaiChaNgungSuDung_ChanThem_VaChanBatLaiDichVu()
    {
        var typeId = _rig.SeedType(1, "CU", 0, active: false);
        var added = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(typeId, _unit, "X"));
        (added.Status, added.Field, added.Message).Should().Be((false, "ServiceTypeId", "Loại dịch vụ CU đã ngừng sử dụng"));

        var existing = _rig.SeedService(1, typeId, "OLD", _unit, active: false);
        var current = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(existing)).Data!;
        var reenable = ServiceServiceRig.EditOf(current);
        reenable.Status = true;
        var blocked = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(reenable);

        (blocked.Status, blocked.Field, blocked.Message).Should().Be((false, "Status", "Hãy dùng lại loại dịch vụ CU trước"));
        _rig.Count($"SELECT Status FROM \"Service\" WHERE Id = {existing}").Should().Be(0);
    }

    [Fact]
    public async Task Sua_KhongDoiGiaThueSuatPhi_QuaEdit()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _revenueType, _unit, "TP");
        var current = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;
        var edit = ServiceServiceRig.EditOf(current);
        edit.Name = "Ten moi"; edit.IsAllowEditPrice = true;

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message);
        _rig.Rows($"SELECT Name, Price, TaxRate, ServiceCharge, IsNET, IsAllowEditPrice, UpdatedUser FROM \"Service\" WHERE Id = {id}")
            .Should().Equal(["Ten moi|100000|10|5|1|1|7"], "giá / thuế / phí / IsNET KHÔNG đổi qua sửa thường (R-02-10-15)");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Cho sửa giá: Không → Có'").Should().Be(1, "đổi IsAllowEditPrice ghi nhật ký (R-02-10-21)");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Giá:%' AND Action LIKE '%→%' AND Action NOT LIKE '%(trống)%'").Should().Be(0, "không có dòng đổi giá");
    }
}
