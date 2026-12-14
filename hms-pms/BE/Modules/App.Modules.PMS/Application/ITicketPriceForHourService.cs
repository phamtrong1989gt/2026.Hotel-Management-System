using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ màn «Giá theo giờ» (F-04-02): đọc theo nhóm đối tác, lưu cả bảng, xoá bảng.</summary>
public interface ITicketPriceForHourService : IService<TicketPriceForHour>
{
    /// <summary>Dữ liệu của màn cho một nhóm đối tác trong khách sạn đang mở.</summary>
    Task<APIResponse<TicketPriceForHourBoardDTO>> GetBoardAsync(GetTicketPriceForHourBoardCommand command, CancellationToken ct = default);

    /// <summary>Lưu cả bảng (tạo hoặc sửa) trong một giao dịch. <paramref name="canRemoveTiers"/> = người gọi giữ quyền Xoá (controller kiểm).</summary>
    Task<APIResponse<TicketPriceForHourTableDTO>> SaveTableAsync(SaveTicketPriceForHourTableCommand command, bool canRemoveTiers, CancellationToken ct = default);

    /// <summary>Xoá một bảng cùng mọi mốc.</summary>
    Task<APIResponse<TicketPriceForHourTableDTO>> DeleteTableAsync(DeleteTicketPriceForHourTableCommand command, CancellationToken ct = default);
}
