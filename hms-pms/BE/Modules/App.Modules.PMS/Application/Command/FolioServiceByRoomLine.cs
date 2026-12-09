namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng của bảng «Ghi dịch vụ theo số phòng» (M7, R-08-02-31, 35): phòng (Id phòng), dịch vụ, sản phẩm (dịch vụ theo từng sản phẩm), số lượng, trang tuỳ chọn (trống = trang của lệnh).</summary>
public class FolioServiceByRoomLine
{
    /// <summary>Phòng (Room.Id) — máy chủ tự chọn phòng-đơn đang Checkin của phòng.</summary>
    public int? RoomId { get; set; }

    /// <summary>Lượt FE (mở từ màn Folio của MỘT đơn): chọn thẳng phòng-đơn đang ở của đơn — có giá trị thì thay cho <see cref="RoomId"/> (vẫn phải Checkin, cùng khách sạn, trong phạm vi đơn).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Dịch vụ doanh thu.</summary>
    public int? ServiceId { get; set; }

    /// <summary>Sản phẩm (bắt buộc với dịch vụ <c>BillType</c> 1).</summary>
    public int? ProductId { get; set; }

    /// <summary>Số lượng (&gt; 0, ≤ CF-43, tối đa 3 chữ số thập phân).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Trang riêng của dòng (trống = trang của lệnh, hoặc 1).</summary>
    public int? Page { get; set; }
}
