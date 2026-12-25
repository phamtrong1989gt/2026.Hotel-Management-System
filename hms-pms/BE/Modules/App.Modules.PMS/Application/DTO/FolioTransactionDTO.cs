namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng giao dịch (M1; R-08-01-12): cột công bố của <c>Transaction</c>; giao dịch Payment để trống Số lượng, Giá, Thuế, Chiết khấu, Phí, Tổng trước thuế phí (FE ẩn theo <c>Nature</c>). Số tiền VND nguyên đồng (R-08-01-17).</summary>
public class FolioTransactionDTO
{
    /// <summary>Id giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Id đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn phát sinh.</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Phòng-đơn của Folio chịu ghi; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Id phòng (snapshot lúc ghi).</summary>
    public int? RoomId { get; set; }

    /// <summary>Mã phòng của <c>RoomId</c>.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Id dịch vụ.</summary>
    public int ServiceId { get; set; }

    /// <summary>Tên dịch vụ đã chép lúc ghi.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Id loại dịch vụ (nhóm bảng — R-08-01-11); 0 = không xác định.</summary>
    public int ServiceTypeId { get; set; }

    /// <summary>Tên loại dịch vụ.</summary>
    public string ServiceTypeName { get; set; } = string.Empty;

    /// <summary>Mã gán dịch vụ lúc ghi.</summary>
    public string? BindingCode { get; set; }

    /// <summary>0 Revenue · 1 Payment.</summary>
    public byte Nature { get; set; }

    /// <summary>0 Payment · 1 Deposit · 2 Refund · 3 Receivable (trống với Revenue).</summary>
    public byte? PaymentKind { get; set; }

    /// <summary>Thu / chi tiền mặt.</summary>
    public bool IsCash { get; set; }

    /// <summary>Giao dịch giảm giá toàn đơn.</summary>
    public bool IsDiscountTrans { get; set; }

    /// <summary>0 Default · 1 BillItems.</summary>
    public byte BillType { get; set; }

    /// <summary>Trang (100 = đã huỷ).</summary>
    public int Page { get; set; }

    /// <summary>Đơn giá (giao dịch Payment mang dấu của Total).</summary>
    public decimal Price { get; set; }

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Thuế suất (%).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Phí phục vụ (%).</summary>
    public decimal ServiceRate { get; set; }

    /// <summary>Chiết khấu thực áp dụng.</summary>
    public decimal TotalDiscount { get; set; }

    /// <summary>Tổng trước thuế phí.</summary>
    public decimal TotalFirstTax { get; set; }

    /// <summary>Phí phục vụ.</summary>
    public decimal TotalService { get; set; }

    /// <summary>Thuế.</summary>
    public decimal TotalTax { get; set; }

    /// <summary>Tổng có dấu (xanh khi dương, đỏ khi âm).</summary>
    public decimal Total { get; set; }

    /// <summary>Giao dịch liên quan (huỷ / điều chỉnh).</summary>
    public int? ReferentId { get; set; }

    /// <summary>0 Cancel · 1 CreateCancel · 2 Edit · 3 Replace.</summary>
    public byte? ReferentType { get; set; }

    /// <summary>Ngày hệ thống lúc ghi.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Ca ghi (trống với Revenue).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Mã tham chiếu thanh toán.</summary>
    public string? PaymentRef { get; set; }

    /// <summary>0 Normal · 1 Adjustment (nhãn «Điều chỉnh»).</summary>
    public byte? PostMode { get; set; }

    /// <summary>Có tiền mặt thật (dòng đảo dấu của ca đã chốt có thể là false).</summary>
    public bool HasRealCash { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }

    /// <summary>Thời điểm ghi thật.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người ghi (cột «Người tạo»).</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Giao dịch đã huỷ: có giao dịch đảo dấu trỏ về hoặc ở trang 100 (khoá hộp chọn — R-08-01-11).</summary>
    public bool IsCancelled { get; set; }

    /// <summary>Giao dịch TIỀN MẶT thuộc ca đã chốt số đếm (ca Closed hoặc PendingClose) — chỉ khi đó hộp Huỷ mới hiện ô «Có trả hoặc nhận tiền mặt thật» (R-08-04-18). Cờ này KHÔNG lộ số kỳ vọng của ca (A-108).</summary>
    public bool SourceShiftClosed { get; set; }

    /// <summary>Có thể chọn để huỷ ở màn (hiệu lực, chưa huỷ, không ở trang 100).</summary>
    public bool CanSelect { get; set; }

    /// <summary>Huỷ được dù Folio đã đóng sổ: phí huỷ của phòng-đơn Cancel / NoShow trong ngày hệ thống (R-08-04-8), để hoàn tác Huỷ / NoShow. Lệnh huỷ vẫn kiểm lại mọi điều kiện.</summary>
    public bool CanCancelWhenClosed { get; set; }
}
