using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>Lịch sử xử lý của một đơn kênh — <c>dbo.ChannelOrderEvent</c> (chỉ thêm; không chứa dữ liệu cá nhân, R-16-06-14).</summary>
public class ChannelOrderEvent : IAggregateRoot, IHotelScoped
{
    public const int ActionMaxLength = 40;
    public const int NoteMaxLength = 500;

    public int Id { get; set; }

    public int HotelId { get; set; }

    public int ChannelOrderId { get; set; }

    [MaxLength(ActionMaxLength)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(NoteMaxLength)]
    public string? Note { get; set; }

    public DateTime CreatedDate { get; set; }

    public int CreatedUser { get; set; }
}
