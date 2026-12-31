using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Màn «Đồng bộ phòng trống» và hộp «Nhật ký Hotel Link» (F-16-05, F-16-08). Khách sạn LUÔN suy từ vai trò (A-83).</summary>
public interface IChannelSyncService : IService<ChannelChange>
{
    /// <summary>Số của PMS và dải số; KHÔNG gọi Hotel Link.</summary>
    Task<APIResponse<ChannelSyncBoardDTO>> Board(ChannelSyncRangeCommand model, CancellationToken ct = default);

    Task<APIResponse<ChannelSyncReadDTO>> ReadChannel(ChannelSyncRangeCommand model, CancellationToken ct = default);

    Task<APIResponse<ChannelSyncHoldsDTO>> Holds(ChannelSyncHoldsCommand model, CancellationToken ct = default);

    Task<APIResponse<ChannelSyncPushDTO>> Push(ChannelSyncPushCommand model, CancellationToken ct = default);

    Task<APIResponse<List<ChannelSyncLogDTO>>> SearchLogs(ChannelSyncLogSearchPagedCommand model, CancellationToken ct = default);

    Task<APIResponse<ChannelSyncLogDetailDTO>> GetLog(int id, CancellationToken ct = default);

    Task<APIResponse<List<ChannelSyncLogUserDTO>>> LogUsers(CancellationToken ct = default);
}
