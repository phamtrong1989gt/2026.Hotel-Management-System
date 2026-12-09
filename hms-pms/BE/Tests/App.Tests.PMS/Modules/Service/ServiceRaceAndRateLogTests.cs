using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Review lại đợt 2 — Lô 1 (dev chốt theo đề xuất reviewer 2026-12-03, A-143): «Đặt Ngừng sử dụng» hàng loạt đọc lại dòng gán trong giao dịch SERIALIZABLE của từng dòng;
/// Đổi giá tắt IsNET chạy SERIALIZABLE (BOUND_KEEP_ISNET không bị write-skew); hàng bị xoá chen ⇒ «Dữ liệu không tồn tại» ở Sửa / Đổi giá / Xoá; lô Đổi thuế / phí ghi MỖI dịch vụ một dòng «cũ → mới» (decisions #22).
/// </summary>
public sealed class ServiceRaceAndRateLogTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _type;

    /// <summary>Đơn vị + loại dịch vụ Revenue của khách sạn 1.</summary>
    public ServiceRaceAndRateLogTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _type = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static string BindingSql(int serviceId, string code) => $"INSERT INTO \"HotelServiceBinding\" (HotelId, BindingCode, ServiceId, CreatedDate, CreatedUser) VALUES (1, '{code}', {serviceId}, '2026-01-01 00:00:00', 0)";

    private ChangeServicePricingCommand Pricing(int id, decimal price, bool net) => new() { Id = id, Price = price, TaxRate = 10, ServiceCharge = 5, IsNET = net, ExpectedUpdatedDate = _rig.StampOf(id) };

    /// <summary>«Đặt Ngừng sử dụng» hàng loạt: dòng gán chen vào SAU Validate ⇒ bản đọc lại trong giao dịch SERIALIZABLE của dòng chặn (BOUND_TO_CONFIG), dịch vụ vẫn Sử dụng; dòng khác vẫn ngừng.</summary>
    [Fact]
    public async Task NgungLo_DongGanChenVao_BanDocLaiTrongPerRowChan()
    {
        var bound = _rig.SeedService(1, _type, "A_GAN", _unit);
        var free = _rig.SeedService(1, _type, "B_TU_DO", _unit);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(BindingSql(bound, "ROOM_DAY"));
        var batch = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [bound, free] });

        batch.Data!.SuccessIds.Should().Equal(free);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == bound && f.Code == "BOUND_TO_CONFIG");
        _rig.Rows("SELECT Code, Status FROM \"Service\" ORDER BY Code").Should().Equal("A_GAN|1", "B_TU_DO|0");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "mỗi dòng MỘT giao dịch SERIALIZABLE (khuôn BatchActivate)");
    }

    /// <summary>Đổi giá tắt IsNET (true → false): giao dịch SERIALIZABLE, dòng gán CANCEL_FEE chen vào đầu giao dịch bị bắt ⇒ BOUND_KEEP_ISNET, không ghi; bế tắc ⇒ ConcurrentWrite; đổi giá giữ IsNET ⇒ RepeatableRead.</summary>
    [Fact]
    public async Task DoiGia_TatIsNET_Serializable_DongGanChenVaoBiBat()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "PHAT");

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 100000, net: false))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(BindingSql(id, HotelServiceBindingCodes.CancelFee));
        var blocked = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 100000, net: false));
        (blocked.Status, blocked.Field).Should().Be((false, nameof(ChangeServicePricingCommand.IsNET)), "dòng gán chen vào ĐẦU giao dịch bị bản đọc lại TRONG giao dịch SERIALIZABLE bắt");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);
        _rig.Rows($"SELECT IsNET FROM \"Service\" WHERE Id = {id}").Should().Equal("1");

        _rig.Isolations.Clear();
        (await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 120000, net: true))).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.RepeatableRead], "không tắt IsNET ⇒ mức mặc định + khoá lạc quan (A-142)");
    }

    /// <summary>Hàng bị xoá chen: Sửa / Xoá nạp lại TRONG giao dịch ⇒ không thấy hàng ⇒ «Dữ liệu không tồn tại»; Đổi giá nạp NGOÀI giao dịch ⇒ UPDATE chạm 0 dòng (DbUpdateConcurrencyException) ⇒ hàng mất ⇒ «Dữ liệu không tồn tại», không ghi log lỗi hệ thống.</summary>
    /// <param name="action">0 = Sửa, 1 = Đổi giá, 2 = Xoá.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task HangBiXoaChen_KhongTonTai(int action)
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        var opened = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;
        void Remove(Microsoft.EntityFrameworkCore.DbContext db) => db.Database.ExecuteSqlRaw($"DELETE FROM \"Service\" WHERE Id = {id}");

        var request = _rig.Request(ServiceServiceRig.Dept1);
        APIResponse<App.Modules.PMS.Application.DTO.ServiceDTO> response;
        switch (action)
        {
            case 0:
                _rig.InsideNextTransaction = Remove;
                var edit = ServiceServiceRig.EditOf(opened);
                edit.Name = "Ten moi";
                response = await request.Service.Edit(edit);
                break;
            case 1:
                _rig.BeforeNextTransaction = Remove;   // nạp xong (ngoài giao dịch) rồi người khác xoá + commit ⇒ UPDATE chạm 0 dòng
                response = await request.Service.ChangePricing(Pricing(id, 150000, net: true));
                break;
            default:
                _rig.InsideNextTransaction = Remove;
                response = await request.Service.Delete(id);
                break;
        }

        (response.Status, response.Message).Should().Be((false, ResponseMessages.NotFound), request.Errors);
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(0);
        request.ServiceLog.Entries.Should().NotContain(e => e.Level >= LogLevel.Error, "hàng mất là xung đột đồng thời, không phải lỗi hệ thống");
    }

    /// <summary>Lô Đổi thuế / phí (đường tiền): MỖI dịch vụ đã đổi một dòng adm.Log «Thuế suất / Phí dịch vụ: cũ → mới» (ObjectId = Id dịch vụ, R-02-10-17 / A-67); dòng đã đúng giá trị không có dòng; vẫn có MỘT dòng tổng kết của lô.</summary>
    [Fact]
    public async Task DoiThuePhiLo_MoiDichVuMotDongCuMoi_GiuDongTongKet()
    {
        var a = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "A");
        var b = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "B");
        var same = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "C");
        _rig.Execute($"UPDATE \"Service\" SET TaxRate = 8.5 WHERE Id = {same}");
        _rig.Execute($"UPDATE \"Service\" SET ServiceCharge = 7 WHERE Id = {b}");
        _rig.Execute("DELETE FROM \"Log\"");

        var tax = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [a, b, same], Value = 8.5m });
        tax.Data!.SuccessIds.Should().BeEquivalentTo([a, b, same]);
        _rig.Rows("SELECT ObjectId, Action FROM \"Log\" WHERE ObjectId <> '0' ORDER BY Id").Should().Equal($"{a}|Thuế suất: 10 → 8.5", $"{b}|Thuế suất: 10 → 8.5");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '0'").Should().Be(1, "dòng tổng kết của lô vẫn giữ");

        _rig.Execute("DELETE FROM \"Log\"");
        var charge = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchSetServiceChargeAsync(new ServiceBatchRateRequest { SelectedIds = [a, b], Value = 6 });
        charge.Data!.SuccessIds.Should().BeEquivalentTo([a, b]);
        _rig.Rows("SELECT ObjectId, Action FROM \"Log\" WHERE ObjectId <> '0' ORDER BY Id").Should().Equal($"{a}|Phí dịch vụ: 5 → 6", $"{b}|Phí dịch vụ: 7 → 6");
    }
}
