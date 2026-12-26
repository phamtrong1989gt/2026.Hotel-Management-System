namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh hộp tạo đơn M5 (GET GetCreateContext — R-05-04-5, 9, 11, 18): tái dùng ngữ cảnh form tạo đơn của MOD-06 + đối tác mặc định + bảng màu.</summary>
public class RoomPlanCreateContextDTO
{
    /// <summary>Ngày hệ thống D.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Giờ chuẩn nhận phòng (CF-07).</summary>
    public string? CheckInTimeStandard { get; set; }

    /// <summary>Giờ chuẩn trả phòng (CF-07).</summary>
    public string? CheckOutTimeStandard { get; set; }

    /// <summary>CF-10.</summary>
    public int MaxRoomsPerReservation { get; set; }

    /// <summary>Hình thức thanh toán đang Sử dụng.</summary>
    public List<ReservationOptionDTO> Payments { get; set; } = [];

    /// <summary>Nguồn đặt phòng đang Sử dụng.</summary>
    public List<ReservationOptionDTO> BookingStatuses { get; set; } = [];

    /// <summary>Đối tác mặc định «Khách lẻ» của khách sạn (null ⇒ ô trống, phải chọn).</summary>
    public ReservationPartnerOptionDTO? DefaultPartner { get; set; }

    /// <summary>Tám màu ColorVisitors.</summary>
    public List<RoomPlanColorDTO> Palette { get; set; } = [];

    /// <summary>Mốc giờ do máy chủ tính (A-233); trống khi khách sạn chưa có ngày hệ thống.</summary>
    public TimeMarksDTO? TimeMarks { get; set; }
}
