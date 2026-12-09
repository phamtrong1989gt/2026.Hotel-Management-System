namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh của Sơ đồ phòng (GET GetContext — F-05-01 R-05-01-3, 17, 18, 27; F-05-02 R-05-02-14).</summary>
public class RoomPlanContextDTO
{
    /// <summary>Ngày hệ thống D (VW-01); null ⇒ «Khách sạn chưa có ngày hệ thống», khoá mọi nút (R-05-01-3).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Ngày đầu mặc định D − 5 (R-05-01-18).</summary>
    public DateTime? DefaultFromDate { get; set; }

    /// <summary>Cận dưới ngày đầu D − 366.</summary>
    public DateTime? MinFromDate { get; set; }

    /// <summary>Cận trên ngày đầu D + 366.</summary>
    public DateTime? MaxFromDate { get; set; }

    /// <summary>Khoảng xem hợp lệ 7 / 15 / 31 (mặc định 31).</summary>
    public List<int> AllowedDays { get; set; } = [];

    /// <summary>Cỡ trang phòng của một nhóm (DC-14).</summary>
    public int PageSize { get; set; }

    /// <summary>Chu kỳ tự nạp lại tối đa (R-05-01-17).</summary>
    public int RefreshSeconds { get; set; }

    /// <summary>CF-10 — số phòng tối đa của một đơn (Hotel.MaxRoomsPerReservation); FE chặn chọn phòng thứ CF-10 + 1 ngay trên Lịch (ROOM_LIMIT — F-05-04, review #29).</summary>
    public int MaxRoomsPerReservation { get; set; }

    /// <summary>Loại phòng đang Sử dụng (Order, Code).</summary>
    public List<RoomPlanOptionDTO> RoomTypes { get; set; } = [];

    /// <summary>Khu vực loại Hotel (Code).</summary>
    public List<RoomPlanOptionDTO> Zones { get; set; } = [];

    /// <summary>Tầng của các khu vực đó (Order).</summary>
    public List<RoomPlanFloorOptionDTO> Floors { get; set; } = [];
}
