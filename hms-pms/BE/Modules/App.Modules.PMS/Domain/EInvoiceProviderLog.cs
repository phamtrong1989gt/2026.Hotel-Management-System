using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nhật ký gọi nhà cung cấp hoá đơn (MOD-09; DDL <c>sql-table/EInvoiceProviderLog.sql</c>) — bảng DÙNG CHUNG (#34 ghi, #35 EInvoiceLog đọc): CHỈ model + EF + repository (B2), không controller / dịch vụ / DTO riêng.
/// CHỈ GHI THÊM, không sửa / xoá (R-09-02-33). Mỗi cuộc gọi một dòng, ghi ở giao dịch RIÊNG. Payload lưu nguyên văn (D90) — bảng nghiệp vụ, KHÔNG phải <c>adm.Log</c>; Action 7 / 8: <see cref="RequestPayload"/> trống, <see cref="ResponsePayload"/> chỉ tóm tắt.
/// </summary>
/// <remarks>[PII] Payload có thể chứa số giấy tờ người mua và khoá của nhà cung cấp — KHÔNG đưa vào nhật ký lõi / thông điệp lỗi.</remarks>
public class EInvoiceProviderLog : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Hoá đơn gọi nhà cung cấp.</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Hành động.</summary>
    public EInvoiceProviderLogAction Action { get; set; }

    /// <summary>Bằng <c>EInvoice.IssueRequestId</c> khi có (khác RequestId của DC-08).</summary>
    [MaxLength(50)]
    public string? RequestId { get; set; }

    /// <summary>Thứ tự lần gọi (từ 1).</summary>
    public int? AttemptNo { get; set; }

    /// <summary>Nội dung gửi nguyên văn.</summary>
    public string? RequestPayload { get; set; }

    /// <summary>Nội dung nhận nguyên văn / tóm tắt.</summary>
    public string? ResponsePayload { get; set; }

    /// <summary>Nhà cung cấp trả thành công.</summary>
    public bool IsSuccess { get; set; }

    /// <summary>Thời điểm gọi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người bấm nút dẫn tới cuộc gọi (0 = Hệ thống).</summary>
    public int CreatedUser { get; set; }
}
