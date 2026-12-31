using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Trang «Cấu hình Hotel Link» của khách sạn đang mở (MOD-16 · F-16-01, F-16-02). Khách sạn LUÔN suy từ vai trò (A-83).</summary>
public interface IChannelConfigService : IService<ChannelConnection>
{
    /// <param name="requestBaseUrl">Địa chỉ của chính yêu cầu — dùng cho webhook khi máy chủ không khai địa chỉ công khai.</param>
    /// <param name="ct">Token huỷ.</param>
    Task<APIResponse<ChannelConnectionDTO>> GetAsync(string requestBaseUrl, CancellationToken ct = default);

    Task<APIResponse<bool>> SetActive(SetChannelActiveCommand model, CancellationToken ct = default);

    Task<APIResponse<bool>> SaveConnection(SaveChannelConnectionCommand model, CancellationToken ct = default);

    Task<APIResponse<bool>> SaveRoomMap(SaveChannelRoomMapCommand model, CancellationToken ct = default);

    Task<APIResponse<bool>> SaveDefaults(SaveChannelDefaultsCommand model, CancellationToken ct = default);

    Task<APIResponse<bool>> SaveSchedule(SaveChannelScheduleCommand model, CancellationToken ct = default);

    Task<APIResponse<bool>> TestConnection(CancellationToken ct = default);

    Task<APIResponse<List<ChannelRoomOptionDTO>>> FetchRoomTypes(CancellationToken ct = default);
}
