namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh ô tìm đơn của hộp ghi / sửa khiếu nại (GET SearchReservations; R-13-01-5 / 6): chuỗi từ 2 ký tự trở lên mới tìm.</summary>
public class ComplaintReservationSearchCommand
{
    /// <summary>Chuỗi tìm (mã đặt phòng · tên đặt phòng · họ tên người đặt · số phòng).</summary>
    public string? Keyword { get; set; }
}
