using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.Zone;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>
/// Chặn từ phía đối tác cho luật «nhóm chứa đối tác mặc định không ngừng sử dụng được» (R-03-01-23, R-03-02-3, dev 2026-12-09): đối tác MẶC ĐỊNH không chuyển được sang nhóm đang Ngừng sử dụng
/// (⇒ «nhóm không hợp lệ» dưới ô <c>PartnerGroupId</c>, không ghi), chuyển sang nhóm đang Sử dụng thì được — nên không có đường nào đưa đối tác mặc định vào một nhóm ngừng.
/// </summary>
public sealed class PartnerDefaultGroupMoveTests : IDisposable
{
    private readonly PartnerServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private DateTime? StampOf(int id) => EditStampReader.Of<App.Modules.PMS.Domain.Partner>(_rig.Request(PartnerServiceRig.Dept1).Db, id);

    private EditPartnerCommand Edit(int id, int groupId)
        => new() { Id = id, PartnerGroupId = groupId, Code = "KHACH_LE", Name = "Khach le", Status = true, ConfirmWarnings = true, ExpectedUpdatedDate = StampOf(id) };

    [Fact]
    public async Task DoiTacMacDinh_ChuyenSangNhomNgung_BiChan_ChuyenSangNhomSuDungThiDuoc()
    {
        // Rig đã có nhóm 10 (DAI_LY, đang dùng) và 11 (NGUNG, đã ngừng) của khách sạn 1; thêm nhóm 12 đang dùng.
        _rig.Execute("INSERT INTO \"PartnerGroup\" (Id, HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser) VALUES (12, 1, 'DANG_DUNG', 'Nhom dang dung', 1, 0, '2026-01-01 00:00:00', 0)");
        _rig.Execute("INSERT INTO \"Partner\" (HotelId, PartnerGroupId, Code, Name, IsDefault, Status, CreatedDate, CreatedUser) VALUES (1, 10, 'KHACH_LE', 'Khach le', 1, 1, '2026-01-01 00:00:00', 0)");
        var id = (int)_rig.Rows("SELECT Id FROM \"Partner\" WHERE Code = 'KHACH_LE'").Select(long.Parse).Single();

        var toInactive = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, 11));
        (toInactive.Status, toInactive.Field).Should().Be((false, "PartnerGroupId"), "đối tác mặc định không vào được nhóm đã Ngừng sử dụng");
        _rig.Rows($"SELECT PartnerGroupId FROM \"Partner\" WHERE Id = {id}").Should().Equal("10");

        var toActive = await _rig.Request(PartnerServiceRig.Dept1).Service.Edit(Edit(id, 12));
        toActive.Status.Should().BeTrue(toActive.Message);
        _rig.Rows($"SELECT PartnerGroupId FROM \"Partner\" WHERE Id = {id}").Should().Equal("12");
    }
}
