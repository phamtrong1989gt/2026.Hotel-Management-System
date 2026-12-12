namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả lệnh Xem chênh lệch (bước một của K27; hoặc lệnh Xem của quản lý — F-10-04): đây là nơi trả đủ sáu số tiền mặt của ca chưa đóng (R-10-02-8, R-10-04-21; riêng <c>ExpectedCash</c> có thêm ở «Ca của tôi» cho ca đang mở — decisions Shift #38).
/// Lưu theo <c>RequestId</c> (R-10-02-12): gửi lại cùng mã trả đúng kết quả này, không tăng <c>RecountCount</c>.
/// </summary>
public class ShiftDifferenceResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Mã ca.</summary>
    public int ShiftId { get; set; }

    /// <summary>Số đếm đã nhập.</summary>
    public decimal CountedCash { get; set; }

    /// <summary>Tiền đầu ca.</summary>
    public decimal OpeningCash { get; set; }

    /// <summary>Tổng thu tiền mặt.</summary>
    public decimal TotalCashIn { get; set; }

    /// <summary>Tổng chi tiền mặt.</summary>
    public decimal TotalCashOut { get; set; }

    /// <summary>Tổng nộp két (chưa huỷ).</summary>
    public decimal TotalDrop { get; set; }

    /// <summary>Tổng chi tiền mặt khoản (chưa huỷ, không bị từ chối).</summary>
    public decimal TotalPayout { get; set; }

    /// <summary>Tiền mặt kỳ vọng — giá trị cho <c>ExpectedCashSeen</c> của lệnh Đóng.</summary>
    public decimal ExpectedCash { get; set; }

    /// <summary>Chênh lệch có dấu (đếm trừ kỳ vọng).</summary>
    public decimal Difference { get; set; }

    /// <summary>Số lần đếm lại hiện tại của ca.</summary>
    public int RecountCount { get; set; }

    /// <summary>
    /// Ngưỡng chênh lệch cần người thứ hai duyệt tại lúc xem (CF-05; D3) — trống khi khách sạn không đặt ngưỡng, và LUÔN trống ở lệnh Xem của quản lý (đóng cưỡng bức không qua duyệt).
    /// Chỉ trả SAU lệnh Xem chênh lệch (đếm mù A-108 / A-126): không có ở «Ca của tôi» hay ngữ cảnh nào trước đó.
    /// </summary>
    public decimal? DifferenceThreshold { get; set; }

    /// <summary>Tổng hợp theo phương thức.</summary>
    public List<ShiftMethodRowDTO> Methods { get; set; } = [];

    /// <summary>Dòng sửa sổ (không vào kỳ vọng).</summary>
    public List<ShiftSettleRowDTO> Settles { get; set; } = [];
}
