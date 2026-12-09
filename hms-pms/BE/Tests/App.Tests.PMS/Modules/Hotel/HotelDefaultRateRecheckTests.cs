using System.Data;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// A-145 (dev chốt 2026-12-03 — ảnh hưởng TIỀN, phía Hotel của cặp Tax ↔ Hotel): lệnh Sửa khách sạn ĐỔI mức thuế / phí dịch vụ mặc định ⇒ kiểm LẠI «mức còn, đang Sử dụng, đúng loại» TRONG giao dịch ghi SERIALIZABLE ngay trước khi ghi
/// (HotelService.Edit + CheckDefaultRatesAsync). «Người khác» = câu SQL thô chạy qua <c>HookableCurrentUserService.OnUserIdRead</c> — lần đầu dịch vụ đọc UserId là SAU bước kiểm sớm, TRƯỚC giao dịch ghi.
/// Chiều ngược (Tax Sửa / Xoá đọc mặc định của Hotel trong giao dịch SERIALIZABLE): <c>TaxAndServiceChargeConcurrencyTests</c>. Bế tắc thật giữa hai giao dịch SERIALIZABLE: CHƯA thử trên SQL Server (SQLite không có khoá khoảng).
/// </summary>
public sealed class HotelDefaultRateRecheckTests : IDisposable
{
    /// <summary>Đơn vị của vai trò gán khách sạn 1 (= khách sạn K77 đầu tiên của giàn) — đọc chéo mức thuế phí cần ngữ cảnh khách sạn (GAP G10).</summary>
    private readonly HotelServiceRig _rig = new(roleHotelId: 1);

    private const string DefaultRateInvalid = "Chọn mức đang Sử dụng của khách sạn này";

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private string Defaults() => _rig.Rows("SELECT CAST(DefaultTaxRate AS REAL) || '/' || CAST(DefaultServiceCharge AS REAL) FROM Hotel").Single();

    /// <summary>
    /// Đổi thuế mặc định 10 → 8 (mức 8 Sử dụng lúc kiểm sớm) nhưng người khác NGỪNG mức 8 trước giao dịch ghi ⇒ từ chối dưới ô DefaultTaxRate, KHÔNG ghi, KHÔNG nhật ký; giao dịch SERIALIZABLE.
    /// Bỏ lần kiểm lại trong giao dịch ⇒ ca này ĐỎ (mặc định trỏ mức Ngừng sử dụng).
    /// </summary>
    [Fact]
    public async Task DoiThueMacDinh_MucBiNgungChenTruocGhi_TuChoiDuoiO_KhongGhi()
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;
        _rig.Isolations.Clear();
        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.DefaultTaxRate = 8m;
        _rig.ServiceUser.OnUserIdRead = () => _rig.Execute("UPDATE \"TaxAndServiceCharge\" SET Status = 0 WHERE Type = 0 AND CAST(Percentage AS REAL) = 8");

        var result = await _rig.EditAsync(edit);

        (result.Status, result.Message, result.Field).Should().Be((false, DefaultRateInvalid, "DefaultTaxRate"), _rig.Errors);
        Defaults().Should().Be("10.0/5.0", "mặc định không trỏ mức vừa Ngừng sử dụng");
        _rig.LogActions().Count.Should().Be(logsBefore, "không nhật ký");
        _rig.Isolations.Should().Equal(IsolationLevel.Serializable);
    }

    /// <summary>Cùng kịch bản với phí dịch vụ: người khác XOÁ mức phí 7 trước giao dịch ghi ⇒ từ chối dưới ô DefaultServiceCharge, không ghi.</summary>
    [Fact]
    public async Task DoiPhiMacDinh_MucBiXoaChenTruocGhi_TuChoiDuoiO_KhongGhi()
    {
        var id = await _rig.CreateAsync();
        _rig.Execute($"INSERT INTO \"TaxAndServiceCharge\" (HotelId, Type, Percentage, Status, CreatedDate, CreatedUser) VALUES ({id}, 1, 7, 1, '2026-01-01 00:00:00', 0)");
        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.DefaultServiceCharge = 7m;
        _rig.ServiceUser.OnUserIdRead = () => _rig.Execute("DELETE FROM \"TaxAndServiceCharge\" WHERE Type = 1 AND CAST(Percentage AS REAL) = 7");

        var result = await _rig.EditAsync(edit);

        (result.Status, result.Message, result.Field).Should().Be((false, DefaultRateInvalid, "DefaultServiceCharge"), _rig.Errors);
        Defaults().Should().Be("10.0/5.0");
    }

    /// <summary>Đổi mức mặc định hợp lệ ⇒ ghi trong MỘT giao dịch SERIALIZABLE; không đổi mức (chỉ đổi tên) ⇒ giữ mức cô lập mặc định (không khoá khoảng bảng mức thuế phí).</summary>
    [Fact]
    public async Task DoiMucHopLe_GhiSerializable_KhongDoiMuc_KhongSerializable()
    {
        var id = await _rig.CreateAsync();
        _rig.Isolations.Clear();
        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.DefaultTaxRate = 8m;

        (await _rig.EditAsync(edit)).Status.Should().BeTrue(_rig.Errors);

        Defaults().Should().Be("8.0/5.0");
        _rig.Isolations.Should().Equal(IsolationLevel.Serializable);

        _rig.Db.ChangeTracker.Clear();
        _rig.Isolations.Clear();
        var rename = HotelServiceRig.UnchangedEdit(id, name: "Doi ten");
        rename.DefaultTaxRate = 8m;
        (await _rig.EditAsync(rename)).Status.Should().BeTrue(_rig.Errors);
        _rig.Isolations.Should().ContainSingle().Which.Should().NotBe(IsolationLevel.Serializable);
        _rig.ServiceLog.Entries.Should().NotContain(e => e.Level >= LogLevel.Error);
    }
}
