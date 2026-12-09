using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Test HÀNH VI NHẮM ĐÍCH của ba luật của loại dịch vụ mà màn hình KHÔNG đủ canh (máy chủ phải từ chối kể cả gọi thẳng API): (d) ba thuộc tính KHOÁ khi đã có dịch vụ — KEY_ATTRIBUTE_LOCKED (R-02-09-12/13) · (e) kiểm CHÉO Bản chất ↔ Loại thanh toán (R-02-09-8…10)
/// ở lệnh (<c>IValidatableObject</c> — dùng chung với «Kiểm tra» của Nhập Excel) lẫn dịch vụ · (f) chặn Ngừng sử dụng khi còn dịch vụ đang Sử dụng — HAS_ACTIVE_CHILD, đơn lẫn hàng loạt (R-02-09-16). Dịch vụ THẬT trên CSDL SQLite — xem <see cref="ServiceTypeRig"/>.
/// </summary>
public sealed class ServiceTypeRulesTests : IDisposable
{
    private readonly ServiceTypeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ═══ (d) Ba thuộc tính khoá ══════════════════════════════════════════════════

    /// <summary>
    /// (d) Loại CHƯA có dịch vụ: đổi tự do cả ba thuộc tính. Đã có dịch vụ (kể cả dịch vụ đã Ngừng sử dụng): đổi Bản chất / Gắn phòng / Loại thanh toán bị chặn — gọi thẳng <c>Service.Edit</c> — với lỗi đặt dưới đúng ô, nêu số + bảng, bản ghi nguyên vẹn, không nhật ký;
    /// đổi Mã / Tên vẫn được; Xoá bị chặn IN_USE nêu cùng số.
    /// </summary>
    [Fact]
    public async Task KeyAttributeLocked_DaCoDichVu_ChanDoiBaThuocTinh_KeCaGoiThang_ChuaCoDichVuThiDoiTuDo()
    {
        using var request = _rig.As(ServiceTypeRig.Dept1);
        var id = await request.CreateAsync(ServiceTypeRequest.Revenue("PHONG", "Phong"));

        // Chưa có dịch vụ ⇒ đổi tự do: Doanh thu / Gắn phòng Có → Thanh toán / Không / Đặt cọc.
        using (var free = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await free.UnchangedEditAsync(id);
            edit.Nature = EServiceTypeNature.Payment;
            edit.RequireRoom = false;
            edit.PaymentKind = EServiceTypePaymentKind.Deposit;
            var response = await free.EditStamped(edit);
            response.Status.Should().BeTrue(response.Message + " " + free.Errors);
            _rig.Rows("SELECT Nature, RequireRoom, PaymentKind FROM ServiceType").Should().Equal("1|0|1");
        }

        _rig.AddService(ServiceTypeRig.Hotel1, id, "DV1", active: true);
        _rig.AddService(ServiceTypeRig.Hotel1, id, "DV2", active: false);   // đã ngừng vẫn được đếm (R-02-09-12)
        var logsBefore = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        foreach (var (mutate, field) in new (Action<EditServiceTypeCommand>, string)[]
        {
            (c => { c.Nature = EServiceTypeNature.Revenue; c.PaymentKind = null; }, "Nature"),
            (c => c.RequireRoom = true, "RequireRoom"),
            (c => c.PaymentKind = EServiceTypePaymentKind.Refund, "PaymentKind"),
        })
        {
            using var locked = _rig.As(ServiceTypeRig.Dept1);
            var edit = await locked.UnchangedEditAsync(id);
            mutate(edit);
            var response = await locked.EditStamped(edit);

            response.Status.Should().BeFalse($"đổi {field} khi đã có dịch vụ phải bị chặn");
            response.Field.Should().Be(field, "lỗi đặt dưới đúng ô bị đổi");
            response.Message.Should().Contain("Không thể đổi vì đã có 2 bản ghi khác sử dụng").And.Contain("Service: 2").And.Contain("hãy tạo loại dịch vụ và dịch vụ mới");
            _rig.Rows("SELECT Nature, RequireRoom, PaymentKind FROM ServiceType").Single().Should().Be("1|0|1", "bản ghi nguyên vẹn");
        }
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logsBefore, "bị chặn thì không ghi nhật ký");

        using (var rename = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await rename.UnchangedEditAsync(id);
            edit.Name = "Dat coc";
            (await rename.EditStamped(edit)).Status.Should().BeTrue("Tên không thuộc ba thuộc tính khoá (Mã thì không đổi được sau khi tạo — R-02-09-24)");
        }

