namespace App.Modules.PMS.Application;

/// <summary>Kết quả VW-20 (R-08-11-43…46): công nợ, dư chưa phân bổ, bốn thẻ tuổi nợ của đối tác (KHÔNG đổi theo bộ lọc) + trang dòng phần còn nợ + phiếu trong khoảng ngày.</summary>
public sealed class PartnerDebtViewResult
{
    /// <summary>Tham số hợp lệ.</summary>
    public bool IsAccepted { get; init; }

    /// <summary>Mã lỗi khi từ chối (LIST_EMPTY · LIST_TOO_LONG · DATE_RANGE_INVALID · NOT_FOUND).</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Thông điệp khi từ chối.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>Sổ công nợ của đối tác tại D (không lọc).</summary>
    public PartnerDebtLedger? Ledger { get; init; }

    /// <summary>Trang dòng phần còn nợ (kể cả bằng 0, mang ReservationId) sau bộ lọc mã đơn.</summary>
    public IReadOnlyList<PartnerDebtLine> Lines { get; init; } = [];

    /// <summary>Tổng số dòng phần còn nợ sau lọc.</summary>
    public int LineTotal { get; init; }

    /// <summary>Phiếu thu và phiếu đảo có <c>DateSystem</c> trong khoảng lọc (và không sau D).</summary>
    public IReadOnlyList<PartnerDebtViewReceipt> Receipts { get; init; } = [];
}
