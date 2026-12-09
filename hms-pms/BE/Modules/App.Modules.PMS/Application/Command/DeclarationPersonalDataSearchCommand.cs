using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm của ba thẻ dữ liệu cá nhân (M13…M15 — R-07-06-27…30).</summary>
public class DeclarationPersonalDataSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Thẻ: 0 Đã dọn (mặc định) · 1 Chờ dọn khi hết thời hạn lưu · 2 Hết thời hạn lưu.</summary>
    public byte? View { get; set; }

    /// <summary>Mã khách (thẻ Đã dọn).</summary>
    public int? CustomerId { get; set; }

    /// <summary>Từ ngày dọn (thẻ Đã dọn).</summary>
    public DateTime? DateFrom { get; set; }

    /// <summary>Đến ngày dọn (thẻ Đã dọn).</summary>
    public DateTime? DateTo { get; set; }
}
