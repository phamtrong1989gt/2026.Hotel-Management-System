using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Đổi vi phạm phạm vi thành HTTP đúng (A-82 mục 2 và 4): bản ghi khách sạn khác ⇒ 403 (+ <c>X-Error-Code</c> + nhật ký bảo mật); đơn vị chưa gán khách sạn ⇒ 400 «Đơn vị hiện tại chưa được gán khách sạn».
/// Lõi chỉ ánh xạ <c>AuthenticationRequiredException</c> → 401 còn dịch vụ sinh ra bắt mọi ngoại lệ (<c>LogErrorAndReturn</c> ⇒ 200 + Status=false) nên bộ lọc đọc <see cref="IHotelContext.Violation"/> do repository ghi — test bên dưới
/// mô phỏng đúng kiểu dịch vụ đó để chứng minh 403 / 400 vẫn ra.
/// </summary>
public sealed class HotelScopeViolationFilterTests : IDisposable
{
    private readonly HotelScopeRig _rig = new();
    private readonly Mock<ISecurityAuditSink> _audit = new();
    private readonly ListLogger<HotelScopeViolationFilter> _filterLog = new();

    /// <summary>Khởi tạo <c>AppHttpContext</c> giả mà <c>LogErrorAndReturn</c> / <c>APIResponseWith</c> của lõi cần (ngôn ngữ phản hồi).</summary>
    public HotelScopeViolationFilterTests() => HttpContextStub.EnsureInit();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Chạy bộ lọc quanh một «action» giả; trả về ngữ cảnh đã thực thi (Result / Exception sau bộ lọc).</summary>
    private async Task<ActionExecutedContext> Run(HotelContext hotelContext, Func<Task<IActionResult>> action)
    {
        var filter = new HotelScopeViolationFilter(hotelContext, _audit.Object, _filterLog);
        var http = new DefaultHttpContext();
        var route = new RouteData();
        route.Values["controller"] = "Reservation";
        route.Values["action"] = "GetById";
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

    [Fact]
    public async Task KhongViPham_KetQuaGiuNguyen()
    {
        var ok = new OkObjectResult("ổn");
        var executed = await Run(_rig.NewContext(HotelScopeRig.Dept1), () => Task.FromResult<IActionResult>(ok));

        executed.Result.Should().BeSameAs(ok);
        _audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NgoaiLeCuaNguoiKhac_KhongBiDung()
    {
        var executed = await Run(_rig.NewContext(HotelScopeRig.Dept1), () => throw new InvalidOperationException("lỗi khác"));

        executed.Exception.Should().BeOfType<InvalidOperationException>();
        executed.ExceptionHandled.Should().BeFalse();
        _audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BanGhiKhachSanKhac_NgoaiLeLotRa_Tra403()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var executed = await Run(s.Context, async () =>
        {
            await s.Repo.GetByIdAsync(_rig.Hotel2Ids[0]);
            return new OkResult();
        });

        executed.Result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(403);
        executed.Exception.Should().BeNull();
        executed.ExceptionHandled.Should().BeTrue();
        ErrorCode(executed).Should().Be(HotelScopeErrorCodes.AccessDenied);
        _audit.Verify(a => a.AccessDenied("Reservation/GetById", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task DichVuBatNgoaiLeKieuLogErrorAndReturn_VanTra403()
    {
        // Mô phỏng dịch vụ sinh ra: try { repo... } catch (Exception ex) { return _logger.LogErrorAndReturn<T>(ex); } — ngoại lệ KHÔNG lọt ra, action trả 200 + Status=false.
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var executed = await Run(s.Context, async () =>
        {
            APIResponse<TestHotelEntity> response;
            try
            {
                var entity = await s.Repo.GetByIdAsync(_rig.Hotel2Ids[0]);
                response = new APIResponse<TestHotelEntity> { Status = true, Data = entity! };
            }
            catch (Exception ex)
            {
                response = ServiceBase.LogErrorAndReturn<TestHotelEntity>(NullLogger.Instance, ex);
            }
            return new OkObjectResult(response);
        });

        executed.Result.Should().BeOfType<StatusCodeResult>("dịch vụ đã nuốt ngoại lệ nhưng repository đã ghi vi phạm vào ngữ cảnh — bộ lọc thay kết quả 200 bằng 403")
            .Which.StatusCode.Should().Be(403);
        ErrorCode(executed).Should().Be(HotelScopeErrorCodes.AccessDenied);
        _audit.Verify(a => a.AccessDenied(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task NguCanhRong_Tra400VoiThongDiepRoRang()
    {
        var s = _rig.Hotel(HotelScopeRig.DeptUnmapped);
        var executed = await Run(s.Context, async () =>
        {
            try { await s.Repo.GetAllAsync(); }
            catch (Exception ex) { return new OkObjectResult(ServiceBase.LogErrorAndReturn<object>(NullLogger.Instance, ex)); }
            return new OkResult();
        });

        var result = executed.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(400);
        var body = result.Value.Should().BeOfType<APIResponse<object>>().Subject;
        body.Status.Should().BeFalse();
        body.ErrorCode.Should().Be(ResponseCode.InvalidData);
        body.Message.Should().Be("Đơn vị hiện tại chưa được gán khách sạn");
        ErrorCode(executed).Should().Be(HotelScopeErrorCodes.NotAssigned);
        _audit.Verify(a => a.SecurityBlocked("Reservation/GetById", It.IsAny<string>()), Times.Once);
        _audit.Verify(a => a.AccessDenied(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ResolverLoi_DichVuNuotNgoaiLe_VanTra400_KhongPhaiServerError()
    {
        // A-84 mục E + vòng bốn mục 3: bộ tra khách sạn ném lỗi hạ tầng ⇒ HotelResolveFailedException ghi vào ngữ cảnh ⇒ 400 mã RIÊNG HOTEL_RESOLVE_FAILED («thử lại sau»), KHÔNG phải «chưa gán khách sạn»; ghi nhật ký Error kèm lỗi gốc; không ghi sự kiện bảo mật; không để dịch vụ đổi thành 200 + ServerError.
        _rig.Resolver.Hook = _ => Task.FromException(new TimeoutException("bộ tra khách sạn chậm"));
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var executed = await Run(s.Context, async () =>
        {
            try { await s.Repo.GetAllAsync(); }
            catch (Exception ex) { return new OkObjectResult(ServiceBase.LogErrorAndReturn<object>(NullLogger.Instance, ex)); }
            return new OkResult();
        });

        var result = executed.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(400);
        result.Value.Should().BeOfType<APIResponse<object>>().Which.Message.Should().Be("Không xác định được khách sạn của đơn vị hiện tại, thử lại sau");
        ErrorCode(executed).Should().Be(HotelScopeErrorCodes.ResolveFailed);
        _audit.Verify(a => a.SecurityBlocked(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        var logged = _filterLog.Entries.Should().ContainSingle(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Error).Which;
        logged.Exception.Should().BeOfType<HotelResolveFailedException>().Which.InnerException.Should().BeOfType<TimeoutException>("filter ghi cả lỗi gốc (InnerException), không chỉ thông điệp");
    }

    [Fact]
    public async Task ViPhamTuLopLuuCuaContext_AddLogAsyncTuLuu_DichVuNuotNgoaiLe_VanTra403()
    {
        // Thực thể rời giả mạo + bước «nhật ký tự SaveChanges trên cùng context» (lỗ chặn 1 của review) — ngoại lệ phát ra từ HotelScopedDbContext, không từ repository.
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var executed = await Run(s.Context, async () =>
        {
            try
            {
                s.Repo.Update(new TestHotelEntity { Id = _rig.Hotel2Ids[0], HotelId = 1, Name = "cuop" });
                await s.Db.SaveChangesAsync();   // = LogService.AddLogAsync → SaveChangesAsync
                return new OkResult();
            }
            catch (Exception ex)
            {
                return new OkObjectResult(ServiceBase.LogErrorAndReturn<object>(NullLogger.Instance, ex));
            }
        });

        executed.Result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(403);
        ErrorCode(executed).Should().Be(HotelScopeErrorCodes.AccessDenied);
        _rig.RawHotelRows().Single(x => x.Id == _rig.Hotel2Ids[0]).Name.Should().Be("H2-A");
    }

    [Fact]
    public async Task BoLoc_PhanGiaiKhachSanBatDongBoODauAction_TruocKhiActionChay()
    {
        // A-84 vòng ba mục 4: ở thời điểm action chạy, khách sạn ĐÃ được phân giải (resolver đã gọi đúng một lần) nên mọi truy vấn / hàm đồng bộ chỉ đọc giá trị đã nhớ.
        var hotel = _rig.NewContext(HotelScopeRig.Dept1);
        int? seenInsideAction = null;
        var callsWhenActionStarts = -1;
        var executed = await Run(hotel, () =>
        {
            callsWhenActionStarts = _rig.Resolver.Calls;
            seenInsideAction = hotel.GetHotelId();   // đường ĐỒNG BỘ — chỉ chạy được vì filter đã phân giải trước
            return Task.FromResult<IActionResult>(new OkResult());
        });

        callsWhenActionStarts.Should().Be(1, "filter gọi PrefetchAsync TRƯỚC next()");
        seenInsideAction.Should().Be(1);
        executed.Result.Should().BeOfType<OkResult>();
    }

    [Fact]
    public async Task BoLoc_PrefetchLoiHaTang_ActionKhongDungDuLieuCoPhamVi_VanChayBinhThuong()
    {
        _rig.Resolver.Hook = _ => Task.FromException(new TimeoutException("bộ tra khách sạn chậm"));
        var hotel = _rig.NewContext(HotelScopeRig.Dept1);
        var ok = new OkObjectResult("không đụng khách sạn");

        var executed = await Run(hotel, () => Task.FromResult<IActionResult>(ok));

        executed.Result.Should().BeSameAs(ok, "resolver hỏng không được làm hỏng endpoint không dùng repository có phạm vi (SSO, danh mục dùng chung…)");
        hotel.Violation.Should().BeNull();
        _audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NgoaiLeVaViPhamCungLuc_ThayKetQuaVaGoNgoaiLe()
    {
        var s = _rig.Hotel(HotelScopeRig.Dept1);
        var executed = await Run(s.Context, async () =>
        {
            await s.Repo.GetByIdAsync(_rig.Hotel2Ids[0]);   // ném HotelAccessDeniedException
            return new OkResult();
        });

        executed.Exception.Should().BeNull("ngoại lệ vi phạm đã được đổi thành 403, không để lọt sang bộ xử lý lỗi toàn cục (sẽ thành 200 + ServerError)");
    }
}
