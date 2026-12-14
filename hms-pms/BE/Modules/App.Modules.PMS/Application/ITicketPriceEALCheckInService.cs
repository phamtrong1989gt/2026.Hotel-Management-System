using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ màn «Phụ phí đến sớm và về muộn» (F-04-03): đọc theo nhóm đối tác, lưu cả bảng, xoá bảng.</summary>
public interface ITicketPriceEALCheckInService : IService<TicketPriceEALCheckIn>
{
    /// <summary>Dữ liệu của màn cho một nhóm đối tác trong khách sạn đang mở.</summary>
    Task<APIResponse<TicketPriceEALBoardDTO>> GetBoardAsync(GetTicketPriceEALBoardCommand command, CancellationToken ct = default);

    /// <summary>Lưu cả bảng (tạo hoặc sửa) trong một giao dịch. <paramref name="canRemoveTiers"/> = người gọi giữ quyền Xoá (controller kiểm).</summary>
    Task<APIResponse<TicketPriceEALTableDTO>> SaveTableAsync(SaveTicketPriceEALTableCommand command, bool canRemoveTiers, CancellationToken ct = default);

    /// <summary>Xoá một bảng cùng mọi mốc.</summary>
    Task<APIResponse<TicketPriceEALTableDTO>> DeleteTableAsync(DeleteTicketPriceEALTableCommand command, CancellationToken ct = default);
}
