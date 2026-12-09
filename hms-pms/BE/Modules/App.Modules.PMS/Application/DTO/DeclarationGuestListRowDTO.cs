namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng danh sách khách lưu trú giao công an (M16 — R-07-07-5…22): mỗi (phòng-đơn, khách). Số giấy tờ chỉ trong phản hồi, không lưu / đệm (R-07-07-27).</summary>
public class DeclarationGuestListRowDTO
{
    /// <summary>STT liên tục trên toàn kết quả (R-07-07-9).</summary>
    public int Sequence { get; set; }

    /// <summary>Số phòng.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Mã khách.</summary>
    public int CustomerId { get; set; }

    /// <summary>Họ và tên («ĐÃ ẨN DANH» / «Không đọc được hồ sơ khách» — R-07-07-20, 21).</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Giới tính (Nam / Nữ / Khác).</summary>
    public string? Sex { get; set; }

    /// <summary>Ngày sinh (chỉ phần ngày).</summary>
    public DateOnly? Birthday { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Quốc tịch.</summary>
    public string? NationalityName { get; set; }

    /// <summary>«Tên loại: số» hoặc dạng khác của R-07-07-22.</summary>
    public string? IdentificationText { get; set; }

    /// <summary>Ngày đến.</summary>
    public DateOnly? ArrivalDate { get; set; }

    /// <summary>Ngày đi (thật hoặc dự kiến).</summary>
    public DateOnly? DepartureDate { get; set; }

    /// <summary>Ngày đi là dự kiến (phòng-đơn còn Checkin — R-07-07-18).</summary>
    public bool DepartureIsPlanned { get; set; }

    /// <summary>Trạng thái khai báo hiển thị (kèm « (quá hạn)» — R-07-07-14, 15).</summary>
    public string DeclarationStatusText { get; set; } = string.Empty;
}
