using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// Đợt sửa A-140 cho nhóm đối tác (#18): (C2) lệnh Sửa mang <c>ExpectedUpdatedDate</c> — lệch mốc / người khác ghi chen giữa lúc nạp và lúc lưu ⇒ ERR-STATE, KHÔNG ghi;
/// (C3) xoá đơn ở giao dịch SERIALIZABLE, xoá hàng loạt đếm tham chiếu TRONG giao dịch của lô (tham chiếu chen vào sau bước kiểm cũ vẫn chặn được); đọc chéo khách sạn có TRẦN + Xuất dùng lại MỘT ảnh chụp mỗi request.
/// Chạy trên giàn SQLite + repository / executor THẬT (<see cref="PartnerGroupServiceRig"/>); «người khác» = câu SQL thô chạy qua <c>CatalogTransactionProbe.BeforeTransaction</c>.
/// </summary>
public sealed class PartnerGroupConcurrencyTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static EditPartnerGroupCommand EditOf(int id, DateTime? stamp, string name) => new() { Id = id, ExpectedUpdatedDate = stamp, Code = "OTA", Name = name, IsOta = false, Status = true };

    /// <summary>Mốc lúc mở hộp đã cũ (lô Ngừng sử dụng chen giữa) ⇒ ERR-STATE dưới khoá <c>ExpectedUpdatedDate</c>, tên KHÔNG đổi, không nhật ký Sửa; mốc mới ⇒ lưu được. Thiếu mốc ⇒ từ chối.</summary>
    [Fact]
    public async Task Sua_MocCu_ErrState_KhongGhi_MocMoiThiLuu_ThieuMocTuChoi()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var opened = _rig.StampOf(id);
        (await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);

        var stale = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(EditOf(id, opened, "Ten moi"));
        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT Name, Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal(["Khach OTA|0"], "lệch mốc ⇒ không ghi đè lượt Ngừng sử dụng của người khác");

        var missing = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(EditOf(id, null, "Ten moi"));
        (missing.Status, missing.Message, missing.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));

        var fresh = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(EditOf(id, _rig.StampOf(id), "Ten moi"));
        fresh.Status.Should().BeTrue(fresh.Message);
        fresh.Data!.UpdatedDate!.Value.Ticks.Should().Be(_rig.StampOf(id)!.Value.Ticks, "phản hồi mang mốc MỚI — «Lưu» giữ hộp gửi mốc này ở lần sau");
        var again = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(EditOf(id, fresh.Data.UpdatedDate, "Ten moi nua"));
        again.Status.Should().BeTrue("lưu lần hai bằng mốc của phản hồi lần một: " + again.Message);
    }

    /// <summary>Người khác ghi CHEN giữa bước kiểm mốc và lần lưu (UpdatedDate đổi ngay trước giao dịch) ⇒ concurrency token chặn ⇒ ERR-STATE, giá trị của người khác giữ nguyên.</summary>
    [Fact]
    public async Task Sua_NguoiKhacGhiChenTruocGiaoDich_ErrState_KhongGhiDe()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.Execute($"UPDATE \"PartnerGroup\" SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var result = await request.Service.Edit(EditOf(id, _rig.StampOf(id), "Ten cua toi"));

        (result.Status, result.Message, result.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT Name FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("Nguoi khac");
    }

    /// <summary>Xoá đơn: đếm + xoá trong MỘT giao dịch SERIALIZABLE (lessons #26).</summary>
    [Fact]
    public async Task XoaDon_GiaoDichSerializable()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "XOA", "Nhom xoa");
        var request = _rig.Request(PartnerGroupServiceRig.Dept1);

        (await request.Service.Delete(id)).Status.Should().BeTrue();

        request.Transactions.Requested.Should().Equal(IsolationLevel.Serializable);
    }

    /// <summary>
    /// Xoá hàng loạt: đối tác được thêm SAU bước nạp / kiểm ngoài giao dịch nhưng TRƯỚC giao dịch của lô ⇒ phép đếm TRONG giao dịch vẫn thấy ⇒ IN_USE, nhóm còn nguyên; nhóm kia vẫn xoá; lô chạy SERIALIZABLE.
    /// (Đếm ở <c>Validate</c> ngoài giao dịch như trước ⇒ ca này đỏ.)
    /// </summary>
    [Fact]
    public async Task XoaLo_ThamChieuChenTruocGiaoDich_VanChan_InUse()
    {
        var busy = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "A", "Nhom A");
        var free = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "B", "Nhom B");
        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.SeedPartner(1, busy, "P-CHEN");

        var result = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [busy, free], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(free);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((busy, "IN_USE"));
        _rig.Count($"SELECT COUNT(*) FROM \"PartnerGroup\" WHERE Id = {busy}").Should().Be(1, "nhóm đã có đối tác không được xoá");
        request.Transactions.Requested.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>Đọc chéo: quá <see cref="PartnerGroupService.MaxCrossHotelRows"/> nhóm khớp ⇒ lỗi rõ dưới ô Khách sạn (SearchPaged và Count), không trả trang.</summary>
    [Fact]
    public async Task DocCheo_QuaTran_LoiRo()
    {
        _rig.Execute("WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < " + (PartnerGroupService.MaxCrossHotelRows + 1) + ") " +
                     "INSERT INTO \"PartnerGroup\" (HotelId, Code, Name, IsOta, Status, CreatedDate, CreatedUser) SELECT 2, 'G' || i, 'Nhom ' || i, 0, 1, '2026-01-01 00:00:00', 0 FROM n");

        var page = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2 });
        (page.Status, page.Field).Should().Be((false, nameof(PartnerGroupSearchPagedCommand.HotelId)));
        page.Message.Should().Contain(PartnerGroupService.MaxCrossHotelRows.ToString()).And.Contain("lọc hẹp hơn");
        var count = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Count(new PartnerGroupCountCommand { HotelId = 2 });
        count.Status.Should().BeFalse();

        var narrowed = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, Code = "G100" });
        narrowed.Status.Should().BeTrue("lọc hẹp dưới trần ⇒ đọc được: " + narrowed.Message);
    }

    /// <summary>Xuất (gọi SearchPaged từng trang trên CÙNG dịch vụ của request) ⇒ đọc CSDL MỘT lần cho cả bộ lọc: dòng chèn giữa hai trang không lọt vào (ảnh chụp nhất quán); request mới thấy dòng mới.</summary>
    [Fact]
    public async Task DocCheo_CungRequest_DungLaiAnhChup_RequestMoiDocLai()
    {
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "B1", "Nhom B1");
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "B2", "Nhom B2");
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "B3", "Nhom B3");
        var export = _rig.Request(PartnerGroupServiceRig.Dept1).Service;

        var first = await export.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, PageIndex = 1, PageSize = 2 });
        _rig.Execute("INSERT INTO \"PartnerGroup\" (HotelId, Code, Name, IsOta, Status, CreatedDate, CreatedUser) VALUES (2, 'B4', 'Nhom B4', 0, 1, '2026-01-01 00:00:00', 0)");
        var second = await export.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, PageIndex = 2, PageSize = 2 });

        (first.Total, second.Total).Should().Be((3L, 3L), "cùng request + cùng bộ lọc ⇒ một ảnh chụp (không đọc lại toàn bộ mỗi trang)");
        first.Data!.Concat(second.Data!).Select(x => x.Code).Should().Equal("B3", "B2", "B1");
        (await _rig.Request(PartnerGroupServiceRig.Dept1).Service.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2 })).Total.Should().Be(4, "request mới đọc lại");
        (await export.SearchPagedAsync(new PartnerGroupSearchPagedCommand { HotelId = 2, Code = "B4" })).Total.Should().Be(1, "bộ lọc khác ⇒ khoá ảnh chụp khác ⇒ đọc lại");
    }
}
