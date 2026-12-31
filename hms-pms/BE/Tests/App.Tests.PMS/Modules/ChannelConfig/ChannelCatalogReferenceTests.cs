using App.Tests.PMS.Modules.BookingStatus;
using App.Tests.PMS.Modules.Partner;
using App.Tests.PMS.Modules.PaymentMethod;
using App.Tests.PMS.Modules.RoomType;
using FluentAssertions;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>R-16-02-9: bản ghi đang được cấu hình Hotel Link dùng thì Xoá đơn và Xoá hàng loạt đều bị từ chối; «Ngừng hàng loạt» cảnh báo đếm cả cấu hình.</summary>
public sealed class ChannelCatalogReferenceTests
{
    private const string Refusal = "Không thể xoá vì đã có 1 bản ghi khác sử dụng";

    private static string Connection(string column, int id) =>
        "INSERT INTO \"ChannelConnection\" (HotelId, ProviderCode, Mode, PushEnabled, PushIntervalMinutes, PushDays, PullEnabled, PullIntervalMinutes, PullLookbackDays, WebhookKey, CreatedDate, CreatedUser, " +
        $"{column}) VALUES (1, 'HOTELLINK', 0, 1, 5, 365, 1, 1, 3, 'khoa-webhook', '2026-01-01 00:00:00', 1, {id})";

    private static BatchActionRequest Batch(int id) => new() { SelectedIds = [id], ConfirmIrreversible = true };

    [Fact]
    public async Task NguonDatPhong()
    {
        using var rig = new BookingStatusServiceRig();
        var id = await rig.CreateAsync(BookingStatusServiceRig.Dept1, "OTA", "Kênh bán");
        rig.ExecuteSql(Connection("BookingStatusId", id));

        var single = await rig.Request(BookingStatusServiceRig.Dept1).Service.Delete(id);
        var batch = await rig.Request(BookingStatusServiceRig.Dept1).Service.BatchDeleteAsync(Batch(id));
        var warning = await rig.Request(BookingStatusServiceRig.Dept1).Service.CountReferencesBatch(Batch(id));

        (single.Status, single.Message).Should().Be((false, Refusal));
        batch.Data!.Failed.Select(x => (x.Id, x.Code)).Should().Equal((id, "IN_USE"));
        warning.Data!.Select(x => (x.Id, x.Count, x.OpenCount)).Should().Equal((id, 1, 0));
    }

    [Fact]
    public async Task HinhThucThanhToan()
    {
        using var rig = new PaymentMethodServiceRig();
        var id = await rig.CreateAsync(PaymentMethodServiceRig.Dept1, "OTA", "Thu hộ");
        rig.Rows(Connection("PaymentId", id));

        var single = await rig.Request(PaymentMethodServiceRig.Dept1).Service.Delete(id);
        var batch = await rig.Request(PaymentMethodServiceRig.Dept1).Service.BatchDeleteAsync(Batch(id));
        var warning = await rig.Request(PaymentMethodServiceRig.Dept1).Service.CountReferencesBatch(Batch(id));

        (single.Status, single.Message).Should().Be((false, Refusal));
        batch.Data!.Failed.Select(x => (x.Id, x.Code)).Should().Equal((id, "IN_USE"));
        warning.Data!.Select(x => (x.Id, x.Count, x.OpenCount)).Should().Equal((id, 1, 0));
    }

    [Fact]
    public async Task DoiTac()
    {
        using var rig = new PartnerServiceRig();
        var created = await rig.Request(PartnerServiceRig.Dept1).Service.Create(PartnerServiceRig.NewPartner(10, "HL"));
        created.Status.Should().BeTrue(created.Message);
        var id = created.Data!.Id;
        rig.Execute(Connection("PartnerId", id));

        var single = await rig.Request(PartnerServiceRig.Dept1).Service.Delete(id);
        var batch = await rig.Request(PartnerServiceRig.Dept1).Service.BatchDeleteAsync(Batch(id));

        (single.Status, single.Message).Should().Be((false, Refusal));
        batch.Data!.Failed.Select(x => (x.Id, x.Code)).Should().Equal((id, "IN_USE"));
    }

    [Fact]
    public async Task LoaiPhong()
    {
        using var rig = new RoomTypeServiceRig();
        var id = await rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "DLX");
        rig.Execute($"INSERT INTO \"ChannelRoomMap\" (HotelId, RoomTypeId, ChannelRoomCode, ChannelRoomName, ReserveRooms, CreatedDate, CreatedUser) VALUES (1, {id}, '101', 'Deluxe', 0, '2026-01-01 00:00:00', 1)");

        var single = await rig.Request(RoomTypeServiceRig.Dept1).Service.Delete(id);
        var batch = await rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeleteAsync(Batch(id));

        (single.Status, single.Message).Should().Be((false, Refusal));
        batch.Data!.Failed.Select(x => (x.Id, x.Code)).Should().Equal((id, "IN_USE"));
    }
}
