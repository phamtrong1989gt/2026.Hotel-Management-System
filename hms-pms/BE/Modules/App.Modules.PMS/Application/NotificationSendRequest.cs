using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Một lần chạy khung gửi cho MỘT cặp (quy tắc, người nhận) — F-14-04 R-14-04-7, 9, 20, 34. Điểm vào chung: EV-17 (#45), tự thử lại (#45) và gửi theo sự kiện nghiệp vụ của #43 (F-14-02 đợt 2).
/// Người gọi dựng <see cref="DedupKey"/> theo R-14-04-9 / 10 (hậu tố R-14-04-11). <see cref="Address"/> là địa chỉ THÔ (khung tự chuẩn hoá theo R-14-04-16, 17).
/// </summary>
public sealed class NotificationSendRequest
{
    /// <summary>Khách sạn (từ phong bì / khách sạn đang quét — R-14-04-1).</summary>
    public int HotelId { get; init; }

    /// <summary>Mã loại thông báo (chuỗi SRS).</summary>
    public string TriggerCode { get; init; } = string.Empty;

    /// <summary>Kênh của quy tắc.</summary>
    public ENotificationChannel Channel { get; init; }

    /// <summary>Mẫu của quy tắc.</summary>
    public int TemplateId { get; init; }

    /// <summary>Khoá chống trùng ĐẦY ĐỦ của dòng sẽ ghi.</summary>
    public string DedupKey { get; init; } = string.Empty;

    /// <summary>Khách nhận (cùng khách sạn) hoặc null.</summary>
    public int? CustomerId { get; init; }

    /// <summary>Địa chỉ thô (Email / SMS); null với Internal.</summary>
    public string? Address { get; init; }

    /// <summary>Đơn.</summary>
    public int? ReservationId { get; init; }

    /// <summary>Phòng-đơn.</summary>
    public int? ReservationRoomId { get; init; }

    /// <summary>Hoá đơn điện tử.</summary>
    public int? EInvoiceId { get; init; }

    /// <summary>Sự kiện gốc.</summary>
    public string? SourceEventId { get; init; }

    /// <summary>Mã lô.</summary>
    public string? BatchId { get; init; }

    /// <summary>Giá trị biến đã đọc (khung thêm biến khách sạn).</summary>
    public IReadOnlyDictionary<string, string?> Values { get; init; } = new Dictionary<string, string?>();

    /// <summary>Ngữ cảnh dựng (R-14-04-23; không tên / địa chỉ / số giấy tờ).</summary>
    public string? RenderContext { get; init; }

    /// <summary>Lần gửi (1 = gửi đầu).</summary>
    public int AttemptNo { get; init; } = 1;

    /// <summary>Dòng nguồn của lần thử lại / gửi lại.</summary>
    public int? PreviousLogId { get; init; }

    /// <summary>Phần thêm vào khoá chống lặp gửi của lõi (vd băm địa chỉ mới của «Gửi lại tới địa chỉ khác» — đổi địa chỉ ⇒ khoá mới); null ⇒ chỉ DedupKey.</summary>
    public string? IdempotencyExtra { get; init; }

    /// <summary>Gửi lại bằng tay.</summary>
    public bool IsManualResend { get; init; }

    /// <summary>Không đọc được dữ liệu để dựng (tên sản phẩm, loại phòng khác khách sạn…) ⇒ Failed KHONG_DOC_DUOC_DU_LIEU (R-14-06-12, 15).</summary>
    public bool IsDataUnreadable { get; init; }

    /// <summary>Cờ cảnh báo cao (chỉ EV-10).</summary>
    public bool IsHighAlert { get; init; }
}
