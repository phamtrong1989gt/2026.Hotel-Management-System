using System.Linq.Expressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Domain;
using PTCore.Modules.Identity.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Dựng dịch vụ đợt 2 (ẩn danh hoá / gộp / sao chép — A-121) trên CÙNG DbContext / ngữ cảnh khách sạn / nhật ký của một <see cref="CustomerRequest"/> của <see cref="CustomerServiceRig"/>.
/// GATE-11 nhận bên đăng ký do ca test truyền vào; sự kiện qua <see cref="DispatchingEventPublisher"/> (ghi lại + tuỳ chọn chạy bên nhận / ném lỗi).
/// </summary>
public sealed class CustomerErasureHarness
{
    private CustomerErasureHarness(CustomerRequest request, CustomerErasureService erasure, CustomerCopyService copy, DispatchingEventPublisher events, ListLogger<CustomerErasureService> logs, FakeCustomerRowLock locks)
    {
        Locks = locks;
        Request = request;
        Erasure = erasure;
        Copy = copy;
        Events = events;
        Logs = logs;
    }

    public CustomerRequest Request { get; }

    public CustomerErasureService Erasure { get; }

    public CustomerCopyService Copy { get; }

    public DispatchingEventPublisher Events { get; }

    public ListLogger<CustomerErasureService> Logs { get; }

    /// <summary>Khoá hàng giả (SQLite không có LockRowsAsync).</summary>
    public FakeCustomerRowLock Locks { get; }

    /// <summary>Hàm làm gì: dựng dịch vụ đợt 2 cho đơn vị <paramref name="departmentId"/> với các bên đăng ký GATE-11 <paramref name="checks"/>.</summary>
    public static CustomerErasureHarness Build(CustomerServiceRig rig, int departmentId, params ICustomerGateCheck[] checks)
        => Build(rig, departmentId, _ => checks);

    /// <summary>Hàm làm gì: như trên nhưng bên đăng ký dựng trên CÙNG yêu cầu (cùng DbContext / giao dịch — SQLite một kết nối).</summary>
    public static CustomerErasureHarness Build(CustomerServiceRig rig, int departmentId, Func<CustomerRequest, ICustomerGateCheck[]> checksOf)
        => Build(rig, departmentId, checksOf, [CustomerServiceRig.Dept1, CustomerServiceRig.Dept2]);

    /// <summary>Hàm làm gì: như trên, người dùng có vai trò ở đúng các đơn vị <paramref name="roleDepartments"/> (tập khách sạn nguồn của sao chép — A-129 mục 3).</summary>
    public static CustomerErasureHarness Build(CustomerServiceRig rig, int departmentId, Func<CustomerRequest, ICustomerGateCheck[]> checksOf, int[] roleDepartments)
    {
        var request = rig.Request(departmentId);
        var checks = checksOf(request);
        var db = request.Db;
        var hotel = request.Hotel;
        var cache = new MemoryCache(new MemoryCacheOptions());
        var user = new FakeCurrentUserService(departmentId) { UserId = CustomerServiceRig.ActorId };
        var transaction = new TransactionExecutor(db);
        var events = new DispatchingEventPublisher();
        var hotels = new HotelRepository(db, cache);
        var gate = new CustomerGate(checks, hotel, hotels, NullLogger<CustomerGate>.Instance);
        var logs = new ListLogger<CustomerErasureService>();
        var locks = new FakeCustomerRowLock(id => request.Repository.AnyAsync(x => x.Id == id));   // cùng DbContext / giao dịch; khách sạn khác ⇒ không thấy như bản thật
        var roles = new Mock<IUserRoleDepartmentRepository>();
        roles.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<UserRoleDepartment, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<UserRoleDepartment, bool>> p, CancellationToken _, bool _) => roleDepartments.Select(d => new UserRoleDepartment { UserId = CustomerServiceRig.ActorId, RoleId = 1, DepartmentId = d }).Where(p.Compile()).ToList());

        var erasure = new CustomerErasureService(
            logs, request.Repository, request.Consents, new CommandRequestRepository(db, cache, hotel), new BatchOperationRepository(db, cache, hotel), new BatchOperationItemRepository(db, cache),
            hotels, hotel, gate, request.Log, user, transaction, events, locks);
        var copy = new CustomerCopyService(
            new ListLogger<CustomerCopyService>(), request.Repository, request.Consents, new CommandRequestRepository(db, cache, hotel), hotels, new GuestClassRepository(db, cache, hotel),
            Nationalities(rig), hotel, request.Log, user, transaction, roles.Object);
        return new CustomerErasureHarness(request, erasure, copy, events, logs, locks);
    }

    private static INationalityRepository Nationalities(CustomerServiceRig rig)
    {
        var mock = new Mock<INationalityRepository>();
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Nationality, bool>> p, CancellationToken _, bool _) => rig.Nationalities.Where(p.Compile()).ToList());
        return mock.Object;
    }
}
