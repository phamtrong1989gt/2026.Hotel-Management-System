namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng xem trước / kết quả lô (M7, M19; R-08-02-33, R-08-06-17): kết quả theo <c>EBatchItemResult</c> + mã + thông điệp.</summary>
public class FolioBatchRowDTO
{
    /// <summary>Số thứ tự lô con (1..k).</summary>
    public int BatchNo { get; set; }

    /// <summary>Số thứ tự dòng trong lô con (1..n).</summary>
    public int ItemNo { get; set; }

    /// <summary>Số thứ tự dòng của bảng nhập (0-based; M7) — để giao diện ghép lại dòng đã nhập.</summary>
    public int InputIndex { get; set; }

    /// <summary>Phòng-đơn của dòng (0 khi chưa xác định — M7 dòng Chặn).</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Đơn.</summary>
    public int? ReservationId { get; set; }

    /// <summary>Folio đích (null = MAIN); dòng đã ghi ở lần gửi trước thì đọc từ giao dịch trong sổ, không theo lệnh gửi lại.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang đích; dòng đã ghi ở lần gửi trước thì đọc từ giao dịch trong sổ (trống khi không tìm lại được giao dịch).</summary>
    public int? Page { get; set; }

    /// <summary>0 Chưa xử lý · 1 Đã xử lý · 2 Bỏ qua · 3 Lỗi (xem trước M7: 1 = Hợp lệ, 3 = Chặn).</summary>
    public byte Result { get; set; }

    /// <summary>Mã kết quả (OK · TRUNG · CAN_XAC_NHAN_LAI · ERR-BUSY · ERR-DAY · PHONG_KHONG_CON_CHECKIN …).</summary>
    public string? ResultCode { get; set; }

    /// <summary>Thông điệp (chỉ có ở lượt chạy hiện tại; bản phát lại chỉ còn mã).</summary>
    public string? Message { get; set; }

    /// <summary>Giao dịch đã ghi, kể cả ở bản phát lại (trống khi không tìm lại được).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Thành tiền (xem trước: tạm tính; «Cần xác nhận lại»: số tiền MỚI; dòng đã ghi ở lần gửi trước: số trong sổ).</summary>
    public decimal? Total { get; set; }
}
