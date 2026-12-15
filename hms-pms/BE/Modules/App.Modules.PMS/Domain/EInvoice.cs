using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hoá đơn điện tử (MOD-09; DDL <c>sql-table/EInvoice.sql</c>, bảng <c>dbo.EInvoice</c>) — bảng DO CHỨC NĂNG KHÁC SỞ HỮU (F-09-01 / 02 / 03 chưa sinh); ở module cấu hình CHỈ ĐỌC: đếm hoá đơn dùng một cấu hình (R-09-04-39) và tìm hoá đơn Signed chưa phát hành (R-09-04-14).
/// KHÔNG controller, dịch vụ ghi, DTO. Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>. Chép đủ cột của DDL để module hoá đơn dùng nguyên model (enum chưa có chủ lưu <c>byte</c> theo DDL; enum thật do module hoá đơn định nghĩa).
/// </summary>
/// <remarks>[PII] Cột người mua là dữ liệu cá nhân: đọc ở module này chỉ chiếu <c>Id</c>, <c>Status</c>, <c>InvoiceNumber</c>, <c>ProviderConfigId</c>.</remarks>
public class EInvoice : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Loại hoá đơn (EInvoiceType: 0 GTGT, 1 bán hàng).</summary>
    public byte InvoiceType { get; set; }

    /// <summary>Hoá đơn có mã của cơ quan thuế.</summary>
    public bool HasTaxAuthorityCode { get; set; }

    /// <summary>Ngày hệ thống lúc tạo nháp.</summary>
    public DateTime InvoiceDate { get; set; }

    /// <summary>Ngày lập pháp lý (trống ở nháp).</summary>
    public DateOnly? LegalInvoiceDate { get; set; }

    /// <summary>Trạng thái hoá đơn (SM-02).</summary>
    public EInvoiceStatus Status { get; set; }

    /// <summary>Mẫu số (snapshot lúc ký).</summary>
    [MaxLength(20)]
    public string? TemplateNo { get; set; }

    /// <summary>Ký hiệu (snapshot lúc ký).</summary>
    [MaxLength(20)]
    public string? SeriesSymbol { get; set; }

    /// <summary>Mã nhà cung cấp (snapshot lúc ký).</summary>
    [MaxLength(50)]
    public string? ProviderCode { get; set; }

    /// <summary>Cấu hình đã dùng lúc ký (<see cref="EInvoiceProviderConfig"/>).</summary>
    public int? ProviderConfigId { get; set; }

    /// <summary>Nhãn môi trường chụp lúc phát hành đầu.</summary>
    public EInvoiceEnvironment? ProviderEnvironment { get; set; }

    /// <summary>Người bán — tên.</summary>
    [MaxLength(200)]
    public string? SellerName { get; set; }

    /// <summary>Người bán — mã số thuế.</summary>
    [MaxLength(50)]
    public string? SellerTaxCode { get; set; }

    /// <summary>Người bán — địa chỉ.</summary>
    [MaxLength(1000)]
    public string? SellerAddress { get; set; }

    /// <summary>Người mua — tên.</summary>
    [MaxLength(200)]
    public string BuyerName { get; set; } = string.Empty;

    /// <summary>Người mua — mã số thuế.</summary>
    [MaxLength(20)]
    public string? BuyerTaxCode { get; set; }

    /// <summary>Người mua — địa chỉ.</summary>
    [MaxLength(500)]
    public string? BuyerAddress { get; set; }

    /// <summary>Người mua — số giấy tờ.</summary>
    [MaxLength(20)]
    public string? BuyerIdCard { get; set; }

    /// <summary>Loại giấy tờ người mua (EInvoiceBuyerIdType).</summary>
    public byte? BuyerIdType { get; set; }

    /// <summary>Mã đơn vị quan hệ ngân sách của người mua.</summary>
    [MaxLength(7)]
    public string? BuyerBudgetUnitCode { get; set; }

    /// <summary>Người mua — email.</summary>
    [MaxLength(100)]
    public string? BuyerEmail { get; set; }

    /// <summary>Nguồn người mua (EInvoiceBuyerSourceType: 0 nhập tay, 1 đối tác, 2 khách).</summary>
    public byte BuyerSourceType { get; set; }

    /// <summary>Mã đối tác / khách nguồn.</summary>
    public int? BuyerSourceId { get; set; }

    /// <summary>Kiểu người mua (EInvoiceBuyerKind); trống ở hoá đơn lập trước khi có kiểu.</summary>
    public byte? BuyerKind { get; set; }

    /// <summary>Quốc tịch của khách nước ngoài (danh mục lõi).</summary>
    public int? BuyerNationalityId { get; set; }

    /// <summary>Tên quốc tịch chụp lúc lưu (gửi nhà cung cấp).</summary>
    [MaxLength(200)]
    public string? BuyerNationality { get; set; }

    /// <summary>Đã che nháp theo EV-24.</summary>
    public bool BuyerPersonalDataCleared { get; set; }

    /// <summary>Cần kiểm lại (EV-11).</summary>
    public bool NeedsRecheck { get; set; }

    /// <summary>Hình thức thanh toán (EPaymentMethodType).</summary>
    public byte PaymentMethod { get; set; }

    /// <summary>Đã gộp dòng.</summary>
    public bool LinesMerged { get; set; }

    /// <summary>Đã gom tiền phòng theo đêm liền nhau (quyết định #37).</summary>
    public bool RoomNightsGrouped { get; set; }

    /// <summary>Đã điều chỉnh dòng bằng tay (quyết định #39): khoá gom / gộp / đổi bill tới khi bỏ điều chỉnh.</summary>
    public bool LinesAdjusted { get; set; }

    /// <summary>Tổng trước thuế.</summary>
    [Precision(15, 2)]
    public decimal TotalAmountBeforeTax { get; set; }

    /// <summary>Tổng thuế.</summary>
    [Precision(15, 2)]
    public decimal TotalTaxAmount { get; set; }

    /// <summary>Tổng tiền.</summary>
    [Precision(15, 2)]
    public decimal TotalAmount { get; set; }

    /// <summary>Số tiền bằng chữ.</summary>
    [MaxLength(500)]
    public string AmountInWords { get; set; } = string.Empty;

    /// <summary>Hoá đơn gốc (điều chỉnh / thay thế).</summary>
    public int? RelatedInvoiceId { get; set; }

    /// <summary>Loại quan hệ (EInvoiceRelationType).</summary>
    public byte? RelationType { get; set; }

    /// <summary>Lý do điều chỉnh / thay thế.</summary>
    [MaxLength(500)]
    public string? RelationReason { get; set; }

    /// <summary>Số văn bản thoả thuận.</summary>
    [MaxLength(100)]
    public string? RelationAgreementRef { get; set; }

    /// <summary>Ngày văn bản thoả thuận.</summary>
    public DateOnly? RelationAgreementDate { get; set; }

    /// <summary>Thời điểm ký.</summary>
    public DateTime? SignedAt { get; set; }

    /// <summary>Người ký.</summary>
    public int? SignedBy { get; set; }

    /// <summary>Số hoá đơn do nhà cung cấp cấp (trống đến khi phát hành).</summary>
    [MaxLength(20)]
    public string? InvoiceNumber { get; set; }

    /// <summary>Mã tra cứu.</summary>
    [MaxLength(50)]
    public string? LookupCode { get; set; }

    /// <summary>Mã cơ quan thuế.</summary>
    [MaxLength(50)]
    public string? TaxAuthorityCode { get; set; }

    /// <summary>Mã chính bên nhà cung cấp.</summary>
    [MaxLength(100)]
    public string? ProviderInvoiceId { get; set; }

    /// <summary>Khoá chống phát hành hai lần.</summary>
    [MaxLength(50)]
    public string? IssueRequestId { get; set; }

    /// <summary>Số lần phát hành đã thử.</summary>
    public int IssueAttemptCount { get; set; }

    /// <summary>Thời điểm bắt đầu lần gọi đang chạy.</summary>
    public DateTime? IssueStartedAt { get; set; }

    /// <summary>Lần gọi gần nhất không rõ kết quả.</summary>
    public bool IssueUnknownResult { get; set; }

    /// <summary>Giờ phát hành.</summary>
    public DateTime? IssuedAt { get; set; }

    /// <summary>Người phát hành.</summary>
    public int? IssuedBy { get; set; }

    /// <summary>Thời điểm huỷ.</summary>
    public DateTime? CancelledAt { get; set; }

    /// <summary>Người huỷ.</summary>
    public int? CancelledBy { get; set; }

    /// <summary>Lý do huỷ.</summary>
    [MaxLength(500)]
    public string? CancelReason { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }
}
