using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Tham số giá giờ của khách sạn đang mở (R-04-02-30).</summary>
public class TicketPriceHourSettingDTO
{
    /// <summary>Cách chọn mốc.</summary>
    public EHourTierMode HourTierMode { get; set; }

    /// <summary>Số giờ chuyển giá ngày; trống = không chuyển.</summary>
    public int? HourToDayAfterHours { get; set; }

    /// <summary>Khách sạn chưa có dòng tham số: giá trị đang trả là mặc định.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Cảnh báo mềm sau khi lưu (R-04-02-33); chỉ có ở phản hồi của lệnh lưu.</summary>
    public TicketPriceHourSettingWarningsDTO? Warnings { get; set; }

    /// <summary>Khách sạn của tham số (khách sạn đang làm việc khi chưa có dòng) — hộp gửi lại khi lưu để máy chủ từ chối nếu khách sạn đã đổi (A-142).</summary>
    public int? HotelId { get; set; }

    /// <summary>Lúc tạo dòng tham số; trống khi chưa có dòng. Cùng <see cref="UpdatedDate"/> làm mốc khoá lạc quan (A-142).</summary>
    public DateTime? CreatedDate { get; set; }

    /// <summary>Lần sửa cuối của dòng tham số; trống khi chưa sửa / chưa có dòng.</summary>
    public DateTime? UpdatedDate { get; set; }
}
