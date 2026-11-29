namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của VW-01 (F-11-01 R-11-01-18): đúng HAI giá trị công bố cho module khác — không có <c>Id</c> nội bộ, không trạng thái.</summary>
public class TimeSystemViewDTO
{
    /// <summary>Khách sạn.</summary>
    public int HotelId { get; set; }

    /// <summary>Ngày hệ thống hiện tại (giờ 00:00:00 — R-11-01-12), KHÔNG phải ngày đồng hồ.</summary>
    public DateTime Date { get; set; }
}
