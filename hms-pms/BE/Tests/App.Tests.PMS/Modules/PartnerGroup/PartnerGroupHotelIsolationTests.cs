using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// CÔ LẬP KHÁCH SẠN KHI GHI (R-03-01-1, A-84): người dùng khách sạn A KHÔNG đọc / sửa / xoá / đếm tham chiếu được nhóm của khách sạn B, và lệnh Thêm / Sửa mang <c>HotelId</c> của khách sạn khác ⇒ 403 (HOTEL_MISMATCH).
/// Hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ghi vào <c>IHotelContext.Violation</c> (bộ lọc <c>HotelScopeViolationFilter</c> đổi thành 403 kể cả khi dịch vụ đã bắt ngoại lệ); hàng của khách sạn B nguyên vẹn sau mỗi thao tác.
/// </summary>
public sealed class PartnerGroupHotelIsolationTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khách sạn 1 gọi GetById / Edit / Delete / CountReferences / CountReferencesBatch với Id nhóm của khách sạn 2 ⇒ thất bại + vi phạm 403, hàng của khách sạn 2 không đổi.</summary>
    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDemDuocNhomCuaKhachSanB()
    {
        var groupB = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "OTA-B", "Nhom B", isOta: true);
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA-A", "Nhom A");

        var read = _rig.Request(PartnerGroupServiceRig.Dept1);
        var got = await read.Service.GetById(groupB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id nhóm khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(PartnerGroupServiceRig.Dept1);
        var edited = await edit.Service.Edit(new() { Id = groupB, ExpectedUpdatedDate = _rig.StampOf(groupB), Code = "OTA-B", Name = "Bi doi ten", IsOta = false, Status = false });
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa nhóm khách sạn khác ⇒ 403");

        var remove = _rig.Request(PartnerGroupServiceRig.Dept1);
        var removed = await remove.Service.Delete(groupB);
        removed.Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá nhóm khách sạn khác ⇒ 403");

        var count = _rig.Request(PartnerGroupServiceRig.Dept1);
        await count.Service.CountReferences(groupB);
        count.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đếm tham chiếu theo Id nhóm khách sạn khác ⇒ 403, không đếm");

        var countBatch = _rig.Request(PartnerGroupServiceRig.Dept1);
        await countBatch.Service.CountReferencesBatch(new PTCore.Domain.Core.BatchActionRequest { SelectedIds = [groupB] });
        countBatch.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đếm theo lô có Id khách sạn khác ⇒ 403 cả lô");

        _rig.Rows($"SELECT Code, Name, HotelId, IsOta, Status, IFNULL(UpdatedUser, '') FROM \"PartnerGroup\" WHERE Id = {groupB}")
            .Should().Equal(["OTA-B|Nhom B|2|1|1|"], "hàng của khách sạn B không bị đổi / xoá (Code|Name|HotelId|IsOta|Status|UpdatedUser rỗng)");
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\"").Should().Be(2);
    }

    /// <summary>Lệnh Thêm / Sửa mang <c>HotelId</c> khác khách sạn của vai trò ⇒ 403, KHÔNG ghi gì (kể cả khi đang «xem» khách sạn khác); mang đúng khách sạn của vai trò thì ghi bình thường và <c>HotelId</c> của bản ghi vẫn là của vai trò.</summary>
    [Fact]
    public async Task LenhGhiMangHotelIdKhac_403_KhongGhi_MangDungKhachSan_GhiBinhThuong()
    {
        var own = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH_LE", "Khach le");

        var create = _rig.Request(PartnerGroupServiceRig.Dept1);
        var created = await create.Service.Create(new() { HotelId = 2, Code = "DAI_LY", Name = "Dai ly", Status = true });
        created.Status.Should().BeFalse();
        create.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("Thêm mang HotelId của khách sạn KHÁC ⇒ 403 (HOTEL_MISMATCH)");
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\" WHERE Code = 'DAI_LY'").Should().Be(0, "không ghi ở khách sạn nào");

        var edit = _rig.Request(PartnerGroupServiceRig.Dept1);
        var edited = await edit.Service.Edit(new() { Id = own, ExpectedUpdatedDate = _rig.StampOf(own), HotelId = 2, Code = "KHACH_LE", Name = "Doi ten", IsOta = true, Status = true });
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("Sửa mang HotelId của khách sạn KHÁC ⇒ 403 dù Id là nhóm của mình");
        _rig.Rows($"SELECT Name, IsOta FROM \"PartnerGroup\" WHERE Id = {own}").Should().Equal(["Khach le|0"], "Sửa bị từ chối trước khi đọc / ghi ⇒ tên và cờ OTA không đổi");

        var okCreate = _rig.Request(PartnerGroupServiceRig.Dept1);
        var ok = await okCreate.Service.Create(new() { HotelId = 1, Code = "DAI_LY", Name = "Dai ly", IsOta = true, Status = true });
        ok.Status.Should().BeTrue(ok.Message + " " + okCreate.Errors);
        okCreate.Hotel.Violation.Should().BeNull();
        _rig.Rows("SELECT HotelId, IsOta FROM \"PartnerGroup\" WHERE Code = 'DAI_LY'").Should().Equal("1|1");
        ok.Data!.HotelName.Should().Be("Khach san Mot", "tên khách sạn gắn vào DTO");
    }

    /// <summary>Đơn vị chưa gán khách sạn ⇒ ngữ cảnh rỗng ⇒ mọi thao tác fail-closed (không ghi, không thấy gì).</summary>
    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        var request = _rig.Request(999);
        var created = await request.Service.Create(PartnerGroupServiceRig.NewGroup("OTA"));
        created.Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\"").Should().Be(0);
    }
}
