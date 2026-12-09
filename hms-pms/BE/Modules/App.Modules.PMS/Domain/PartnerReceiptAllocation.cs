using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Dòng phân bổ phiếu thu công nợ đối tác vào một giao dịch Receivable (MOD-08 · F-08-11, module #32 sở hữu; DDL <c>sql-table/PartnerReceiptAllocation.sql</c>).
/// CHỈ GHI THÊM (R-08-11-8, INV-01): không sửa, không xoá; phiếu đảo KHÔNG có dòng riêng (R-08-11-37). Biến thể AUD2 (R-08-11-9): chỉ <c>CreatedDate</c> / <c>CreatedUser</c>.
/// Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/> (A-84).
/// </summary>
public class PartnerReceiptAllocation : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến; cùng khách sạn với phiếu thu và giao dịch Receivable (R-08-11-3).</summary>
    public int HotelId { get; set; }

    /// <summary>Phiếu thu (<see cref="PartnerReceipt.Id"/>, <c>Kind</c> 0) được phân bổ.</summary>
    public int PartnerReceiptId { get; set; }

    /// <summary>Giao dịch Receivable GỐC của CÙNG đối tác (R-08-11-26) — chỉ mục <c>IX_PartnerReceiptAllocation_TransactionId</c>.</summary>
    public int TransactionId { get; set; }

    /// <summary>Số phân bổ: số nguyên đồng lớn hơn 0, không vượt phần còn nợ của giao dịch (R-08-11-25).</summary>
    [Precision(15, 2)]
    public decimal Amount { get; set; }

    /// <summary>Thời điểm ghi thật (AUD2).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (AUD2) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }
}
