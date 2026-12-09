using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.PaymentMethod;

/// <summary>
/// Đợt sửa A-145 (review toàn bộ danh mục 2026-12-03, Lô 1) cho hình thức thanh toán: (1) mốc <c>updatedDate</c> đi vòng JSON của MVC (giao diện nhận rồi gửi lại nguyên chuỗi) vẫn khớp theo tick ⇒ Sửa qua;
/// (2) trùng Tên khi tranh chấp (dòng trùng chen vào TRONG giao dịch ghi) ⇒ chỉ mục duy nhất chặn, phong bì mang khoá trường <c>Name</c>, không ghi.
/// </summary>
public sealed class PaymentMethodA145Tests : IDisposable
{
    private const int Dept1 = PaymentMethodServiceRig.Dept1;
    private readonly PaymentMethodServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Json_MocTraVeQuaMvc_GuiLaiNguyenChuoi_SuaKhop()
    {
        var id = await _rig.CreateAsync(Dept1, "TM", "Tien mat");
        var first = await _rig.Request(Dept1).Service.Edit(new EditPaymentCommand { Id = id, Code = "TM", Name = "Tien mat 2", Status = true, ExpectedUpdatedDate = _rig.Stamp(id) });
        first.Status.Should().BeTrue("lần sửa đầu để UpdatedDate có đủ 7 chữ số lẻ: " + first.Message);
        var dto = (await _rig.Request(Dept1).Service.GetById(id)).Data!;
        var raw = CatalogMvcJson.RawDate(dto, "updatedDate");   // chuỗi giao diện nhận (DateTimeZoneHandling.Local)

        var command = CatalogMvcJson.Read<EditPaymentCommand>($$"""{"id":{{id}},"code":"TM2","name":"Tien mat 3","status":true,"expectedUpdatedDate":"{{raw}}"}""");
        var response = await _rig.Request(Dept1).Service.Edit(command);

        response.Status.Should().BeTrue($"mốc đi vòng JSON của MVC phải khớp theo tick ({raw}): {response.Message}");
        _rig.Rows($"SELECT Code, Name FROM \"Payment\" WHERE Id = {id}").Should().Equal("TM2|Tien mat 3");
    }

    [Fact]
    public async Task Them_TrungTenKhiTranhChap_ChiMucChan_TraFieldName_KhongGhi()
    {
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(
            "INSERT INTO \"Payment\" (HotelId, Code, Name, Status, CreatedDate, CreatedUser) VALUES (1, 'KHAC', 'Tien mat', 1, '2026-01-01 00:00:00', 0)");   // dòng trùng Tên chen vào sau bước kiểm trước

        var response = await _rig.Request(Dept1).Service.Create(new CreatePaymentCommand { Code = "TM", Name = "Tien mat", Status = true });

        (response.Status, response.Message, response.Field).Should().Be((false, "Tên hình thức thanh toán 'Tien mat' đã tồn tại", "Name"));
        _rig.Rows("SELECT COUNT(*) FROM \"Payment\"").Should().Equal(["0"], "cả giao dịch đã huỷ");
    }
}
