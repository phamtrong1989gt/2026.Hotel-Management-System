using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// H1b qua <c>HotelScopeViolationFilter</c> (đúng bộ lọc action toàn cục của host, chạy tay quanh một «action» giả — CHƯA qua pipeline MVC thật):
/// (1) <b>KIỂM CHÉO #6</b> — controller <c>Hotel</c> (entity <c>Hotel</c> không có <c>HotelId</c>, không <c>IHotelScoped</c>) PHẢI chạy khi đơn vị của vai trò CHƯA ánh xạ khách sạn nào (khách sạn ĐẦU TIÊN, quản trị cấp công ty): bộ lọc chỉ đổi kết quả khi
/// repository / DbContext ghi vi phạm, mà vi phạm chỉ phát sinh khi đụng entity CÓ phạm vi ⇒ <c>HOTEL_NOT_ASSIGNED</c> không áp nhầm cho <c>Hotel</c> — KHÔNG cần đánh dấu controller / action.
/// (2) K77 hợp lệ không bị bộ lọc đổi kết quả; tham số khách sạn sai ⇒ 403 + nhật ký bảo mật (kể cả khi dịch vụ nuốt ngoại lệ kiểu <c>LogErrorAndReturn</c>).
/// </summary>
public sealed class NewHotelWriteFilterTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();
    private readonly Mock<ISecurityAuditSink> _audit = new();

    /// <summary>Khởi tạo <c>AppHttpContext</c> giả mà <c>LogErrorAndReturn</c> của lõi cần.</summary>
    public NewHotelWriteFilterTests() => HttpContextStub.EnsureInit();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<ActionExecutedContext> Run(HotelContext hotelContext, Func<Task<IActionResult>> action)
    {
        var filter = new HotelScopeViolationFilter(hotelContext, _audit.Object, NullLogger<HotelScopeViolationFilter>.Instance);
        var http = new DefaultHttpContext();
        var route = new RouteData();
        route.Values["controller"] = "Hotel";
        route.Values["action"] = "CreateHotel";
        var actionContext = new ActionContext(http, route, new ActionDescriptor());
        var executing = new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), new Dictionary<string, object?>(), controller: new object());
        ActionExecutedContext? executed = null;
        await filter.OnActionExecutionAsync(executing, async () =>
        {
            Exception? thrown = null;
            IActionResult? result = null;
            try { result = await action(); }
            catch (Exception ex) { thrown = ex; }
            executed = new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()) { Result = result, Exception = thrown };
            return executed;
        });
        return executed!;
    }

    private static string? ErrorCode(ActionExecutedContext executed) => executed.HttpContext.Response.Headers["X-Error-Code"].ToString();

    /// <summary>Các cách để đơn vị của vai trò «chưa ánh xạ khách sạn nào» (cùng một kết quả: ngữ cảnh rỗng).</summary>
    public static IEnumerable<object[]> EmptyContextCases()
    {
        foreach (var kind in new[] { HotelContextKind.Test, HotelContextKind.Operational })
            foreach (var scenario in new[] { "don-vi-chua-anh-xa", "khong-mang-don-vi", "vai-tro-khong-thuoc-tai-khoan", "resolver-loi-ha-tang" })
                yield return [kind, scenario];
    }

    /// <summary>Dựng một request theo kịch bản «ngữ cảnh rỗng» và trả (context, ngữ cảnh) ĐÃ qua <c>PrefetchAsync</c> như bộ lọc làm ở đầu action.</summary>
    private async Task<(HotelScopedDbContext Db, HotelContext Hotel)> EmptyRequestAsync(HotelContextKind kind, string scenario)
    {
        switch (scenario)
        {
            case "khong-mang-don-vi":
                return await _rig.RequestAsync(kind, 0);
            case "vai-tro-khong-thuoc-tai-khoan":
                _rig.Users.OnlyHolds((1, "admin", HotelScopeRig.Dept2));   // tài khoản 1 chỉ giữ «admin» ở đơn vị 22 — header đòi đơn vị 11
                return await _rig.RequestAsync(kind, HotelScopeRig.Dept1);
            case "resolver-loi-ha-tang":
                _rig.Resolver.Hook = _ => throw new TimeoutException("CSDL hết thời gian chờ");
                return await _rig.RequestAsync(kind, HotelScopeRig.Dept1);
            default:
                return await _rig.RequestAsync(kind, HotelScopeRig.DeptUnmapped);
        }
    }

    // ═══ KIỂM CHÉO #6 — controller Hotel (entity không phạm vi) khi ngữ cảnh rỗng ═══════════

    [Theory]
    [MemberData(nameof(EmptyContextCases))]
    public async Task ControllerHotel_KhiNguCanhRong_DocThemSuaXoa_KhongBiBoLocChanNham(HotelContextKind kind, string scenario)
    {
        var (db, hotel) = await EmptyRequestAsync(kind, scenario);
        var ok = new OkObjectResult("ổn");

        var executed = await Run(hotel, async () =>
        {
            var all = await db.Set<TestHotelRoot>().OrderBy(x => x.Id).ToListAsync();      // Search / GetById
            all.Should().HaveCountGreaterThanOrEqualTo(2);
            var created = new TestHotelRoot { Name = "KS-dau-tien" };
            db.Add(created);                                                                // Create (Hotel không có HotelId)
            await db.SaveChangesAsync();
            created.Name = "KS-dau-tien-sua";                                               // Edit
            await db.SaveChangesAsync();
            db.Remove(created);                                                             // (xoá thử — module thật không có Delete, chỉ để chứng minh không bị chặn)
            await db.SaveChangesAsync();
            return ok;
        });

        executed.Result.Should().BeSameAs(ok, "Hotel không phải entity có phạm vi ⇒ không HOTEL_NOT_ASSIGNED / HOTEL_ACCESS_DENIED dù đơn vị chưa ánh xạ khách sạn nào");
        executed.Exception.Should().BeNull();
        hotel.Violation.Should().BeNull();
        ErrorCode(executed).Should().BeNullOrEmpty();
        _audit.VerifyNoOtherCalls();
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task DoiChieu_CungNguCanhRong_NhungDungEntityCoPhamVi_VanBiChan400_NenKhongCanDanhDauControllerHotel(HotelContextKind kind)
    {
        // chứng minh «không cần đánh dấu» an toàn: cùng ngữ cảnh rỗng, chạm entity CÓ phạm vi vẫn bị chặn như trước (cờ không toàn cục).
        var (db, hotel) = await _rig.RequestAsync(kind, HotelScopeRig.DeptUnmapped);

        var executed = await Run(hotel, async () =>
        {
            db.Add(new TestHotelEntity { Name = "x", HotelId = 1 });
            await db.SaveChangesAsync();
            return new OkResult();
        });

        executed.Result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(400);
        ErrorCode(executed).Should().Be(HotelScopeErrorCodes.NotAssigned);
        _audit.Verify(a => a.SecurityBlocked("Hotel/CreateHotel", It.IsAny<string>()), Times.Once);
    }

    // ═══ K77 qua bộ lọc ═════════════════════════════════════════════════════════════

    [Theory]
    [MemberData(nameof(EmptyContextCases))]
    public async Task K77_KhachSanDau_NguCanhRong_QuaBoLoc_KetQuaGiuNguyen_KhongNhatKyBaoMat(HotelContextKind kind, string scenario)
    {
        var (db, hotel) = await EmptyRequestAsync(kind, scenario);
        var tax = new TestHotelRepository(db, _rig.Cache, hotel);
        var warehouse = new TestSoftDeleteRepository(db, _rig.Cache, hotel);
        var ok = new OkObjectResult("đã thêm khách sạn");
        int newHotelId = 0;

        var executed = await Run(hotel, async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var root = new TestHotelRoot { Name = "KS-dau-tien" };
            db.Add(root);
            await db.SaveChangesAsync();
            newHotelId = root.Id;
            for (var i = 1; i <= 3; i++) await tax.AddForNewHotelAsync(root, new TestHotelEntity { Name = $"Thue-{i}" });
            await warehouse.AddForNewHotelAsync(root, new TestSoftDeleteEntity { Name = "KHO_CHINH" });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return ok;
        });

        executed.Result.Should().BeSameAs(ok);
        hotel.Violation.Should().BeNull();
        _audit.VerifyNoOtherCalls();
        _rig.RawHotelRows().Count(x => x.HotelId == newHotelId).Should().Be(3);
        _rig.RawSoftDeleteRows().Count(x => x.HotelId == newHotelId).Should().Be(1);
    }

    [Theory]
    [MemberData(nameof(HotelScopeRig.Kinds), MemberType = typeof(HotelScopeRig))]
    public async Task K77_ThamSoKhachSanCoTuTruoc_DichVuNuotNgoaiLe_VanTra403_VaGhiNhatKyBaoMat(HotelContextKind kind)
    {
        var (db, hotel) = await _rig.RequestAsync(kind, HotelScopeRig.Dept1);
        var tax = new TestHotelRepository(db, _rig.Cache, hotel);

        var executed = await Run(hotel, async () =>
        {
            APIResponse<TestHotelEntity> response;
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync();
                // Id khách sạn do client đưa vào (không phải khách sạn vừa INSERT): dịch vụ lỗi tin tham số
                await tax.AddForNewHotelAsync(new TestHotelRoot { Id = 2, Name = "khach-san-khac" }, new TestHotelEntity { Name = "lach" });
                response = new APIResponse<TestHotelEntity> { Status = true };
            }
            catch (Exception ex)
            {
                response = ServiceBase.LogErrorAndReturn<TestHotelEntity>(NullLogger.Instance, ex);
            }
            return new OkObjectResult(response);
        });

        executed.Result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(403);
        ErrorCode(executed).Should().Be(HotelScopeErrorCodes.AccessDenied);
        _audit.Verify(a => a.AccessDenied("Hotel/CreateHotel", It.IsAny<string>()), Times.Once);
        _rig.RawHotelRows().Should().NotContain(x => x.Name == "lach");
    }
}
