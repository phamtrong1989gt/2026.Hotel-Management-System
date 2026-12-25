using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Trạng thái của MỘT lệnh lưu bảng phụ phí (giữ qua các lượt chạy lại), để nhánh bắt lỗi biết lệnh có đang bật bảng hay không.</summary>
internal sealed class TicketPriceEALTableWrite
{
    /// <summary>Bảng đã ghi (hoặc bảng không đổi gì).</summary>
    public TicketPriceEALCheckIn? Header { get; set; }

    /// <summary>Lượt này chuyển bảng sang «đang áp dụng».</summary>
    public bool Activating { get; set; }

    /// <summary>Id (tăng dần) các bảng ĐANG ÁP DỤNG khác của cùng loại phòng + nhóm, chụp TRƯỚC lượt ghi đầu tiên; <c>null</c> = lệnh không bật, hoặc không xác định được loại phòng / nhóm.</summary>
    public IReadOnlyList<int>? ActiveSeen { get; set; }
}
