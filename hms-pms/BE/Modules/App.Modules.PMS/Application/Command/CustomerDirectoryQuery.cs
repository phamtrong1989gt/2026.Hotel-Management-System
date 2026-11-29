namespace App.Modules.PMS.Application.Command;

/// <summary>Đầu vào chung của một lời gọi VW-09: khách sạn, module đọc và DANH SÁCH CỘT cần (R-03-03-52). Cột <c>Id</c> và <c>HotelId</c> luôn được trả.</summary>
public class CustomerDirectoryQuery
{
    /// <summary>Khách sạn — bắt buộc, bằng khách sạn của ngữ cảnh (R-03-03-50).</summary>
    public int? HotelId { get; set; }

    /// <summary>Module đọc.</summary>
    public ECustomerReader Reader { get; set; }

    /// <summary>Tên cột cần (phân biệt hoa thường); thiếu ⇒ từ chối cả lệnh.</summary>
    public List<string> Columns { get; set; } = [];
}
