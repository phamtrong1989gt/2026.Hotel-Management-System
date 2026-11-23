namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng của DTO KẾT QUẢ một lệnh ghi có chống gửi trùng bằng <c>RequestId</c> (DC-08): <see cref="CommandRequestGuard"/> cần gắn hai cờ lên DTO của dịch vụ mà không biết kiểu cụ thể.
/// DTO khai thêm trường nghiệp vụ của riêng nó (ca, khoá phòng …); <see cref="CommandRequestGuard"/> chỉ ghi <see cref="IsDuplicate"/> và <see cref="ResultCode"/>.
/// </summary>
public interface ICommandRequestResult
{
    /// <summary><c>true</c> khi đây là kết quả CŨ của cùng <c>RequestId</c> được trả lại (ERR-DUP) — KHÔNG ghi lần hai.</summary>
    bool IsDuplicate { get; set; }

    /// <summary>Mã kết quả: <see cref="CommandRequestGuard.CodeOk"/> · <see cref="CommandRequestGuard.CodeDuplicate"/> · <see cref="CommandRequestGuard.CodeErrState"/>.</summary>
    string ResultCode { get; set; }
}
