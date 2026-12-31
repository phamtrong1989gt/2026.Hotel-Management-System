using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>Nhật ký một LƯỢT việc với Hotel Link — <c>dbo.ChannelSyncLog</c> (chỉ thêm). Ghi qua <c>IChannelSyncLogWriter</c> để luôn che và cắt.</summary>
public class ChannelSyncLog : IAggregateRoot, IHotelScoped
{
    public const int ScopeMaxLength = 200;
    public const int ErrorCodeMaxLength = 40;
    public const int MessageMaxLength = 500;
    public const int PayloadMaxLength = 100_000;

    public int Id { get; set; }

    public int HotelId { get; set; }

    public EChannelSyncOp Operation { get; set; }

    public EChannelSyncResult Result { get; set; }

    [MaxLength(ScopeMaxLength)]
    public string Scope { get; set; } = string.Empty;

    public int ItemCount { get; set; }

    [MaxLength(ErrorCodeMaxLength)]
    public string? ErrorCode { get; set; }

    [MaxLength(MessageMaxLength)]
    public string? Message { get; set; }

    public string? RequestPayload { get; set; }

    public string? ResponsePayload { get; set; }

    public int DurationMs { get; set; }

    public DateTime CreatedDate { get; set; }

    /// <summary>0 = tự động.</summary>
    public int CreatedUser { get; set; }
}