        using (var delete = _rig.As(ServiceTypeRig.Dept1))
        {
            var response = await delete.Service.Delete(id);
            response.Status.Should().BeFalse();
            response.Message.Should().Be("Không thể xoá vì đã có 2 bản ghi khác sử dụng");
            _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(1, "còn tham chiếu thì giữ bản ghi");
        }
    }

    // ═══ (e) Kiểm chéo Bản chất ↔ Loại thanh toán ════════════════════════════════

    /// <summary>
    /// (e) Luật chéo (cùng điều kiện CK_ServiceType_PaymentKind): Thanh toán ⇒ Loại thanh toán BẮT BUỘC 0..3; Doanh thu ⇒ PHẢI trống; Bản chất ngoài {0, 1} bị từ chối. Kiểm ở LỆNH (<c>Validator</c> — đường của hộp Thêm / Sửa và của lượt «Kiểm tra» của Nhập Excel)
    /// VÀ ở DỊCH VỤ (người gọi trực tiếp) — lỗi thiếu / thừa / ngoài miền cùng báo «Loại thanh toán không hợp lệ» dưới ô Loại thanh toán.
    /// </summary>
    [Theory]
    [InlineData(EServiceTypeNature.Revenue, null, true)]
    [InlineData(EServiceTypeNature.Revenue, EServiceTypePaymentKind.Payment, false)]     // thừa
    [InlineData(EServiceTypeNature.Payment, null, false)]                                 // thiếu
    [InlineData(EServiceTypeNature.Payment, EServiceTypePaymentKind.Payment, true)]
    [InlineData(EServiceTypeNature.Payment, EServiceTypePaymentKind.Receivable, true)]    // giá trị cuối 3
    [InlineData(EServiceTypeNature.Payment, (EServiceTypePaymentKind)4, false)]           // ngoài 0..3
    public async Task KiemCheo_BanChatVaLoaiThanhToan_ThieuThuaNgoaiMien_BiTuChoiOLenhVaODichVu(EServiceTypeNature nature, EServiceTypePaymentKind? kind, bool valid)
    {
        var command = new CreateServiceTypeCommand { Code = "MA", Name = "Ten", Nature = nature, RequireRoom = false, PaymentKind = kind };
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().Be(valid, "lệnh Thêm: " + string.Join("; ", errors.Select(e => e.ErrorMessage)));
        if (!valid) errors.Should().ContainSingle(e => e.ErrorMessage == "Loại thanh toán không hợp lệ" && e.MemberNames.Contains("PaymentKind"));

        using var request = _rig.As(ServiceTypeRig.Dept1);
        var response = await request.Service.Create(command);   // gọi thẳng dịch vụ, không qua bước kiểm của lệnh
        response.Status.Should().Be(valid, response.Message + " " + request.Errors);
        if (!valid)
        {
            response.Field.Should().Be("PaymentKind");
            response.Message.Should().Be("Loại thanh toán không hợp lệ");
            _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(0, "từ chối thì không ghi");
        }
        else
        {
            _rig.Rows("SELECT Nature, IFNULL(PaymentKind, 'null') FROM ServiceType").Single().Should().Be($"{(int)nature}|{(kind is null ? "null" : ((int)kind.Value).ToString())}");
        }

        // Bản chất ngoài miền và «chưa chọn» — Bản chất / Gắn phòng không có mặc định.
        var outOfRange = new CreateServiceTypeCommand { Code = "MA2", Name = "Ten 2", Nature = (EServiceTypeNature)2, RequireRoom = true };
        Validator.TryValidateObject(outOfRange, new ValidationContext(outOfRange), [], validateAllProperties: true).Should().BeFalse("Bản chất ngoài {0, 1}");
        var missing = new CreateServiceTypeCommand { Code = "MA3", Name = "Ten 3" };   // không chọn Bản chất, không chọn Gắn phòng
        var missingErrors = new List<ValidationResult>();
        Validator.TryValidateObject(missing, new ValidationContext(missing), missingErrors, validateAllProperties: true).Should().BeFalse();
        missingErrors.Select(e => e.ErrorMessage).Should().Contain(["Bản chất không được để trống", "Gắn phòng không được để trống"]);
    }

    // ═══ (f) Ngừng sử dụng khi còn dịch vụ đang Sử dụng ══════════════════════════

    /// <summary>
    /// (f) Còn dịch vụ ĐANG Sử dụng ⇒ tắt công tắc bị chặn HAS_ACTIVE_CHILD (đơn: lỗi dưới ô Trạng thái nêu số; lô: chặn RIÊNG dòng đó, dòng khác vẫn xử lý); chỉ còn dịch vụ ĐÃ NGỪNG thì ngừng được (cảnh báo M4 là bước của giao diện — máy chủ không ép);
    /// đếm theo lô cho hộp M6 nêu tổng + số đang Sử dụng; bật lại không điều kiện cha.
    /// </summary>
    [Fact]
    public async Task HasActiveChild_NgungSuDungBiChanKhiConDichVuDangSuDung_DonVaHangLoat()
    {
        using var setup = _rig.As(ServiceTypeRig.Dept1);
        var withActive = await setup.CreateAsync(ServiceTypeRequest.Revenue("A", "Co dich vu dang dung"));
        var onlyInactive = await setup.CreateAsync(ServiceTypeRequest.Revenue("B", "Chi con dich vu ngung"));
        var noServices = await setup.CreateAsync(ServiceTypeRequest.Revenue("C", "Khong co dich vu"));
        _rig.AddService(ServiceTypeRig.Hotel1, withActive, "A1", active: true);
        _rig.AddService(ServiceTypeRig.Hotel1, withActive, "A2", active: false);
        _rig.AddService(ServiceTypeRig.Hotel1, onlyInactive, "B1", active: false);

        // Đơn: còn dịch vụ đang Sử dụng ⇒ chặn, Field = Status, nêu số.
        using (var single = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await single.UnchangedEditAsync(withActive);
            edit.Status = false;
            var response = await single.EditStamped(edit);
            response.Status.Should().BeFalse();
            response.Field.Should().Be("Status");
            response.Message.Should().Contain("còn 1 dịch vụ đang Sử dụng");
            _rig.Rows($"SELECT Status FROM ServiceType WHERE Id = {withActive}").Should().Equal("1");
        }

        // Hộp M6: chỉ dòng ĐANG Sử dụng có tham chiếu; ActiveCount > 0 ⇒ «sẽ bị chặn».
        using (var count = _rig.As(ServiceTypeRig.Dept1))
        {
            var refs = await count.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [withActive, onlyInactive, noServices] });
            refs.Data!.Select(r => (r.Id, r.Count, r.ActiveCount)).Should().Equal([(withActive, 2, 1), (onlyInactive, 1, 0)]);
        }

        // Lô: dòng còn dịch vụ đang Sử dụng bị chặn riêng; dòng chỉ còn dịch vụ ngừng / không dịch vụ vẫn được ngừng.
        using (var batch = _rig.As(ServiceTypeRig.Dept1))
        {
            var result = await batch.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [withActive, onlyInactive, noServices] });
            result.Data!.SuccessIds.Should().BeEquivalentTo([onlyInactive, noServices]);
            result.Data.Failed.Should().ContainSingle(f => f.Id == withActive && f.Code == "HAS_ACTIVE_CHILD" && f.Message.Contains("còn 1 dịch vụ đang Sử dụng"));
            _rig.Rows("SELECT Id, Status FROM ServiceType ORDER BY Id").Should().Equal($"{withActive}|1", $"{onlyInactive}|0", $"{noServices}|0");
        }

        // Ngừng hết dịch vụ đang dùng rồi mới ngừng loại được (đơn); bật lại hàng loạt không điều kiện cha.
        _rig.Execute($"UPDATE \"Service\" SET Status = 0 WHERE ServiceTypeId = {withActive}");
        using (var done = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await done.UnchangedEditAsync(withActive);
            edit.Status = false;
            var response = await done.EditStamped(edit);
            response.Status.Should().BeTrue(response.Message + " " + done.Errors);
            _rig.Rows($"SELECT Status FROM ServiceType WHERE Id = {withActive}").Should().Equal("0");
        }
        using (var activate = _rig.As(ServiceTypeRig.Dept1))
        {
            var result = await activate.Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [withActive, onlyInactive, noServices] });
            result.Data!.SuccessIds.Should().BeEquivalentTo([withActive, onlyInactive, noServices]);
            _rig.Count("SELECT COUNT(*) FROM ServiceType WHERE Status = 1").Should().Be(3);
        }
    }
}
