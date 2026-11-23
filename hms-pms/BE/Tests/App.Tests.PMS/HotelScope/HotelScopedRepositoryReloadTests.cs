using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// <c>ReloadEntityAsync</c> (A-84 mục E): chỉ nạp lại thực thể ĐANG được theo dõi ở trạng thái Unchanged / Modified (không dùng làm đường nạp hàng tuỳ ý), và thực thể kiểu T ngoài phạm vi khách sạn đang chọn bị từ chối.
/// </summary>
public sealed class HotelScopedRepositoryReloadTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ThucTheCuaMinhDangTheoDoi_NapLaiDuoc_BoThayDoiChuaLuu()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var entity = (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[0], asNoTracking: false))!;
        entity.Name = "sua-chua-luu";   // Modified

        await s.Repo.ReloadEntityAsync(entity);
        entity.Name.Should().Be("H1-A");
    }

    [Fact]
    public async Task ThucTheRoi_Added_Deleted_BiTuChoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);

        var detached = new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "x" };
        await FluentActions.Awaiting(() => s.Repo.ReloadEntityAsync(detached)).Should().ThrowAsync<InvalidOperationException>("thực thể rời — không dùng ReloadEntityAsync để nạp hàng tuỳ ý theo Id");

        var added = new TestHotelEntity { Name = "moi" };
        await s.Repo.AddAsync(added);
        await FluentActions.Awaiting(() => s.Repo.ReloadEntityAsync(added)).Should().ThrowAsync<InvalidOperationException>();

        var own = (await s.Repo.GetByIdAsync(_rig.Hotel1Ids[0], asNoTracking: false))!;
        s.Repo.Delete(own);
        await FluentActions.Awaiting(() => s.Repo.ReloadEntityAsync(own)).Should().ThrowAsync<InvalidOperationException>("thực thể đã đánh dấu xoá");
    }

    [Fact]
    public async Task ThucTheKhachSanKhacDangTheoDoi_BiTuChoi()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var foreign = s.Db.Attach(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 2, Name = "H2-A" }).Entity;   // Unchanged, thuộc khách sạn 2

        await FluentActions.Awaiting(() => s.Repo.ReloadEntityAsync(foreign)).Should().ThrowAsync<HotelAccessDeniedException>();
        s.Context.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task NguCanhRong_BiChan_VoiThucTheKieuT()
    {
        var s = _rig.Hotel(HotelScopeRig.DeptUnmapped);
        var attached = s.Db.Attach(new TestHotelEntity { Id = _rig.Hotel1Ids[0], HotelId = 1, Name = "H1-A" }).Entity;

        await FluentActions.Awaiting(() => s.Repo.ReloadEntityAsync(attached)).Should().ThrowAsync<HotelContextRequiredException>();
    }
}
