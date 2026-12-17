namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái một dòng hàng đợi đẩy lên kênh bán (<c>dbo.ChannelChange.Status</c> — SM-11 của MOD-16). Giá trị mới chỉ thêm ở cuối.</summary>
public enum EChannelChangeStatus : byte
{
    /// <summary>Chờ đẩy.</summary>
    Pending = 0,

    /// <summary>Job đang xử lý (có hạn thuê <c>LeaseUntil</c>).</summary>
    InProgress = 1,

    /// <summary>Đã đẩy xong (hoặc số trên kênh đã khớp).</summary>
    Done = 2,

    /// <summary>Kênh từ chối / hết số lần thử.</summary>
    Failed = 3,

    /// <summary>Bỏ qua.</summary>
    Skipped = 4,
}
