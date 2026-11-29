using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Đồng ý nhận thông báo theo kênh của khách (MOD-03 · F-03-04, module Customer #20) — bảng <c>dbo.CustomerChannelConsent</c> (DDL: <c>_architecture/sql-table/CustomerChannelConsent.sql</c>).
/// Khoá chính TỔ HỢP (<see cref="CustomerId"/>, <see cref="Channel"/>), KHÔNG cột <c>Id</c> (R-03-04-1); entity THEO KHÁCH SẠN: <see cref="HotelId"/> bằng khách sạn của khách, bất biến.
/// <para>Phụ thuộc: <see cref="Customer"/> (không khoá ngoại vật lý — A-60). Kênh chưa có dòng được hiểu là KHÔNG đồng ý (R-03-04-4).</para>
/// </summary>
public class CustomerChannelConsent : IAggregateRoot, IHotelScoped
{
    /// <summary>Khách sạn của khách (INV-37) — do repository có phạm vi đóng dấu từ ngữ cảnh.</summary>
    public int HotelId { get; set; }

    /// <summary>Khách (<see cref="Customer.Id"/>) cùng khách sạn — thành phần thứ nhất của khoá.</summary>
    public int CustomerId { get; set; }

    /// <summary>Kênh — chỉ Email, SMS (CHECK của CSDL) — thành phần thứ hai của khoá.</summary>
    public ENotificationChannel Channel { get; set; }

    /// <summary>Có đồng ý hay không; mặc định <c>false</c> (R-03-04-5).</summary>
    public bool IsAllowed { get; set; }

    /// <summary>Nguồn ghi nhận đồng ý; trống ở dòng mặc định và dòng đã tắt (R-03-04-9). CSDL lưu chuỗi mã của SRS (<see cref="ConsentSourceCodes"/>).</summary>
    public EConsentSource? ConsentSource { get; set; }

    /// <summary>Ngày tạo (AUD4).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày đổi gần nhất — chỉ điền khi <see cref="IsAllowed"/> đổi (R-03-04-12).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người đổi gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
