namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả MỘT lệnh ghi của ca (Thêm · Sửa · Ngừng dùng · Dùng lại): <see cref="Item"/> = ca sau khi ghi; <see cref="IsDuplicate"/> = <c>true</c> khi trả lại kết quả CŨ của cùng <c>RequestId</c> (ERR-DUP — R-10-09-15);
/// <see cref="ResultCode"/> ∈ «OK» · «ERR-DUP» · «ERR-STATE» · «USED_CONFIRM_REQUIRED» (<c>ERR-STATE</c> đi kèm <c>Status = false</c> ⇒ giao diện sinh <c>RequestId</c> MỚI rồi nạp lại ca). Cùng khuôn <c>RoomBlockSaveResultDTO</c> (#12).
/// </summary>
public class ShiftDefinitionSaveResultDTO : ICommandRequestResult
{
    /// <summary>Mã kết quả của lệnh Sửa bị từ chối vì thiếu <c>ConfirmUsed</c> khi đổi Tên / Giờ của ca đã được chọn (R-10-09-13) — <c>Status = false</c>, <c>Item</c> mang <c>UsedCount</c> mới nhất; KHÔNG lưu theo <c>RequestId</c>.</summary>
    public const string CodeUsedConfirmRequired = "USED_CONFIRM_REQUIRED";

    /// <summary>Số ca làm việc CHƯA ĐÓNG đang chọn ca này — chỉ điền khi lệnh Ngừng dùng bị từ chối vì thiếu <c>ConfirmUsed</c> (R-10-09-24, A-241); các trường hợp khác 0.</summary>
    public int OpenShiftCount { get; set; }

    /// <summary>Ca sau khi ghi (trống khi lỗi).</summary>
    public ShiftDefinitionDTO? Item { get; set; }

    /// <summary><c>true</c> khi đây là kết quả CŨ của cùng <c>RequestId</c> — KHÔNG ghi lần hai.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>«OK» · «ERR-DUP» · «ERR-STATE» · «USED_CONFIRM_REQUIRED».</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
