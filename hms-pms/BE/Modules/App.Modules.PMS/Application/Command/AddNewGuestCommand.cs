using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm khách MỚI vào phòng-đơn (POST AddNewGuest; M06-F09-ADD_NEW, R-06-09-9…16): tạo hồ sơ qua CMD-04 (<c>ICustomerCommands.FindOrCreateAsync</c>, <c>HotelId</c> của đơn) rồi gán. Kết quả <c>Existing</c> / <c>Duplicate</c> chỉ trả ứng viên
/// (KHÔNG gán); giao diện gọi <c>AddGuest</c> với khách được chọn hoặc gửi lại lệnh này với <see cref="ForceCreate"/> và <see cref="RequestId"/> mới.
/// </summary>
public class AddNewGuestCommand : CustomerInputCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Chỉ có tác dụng ở nhánh <c>Duplicate</c> (R-06-09-11).</summary>
    public bool ForceCreate { get; set; }

    /// <summary>Tick đồng ý nhận Email (R-06-09-15).</summary>
    public bool GrantEmailConsent { get; set; }

    /// <summary>Tick đồng ý nhận SMS (R-06-09-15).</summary>
    public bool GrantSmsConsent { get; set; }

    /// <summary>Giờ vào; trống = mặc định.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc (Booked = 1 hoặc Checkin = 3).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Mã ý định thao tác (DC-08); gọi lại với <see cref="ForceCreate"/> là ý định MỚI.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
