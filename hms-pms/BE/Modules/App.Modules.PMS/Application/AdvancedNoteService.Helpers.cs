using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HOOK (Tier 2, mặc định no-op) và HÀM DÙNG CHUNG của <see cref="AdvancedNoteService"/> (chỉ hàm riêng — không phải API công khai): dựng điều kiện lọc (Mã / Tên / Loại kể cả «Chưa phân loại» / Trạng thái), câu báo chặn xoá, ánh xạ DTO, đếm tham chiếu, dựng dòng nhật ký «trường: cũ → mới» (A-67). Cỡ trang / cột sắp / chữ nhật ký dùng helper CỦA LÕI (<c>ListStandard</c>, <c>ChangeLogText</c> — không chép lại).
/// </summary>
public partial class AdvancedNoteService
{
    // ──────────────────────────────────────────
    // ── HOOKS (Tier 2 — mặc định no-op; ghi đè ở lớp con)
    // ──────────────────────────────────────────

    /// <summary>Hook kiểm tra tuỳ biến trước khi thêm — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<AdvancedNoteDTO>?> BeforeCreateValidateAsync(CreateAdvancedNoteCommand model, CancellationToken ct)
        => Task.FromResult<APIResponse<AdvancedNoteDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi thêm.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="data">Entity sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeCreateMutateAsync(CreateAdvancedNoteCommand model, AdvancedNote data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi thêm thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterCreateAsync(AdvancedNote data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi sửa — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="existing">Entity hiện có (chưa đổi).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<AdvancedNoteDTO>?> BeforeEditValidateAsync(EditAdvancedNoteCommand model, AdvancedNote existing, CancellationToken ct)
        => Task.FromResult<APIResponse<AdvancedNoteDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="data">Entity đã ánh xạ, sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeEditMutateAsync(EditAdvancedNoteCommand model, AdvancedNote data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi sửa thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterEditAsync(AdvancedNote data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi xoá — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="id">Id cần xoá.</param>
    /// <param name="existing">Entity hiện có.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<AdvancedNoteDTO>?> BeforeDeleteValidateAsync(int id, AdvancedNote existing, CancellationToken ct)
        => Task.FromResult<APIResponse<AdvancedNoteDTO>?>(null);

    /// <summary>Hook sau khi xoá thành công.</summary>
    /// <param name="data">Entity đã xoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterDeleteAsync(AdvancedNote data, CancellationToken ct) => Task.CompletedTask;

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    /// <summary>
    /// Hàm làm gì: dựng điều kiện lọc cho SearchPaged VÀ Count (MỘT hàm dùng chung — R-01-05-12, PRD 5.2): Mã / Tên (chứa) + Trạng thái do <see cref="SearchBuilder"/> dựng theo tên cột; Loại dựng TAY vì lựa chọn «Chưa phân loại» phải OR với danh sách Loại (GAP G6).
    /// Quy tắc Loại: danh sách rỗng và không chọn «Chưa phân loại» ⇒ KHÔNG lọc; chỉ danh sách ⇒ <c>Type IN (…)</c>; chỉ «Chưa phân loại» ⇒ <c>Type IS NULL</c>; cả hai ⇒ <c>Type IN (…) OR Type IS NULL</c>.
    /// </summary>
    /// <param name="command">Bộ lọc (SearchPaged hoặc Count).</param>
    /// <returns>Biểu thức điều kiện áp lên <see cref="AdvancedNote"/>.</returns>
    private static Expression<Func<AdvancedNote, bool>> BuildPredicate(AdvancedNoteSearchPagedCommand command)
    {
        var types = (command.Type ?? []).Distinct().Select(t => (EAdvancedNoteType?)t).ToList();
        var unclassified = command.TypeUnclassified == true;

        Expression<Func<AdvancedNote, bool>>? typeFilter = (types.Count > 0, unclassified) switch
        {
            (true, true) => x => x.Type == null || types.Contains(x.Type),
            (true, false) => x => types.Contains(x.Type),
            (false, true) => x => x.Type == null,
            _ => null,
        };

        return SearchBuilder.BuildPredicate<AdvancedNote, AdvancedNoteSearchPagedCommand>(command, typeFilter);
    }

    /// <summary>
    /// Hàm làm gì: phân biệt hai nghĩa của lỗi đồng thời (UPDATE / DELETE chạm 0 dòng vì concurrency token <c>UpdatedDate</c>): đọc lại bản ghi — còn ⇒ ERR-STATE (A-140 C2), không còn ⇒ "Dữ liệu không tồn tại" (PRD 9.8).
    /// Trả về: phản hồi lỗi. Tác dụng phụ: MỘT lần đọc CSDL (không theo dõi); lỗi đọc ⇒ ghi log kỹ thuật, trả lỗi chung.
    /// </summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="field">Khoá trường gắn vào câu ERR-STATE (<c>ExpectedUpdatedDate</c> ở lệnh Sửa; null ở lệnh Xoá).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi lỗi.</returns>
    private async Task<APIResponse<AdvancedNoteDTO>> StaleOrGoneAsync(int id, string? field, CancellationToken ct)
    {
        try
        {
            var current = await _repository.GetByIdAsync(id, asNoTracking: true, cancellationToken: ct);
            return current is null
                ? APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound)
                : APIResponseWith<AdvancedNoteDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, field);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<AdvancedNoteDTO>(ex); }
    }

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn tham chiếu (nhãn truy vết IN_USE; R-01-05-9) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu.</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="AdvancedNoteDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<AdvancedNoteDTO> ToDtoAsync(AdvancedNote entity)
    {
        var dto = _mapper.Map<AdvancedNoteDTO>(entity);
        await _userMapping.MapUserObjectAsync<AdvancedNoteDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu ghi chú nâng cao theo từng bảng — dùng chung cho <see cref="CountReferences"/> (cho giao diện) và <see cref="Delete"/> (đếm lại ở máy chủ trong giao dịch ghi).
    /// MỘT tham chiếu <c>RoomAdvancedNote.AdvancedNoteId</c> (cột int NOT NULL; R-01-05-11, DC-12); danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT khối ở đây.
    /// </summary>
    /// <param name="advancedNoteId">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ các bảng có Count &gt; 0 (RoomAdvancedNote).</returns>
    /// <remarks>[Rule] Bên gọi PHẢI đã xác nhận ghi chú thuộc khách sạn đang mở (repository có phạm vi) — bảng nối không có <c>HotelId</c>; phạm vi đếm đi theo ghi chú (R-01-05-11, A-97).</remarks>
    private async Task<List<AdvancedNoteReferenceCountDTO>> CountReferenceItemsAsync(int advancedNoteId, CancellationToken ct)
    {
        var items = new List<AdvancedNoteReferenceCountDTO>();
        var rooms = await _roomAdvancedNoteRepository.CountAsync(x => x.AdvancedNoteId == advancedNoteId, ct);
        if (rooms > 0)
            items.Add(new AdvancedNoteReferenceCountDTO { TableName = ReferenceTableRoomAdvancedNote, Count = rooms });
        return items;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Loại, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(AdvancedNote data)
        =>
        [
            $"Mã: (trống) → {ChangeLogText.Quote(data.Code)}",
            $"Tên: (trống) → {ChangeLogText.Quote(data.Name)}",
            $"Loại: (trống) → {TypeText(data.Type)}",
            $"Trạng thái: (trống) → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới; Trạng thái đã được kiểm khác null ở đầu Edit).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(AdvancedNote before, EditAdvancedNoteCommand after)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (before.Type != after.Type)
            lines.Add($"Loại: {TypeText(before.Type)} → {TypeText(after.Type)}");
        if (after.Status is { } newStatus && before.Status != newStatus)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(newStatus, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>Hàm làm gì: hiện Loại trong dòng nhật ký — nhãn <c>[Display]</c> của lõi (<c>ToDisplayName</c>), hoặc «Chưa phân loại» khi trống (R-01-05-10).</summary>
    /// <param name="type">Loại (có thể trống).</param>
    /// <returns>Chuỗi hiển thị.</returns>
    private static string TypeText(EAdvancedNoteType? type) => type is { } value ? value.ToDisplayName() : "Chưa phân loại";
}
