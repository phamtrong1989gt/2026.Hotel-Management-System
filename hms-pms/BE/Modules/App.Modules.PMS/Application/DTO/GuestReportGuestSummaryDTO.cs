namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối tổng hợp đầu bảng F-15-14 (R-15-14-21) — tính một lần cho kỳ, không đổi theo Xem theo.</summary>
public class GuestReportGuestSummaryDTO
{
    /// <summary>Khách trong nước (chưa ẩn danh, quốc tịch IsMainCurrency).</summary>
    public int Domestic { get; set; }

    /// <summary>Khách nước ngoài (chưa ẩn danh).</summary>
    public int Foreign { get; set; }

    /// <summary>Đã ẩn danh hoá.</summary>
    public int Anonymized { get; set; }

    /// <summary>Tổng số khách = ba số trên.</summary>
    public int TotalGuests { get; set; }

    /// <summary>Phòng-đơn lưu trú chưa gán khách (R-15-14-14).</summary>
    public int StaysWithoutGuest { get; set; }
}
