using System.Data;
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

    /// <summary>
    /// BatchDeactivate: đối tác mặc định chuyển vào nhóm SAU bước <c>Validate</c> (ngoài giao dịch) nhưng TRƯỚC giao dịch ghi của dòng ⇒ phép TÌM LẠI trong <c>PerRow</c> vẫn thấy ⇒ dòng bị loại với DEFAULT_PARTNER_IN_GROUP, Status giữ nguyên,
    /// dòng khác vẫn tắt; mỗi dòng MỘT giao dịch SERIALIZABLE. (Bỏ phép tìm lại trong <c>PerRow</c> ⇒ nhóm bị tắt dù đã chứa đối tác mặc định ⇒ ca này đỏ.)
    /// </summary>
    [Fact]
    public async Task BatchDeactivate_DoiTacMacDinhChenSauKiemTruocKhiGhi_DongBiLoai_DongKhacVanTat()
    {
        var late = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH", "Khach le");
        var plain = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "DAILY", "Dai ly");
        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        request.Transactions.BeforeTransaction = () => SeedDefaultPartner(1, late);   // chen SAU Validate (lúc đó nhóm chưa có đối tác mặc định), TRƯỚC giao dịch ghi của dòng đầu

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [late, plain] });

        _rig.Count($"SELECT COUNT(*) FROM \"Partner\" WHERE PartnerGroupId = {late} AND IsDefault = 1").Should().Be(1, "móc đã chạy: đối tác mặc định có trong nhóm trước khi dòng được ghi");
        result.Data!.SuccessIds.Should().BeEquivalentTo([plain], "dòng khác trong lô vẫn được tắt (lô không nguyên tử)");
        result.Data.Failed.Should().ContainSingle(f => f.Id == late && f.Code == "DEFAULT_PARTNER_IN_GROUP" && f.Message == Blocked);
        _rig.Rows("SELECT Id, Status FROM \"PartnerGroup\" ORDER BY Id").Should().Equal($"{late}|1", $"{plain}|0");
        request.Transactions.Requested.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "mỗi dòng MỘT giao dịch SERIALIZABLE (khoá khoảng đọc của Partner)");
    }

    /// <summary>
    /// Sửa: chuyển Sử dụng → Ngừng mở giao dịch SERIALIZABLE (kiểm lại đối tác mặc định + ghi cùng giao dịch); sửa KHÔNG tắt nhóm (đổi Tên khi còn Sử dụng, bật lại, đổi Tên khi đã Ngừng sẵn) giữ mức mặc định REPEATABLE READ.
    /// (Luôn REPEATABLE READ khi tắt nhóm ⇒ dòng đầu đỏ.)
    /// </summary>
    [Fact]
    public async Task Sua_NgungSuDung_GiaoDichSerializable_SuaKhongTatNhom_MucMacDinh()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH", "Khach le");

        var rename = _rig.Request(PartnerGroupServiceRig.Dept1);
        (await EditWith(rename, id, "Khach le moi", status: true)).Status.Should().BeTrue();
        rename.Transactions.Requested.Should().Equal([IsolationLevel.RepeatableRead], "đổi Tên, nhóm vẫn Sử dụng ⇒ mức mặc định");

        var deactivate = _rig.Request(PartnerGroupServiceRig.Dept1);
        (await EditWith(deactivate, id, "Khach le moi", status: false)).Status.Should().BeTrue();
        deactivate.Transactions.Requested.Should().Equal([IsolationLevel.Serializable], "Sử dụng → Ngừng ⇒ SERIALIZABLE");

        var renameStopped = _rig.Request(PartnerGroupServiceRig.Dept1);
        (await EditWith(renameStopped, id, "Khach le cu", status: false)).Status.Should().BeTrue();
        renameStopped.Transactions.Requested.Should().Equal([IsolationLevel.RepeatableRead], "nhóm đã Ngừng sẵn, không phải bước tắt ⇒ mức mặc định");

        var reactivate = _rig.Request(PartnerGroupServiceRig.Dept1);
        (await EditWith(reactivate, id, "Khach le cu", status: true)).Status.Should().BeTrue();
        reactivate.Transactions.Requested.Should().Equal([IsolationLevel.RepeatableRead], "Ngừng → Sử dụng ⇒ mức mặc định");
        _rig.Rows($"SELECT Name, Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("Khach le cu|1");
    }

    private Task<APIResponse<App.Modules.PMS.Application.DTO.PartnerGroupDTO>> EditWith(PartnerGroupRequest request, int id, string name, bool status)
        => request.Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "KHACH", Name = name, IsOta = false, Status = status });
}
