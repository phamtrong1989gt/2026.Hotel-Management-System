namespace App.Modules.PMS.Application.DTO;

/// <summary>Khách ở ô tìm của người đặt / gán khách (VW-09, tối đa 20, chưa ẩn danh hoá): CHỈ mã hồ sơ, họ tên, điện thoại, email — số giấy tờ và ngày sinh KHÔNG ra ở quyền Index (A-109).</summary>
public class ReservationCustomerOptionDTO
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
}
