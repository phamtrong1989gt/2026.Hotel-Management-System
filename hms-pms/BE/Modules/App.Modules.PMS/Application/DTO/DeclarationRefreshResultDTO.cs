namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả nút Làm mới dữ liệu (M3 — R-07-01-38): bốn số.</summary>
public class DeclarationRefreshResultDTO
{
    /// <summary>Số hồ sơ mới.</summary>
    public int Created { get; set; }

    /// <summary>Số hồ sơ cập nhật.</summary>
    public int Updated { get; set; }

    /// <summary>Số hồ sơ hết hiệu lực.</summary>
    public int Obsoleted { get; set; }

    /// <summary>Số phòng-đơn lỗi (nhóm lỗi được bỏ qua).</summary>
    public int FailedRooms { get; set; }
}
