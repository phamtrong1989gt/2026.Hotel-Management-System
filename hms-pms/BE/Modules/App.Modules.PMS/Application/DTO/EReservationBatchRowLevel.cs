namespace App.Modules.PMS.Application.DTO;

/// <summary>Mức của MỘT dòng ở bảng xem trước (R-06-11-22, R-06-13-9).</summary>
public enum EReservationBatchRowLevel
{
    /// <summary>Hợp lệ.</summary>
    Valid = 0,

    /// <summary>Cảnh báo mềm (gộp một khối xác nhận) — vẫn chạy.</summary>
    Warning = 1,

    /// <summary>Chặn kèm mã — vào lô với kết quả Lỗi, không chạy.</summary>
    Block = 2,

    /// <summary>Bỏ qua: đã ở đúng trạng thái đích lúc xem trước (R-06-11-27).</summary>
    Skip = 3,
}
