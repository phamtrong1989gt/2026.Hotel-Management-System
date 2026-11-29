using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="ICustomerPartnerGateway"/>: dựng dịch vụ đối tác với bộ ghi nhật ký <see cref="CustomerPartnerLogService"/>. Lý do: <c>PartnerService</c> ghi nhật ký không nêu đối tượng nên lõi lấy tên
/// CONTROLLER của request — gọi từ <c>CustomerController</c> thì dòng nhật ký (có tên, điện thoại) sẽ hiện ở lịch sử của một KHÁCH có Id trùng Id đối tác. Bộ ghi đó còn bỏ mọi giá trị, chỉ giữ «Tên trường: đã đổi» (R-03-03-58).
/// </summary>
public sealed class CustomerPartnerGateway : ICustomerPartnerGateway
{
    private readonly ILogService _logService;
    private readonly Func<ILogService, IPartnerService> _partnerServiceFactory;

    /// <summary>Hàm làm gì: khởi tạo cửa gọi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logService">Nhật ký thao tác của database Operational.</param>
    /// <param name="partnerServiceFactory">Dựng dịch vụ đối tác dùng một bộ ghi nhật ký cho trước (cùng DbContext / giao dịch của request).</param>
    public CustomerPartnerGateway(ILogService logService, Func<ILogService, IPartnerService> partnerServiceFactory)
    {
        _logService = logService;
        _partnerServiceFactory = partnerServiceFactory;
    }

    /// <inheritdoc />
    public Task<APIResponse<PartnerDTO>> CreateAsync(CreatePartnerCommand command, CancellationToken ct = default)
        => _partnerServiceFactory(new CustomerPartnerLogService(_logService)).Create(command, ct);
}
