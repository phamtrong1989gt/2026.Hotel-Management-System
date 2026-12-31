using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Giá kênh là giá ĐÃ GỒM thuế phí: tiền phòng ghi lên bill bằng ĐÚNG giá kênh, không cộng thêm (đi tới hàm tính của bill).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelOrderMoneyTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task TienPhongLenBill_BangDungGiaKenh_KhongCongThueHaiLan()
    {
        // Dịch vụ tiền phòng theo ngày: thuế 8%, phí 5%, giá CHƯA gồm (IsNET = 0) — nếu dòng giá không mang cờ «đã gồm» thì bill sẽ cộng thêm.
        _rig.Rig.Base.Execute("INSERT INTO \"ServiceType\" (\"Id\",\"HotelId\",\"Code\",\"Name\",\"Nature\",\"RequireRoom\",\"Status\",\"CreatedDate\",\"CreatedUser\") VALUES (801,1,'TP','Tiền phòng',0,0,1,'2026-01-01 00:00:00',0)");
        _rig.Rig.Base.SeedRaw("Service", ("Id", 1), ("HotelId", 1), ("ServiceTypeId", 801), ("Code", "ROOMDAY"), ("Name", "Tiền phòng ngày"), ("Price", "0.0"), ("TaxRate", "8.0"), ("ServiceCharge", "5.0"), ("IsNET", 0),
            ("BillType", 0), ("IsAllowEditPrice", 1), ("IsDiscountTrans", 0), ("IsCash", 0), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        await _rig.Pull(ChannelOrderRig.Booking(arrivalOffset: 0, rate: 1_234_567m));
        _rig.Order().Status.Should().Be(EChannelOrderStatus.Applied, _rig.Order().ReasonMessage);
        _rig.Rig.Base.Execute("UPDATE \"ReservationRoom\" SET Status = 3");

        var side = _rig.Side();
        var preview = await _rig.Folio(side).RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = FolioRules.BindingRoomDay });

        preview.Status.Should().BeTrue(preview.Message);
        var row = preview.Data!.Rows.Single();
        row.Selectable.Should().BeTrue(row.RowMessage);
        row.Total.Should().Be(1_234_567m, "tổng lên bill đúng bằng giá kênh");
        FolioMath.Compute(1_234_567m, 1, 0, 0, 8, 5, false).Total.Should().BeGreaterThan(1_234_567m, "đối chứng: không có cờ «đã gồm» thì bị cộng thêm");
    }
}
