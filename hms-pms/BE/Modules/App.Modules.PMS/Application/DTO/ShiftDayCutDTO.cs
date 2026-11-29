namespace App.Modules.PMS.Application.DTO;

/// <summary>Mốc «Ngày [ngày] được đóng lúc [giờ] bởi [người]» ở khối 4 của báo cáo bàn giao (R-10-05-21). Đợt 1: bảng mốc chưa có dữ liệu (F-10-07 hoãn) nên danh sách thường rỗng.</summary>
public class ShiftDayCutDTO
{
    /// <summary>Mã mốc.</summary>
    public int Id { get; set; }

    /// <summary>Ngày vừa đóng (trống khi payload thiếu).</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Thời điểm đóng ngày.</summary>
    public DateTime CutAt { get; set; }

    /// <summary>Người đóng ngày (tên theo lõi, trống khi thiếu).</summary>
    public string? CutByName { get; set; }
}
