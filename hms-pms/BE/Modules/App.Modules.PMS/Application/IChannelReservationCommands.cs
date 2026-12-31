using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Ba biến thể lệnh đặt phòng CHỈ cổng kênh dùng: cùng đường ghi của <see cref="IReservationService"/> nhưng nhận thêm <see cref="ChannelReservationOverride"/>. <c>internal</c> có chủ đích:
/// API / controller Đặt phòng và các lệnh công khai không có tham số này (R-16-07-15; test <c>ChannelReservationGatewayTests</c> canh).
/// </summary>
internal interface IChannelReservationCommands
{
    Task<APIResponse<ReservationSaveResultDTO>> CreateForChannelAsync(CreateReservationCommand model, ChannelReservationOverride channel, CancellationToken ct);

    Task<APIResponse<ReservationRoomSaveResultDTO>> AddRoomForChannelAsync(AddReservationRoomCommand model, ChannelReservationOverride channel, CancellationToken ct);

    Task<APIResponse<ReservationRoomSaveResultDTO>> EditRoomForChannelAsync(EditReservationRoomCommand model, ChannelReservationOverride channel, CancellationToken ct);
}
