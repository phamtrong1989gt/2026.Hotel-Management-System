using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Cài <see cref="IChannelReservationCommands"/> trên đúng thân giao dịch của Tạo đơn / Thêm phòng / Sửa phòng-đơn (không chép luật).</summary>
public partial class ReservationService : IChannelReservationCommands
{
    Task<APIResponse<ReservationSaveResultDTO>> IChannelReservationCommands.CreateForChannelAsync(CreateReservationCommand model, ChannelReservationOverride channel, CancellationToken ct)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCreateAsync(requestId, model, true, timeout, ct, channel), null, ct);

    Task<APIResponse<ReservationRoomSaveResultDTO>> IChannelReservationCommands.AddRoomForChannelAsync(AddReservationRoomCommand model, ChannelReservationOverride channel, CancellationToken ct)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunAddRoomAsync(requestId, model, true, timeout, ct, channel), null, ct);

    Task<APIResponse<ReservationRoomSaveResultDTO>> IChannelReservationCommands.EditRoomForChannelAsync(EditReservationRoomCommand model, ChannelReservationOverride channel, CancellationToken ct)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunEditRoomAsync(requestId, model, false, timeout, ct, channel), null, ct);
}
