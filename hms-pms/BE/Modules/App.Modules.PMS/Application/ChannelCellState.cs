namespace App.Modules.PMS.Application;

public enum ChannelCellState
{
    Pushed,
    Matched,
    Rejected,
    NotSent,
    /// <summary>Chạy thử: ô khác số Hotel Link, đáng lẽ gửi nhưng không gửi (R-16-05-6).</summary>
    Tested,
}
