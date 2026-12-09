using App.Tests.PMS.Modules.Complaint;

namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>
/// Review toàn bộ danh mục 2026-12-03 (A-145, Lô 5): (1) DTO trả <c>HotelId</c> của khách sạn suy từ vai trò (CHỈ trả về — giao diện dừng Lưu khi bản đọc lại thuộc khách sạn khác bản đang hiện; khuôn NotificationSetting);
/// (2) bắt xung đột bằng helper LÕI (<c>IsUniqueViolation</c> + <c>SqlConcurrencyErrors.IsDeadlock</c>) thay <c>ConcurrentWriteConflict</c> tự viết — nạn nhân deadlock 1205 vẫn ⇒ câu «người khác vừa lưu», không ghi, không lưu <c>RequestId</c>.
/// </summary>
public sealed class DeclarationSettingHotelIdTests : IDisposable
{
    private const string ConflictMessage = "Cấu hình vừa được người khác lưu, vui lòng tải lại rồi lưu lại.";

    private readonly DeclarationSettingRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xem_TraHotelIdCuaVaiTro_MoiKhachSanMotMa()
    {
        var one = await _rig.Request(DeclarationSettingRig.Dept1).Service.GetSettingAsync();
        var two = await _rig.Request(DeclarationSettingRig.Dept2).Service.GetSettingAsync();

        (one.Data.HotelId, one.Data.HotelName).Should().Be((1, "Khách sạn Một"));
        (two.Data.HotelId, two.Data.HotelName).Should().Be((2, "Khách sạn Hai"), "giao diện so mã này để nhận ra khách sạn đổi giữa chừng");
    }

    [Fact]
    public async Task Luu_KetQuaMangHotelIdCuaKhachSanDaGhi()
    {
        var saved = await _rig.Request(DeclarationSettingRig.Dept2).Service.Edit(DeclarationSettingRig.Command("r-hotel"));

        saved.Status.Should().BeTrue(saved.Message);
        saved.Data.Item!.HotelId.Should().Be(2);
    }

    [Fact]
    public async Task Luu_Deadlock_BaoNguoiKhacVuaLuu_KhongGhi_KhongLuuRequestId_GuiLaiChayDuoc()
    {
        var request = _rig.Request(beforeTransaction: () => throw new FakeDeadlockException());

        var result = await request.Service.Edit(DeclarationSettingRig.Command("r-dl"));

        (result.Status, result.Message).Should().Be((false, ConflictMessage), "deadlock 1205 nhận qua SqlConcurrencyErrors của lõi");
        _rig.SettingCount().Should().Be(0);
        _rig.RequestCount().Should().Be(0);
        _rig.LogLines().Should().BeEmpty();

        var again = await _rig.Request().Service.Edit(DeclarationSettingRig.Command("r-dl"));
        again.Status.Should().BeTrue(again.Message);
        _rig.SettingCount().Should().Be(1);
    }
}
