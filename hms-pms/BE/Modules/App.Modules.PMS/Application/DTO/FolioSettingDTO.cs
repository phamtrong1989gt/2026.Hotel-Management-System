namespace App.Modules.PMS.Application.DTO;

/// <summary>Cấu hình Folio hiện hành (M25; R-08-10-3): chưa có dòng ⇒ <c>HasRow</c> false và ba giá trị mặc định 6 / 100 / tắt, KHÔNG tạo dòng. <c>Version</c> = <c>UpdatedDate ?? CreatedDate</c> (trống khi chưa có dòng) làm <c>ExpectedUpdatedDate</c>.</summary>
public class FolioSettingDTO
{
    /// <summary>Khách sạn đã có dòng cấu hình.</summary>
    public bool HasRow { get; set; }

    /// <summary>CF-08: số trang tối đa.</summary>
    public int MaxPage { get; set; } = Domain.FolioSetting.DefaultMaxPage;

    /// <summary>CF-43: số lượng tối đa của một dòng.</summary>
    public decimal MaxQuantity { get; set; } = Domain.FolioSetting.DefaultMaxQuantity;

    /// <summary>CF-46: cho nhập tay tiền giờ khi thiếu mốc giờ.</summary>
    public bool AllowManualHourPrice { get; set; }

    /// <summary>Phiên bản so sánh: <c>UpdatedDate ?? CreatedDate</c>; trống khi chưa có dòng.</summary>
    public DateTime? Version { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Tên khách sạn ở tiêu đề hộp.</summary>
    public string? HotelName { get; set; }
}
