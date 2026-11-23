using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// THIẾU NGỮ CẢNH ⇒ CHẶN (fail-closed — A-82 mục 4, A-83): đơn vị chưa gán khách sạn, hoặc request không mang đơn vị (<c>DepartmentId</c> = 0), mà đụng repository có phạm vi thì MỌI hàm ném
/// <see cref="HotelContextRequiredException"/> «Đơn vị hiện tại chưa được gán khách sạn»; không đọc, không ghi gì.
/// </summary>
public sealed class HotelScopedRepositoryMissingContextTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    public static IEnumerable<object[]> ThieuNguCanh() => new[]
    {
        new object[] { HotelScopeRig.DeptUnmapped },   // đơn vị chưa gán khách sạn
        new object[] { 0 },                            // request không mang header RoleCode
    };

    [Theory]
    [MemberData(nameof(ThieuNguCanh))]
    public async Task MoiHamDoc_BiChan(int departmentId)
    {
        var s = _rig.Hotel(departmentId);
        var repo = s.Repo;
        var calls = new Dictionary<string, Func<Task>>
        {
            ["GetAll"] = () => repo.GetAllAsync(),
            ["GetAll(predicate)"] = () => repo.GetAllAsync(x => true),
            ["GetById"] = () => repo.GetByIdAsync(1),
            ["GetByIds"] = () => repo.GetByIdsAsync([1]),
            ["GetByIds(rỗng)"] = () => repo.GetByIdsAsync([]),
            ["FirstOrDefault"] = () => repo.FirstOrDefaultAsync(x => true),
            ["Find"] = () => repo.FindAsync(1),
            ["Exists"] = () => repo.ExistsAsync(1),
            ["SearchPaged"] = () => repo.SearchPagedAsync(1, 10),
            ["SearchPagedByCursor"] = () => repo.SearchPagedByCursorAsync(10, x => true, q => q.OrderBy(x => x.Id), x => x.Id),
            ["Search"] = () => repo.SearchAsync(),
            ["Search(asNoTracking)"] = () => repo.SearchAsync(true),
            ["Search<TResult>"] = () => repo.SearchAsync<string>(select: x => x.Name),
            ["SearchTop"] = () => repo.SearchTopAsync(5),
            ["Count"] = () => repo.CountAsync(x => true),
            ["Sum"] = () => repo.SumAsync(x => true, x => x.Amount),
            ["Any"] = () => repo.AnyAsync(x => true),
            ["GetSingle"] = () => repo.GetSingleAsync(true, x => true),
            ["GetSingle(ignoreQueryFilter)"] = () => repo.GetSingleAsync(true, true, x => true),
            ["GetAllFromHotel"] = () => repo.GetAllFromHotelAsync(2),
            ["AddAsync"] = () => repo.AddAsync(new TestHotelEntity { Name = "x" }),
            ["AddRange"] = () => repo.AddRangeAsync([new TestHotelEntity { Name = "x" }]),
            ["DeleteWhereAsync"] = () => repo.DeleteWhereAsync(x => true),
        };

        foreach (var (name, call) in calls)
        {
            var ex = await Record.ExceptionAsync(call);
            ex.Should().BeOfType<HotelContextRequiredException>($"{name} phải bị chặn khi ngữ cảnh khách sạn rỗng");
            ex!.Message.Should().Contain("Đơn vị hiện tại chưa được gán khách sạn");
        }

        // hàm đồng bộ
        Record.Exception(() => repo.Add(new TestHotelEntity { Name = "x" })).Should().BeOfType<HotelContextRequiredException>();
        Record.Exception(() => repo.Update(new TestHotelEntity { Id = 1, Name = "x" })).Should().BeOfType<HotelContextRequiredException>();
        Record.Exception(() => repo.Delete(new TestHotelEntity { Id = 1, Name = "x" })).Should().BeOfType<HotelContextRequiredException>();
        Record.Exception(() => repo.DeleteWhere(x => true)).Should().BeOfType<HotelContextRequiredException>();

        s.Context.Violation.Should().BeOfType<HotelContextRequiredException>("ghi vào ngữ cảnh để bộ lọc trả 400");
        _rig.RawHotelRows().Should().HaveCount(4, "không có gì được ghi");
    }

    [Fact]
    public async Task ChiGoiResolverMotLan_VaKhongGoiKhiThieuDonVi()
    {
        var unmapped = _rig.Hotel(HotelScopeRig.DeptUnmapped);
        await Record.ExceptionAsync(() => unmapped.Repo.GetAllAsync());
        await Record.ExceptionAsync(() => unmapped.Repo.CountAsync(x => true));
        _rig.Resolver.Calls.Should().Be(1, "kết quả «chưa ánh xạ» cũng được nhớ trong request");

        var noDepartment = _rig.Hotel(0);
        await Record.ExceptionAsync(() => noDepartment.Repo.GetAllAsync());
        _rig.Resolver.Calls.Should().Be(1, "không có DepartmentId thì không hỏi resolver");
    }
}
