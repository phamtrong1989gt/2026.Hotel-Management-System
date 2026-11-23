using App.Modules.PMS.Application.Events;
using PTCore.Application;
using PTCore.Modules.Identity.Application;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>Giả <see cref="IDepartmentDirectory"/> (danh bạ đơn vị của lõi — PMS CHỈ ĐỌC): danh sách đơn vị đặt tay; chỉ <see cref="ListAsync"/> được dịch vụ Hotel dùng.</summary>
public sealed class FakeDepartmentDirectory : IDepartmentDirectory
{
    /// <summary>Các đơn vị «đồng bộ từ SSO» — sửa trực tiếp trong test.</summary>
    public List<DepartmentRef> Items { get; } = [];

    /// <summary>Thêm một đơn vị.</summary>
    /// <param name="id">Id đơn vị.</param>
    /// <param name="code">Mã đơn vị.</param>
    /// <param name="name">Tên đơn vị.</param>
    /// <param name="active">Đang hoạt động.</param>
    public void Add(int id, string code, string name, bool active = true) => Items.Add(new DepartmentRef(id, name, null, active, Code: code));

    /// <inheritdoc />
    public Task<IReadOnlyList<DepartmentRef>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DepartmentRef>>(Items.ToList());

    /// <inheritdoc />
    public Task<IReadOnlyList<DepartmentRef>> ListCachedAsync(CancellationToken ct = default) => ListAsync(ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<DepartmentRef>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<DepartmentRef>>(Items.Where(d => ids.Contains(d.Id)).ToList());

    /// <inheritdoc />
    public Task<DepartmentRef?> FindAsync(int id, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(d => d.Id == id));

    /// <inheritdoc />
    public bool IsActive(int departmentId) => Items.Any(d => d.Id == departmentId && d.IsActive);
}

/// <summary>Giả <see cref="IEventPublisher"/>: ghi lại sự kiện đã phát; đặt <see cref="ThrowOnPublish"/> để giả MOD-11 TỪ CHỐI EV-18 (R-02-01-30).</summary>
public sealed class RecordingEventPublisher : IEventPublisher
{
    /// <summary>Các sự kiện đã phát (theo thứ tự).</summary>
    public List<object> Published { get; } = [];

    /// <summary>Khác null ⇒ <see cref="PublishAsync{TEvent}"/> ném lỗi này (sau khi bản ghi con đã ghi, TRƯỚC commit).</summary>
    public Exception? ThrowOnPublish { get; set; }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        if (ThrowOnPublish is not null) throw ThrowOnPublish;
        Published.Add(@event);
        return Task.CompletedTask;
    }
}

/// <summary>Bọc <see cref="ILogService"/> thật: đặt <see cref="Fail"/> để nhật ký ném lỗi giữa giao dịch (giả sự cố ở bước CUỐI của K77).</summary>
public sealed class SwitchableLogService : ILogService
{
    private readonly ILogService _inner;

    /// <summary>Tạo bộ bọc quanh <paramref name="inner"/>.</summary>
    /// <param name="inner">Nhật ký thật.</param>
    public SwitchableLogService(ILogService inner) => _inner = inner;

    /// <summary>Khi true, mọi lần ghi nhật ký ném <see cref="InvalidOperationException"/>.</summary>
    public bool Fail { get; set; }

    /// <summary>Các <c>Action</c> đã ghi thành công qua bộ bọc này.</summary>
    public List<string> Actions { get; } = [];

    /// <inheritdoc />
    public async Task AddLogAsync(long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
    {
        if (Fail) throw new InvalidOperationException("Nhật ký lỗi (thử)");
        await _inner.AddLogAsync(objectId, action, type, isSuccess);
        Actions.Add(action);
    }

    /// <inheritdoc />
    public async Task AddLogAsync(string objectName, long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
    {
        if (Fail) throw new InvalidOperationException("Nhật ký lỗi (thử)");
        await _inner.AddLogAsync(objectName, objectId, action, type, isSuccess);
        Actions.Add(action);
    }

    /// <inheritdoc />
    public async Task AddLogAsync(string objectName, string objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
    {
        if (Fail) throw new InvalidOperationException("Nhật ký lỗi (thử)");
        await _inner.AddLogAsync(objectName, objectId, action, type, isSuccess);
        Actions.Add(action);
    }
}

/// <summary>Giả <see cref="IUserMappingService"/>: không gắn gì (test không cần tên người dùng).</summary>
public sealed class NoOpUserMappingService : IUserMappingService
{
    /// <inheritdoc />
    public Task MapUserObjectsAsync<T>(List<T> dtos) where T : class => Task.CompletedTask;

    /// <inheritdoc />
    public Task MapUserObjectAsync<T>(T dto) where T : class => Task.CompletedTask;

    /// <inheritdoc />
    public Task MapUserObjectsAsync<T, TUserDTO>(List<T> dtos) where T : class where TUserDTO : class => Task.CompletedTask;

    /// <inheritdoc />
    public Task MapUserObjectAsync<T, TUserDTO>(T dto) where T : class where TUserDTO : class => Task.CompletedTask;
}
