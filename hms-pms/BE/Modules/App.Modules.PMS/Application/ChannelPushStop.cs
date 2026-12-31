namespace App.Modules.PMS.Application;

/// <summary>Vì sao lượt đẩy dừng giữa chừng.</summary>
public enum ChannelPushStop
{
    None,
    SettingsChanged,
    LeaseLost,
    Timeout,
    Transient,
    Auth,
}
