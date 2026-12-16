namespace App.Modules.PMS.Application.DTO;

/// <summary>Số đếm của Sơ đồ phòng tại lúc gọi (R-15-10-37): Đang ở + Sắp trả + Đã đặt + Trống = Tổng; phòng đang khoá đếm riêng.</summary>
public class OperationsReportRoomMixDTO
{
    public int Total { get; set; }
    public int Occupied { get; set; }
    public int DueOut { get; set; }
    public int Reserved { get; set; }
    public int Vacant { get; set; }
    public int OutOfOrder { get; set; }
    public int Dirty { get; set; }
    public int Cleaning { get; set; }
}
