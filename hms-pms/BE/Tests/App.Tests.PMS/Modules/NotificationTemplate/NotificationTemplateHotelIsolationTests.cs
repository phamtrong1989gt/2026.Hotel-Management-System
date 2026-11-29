using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.NotificationTemplate.NotificationTemplateServiceRig;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>CÔ LẬP KHÁCH SẠN (R-14-01-1, A-10): khách sạn A không đọc / sửa / xoá / bật tắt / đếm được mẫu của khách sạn B, kể cả gọi thẳng theo Id; đơn và lô.</summary>
public sealed class NotificationTemplateHotelIsolationTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Đơn: đọc / sửa / xoá / đếm mẫu khách sạn khác ⇒ 403, hàng nguyên vẹn; danh sách và chip chỉ lọc.</summary>
    [Fact]
    public async Task ThaoTacDon_MauKhachSanKhac_403_HangNguyenVen()
    {
        var own = await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        var foreign = await _rig.CreateAsync(Rig.Dept2, "TPL_B", isActive: false);
        var command = await _rig.EditOfAsync(Rig.Dept2, foreign);
        command.Name = "Đổi trộm";

        var read = _rig.Request(Rig.Dept1);
        (await read.Service.GetById(foreign)).Status.Should().BeFalse();
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var edit = _rig.Request(Rig.Dept1);
        (await edit.Service.Edit(command)).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var remove = _rig.Request(Rig.Dept1);
        (await remove.Service.Delete(foreign)).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var count = _rig.Request(Rig.Dept1);
        (await count.Service.CountReferences(foreign)).Data.Should().BeNull();
        count.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        _rig.Rows($"SELECT Code, Name, HotelId, IsActive, IFNULL(UpdatedUser, '') FROM \"NotificationTemplate\" WHERE Id = {foreign}")
            .Should().Equal("TPL_B|Mẫu TPL_B|2|0|");

        var list = await _rig.Request(Rig.Dept1).Service.SearchPagedAsync(new NotificationTemplateSearchPagedCommand());
        list.Data!.Select(x => x.Id).Should().Equal(own);
        var chips = await _rig.Request(Rig.Dept1).Service.Count(new NotificationTemplateCountCommand());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1);
    }

    /// <summary>Lô: dòng khách sạn khác bị loại từng dòng (NOT_FOUND), không bị đổi / xoá; đếm theo lô ⇒ 403; quy tắc của khách sạn khác không tính vào phép đếm.</summary>
    [Fact]
    public async Task HangLoat_DongKhachSanKhac_BiLoai_KhongGhi()
    {
        var own = await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        var foreign = await _rig.CreateAsync(Rig.Dept2, "TPL_B");
        _rig.SeedRule(2, foreign);
        _rig.SeedRule(2, own);   // quy tắc của khách sạn KHÁC trỏ cùng Id — không được tính cho khách sạn 1

        var off = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new NotificationTemplateBatchDeactivateRequest { SelectedIds = [own, foreign] });
        off.Status.Should().BeTrue(off.Message);
        off.Data!.SuccessIds.Should().Equal(own);
        off.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));

        var on = await _rig.Request(Rig.Dept2).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [own] });
        on.Data!.Failed.Select(f => f.Code).Should().Equal("NOT_FOUND");

        var delete = await _rig.Request(Rig.Dept2).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [own], ConfirmIrreversible = true });
        delete.Data!.Failed.Select(f => f.Code).Should().Equal("NOT_FOUND");

        _rig.Rows("SELECT Id, IsActive FROM \"NotificationTemplate\" ORDER BY Id").Should().Equal($"{own}|0", $"{foreign}|1");

        var count = _rig.Request(Rig.Dept1);
        (await count.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] })).Data.Should().BeNull();
        count.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    /// <summary>Hai khách sạn được cùng Mã; trong một khách sạn trùng Mã (khác hoa thường, kể cả mẫu ngừng) bị từ chối (R-14-01-2, -3).</summary>
    [Fact]
    public async Task Ma_DuyNhatTheoKhachSan_KhongPhanBietHoaThuong()
    {
        await _rig.CreateAsync(Rig.Dept1, "TPL_A", isActive: false);
        await _rig.CreateAsync(Rig.Dept2, "TPL_A");

        var duplicate = await _rig.Request(Rig.Dept1).Service.Create(Rig.NewTemplate("  tpl_a "));

        duplicate.Status.Should().BeFalse();
        duplicate.Message.Should().Be("Mã đã tồn tại");
        duplicate.Field.Should().Be("Code");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(2);
    }
}
