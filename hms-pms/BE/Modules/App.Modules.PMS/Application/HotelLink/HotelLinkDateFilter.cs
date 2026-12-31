namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Cách lọc ngày của <c>pms/getBookings</c>; tên giá trị gửi đúng như Hotel Link.</summary>
public enum HotelLinkDateFilter
{
    LastModifiedDate,
    BookingDate,
    CheckIn,
    CheckOut,
}
