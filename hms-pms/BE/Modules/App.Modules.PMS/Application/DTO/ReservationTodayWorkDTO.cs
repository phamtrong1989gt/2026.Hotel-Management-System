namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Việc phải xử lý HÔM NAY của một đơn (GET GetTodayWork/{reservationId}; F-06-01 R-06-01-30, quyền Detail). Cùng điều kiện với kiểm Đóng ngày NA-02 … NA-07, NA-19, NA-31 nhưng chỉ xét một đơn. CHỈ ĐỌC.
/// </summary>
public class ReservationTodayWorkDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Ngày hệ thống lúc đọc; trống khi khách sạn chưa có ngày hệ thống (khi đó không xét việc nào).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Đơn có gì để theo dõi hôm nay: còn việc, hoặc có phòng đang ở. false (chưa tới ngày nhận, đã kết thúc) ⇒ màn không hiện nhãn.</summary>
    public bool IsRelevant { get; set; }

    /// <summary>Các việc, mỗi loại một dòng, xếp theo thứ tự hiện; rỗng khi đã xong hết.</summary>
    public List<ReservationTodayWorkItemDTO> Items { get; set; } = [];
}
