using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Khoá ngoại tới entity theo khách sạn phải CÙNG khách sạn (A-84 mục 4; INV-37 của SRS). <c>RequireSameHotelAsync</c> NÉM nên không thể bỏ qua kết quả (khác khách sạn ⇒ <see cref="HotelAccessDeniedException"/> 403; không tồn tại ⇒
/// <see cref="HotelReferenceNotFoundException"/>); <c>ExistsInSameHotelAsync</c> trả <c>bool</c> (cùng khách sạn <c>true</c>, không tồn tại <c>false</c>, khách sạn KHÁC ⇒ vẫn ném 403); khoá ngoại tuỳ chọn <c>null</c> ⇒ hợp lệ;
/// repository không có phạm vi ⇒ từ chối chạy. Gate chặn việc gọi <c>ExistsInSameHotelAsync</c> như câu lệnh trần (bỏ qua kết quả) — xem <c>HotelScopeArchitectureTests</c>.
/// </summary>
public sealed class HotelScopeReferenceTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ═══ ExistsInSameHotelAsync (bool) ═════════════════════════════════════════════

    [Fact]
    public async Task Exists_CungKhachSan_True_KhongTonTai_False_KhachSanKhac_TuChoi403()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);

        (await s.Repo.ExistsInSameHotelAsync(_rig.Hotel1Ids[0])).Should().BeTrue();
        (await s.Repo.ExistsInSameHotelAsync(987654)).Should().BeFalse("không tồn tại — dịch vụ trả lỗi «không tìm thấy» theo nghiệp vụ của nó (PHẢI dùng kết quả)");
        await FluentActions.Awaiting(() => s.Repo.ExistsInSameHotelAsync(_rig.Hotel2Ids[0])).Should().ThrowAsync<HotelAccessDeniedException>("tham chiếu sang bản ghi của khách sạn khác — từ chối, không trả false");
        s.Context.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task Exists_KhoaNgoaiTuyChon_Null_LaTrue_KhongHoiCoSoDuLieu()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        int? none = null;
        int? other = _rig.Hotel2Ids[0];

        (await s.Repo.ExistsInSameHotelAsync(none)).Should().BeTrue();
        await FluentActions.Awaiting(() => s.Repo.ExistsInSameHotelAsync(other)).Should().ThrowAsync<HotelAccessDeniedException>();
    }

    // ═══ RequireSameHotelAsync (NÉM — không thể quên kiểm kết quả) ═════════════════════

    [Fact]
    public async Task Require_CungKhachSan_KhongNem()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);

        await s.Repo.RequireSameHotelAsync(_rig.Hotel1Ids[0]);
        await s.Repo.RequireSameHotelAsync((int?)_rig.Hotel1Ids[1]);
        await s.Repo.RequireSameHotelAsync((int?)null);   // khoá ngoại tuỳ chọn trống
        s.Context.Violation.Should().BeNull();
    }

    [Fact]
    public async Task Require_KhachSanKhac_Nem403_KhongTonTai_NemKhongTimThay()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);

        await FluentActions.Awaiting(() => s.Repo.RequireSameHotelAsync(_rig.Hotel2Ids[0])).Should().ThrowAsync<HotelAccessDeniedException>();
        s.Context.Violation.Should().BeOfType<HotelAccessDeniedException>("ghi vi phạm để bộ lọc trả 403");

        var missing = await FluentActions.Awaiting(() => s.Repo.RequireSameHotelAsync(987654)).Should().ThrowAsync<HotelReferenceNotFoundException>();
        missing.Which.Should().BeAssignableTo<ArgumentException>("lọt ra bộ xử lý toàn cục thì thành InvalidData chứ không phải ServerError");
        (missing.Which.EntityName, missing.Which.ReferencedId).Should().Be(("TestHotelEntity", 987654));
    }

    [Fact]
    public async Task NguCanhRong_BiChan_CaHaiHam()
    {
        var s = _rig.Hotel(HotelScopeRig.DeptUnmapped);
        await FluentActions.Awaiting(() => s.Repo.ExistsInSameHotelAsync(_rig.Hotel1Ids[0])).Should().ThrowAsync<HotelContextRequiredException>();
        await FluentActions.Awaiting(() => s.Repo.RequireSameHotelAsync(_rig.Hotel1Ids[0])).Should().ThrowAsync<HotelContextRequiredException>();
    }

    [Fact]
    public async Task RepositoryKhongCoPhamVi_TuChoiChay_CaHaiHam()
    {
        using var raw = _rig.NewRawDb();
        var unscoped = new EntityBaseRepository<TestHotelEntity>(raw, _rig.Cache);

        await FluentActions.Awaiting(() => unscoped.ExistsInSameHotelAsync(1)).Should().ThrowAsync<InvalidOperationException>("ExistsAsync của repository không phạm vi không ném 403 — helper không bảo đảm gì ở đó");
        await FluentActions.Awaiting(() => unscoped.RequireSameHotelAsync(1)).Should().ThrowAsync<InvalidOperationException>();
    }
}
