using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cửa gọi module Đối tác cho «Tạo đối tác từ khách này» (R-03-03-56): ghi bằng ĐÚNG đường Thêm đối tác (<see cref="IPartnerService"/> <c>Create</c>), không sao chép luật,
/// nhưng nhật ký của đối tác được ghi dưới đối tượng <c>Partner</c> (không lẫn vào lịch sử của khách) và chỉ còn «Tên trường: đã đổi», không giá trị (dev chốt 2026-11-26).
/// </summary>
public interface ICustomerPartnerGateway
{
    /// <summary>Hàm làm gì: thêm đối tác theo luật của module Partner trong giao dịch đang mở của nơi gọi.</summary>
    /// <param name="command">Lệnh thêm đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi nguyên văn của module Partner.</returns>
    Task<APIResponse<PartnerDTO>> CreateAsync(CreatePartnerCommand command, CancellationToken ct = default);
}
