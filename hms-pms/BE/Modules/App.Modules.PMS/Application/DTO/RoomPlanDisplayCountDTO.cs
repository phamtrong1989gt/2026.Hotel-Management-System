using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Số phòng của MỘT trong chín trạng thái HIỂN THỊ (R-05-02-9) — một phần tử của <see cref="RoomPlanSummaryDTO.DisplayTotals"/>; dùng cho cửa sổ lọc «Trạng thái» của Lịch phòng (R-05-01-45).</summary>
public class RoomPlanDisplayCountDTO
{
    /// <summary>Trạng thái hiển thị (0 Hỏng · 1 Sắp trả · 2 Đang ở · 3 Đã đặt · 4 Bẩn · 5 Đang dọn · 6 Trống sạch · 7 Đã kiểm · 8 Không làm phiền).</summary>
    public ERoomPlanDisplayStatus DisplayStatus { get; set; }

    /// <summary>Số phòng thuộc tập hiển thị (sau lọc khu vực / tầng / loại phòng, trước Mã đặt phòng) đang ở trạng thái này.</summary>
    public int Count { get; set; }
}
