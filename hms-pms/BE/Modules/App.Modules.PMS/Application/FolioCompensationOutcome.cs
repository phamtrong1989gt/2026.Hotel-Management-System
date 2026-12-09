namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả của <see cref="IFolioCompensationPoster.PostCompensationInTransactionAsync"/>: đã ghi (<see cref="TransactionId"/> có giá trị) hoặc bị chặn với mã / thông điệp NGUYÊN VĂN của Folio (người gọi hiện nguyên văn — R-13-02-9 / 12 / 15).
/// </summary>
public sealed class FolioCompensationOutcome
{
    /// <summary>Mã giao dịch đền bù vừa ghi; null khi bị chặn.</summary>
    public int? TransactionId { get; init; }

    /// <summary>Số dư bill chịu ghi sau khi ghi (chỉ khi đã ghi).</summary>
    public decimal BillBalance { get; init; }

    /// <summary>Ngày hệ thống đọc DƯỚI khoá (chỉ khi đã ghi).</summary>
    public DateTime? SystemDate { get; init; }

    /// <summary>Mã chặn (ERR-INPUT · ERR-DAY · NO_SYSTEM_DATE · BINDING_MISSING · COMPENSATION_CAP · PAGE_INVALID · FOLIO_CLOSED · HOTEL_MISMATCH · RESERVATION_ENDED …); null khi đã ghi.</summary>
    public string? Code { get; init; }

    /// <summary>Thông điệp chặn nguyên văn của Folio.</summary>
    public string? Message { get; init; }

    /// <summary>Ô gây lỗi (Amount / Reason / Page …) khi lỗi theo ô.</summary>
    public string? Field { get; init; }

    /// <summary>True khi bị chặn vì trạng thái đơn đã đổi (không còn phòng-đơn Giữ chỗ / Đang ở — R-13-02-5) ⇒ người gọi trả ERR-STATE (lưu theo RequestId).</summary>
    public bool IsStateChange { get; init; }

    /// <summary>Đã ghi được giao dịch.</summary>
    public bool IsPosted => TransactionId is not null;
}
