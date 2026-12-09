using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Shift;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>
/// Vòng sửa #27: (1) thứ tự khoá TX-14 của K33 / K34 / K35 — chia sẻ TimeSystem TRƯỚC, độc quyền hàng Shift CỦA KHOẢN SAU, cả hai trong giao dịch (R-10-08-20);
/// (2) lệnh không mang <c>[MaxLength]</c> ở ô chữ (dev chốt Q2) — độ dài đếm SAU khi cắt ở dịch vụ; (3) báo cáo bàn giao trả <c>SuggestedOpeningCash</c> / <c>OpeningDelta</c> (sửa lỗi của #26).
/// </summary>
public sealed class ShiftCashMovementLockAndBindingTests : IDisposable
{
    private readonly CashRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static void AssertLockOrder(List<string> journal, int shiftId)
    {
        journal.Should().HaveCount(2, string.Join(" | ", journal));
        journal[0].Should().StartWith("time:").And.EndWith("tx=True");
        journal[1].Should().Be($"shift:{shiftId}:tx=True");
    }

    [Fact]
    public async Task Huy_KhoaTimeSystemRoiKhoaCaCuaKhoan_TrongGiaoDich()
    {
        var shiftId = await _rig.OpenAsync();
        var id = await _rig.AddAsync(CashRig.Drop(10m, "d"));
        var request = _rig.Request();

        (await request.Service.Void(CashRig.Void(id))).Status.Should().BeTrue();

        AssertLockOrder(request.Journal, shiftId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task XacNhanTuChoi_KhoaTimeSystemRoiKhoaCaCuaKhoan_KhongPhaiCaNguoiDuyet(bool confirm)
    {
        _rig.SetLimit(1, 1m);
        var ownerShift = await _rig.OpenAsync();
        await _rig.OpenAsync(ShiftRig.Manager);   // người duyệt cũng có ca — khoá phải là ca CỦA KHOẢN
        var id = await _rig.AddAsync(CashRig.Payout(10m, "p"));
        var request = _rig.Request(ShiftRig.Manager);

        var response = confirm ? await request.Service.Confirm(CashRig.Decide(id)) : await request.Service.Reject(CashRig.Decide(id));

        response.Status.Should().BeTrue(response.Message);
        AssertLockOrder(request.Journal, ownerShift);
    }

    public static TheoryData<object> PaddedCommands => new()
    {
        new AddShiftCashMovementCommand { Type = EShiftCashMovementType.NopKet, Amount = 1m, Reason = "  " + new string('a', 500) + "  ", Recipient = " " + new string('b', 200) + " ", RequestId = "r" },
        new VoidShiftCashMovementCommand { MovementId = 1, VoidReason = "  " + new string('a', 500) + "  ", RequestId = "r" },
        new DecideShiftCashMovementCommand { MovementId = 1, DecisionNote = "  " + new string('a', 500) + "  ", RequestId = "r" },
    };

    [Theory]
    [MemberData(nameof(PaddedCommands))]
    public void Lenh_KhongChanDoDaiTruocKhiCat_ODichVuDem(object command)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), results, validateAllProperties: true)
            .Should().BeTrue("500 ký tự + khoảng trắng hai đầu phải tới được dịch vụ (Q2): " + string.Join(" | ", results.Select(r => r.ErrorMessage)));
    }

    [Fact]
    public async Task Ghi_LyDo500SauKhiCat_CoKhoangTrangHaiDau_DuocGhi_501ThiLoiLength()
    {
        await _rig.OpenAsync();
        (await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 1m, "   " + new string('a', 500) + "   ", requestId: "ok"))).Status.Should().BeTrue();
        (await _rig.Request().Service.Add(CashRig.Add(EShiftCashMovementType.NopKet, 1m, new string('a', 501), requestId: "long"))).Data.ResultCode.Should().Be("LENGTH");
    }

    [Fact]
    public async Task BaoCaoBanGiao_SoBanGiaoVaChenhLechDauCa_DuocTra_SuaLoi26()
    {
        var first = await _rig.OpenAsync(opening: 100_000m);
        _rig.Shift.Base.Execute($"UPDATE \"Shift\" SET Status = 1, CountedCash = 500000, ClosedAt = '2026-01-01 10:00:00' WHERE Id = {first}");
        var open = await _rig.Shift.Request().Service.Open(_rig.Shift.OpenCommand(600_000m, "open-2", reason: "Thêm tiền lẻ"));
        open.Status.Should().BeTrue(open.Message);

        var (_, _, _, report) = await _rig.ShiftNumbersAsync(open.Data.ShiftId);

        report.SuggestedOpeningCash.Should().Be(500_000m, "số bàn giao do máy chủ lưu lúc Mở ca (R-10-05-15)");
        report.OpeningDelta.Should().Be(100_000m, "tiền đầu ca lúc mở − số bàn giao");
    }
}
