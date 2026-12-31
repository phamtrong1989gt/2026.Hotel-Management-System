namespace App.Modules.PMS.Application;

/// <summary>MỘT phòng-đơn mong muốn: loại phòng PMS, số khách, giá từng đêm (đồng, đã gồm thuế phí).</summary>
public sealed record ChannelReservationGatewayRoom(int RoomTypeId, int Adults, int Children, int Babies, IReadOnlyDictionary<DateTime, decimal> Nights);
