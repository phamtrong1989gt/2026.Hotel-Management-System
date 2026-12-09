using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Danh sách «Phương thức cọc» của form Tạo đơn và dịch vụ chọn sẵn (F-06-02 R-06-02-37; trả bởi <see cref="IFolioDepositPoster.GetDepositChoicesAsync"/>).</summary>
public sealed class FolioDepositChoices
{
    /// <summary>Dịch vụ đặt cọc đang Sử dụng của khách sạn, theo Tên.</summary>
    public List<ReservationDepositServiceDTO> Services { get; init; } = [];

    /// <summary>Dịch vụ chọn sẵn: gán mã <c>DEPOSIT</c> (còn trong danh sách) ⇒ nó; không ⇒ danh sách một mục ⇒ mục đó; còn lại null.</summary>
    public int? DefaultServiceId { get; init; }
}
