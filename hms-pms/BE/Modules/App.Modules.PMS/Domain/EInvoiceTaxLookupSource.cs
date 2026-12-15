using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nguồn tra cứu mã số thuế người mua (quyết định EInvoice #41; DDL <c>sql-table/EInvoiceTaxLookupSource.sql</c>). DÙNG CHUNG mọi khách sạn — KHÔNG cài <c>IHotelScoped</c>.
/// Giá trị header mã hoá khi lưu (cột mã hoá của lõi), không bao giờ trả về client và không ghi nhật ký.
/// </summary>
public class EInvoiceTaxLookupSource : IAggregateRoot
{
    /// <summary>Độ dài cột mã hoá của danh sách header (byte).</summary>
    public const int HeadersColumnBytes = 8000;

    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Thứ tự gọi (nhỏ gọi trước).</summary>
    public int SortOrder { get; set; }

    /// <summary>Tên nguồn.</summary>
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang bật.</summary>
    public bool IsActive { get; set; }

    /// <summary>Cách gọi.</summary>
    public EInvoiceTaxLookupMethod Method { get; set; }

    /// <summary>Địa chỉ https (chứa {mst}, hoặc {mst} ở body khi POST).</summary>
    [MaxLength(500)]
    public string Url { get; set; } = string.Empty;

    /// <summary>Khuôn body của POST.</summary>
    [MaxLength(4000)]
    public string? Body { get; set; }

    /// <summary>Header dạng JSON [{name,value}] — MÃ HOÁ; không trả về client, không ghi log.</summary>
    [EncryptedColumn(HeadersColumnBytes)]
    [Column("HeadersEnc")]
    public string? Headers { get; set; }

    /// <summary>Thời gian chờ (giây, 1…30).</summary>
    public int TimeoutSeconds { get; set; }

    /// <summary>Đường dẫn JSON của điều kiện thành công.</summary>
    [MaxLength(200)]
    public string? SuccessPath { get; set; }

    /// <summary>Giá trị mong đợi của điều kiện thành công.</summary>
    [MaxLength(200)]
    public string? SuccessValue { get; set; }

    /// <summary>Đường dẫn JSON của tên.</summary>
    [MaxLength(200)]
    public string NamePath { get; set; } = string.Empty;

    /// <summary>Đường dẫn JSON của địa chỉ.</summary>
    [MaxLength(200)]
    public string AddressPath { get; set; } = string.Empty;

    /// <summary>Đường dẫn JSON của tình trạng.</summary>
    [MaxLength(200)]
    public string? StatusPath { get; set; }

    /// <summary>Đường dẫn JSON của email.</summary>
    [MaxLength(200)]
    public string? EmailPath { get; set; }

    /// <summary>Kết quả lần gọi thử gần nhất.</summary>
    public bool? LastTestOk { get; set; }

    /// <summary>Giờ lần gọi thử gần nhất.</summary>
    public DateTime? LastTestAt { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }
}
