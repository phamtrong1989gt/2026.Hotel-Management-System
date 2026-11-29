using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Tham số gửi thông báo của MỘT khách sạn (MOD-14 · F-14-03, module NotificationSetting #44): ngưỡng gộp đơn đoàn, thử lại, chờ gộp lô, chu kỳ quét, hạn lưu địa chỉ nhận, công tắc gửi thông báo giao dịch cho đơn kênh bán.
/// Mỗi khách sạn TỐI ĐA một hàng (<c>UX_NotificationHotelSetting_HotelId</c>); chưa có hàng nghĩa là dùng mặc định; hàng tạo ở lần Lưu đầu; không có thao tác xoá (R-14-03-21).
/// Entity THEO KHÁCH SẠN (<see cref="HotelId"/>): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>. Cột theo <c>_architecture/sql-table/NotificationHotelSetting.sql</c>; các CHECK khoảng và CHECK chéo thử lại nằm ở CSDL.
/// </summary>
/// <remarks>[Rule] KHÔNG gán giá trị khởi đầu cho <see cref="ProviderTimeoutSeconds"/>: để 0 thì lệnh INSERT bỏ cột và CSDL điền mặc định (R-14-03-35).</remarks>
public class NotificationHotelSetting : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — do repository có phạm vi đóng dấu từ ngữ cảnh (A-83), bất biến sau khi tạo (R-14-03-1).</summary>
    public int HotelId { get; set; }

    /// <summary>Ngưỡng gộp đơn đoàn thành một thông báo, 2..500 phòng-đơn (R-14-03-22).</summary>
    public int GroupThreshold { get; set; }

    /// <summary>Số lần tự thử lại 0..10; 0 = không tự thử lại.</summary>
    public int RetryCount { get; set; }

    /// <summary>Giãn cách giữa hai lần thử lại 1..1440 phút.</summary>
    public int RetryIntervalMinutes { get; set; }

    /// <summary>Tuổi tối đa của chuỗi thử lại 1..168 giờ.</summary>
    public int RetryWindowHours { get; set; }

    /// <summary>Số lần giao lại khi chờ gộp lô 1..20.</summary>
    public int BatchWaitRetryCount { get; set; }

    /// <summary>Giãn cách giữa các lần giao lại đó 1..60 phút.</summary>
    public int BatchWaitMinutes { get; set; }

    /// <summary>Cột giữ nguyên nhưng KHÔNG dùng từ A-101 (gửi qua lõi): không trả ở API, không ghi khi sửa; CSDL điền mặc định khi tạo (R-14-03-35).</summary>
    public int ProviderTimeoutSeconds { get; set; }

    /// <summary>Chu kỳ quét của tác vụ theo lịch 5..60 phút.</summary>
    public int ScanIntervalMinutes { get; set; }

    /// <summary>Hạn lưu địa chỉ nhận trong nhật ký gửi 90..3650 ngày (R-14-03-27).</summary>
    public int AddressRetentionDays { get; set; }

    /// <summary>Gửi cả thông báo giao dịch cho đơn kênh bán (mặc định tắt — R-14-03-28).</summary>
    public bool SendChannelOrderNotices { get; set; }

    /// <summary>Ngày tạo (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (<c>0</c> = Hệ thống, A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
