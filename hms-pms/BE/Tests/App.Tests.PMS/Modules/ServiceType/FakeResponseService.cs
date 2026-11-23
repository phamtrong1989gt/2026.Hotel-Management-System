using MapsterMapper;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Giả <see cref="IResponseService"/> CHỈ thật ở <see cref="WithSearchPaged{TEntity, TDto}"/> (ánh xạ từng dòng bằng Mapster của module, giữ nguyên Total / PageIndex / PageSize của kết quả phân trang) — đủ để thử SearchPaged và Xuất Excel
/// (kẹp cỡ trang 50 / 100, thứ tự mặc định); các hàm dựng phản hồi còn lại KHÔNG được dịch vụ ServiceType dùng nên ném lỗi nếu bị gọi nhầm.
/// </summary>
public sealed class FakeResponseService : IResponseService
{
    private readonly IMapper _mapper;

    /// <summary>Tạo bản giả với bộ ánh xạ của module (<c>PmsMappingProfile</c>).</summary>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    public FakeResponseService(IMapper mapper) => _mapper = mapper;

    /// <inheritdoc />
    public Task<APIResponse<List<TDto>>> WithSearchPaged<TEntity, TDto>(APIResponse<List<TEntity>> entities) where TDto : class
        => Task.FromResult(new APIResponse<List<TDto>>
        {
            Status = entities.Status,
            Message = entities.Message,
            PageIndex = entities.PageIndex,
            PageSize = entities.PageSize,
            Total = entities.Total,
            Data = (entities.Data ?? []).Select(e => _mapper.Map<TDto>(e!)).ToList(),
        });

    /// <inheritdoc />
    public APIResponse<TDto> StatusOk<TDto>(object entity, string? message = null) => throw new NotSupportedException();

    /// <inheritdoc />
    public APIResponse<TDto> StatusInvalidData<TDto>(object entity) => throw new NotSupportedException();

    /// <inheritdoc />
    public APIResponse<TDto> StatusNotOk<TDto>(object entity) => throw new NotSupportedException();

    /// <inheritdoc />
    public APIResponse<TDto> WithStatus<TDto>(bool status, object entity, ResponseCode errorCode, params string[] errorCodeParam) => throw new NotSupportedException();

    /// <inheritdoc />
    public APIResponse<TDto> WithMessage<TDto>(bool status, string message) => throw new NotSupportedException();

    /// <inheritdoc />
    public APIResponse<TDto> DecodingFailed<TDto>(object entity) => throw new NotSupportedException();
}
