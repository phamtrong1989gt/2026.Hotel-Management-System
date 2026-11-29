namespace App.Modules.PMS.Application.DTO;

/// <summary>Một lựa chọn của ô «Ca» ở hộp Mở ca (R-10-01-14): ca định nghĩa ĐANG DÙNG của khách sạn, sắp <c>Order</c> → <c>StartTime</c> → <c>Id</c>.</summary>
public class ShiftDefinitionOptionDTO
{
    /// <summary>Mã ca định nghĩa.</summary>
    public int Id { get; set; }

    /// <summary>Tên ca.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Giờ bắt đầu.</summary>
    public TimeOnly StartTime { get; set; }

    /// <summary>Giờ kết thúc (nhỏ hơn giờ bắt đầu ⇒ ca qua nửa đêm).</summary>
    public TimeOnly EndTime { get; set; }
}
