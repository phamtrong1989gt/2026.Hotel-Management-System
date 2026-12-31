namespace App.Modules.PMS.Domain;

/// <summary>Giá trị cột <c>ChannelOrderEvent.Action</c> (F-16-06, F-16-07).</summary>
public static class ChannelOrderActions
{
    public const string Received = "RECEIVED";
    public const string Applied = "APPLIED";
    public const string NeedAction = "NEED_ACTION";
    public const string Failed = "FAILED";
    public const string Retry = "RETRY";
    public const string Overbook = "OVERBOOK";
    public const string Handled = "HANDLED";
    public const string Ignored = "IGNORED";
    public const string Acked = "ACKED";
    public const string Superseded = "SUPERSEDED";
}
