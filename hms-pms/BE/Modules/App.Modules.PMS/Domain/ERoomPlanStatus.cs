using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Trạng thái NỀN của một phòng trên Sơ đồ phòng tại ngày hệ thống D (MOD-05 · F-05-01 R-05-01-5…10, F-05-02 R-05-02-5…8). Là kết quả TÍNH khi đọc — KHÔNG lưu, KHÔNG là mã trạng thái (A-45).
/// Mỗi phòng thuộc đúng MỘT giá trị theo thứ tự ưu tiên Hỏng → Sắp trả → Đang ở → Đã đặt → Trống (R-05-01-4). Dùng cho ô đếm và nhóm hộp chọn nền (R-05-02-18).
/// Tên thành viên CỐ Ý khác <see cref="ERoomPlanDisplayStatus"/> (A-238, K6-22): hai enum đánh số khác nhau (đều đi ra JSON, giao diện đang dùng cả hai) nên không được trùng tên — ép nhầm sẽ đọc ra ngay.
/// </summary>
public enum ERoomPlanStatus : byte
{
    /// <summary>Trống: không Hỏng, không Sắp trả, không Đang ở, không Đã đặt (R-05-01-10).</summary>
    [Display(Name = "Trống")]
    Vacant = 0,

    /// <summary>Đang ở: có phòng-đơn Checkin với ngày trả sau D (R-05-01-8).</summary>
    [Display(Name = "Đang ở")]
    InHouse = 1,

    /// <summary>Đã đặt: có phòng-đơn Booked giữ đêm D, hoặc Booked thuê giờ nhận ngày D (R-05-01-9).</summary>
    [Display(Name = "Đã đặt")]
    Booked = 2,

    /// <summary>Hỏng: có khoá phòng hiệu lực tại D (R-05-01-5).</summary>
    [Display(Name = "Hỏng")]
    Blocked = 3,

    /// <summary>Sắp trả: có phòng-đơn Checkin với ngày trả không sau D (R-05-01-7).</summary>
    [Display(Name = "Sắp trả")]
    Departing = 4,
}
