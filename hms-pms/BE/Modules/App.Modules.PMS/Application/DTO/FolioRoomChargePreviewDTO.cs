namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả xem trước tiền phòng của một biến thể (M17; R-08-06-4, 16, 21, 22, 23, 27).</summary>
public class FolioRoomChargePreviewDTO
{
    /// <summary>Mã gán của biến thể.</summary>
    public string BindingCode { get; set; } = string.Empty;

    /// <summary>Tiêu đề hộp theo biến thể (R-08-06-21).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Ngày hệ thống lúc xem (dùng làm ExpectedDate khi mở hộp xác nhận).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Dịch vụ gán của biến thể (trống khi chưa cấu hình).</summary>
    public int? ServiceId { get; set; }

    /// <summary>Tên dịch vụ gán.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Thông điệp «Khách sạn chưa cấu hình dịch vụ [loại]» — có giá trị thì biến thể bị chặn (R-08-06-4).</summary>
    public string? NotConfiguredMessage { get; set; }

    /// <summary>Thuế suất (%) của dịch vụ gán (dev 2026-12-03 — dải đầu hộp hiện như bill).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Phí phục vụ (%) của dịch vụ gán.</summary>
    public decimal ServiceRate { get; set; }

    /// <summary>Trang hiện (sau lọc chip).</summary>
    public List<FolioRoomChargeRowDTO> Rows { get; set; } = [];

    /// <summary>Tổng số dòng khớp bộ lọc và chip.</summary>
    public int TotalCount { get; set; }

    /// <summary>Đếm theo chip (khớp bộ lọc, không theo chip): tất cả.</summary>
    public int CountAll { get; set; }

    /// <summary>Đếm dòng hợp lệ.</summary>
    public int CountValid { get; set; }

    /// <summary>Đếm dòng lỗi (THIEU_GIA, THIEU_MOC_GIO, PHONG_KHONG_CON_CHECKIN).</summary>
    public int CountError { get; set; }

    /// <summary>Đếm dòng trùng.</summary>
    public int CountDuplicate { get; set; }

    /// <summary>Đếm dòng chỉ xem.</summary>
    public int CountViewOnly { get; set; }

    /// <summary>Có ít nhất một dòng hợp lệ (nút Commit mở — R-08-06-16).</summary>
    public bool CanCommit { get; set; }

    /// <summary>Khi <c>SelectAll</c>: TẬP CHỌN mọi dòng hợp lệ khớp bộ lọc (mọi trang) — mã phòng-đơn, tổng tạm tính, cơ sở giá.</summary>
    public List<FolioRoomChargeRowDTO> Selection { get; set; } = [];

    /// <summary>Khi <c>SelectAll</c>: tổng tạm tính của cả tập chọn (R-08-06-27).</summary>
    public decimal SelectionTotal { get; set; }

    /// <summary>Số lô sẽ chạy cho tập chọn (CF-10 dòng mỗi lô).</summary>
    public int SelectionBatchCount { get; set; }

    /// <summary>CF-10 của khách sạn (trần dòng một lô).</summary>
    public int MaxRowsPerBatch { get; set; }

    /// <summary>
    /// Giờ ra MẶC ĐỊNH để tính tiền (R-08-06-10): chỉ khi bảng có đúng MỘT phòng-đơn thiếu giờ ra (<c>ROOM_HOUR</c> / <c>EAL_OUT</c>) — cùng cách tính với hộp Check-out.
    /// </summary>
    public DateTime? DefaultCheckoutTime { get; set; }

    /// <summary>Phòng-đơn nhận <see cref="DefaultCheckoutTime"/>.</summary>
    public int? CheckoutRoomId { get; set; }

    /// <summary>Mốc giờ do máy chủ tính (A-233); trống khi chưa có ngày hệ thống.</summary>
    public TimeMarksDTO? TimeMarks { get; set; }
}
