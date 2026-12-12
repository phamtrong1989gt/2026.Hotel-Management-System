namespace App.Modules.PMS.Application.DTO;

/// <summary>Dịch vụ doanh thu ĐANG DÙNG nhưng KHÔNG ghi được ở hộp «Thêm dịch vụ» (R-08-02-5): hộp chỉ HIỆN MỜ kèm nơi ghi được (dev «2b» 2026-12-10). Chỉ để hiển thị và mở đúng hộp — lệnh ghi dịch vụ vẫn từ chối.</summary>
public class FolioElsewhereServiceDTO
{
    /// <summary>Id dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Id loại dịch vụ (lọc theo loại đang chọn ở hộp).</summary>
    public int ServiceTypeId { get; set; }

    /// <summary>Tên loại dịch vụ.</summary>
    public string ServiceTypeName { get; set; } = string.Empty;

    /// <summary>Nơi ghi được: <c>compensation</c> · <c>roomCharge</c> · <c>cancelFee</c> · <c>discount</c>.</summary>
    public string Route { get; set; } = string.Empty;

    /// <summary>Mã gán của dịch vụ (màn tính tiền phòng mở đúng biến thể); trống với dịch vụ giảm giá.</summary>
    public string? BindingCode { get; set; }
}
