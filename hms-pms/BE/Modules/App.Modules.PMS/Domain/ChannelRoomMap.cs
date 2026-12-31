using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>Ghép một loại phòng PMS với một loại phòng Hotel Link — <c>dbo.ChannelRoomMap</c> (F-16-02). «Không đồng bộ» = không có dòng.</summary>
public class ChannelRoomMap : IAggregateRoot, IHotelScoped
{
    public const int CodeMaxLength = 100;
    public const int NameMaxLength = 200;

    public int Id { get; set; }

    public int HotelId { get; set; }

    public int RoomTypeId { get; set; }

    /// <summary><c>RoomId</c> của Hotel Link.</summary>
    [MaxLength(CodeMaxLength)]
    public string ChannelRoomCode { get; set; } = string.Empty;

    /// <summary>Tên lúc ghép.</summary>
    [MaxLength(NameMaxLength)]
    public string ChannelRoomName { get; set; } = string.Empty;

    /// <summary>Số phòng giữ lại, không đưa lên kênh.</summary>
    public int ReserveRooms { get; set; }

    public DateTime CreatedDate { get; set; }

    public int CreatedUser { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public int? UpdatedUser { get; set; }
}
