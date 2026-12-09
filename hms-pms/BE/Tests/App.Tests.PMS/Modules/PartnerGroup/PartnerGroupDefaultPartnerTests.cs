using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// Nhóm đối tác đang chứa đối tác MẶC ĐỊNH («Khách lẻ») KHÔNG ngừng sử dụng được (R-03-01-23, dev 2026-12-09 «toàn vẹn danh mục»; không có khoá ngoại ⇒ chặn ở máy chủ): Sửa chuyển Sử dụng → Ngừng bị từ chối dưới ô
/// <c>Status</c> kèm tên đối tác; BatchDeactivate loại dòng đó với mã DEFAULT_PARTNER_IN_GROUP và vẫn tắt các dòng khác; đối tác mặc định của KHÁCH SẠN KHÁC không chặn; nhóm cũ đã Ngừng (dữ liệu có sẵn) vẫn sửa Tên được.
/// </summary>
public sealed class PartnerGroupDefaultPartnerTests : IDisposable
{
    private const string Blocked = "Nhóm đang chứa đối tác mặc định «Khach le mac dinh» nên không ngừng sử dụng được; hãy chuyển đối tác này sang nhóm khác trước";

    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SeedDefaultPartner(int hotelId, int groupId)
        => _rig.Execute($"INSERT INTO \"Partner\" (HotelId, PartnerGroupId, Code, Name, IsDefault, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {groupId}, 'KHACH_LE', 'Khach le mac dinh', 1, 1, '2026-01-01 00:00:00', 0)");

    private Task<APIResponse<App.Modules.PMS.Application.DTO.PartnerGroupDTO>> EditAsync(int id, string name, bool status)
        => _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "KHACH", Name = name, IsOta = false, Status = status });

    [Fact]
    public async Task Sua_NgungSuDungNhomChuaDoiTacMacDinh_BiChanDuoiOStatus_KhongGhi_SuaTenVanDuoc()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH", "Khach le");
        SeedDefaultPartner(1, id);
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var response = await EditAsync(id, "Khach le", status: false);

        (response.Status, response.Field, response.Message).Should().Be((false, "Status", Blocked));
        _rig.Rows($"SELECT Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("1");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        var rename = await EditAsync(id, "Khach le moi", status: true);
        rename.Status.Should().BeTrue("không tắt nhóm ⇒ không bị chặn: " + rename.Message);
        _rig.Rows($"SELECT Name, Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("Khach le moi|1");
    }

    [Fact]
    public async Task Sua_DoiTacMacDinhCuaKhachSanKhac_KhongChan()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH", "Khach le");
        SeedDefaultPartner(2, id);   // dòng của khách sạn 2 trỏ nhầm tới nhóm của khách sạn 1: phạm vi khách sạn loại nó khỏi phép đếm

        var response = await EditAsync(id, "Khach le", status: false);

        response.Status.Should().BeTrue("đối tác mặc định của khách sạn khác không thuộc phạm vi: " + response.Message);
        _rig.Rows($"SELECT Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("0");
    }

    [Fact]
    public async Task Sua_NhomDaNgungSanCoDoiTacMacDinh_DuLieuCu_SuaTenVanDuoc()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH", "Khach le");
        SeedDefaultPartner(1, id);
        _rig.Execute($"UPDATE \"PartnerGroup\" SET Status = 0 WHERE Id = {id}");   // dữ liệu có sẵn từ trước khi có luật

        var rename = await EditAsync(id, "Khach le moi", status: false);

        rename.Status.Should().BeTrue("chỉ chặn bước chuyển Sử dụng → Ngừng; nhóm đã Ngừng sẵn sửa Tên được: " + rename.Message);
        _rig.Rows($"SELECT Name, Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("Khach le moi|0");
    }

    [Fact]
    public async Task BatchDeactivate_NhomChuaDoiTacMacDinhBiLoai_DongKhacVanTat()
    {
        var withDefault = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH", "Khach le");
        var plain = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "DAILY", "Dai ly");
        SeedDefaultPartner(1, withDefault);

        var result = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [withDefault, plain] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([plain], "dòng khác trong lô vẫn được tắt (lô không nguyên tử)");
        result.Data.Failed.Should().ContainSingle(f => f.Id == withDefault && f.Code == "DEFAULT_PARTNER_IN_GROUP" && f.Message == Blocked);
        _rig.Rows("SELECT Id, Status FROM \"PartnerGroup\" ORDER BY Id").Should().Equal($"{withDefault}|1", $"{plain}|0");
    }
}
