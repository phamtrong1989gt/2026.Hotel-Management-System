using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Tình trạng chạy của kết nối kênh bán — <c>dbo.ChannelConnectionState</c> (MOD-16). Do hệ thống ghi qua <c>IChannelConnectionStateStore</c>.
/// </summary>
public class ChannelConnectionState : IAggregateRoot, IHotelScoped
{
    public const int MessageMaxLength = 500;

    public int Id { get; set; }

    public int HotelId { get; set; }

    public DateTime? LastAuthAt { get; set; }

    /// <summary><c>null</c> = chưa kiểm tra; <c>false</c> = Hotel Link từ chối khoá, mọi lượt tự động dừng (R-16-01-11).</summary>
    public bool? LastAuthOk { get; set; }

    public DateTime? LastPushAt { get; set; }

    public bool? LastPushOk { get; set; }

    public int? LastPushCells { get; set; }

    [MaxLength(MessageMaxLength)]
    public string? LastPushMessage { get; set; }

    /// <summary>Giờ của lượt kéo đơn ĐẠT gần nhất (lượt hỏng không đè).</summary>
    public DateTime? LastPullAt { get; set; }

    public bool? LastPullOk { get; set; }

    /// <summary>Số đơn / phiên bản mới của lượt kéo ĐẠT gần nhất.</summary>
    public int? LastPullOrders { get; set; }

    [MaxLength(MessageMaxLength)]
    public string? LastPullMessage { get; set; }

    public DateTime? LastOrderAt { get; set; }

    public DateTime? PullRequestedAt { get; set; }

    public bool FirstLivePullDone { get; set; }

    /// <summary>Hạn thuê lượt đẩy đang chạy (concurrency token).</summary>
    public DateTime? PushLeaseUntil { get; set; }

    /// <summary>Hạn thuê lượt kéo đang chạy (concurrency token).</summary>
    public DateTime? PullLeaseUntil { get; set; }

    public string? RoomCatalogJson { get; set; }

    public DateTime? RoomCatalogAt { get; set; }

    public DateTime CreatedDate { get; set; }

    public int CreatedUser { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public int? UpdatedUser { get; set; }
}
