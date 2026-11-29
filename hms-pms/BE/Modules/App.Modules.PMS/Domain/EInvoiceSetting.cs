using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Thiết lập hoá đơn điện tử của MỘT khách sạn (MOD-09 · F-09-04, module #33): trần dòng / đơn (CF-14), cảnh báo lập chậm (CF-23), số lần phát hành, thời hạn lưu (CF-09), gửi số giấy tờ người mua.
/// Mỗi khách sạn TỐI ĐA một hàng (<c>UX_EInvoiceSetting_HotelId</c>); chưa có hàng = mặc định; hàng tạo ở lần lưu đầu (R-09-04-27). Entity THEO KHÁCH SẠN.
/// </summary>
/// <remarks>[Rule] KHÔNG khai giá trị mặc định ở cấu hình EF: <see cref="LateInvoiceWarnDays"/> trống là giá trị hợp lệ (không cảnh báo) nên EF không được thay bằng <c>DEFAULT</c> của cột.</remarks>
public class EInvoiceSetting : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn — duy nhất trong bảng, bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Số dòng tối đa mỗi hoá đơn, 1..500 (R-09-04-28).</summary>
    public int MaxLinesPerInvoice { get; set; }

    /// <summary>Số đơn tối đa mỗi hoá đơn, 1..100.</summary>
    public int MaxOrdersPerInvoice { get; set; }

    /// <summary>Số ngày cảnh báo lập chậm, 1..365; trống = không cảnh báo (R-09-04-29).</summary>
    public int? LateInvoiceWarnDays { get; set; }

    /// <summary>Số lần phát hành tối đa của một hoá đơn, 1..10.</summary>
    public int MaxIssueAttempts { get; set; }

    /// <summary>Số năm lưu chứng từ, 1..50.</summary>
    public int RetentionYears { get; set; }

    /// <summary>Gửi số giấy tờ người mua lên nhà cung cấp (R-09-04-32).</summary>
    public bool SendBuyerIdToProvider { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
