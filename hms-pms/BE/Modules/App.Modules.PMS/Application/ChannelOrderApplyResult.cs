using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

public sealed record ChannelOrderApplyResult(EChannelOrderStatus Status, string? ReasonCode, string? Message);
