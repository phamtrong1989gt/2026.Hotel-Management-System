namespace App.Modules.PMS.Application.DTO;

/// <summary>Mười hai ô đếm của Sơ đồ phòng (Lịch dùng bảy) — tính trên MỌI phòng thuộc tập hiển thị sau bộ lọc, KHÔNG phụ thuộc hộp chọn / phần đã nạp (R-05-01-11, 12, 25; R-05-02-17, 19).</summary>
public class RoomPlanCountsDTO
{
    /// <summary>Trống = Tổng − Đang ở − Đã đặt − Sắp trả.</summary>
    public int Vacant { get; set; }

    /// <summary>Đang ở.</summary>
    public int Occupied { get; set; }

    /// <summary>Đã đặt.</summary>
    public int Reserved { get; set; }

    /// <summary>Hỏng.</summary>
    public int OutOfOrder { get; set; }

    /// <summary>Sắp trả.</summary>
    public int DueOut { get; set; }

    /// <summary>Tổng = phòng không Hỏng (mẫu số công suất).</summary>
    public int Total { get; set; }

    /// <summary>Bẩn (không Hỏng, tính chéo).</summary>
    public int Dirty { get; set; }

    /// <summary>Đang dọn.</summary>
    public int Cleaning { get; set; }

    /// <summary>Đã dọn sạch.</summary>
    public int Clean { get; set; }

    /// <summary>Đã kiểm.</summary>
    public int Inspected { get; set; }

    /// <summary>Không làm phiền.</summary>
    public int DoNotDisturb { get; set; }

    /// <summary>Cần dọn gấp (R-05-02-19).</summary>
    public int UrgentClean { get; set; }
}
