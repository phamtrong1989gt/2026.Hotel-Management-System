namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Số phòng cần đặt cho một loại trong một khoảng đêm (<c>pms/saveInventory</c>).</summary>
public sealed record HotelLinkInventoryLine(string RoomId, DateOnly From, DateOnly To, int Quantity);
