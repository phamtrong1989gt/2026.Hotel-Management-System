using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Màn «Đơn từ kênh» (F-16-06, F-16-07): xem danh sách, chi tiết và các việc người dùng làm trên đơn.</summary>
public interface IChannelOrderService : IService<ChannelOrder>
{
    Task<APIResponse<List<ChannelOrderDTO>>> SearchPagedAsync(ChannelOrderSearchPagedCommand command, CancellationToken ct = default);

    Task<APIResponse<List<StatusCountDTO<EChannelOrderStatus>>>> Count(ChannelOrderCountCommand command, CancellationToken ct = default);

    Task<APIResponse<ChannelOrderStatusDTO>> GetStatus(CancellationToken ct = default);

    Task<APIResponse<ChannelOrderDetailDTO>> GetById(int id, CancellationToken ct = default);

    Task<APIResponse<ChannelOrderPullDTO>> PullNow(CancellationToken ct = default);

    Task<APIResponse<ChannelOrderActionDTO>> Retry(ChannelOrderActionCommand command, CancellationToken ct = default);

    Task<APIResponse<bool>> MarkHandled(ChannelOrderHandleCommand command, CancellationToken ct = default);

    Task<APIResponse<bool>> Ignore(ChannelOrderReasonCommand command, CancellationToken ct = default);

    Task<APIResponse<ChannelOrderActionDTO>> ApplyOverbook(ChannelOrderReasonCommand command, CancellationToken ct = default);
}
