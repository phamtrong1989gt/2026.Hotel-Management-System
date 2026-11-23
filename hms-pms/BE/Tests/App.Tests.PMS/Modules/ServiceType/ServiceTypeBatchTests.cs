using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Test HÀNH VI NHẮM ĐÍCH của thao tác HÀNG LOẠT (BatchDelete là Atomic + Irreversible; BatchActivate / BatchDeactivate non-atomic) trên CSDL SQLite thật với <c>BatchActionExecutor</c> thật — từng dòng độc lập (IN_USE · NOT_FOUND), thiếu xác nhận không xoá gì,
/// id của khách sạn khác lẫn trong lô ⇒ NOT_FOUND và hàng của khách sạn kia nguyên vẹn (R-02-09-16/18/19, H1). Xem <see cref="ServiceTypeRig"/>.
/// </summary>
public sealed class ServiceTypeBatchTests : IDisposable
{
    private readonly ServiceTypeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ═══ BatchDelete ═════════════════════════════════════════════════════════════

    /// <summary>
    /// (i) Lô [loại còn dịch vụ ĐÃ NGỪNG, loại còn dịch vụ ĐANG dùng, loại trống]: chỉ loại trống bị xoá; hai loại kia bị chặn IN_USE ĐỘC LẬP từng dòng, nêu đúng số dịch vụ (mọi dịch vụ, kể cả đã ngừng — R-02-09-19), hàng và dịch vụ nguyên vẹn.
    /// </summary>
    [Fact]
    public async Task BatchDelete_LoConDichVuNgungVaDangDung_ChiXoaLoaiTrong_HaiLoaiKiaInUseDocLapTungDong()
    {
        using var setup = _rig.As(ServiceTypeRig.Dept1);
        var onlyInactive = await setup.CreateAsync(ServiceTypeRequest.Revenue("A", "Chi con dich vu ngung"));
        var withActive = await setup.CreateAsync(ServiceTypeRequest.Revenue("B", "Co dich vu dang dung"));
        var empty = await setup.CreateAsync(ServiceTypeRequest.Revenue("C", "Loai trong"));
        _rig.AddService(ServiceTypeRig.Hotel1, onlyInactive, "A1", active: false);
        _rig.AddService(ServiceTypeRig.Hotel1, withActive, "B1", active: true);
        _rig.AddService(ServiceTypeRig.Hotel1, withActive, "B2", active: false);

        using var request = _rig.As(ServiceTypeRig.Dept1);
        var result = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [onlyInactive, withActive, empty], ConfirmIrreversible = true });

        result.Data.Should().NotBeNull(result.Message + " " + request.Errors);
        result.Data!.SuccessIds.Should().Equal([empty], "chỉ loại trống bị xoá");
        result.Data.Failed.Should().HaveCount(2);
        result.Data.Failed.Single(f => f.Id == onlyInactive).Should().Match<BatchActionFailure>(f => f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        result.Data.Failed.Single(f => f.Id == withActive).Should().Match<BatchActionFailure>(f => f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        _rig.Rows("SELECT Id FROM ServiceType ORDER BY Id").Should().Equal(onlyInactive.ToString(), withActive.ToString());
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(3, "dịch vụ không bị đụng tới");
    }

    /// <summary>(ii) Thiếu <c>ConfirmIrreversible</c> (ô «Tôi hiểu…» của hộp lõi): bộ chạy lô từ chối cả lô — không xoá gì, kể cả loại trống.</summary>
    [Fact]
    public async Task BatchDelete_ThieuConfirmIrreversible_TuChoiCaLo_KhongXoaGi()
    {
        using var setup = _rig.As(ServiceTypeRig.Dept1);
        var first = await setup.CreateAsync(ServiceTypeRequest.Revenue("A", "Loai trong A"));
        var second = await setup.CreateAsync(ServiceTypeRequest.Revenue("B", "Loai trong B"));

        using var request = _rig.As(ServiceTypeRig.Dept1);
        var result = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [first, second], ConfirmIrreversible = false });

        result.Status.Should().BeFalse("xoá thật không hoàn tác được ⇒ phải có xác nhận");
        (result.Data?.SuccessCount ?? 0).Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(2, "không xoá gì");
    }

    /// <summary>
    /// (iii) Id của khách sạn KHÁC lẫn trong lô: dòng đó NOT_FOUND (bộ chạy lô nạp qua context có phạm vi nên không thấy), hàng của khách sạn kia nguyên vẹn; dòng của mình vẫn xử lý đúng — trống thì xoá, còn dịch vụ thì IN_USE; không ghi vi phạm (lô chỉ lọc, không 403).
    /// </summary>
    [Fact]
    public async Task BatchDelete_IdKhachSanKhacLanTrongLo_DongDoNotFound_CacDongConLaiXuLyDung()
    {
        using var other = _rig.As(ServiceTypeRig.Dept2);
        var idOther = await other.CreateAsync(ServiceTypeRequest.Revenue("X", "Cua khach san 2"));
        using var setup = _rig.As(ServiceTypeRig.Dept1);
        var empty = await setup.CreateAsync(ServiceTypeRequest.Revenue("C", "Loai trong"));
        var used = await setup.CreateAsync(ServiceTypeRequest.Revenue("D", "Loai co dich vu"));
        _rig.AddService(ServiceTypeRig.Hotel1, used, "D1", active: true);

        using var request = _rig.As(ServiceTypeRig.Dept1);
        var result = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [empty, idOther, used], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal([empty]);
        result.Data.Failed.Single(f => f.Id == idOther).Code.Should().Be("NOT_FOUND");
        result.Data.Failed.Single(f => f.Id == used).Code.Should().Be("IN_USE");
        request.HotelCtx.Violation.Should().BeNull("hàm lô chỉ LỌC, không ghi vi phạm");
        _rig.Rows("SELECT Id, HotelId FROM ServiceType ORDER BY Id").Should().Equal($"{idOther}|2", $"{used}|1");
    }

    // ═══ BatchActivate / BatchDeactivate với id khách sạn khác ═══════════════════

    /// <summary>
    /// Đặt Sử dụng / Ngừng sử dụng hàng loạt với Id của khách sạn KHÁC lẫn trong lô: dòng đó NOT_FOUND và KHÔNG đổi trạng thái; dòng của mình xử lý bình thường (R-02-09-18, H1: bộ chạy lô nạp qua context có phạm vi).
    /// </summary>
    [Fact]
    public async Task BatchActivateVaDeactivate_IdKhachSanKhacLanTrongLo_NotFoundVaKhongDoiTrangThai()
    {
        using var other = _rig.As(ServiceTypeRig.Dept2);
        var activeOther = await other.CreateAsync(ServiceTypeRequest.Revenue("X", "Dang dung cua khach san 2"));
        var inactiveOther = await other.CreateAsync(ServiceTypeRequest.Revenue("Y", "Ngung cua khach san 2"));
        var edit = await other.UnchangedEditAsync(inactiveOther);
        edit.Status = false;
        (await other.Service.Edit(edit)).Status.Should().BeTrue();

        using var setup = _rig.As(ServiceTypeRig.Dept1);
        var mineInactive = await setup.CreateAsync(ServiceTypeRequest.Revenue("P", "Cua toi dang ngung"));
        var mineActive = await setup.CreateAsync(ServiceTypeRequest.Revenue("Q", "Cua toi dang dung"));
        var editMine = await setup.UnchangedEditAsync(mineInactive);
        editMine.Status = false;
        (await setup.Service.Edit(editMine)).Status.Should().BeTrue();

        using (var activate = _rig.As(ServiceTypeRig.Dept1))
        {
            var result = await activate.Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [mineInactive, inactiveOther] });
            result.Data!.SuccessIds.Should().Equal([mineInactive]);
            result.Data.Failed.Should().ContainSingle(f => f.Id == inactiveOther && f.Code == "NOT_FOUND");
            activate.HotelCtx.Violation.Should().BeNull();
        }

        using (var deactivate = _rig.As(ServiceTypeRig.Dept1))
        {
            var result = await deactivate.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [mineActive, activeOther] });
            result.Data!.SuccessIds.Should().Equal([mineActive]);
            result.Data.Failed.Should().ContainSingle(f => f.Id == activeOther && f.Code == "NOT_FOUND");
        }

        _rig.Rows("SELECT Id, HotelId, Status FROM ServiceType ORDER BY Id").Should().Equal(
            $"{activeOther}|2|1",       // khách sạn 2 — đang Sử dụng, không bị ngừng
            $"{inactiveOther}|2|0",     // khách sạn 2 — đang Ngừng, không bị bật
            $"{mineInactive}|1|1",      // đã bật
            $"{mineActive}|1|0");       // đã ngừng
    }
}
