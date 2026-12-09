namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả của <see cref="IFolioDepositPoster.PostDepositInTransactionAsync"/>: đã ghi (<see cref="TransactionId"/> có giá trị) hoặc bị chặn với mã / thông điệp / ô NGUYÊN VĂN của Folio (người gọi đổi ô sang ô của mình rồi ném để hoàn lại cả giao dịch).
/// </summary>
public sealed class FolioDepositOutcome
{
    /// <summary>Id giao dịch cọc đã ghi; null khi bị chặn.</summary>
    public int? TransactionId { get; init; }

    /// <summary>Số dư bill «sổ quỹ chung, trang 1» sau khi ghi.</summary>
    public decimal BillBalance { get; init; }

    /// <summary>Mã chặn (vd <c>BINDING_MISSING</c>, <c>CA_CHUA_MO</c>, <c>CA_CHO_DUYET</c>, <c>WARN_DUP_PAYMENTREF</c>, mã ERR-STATE của Folio); null khi đã ghi hoặc lỗi theo ô.</summary>
    public string? Code { get; init; }

    /// <summary>Câu hiện cho người dùng.</summary>
    public string? Message { get; init; }

    /// <summary>Ô của lệnh Folio bị lỗi (<c>Amount</c> · <c>PaymentRef</c>); null khi lỗi không gắn ô.</summary>
    public string? Field { get; init; }

    /// <summary>Trạng thái đổi giữa lúc kiểm và lúc ghi (vd ca vừa đóng — R-08-03-23).</summary>
    public bool IsStateChange { get; init; }

    /// <summary>Đã ghi giao dịch cọc.</summary>
    public bool IsPosted => TransactionId is not null;
}
