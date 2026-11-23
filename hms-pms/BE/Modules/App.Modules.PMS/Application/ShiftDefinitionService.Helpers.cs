using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM PHỤ của <see cref="ShiftDefinitionService"/>: tên cột sắp hợp lệ, kiểm trùng Tên, dựng DTO (cột tính ra + người tạo / sửa), dựng dòng nhật ký (R-10-09-19) và JSON lưu ở <c>CommandRequest.ResultJson</c> (không dữ liệu cá nhân).
/// </summary>
public partial class ShiftDefinitionService
{
    /// <summary>Hàm làm gì: tên cột sắp đầu tiên hợp lệ (chặn sắp theo cột lạ — <c>ListStandard</c>). Tham số: <paramref name="sortBy"/> — chuỗi client gửi. Trả về: tên cột hoặc rỗng. Tác dụng phụ: không.</summary>
    /// <param name="sortBy">Chuỗi sắp client gửi.</param>
    /// <returns>Tên cột hoặc rỗng.</returns>
    private static string FirstSortColumn(string? sortBy)
    {
        var valid = ListStandard.ValidateSortBy(sortBy, _sortableFields);
        return valid.Length == 0 ? string.Empty : valid.Split(',')[0].Trim();
    }

    /// <summary>
    /// Hàm làm gì: có ca KHÁC (loại trừ <paramref name="excludeId"/>) cùng Tên trong khách sạn không — so sánh KHÔNG phân biệt hoa thường trên tên đã cắt khoảng trắng, TÍNH CẢ ca Ngừng dùng (R-10-09-5).
    /// Tham số: <paramref name="name"/> — tên đã cắt; <paramref name="excludeId"/> — Id ca đang sửa (null khi thêm); <paramref name="ct"/> — token huỷ. Trả về: <c>true</c> khi trùng. Tác dụng phụ: một lần đọc CSDL (repository có phạm vi khách sạn).
    /// </summary>
    /// <param name="name">Tên đã cắt.</param>
    /// <param name="excludeId">Id loại trừ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trùng hay không.</returns>
    private async Task<bool> IsNameTakenAsync(string name, int? excludeId, CancellationToken ct)
    {
        var lower = name.ToLower();
        return excludeId is { } id
            ? await _repository.AnyAsync(x => x.Name.ToLower() == lower && x.Id != id, ct)
            : await _repository.AnyAsync(x => x.Name.ToLower() == lower, ct);
    }

    /// <summary>Hàm làm gì: phản hồi lỗi NAME_DUPLICATE «Đã có ca tên [tên] ở khách sạn này.» dưới ô Tên — KHÔNG lưu theo <c>RequestId</c> (R-10-09-5 / 15). Tham số: <paramref name="name"/> — tên đã cắt. Trả về: phản hồi lỗi. Tác dụng phụ: không.</summary>
    /// <param name="name">Tên đã cắt.</param>
    /// <returns>Phản hồi lỗi.</returns>
    private static APIResponse<ShiftDefinitionSaveResultDTO> NameDuplicate(string name)
        => APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, $"Đã có ca tên {name} ở khách sạn này.", ShiftDefinitionRules.FieldName);

    /// <summary>Hàm làm gì: phản hồi lỗi đầu vào dưới đúng ô (R-10-09-4…9) — KHÔNG lưu theo <c>RequestId</c>. Tham số: <paramref name="error"/> — ô + câu. Trả về: phản hồi lỗi. Tác dụng phụ: không.</summary>
    /// <param name="error">Lỗi đầu vào.</param>
    /// <returns>Phản hồi lỗi.</returns>
    private static APIResponse<ShiftDefinitionSaveResultDTO> InputError(ShiftDefinitionInputError error)
        => APIResponseWith<ShiftDefinitionSaveResultDTO>.WithMessage(false, error.Message, error.Field);

    /// <summary>
    /// Hàm làm gì: dựng DTO của một ca: ánh xạ (giờ «HH:mm» + <c>IsOvernight</c> do Mapster), gán <c>UsedCount</c> và gắn người tạo / sửa. Tham số: <paramref name="entity"/> — ca; <paramref name="usedCount"/> — số ca làm việc đã chọn; <paramref name="ct"/> — token huỷ.
    /// Trả về: DTO. Tác dụng phụ: tra tên người dùng.
    /// </summary>
    /// <param name="entity">Ca.</param>
    /// <param name="usedCount">Số ca làm việc đã chọn ca này.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO của ca.</returns>
    private async Task<ShiftDefinitionDTO> ToDtoAsync(ShiftDefinition entity, int usedCount, CancellationToken ct)
    {
        _ = ct;
        var dto = _mapper.Map<ShiftDefinitionDTO>(entity);
        dto.UsedCount = usedCount;
        await _userMapping.MapUserObjectAsync<ShiftDefinitionDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>Hàm làm gì: đếm số ca làm việc đã chọn MỘT ca định nghĩa (R-10-09-12). Tham số: <paramref name="id"/> — Id ca; <paramref name="ct"/> — token huỷ. Trả về: số ca (0 khi chưa có). Tác dụng phụ: một lần đọc CSDL.</summary>
    /// <param name="id">Id ca định nghĩa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số ca làm việc đã chọn.</returns>
    private async Task<int> CountUsedAsync(int id, CancellationToken ct)
        => (await _shiftRepository.CountByShiftDefinitionAsync([id], ct)).GetValueOrDefault(id);

    /// <summary>
    /// Hàm làm gì: điền các cột TÍNH RA + người tạo / sửa cho một danh sách DTO — MỘT câu GROUP BY cho cả trang (<c>UsedCount</c>); <c>IsOvernight</c> đã do ánh xạ gán. Dùng chung cho SearchPaged và «Xuất» (<see cref="EnrichExportRowsAsync"/>, lessons #11).
    /// Tham số: <paramref name="rows"/> — các DTO; <paramref name="ct"/> — token huỷ. Trả về: không. Tác dụng phụ: một lần đọc CSDL + tra tên người dùng; sửa DTO tại chỗ.
    /// </summary>
    /// <param name="rows">Các DTO.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task HydrateAsync(List<ShiftDefinitionDTO> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
            return;
        var counts = await _shiftRepository.CountByShiftDefinitionAsync(rows.Select(x => x.Id).ToList(), ct);
        foreach (var row in rows)
            row.UsedCount = counts.GetValueOrDefault(row.Id);
        await _userMapping.MapUserObjectsAsync<ShiftDefinitionDTO, MinApplicationUserDTO>(rows);
    }

    /// <summary>Hàm làm gì: dựng lại người tạo / sửa của kết quả CŨ khi phát lại ERR-DUP — bảng nền tảng KHÔNG giữ tên / ảnh đại diện. Tham số: <paramref name="result"/> — kết quả đã đọc từ <c>ResultJson</c>. Trả về: không. Tác dụng phụ: tra tên người dùng; sửa DTO.</summary>
    /// <param name="result">Kết quả cũ.</param>
    private async Task RebuildUsersAsync(ShiftDefinitionSaveResultDTO result)
    {
        if (result.Item is not null)
            await _userMapping.MapUserObjectAsync<ShiftDefinitionDTO, MinApplicationUserDTO>(result.Item);
    }

    /// <summary>
    /// Hàm làm gì: dựng chuỗi JSON lưu ở <c>CommandRequest.ResultJson</c> cho kết quả Thành công: chỉ Id + trường nghiệp vụ; <c>CreatedUserObject</c> / <c>UpdatedUserObject</c> (tên hiển thị, ảnh đại diện) KHÔNG được lưu vào bảng nền tảng — dựng lại khi phát lại ERR-DUP.
    /// Tham số: <paramref name="saved"/> — kết quả vừa trả cho người dùng (không bị sửa). Trả về: JSON. Tác dụng phụ: không.
    /// </summary>
    /// <param name="saved">Kết quả Thành công.</param>
    /// <returns>JSON đã bỏ dữ liệu cá nhân.</returns>
    private static string SerializeForStore(ShiftDefinitionSaveResultDTO saved)
    {
        var item = saved.Item;
        var slim = new ShiftDefinitionSaveResultDTO
        {
            Item = item is null ? null : new ShiftDefinitionDTO
            {
                Id = item.Id, Name = item.Name, StartTime = item.StartTime, EndTime = item.EndTime, IsActive = item.IsActive, Order = item.Order,
                IsOvernight = item.IsOvernight, UsedCount = item.UsedCount, CreatedDate = item.CreatedDate, CreatedUser = item.CreatedUser,
                UpdatedDate = item.UpdatedDate, UpdatedUser = item.UpdatedUser,
            },
            ResultCode = saved.ResultCode,
        };
        return CommandRequestGuard.Serialize(slim);
    }

    /// <summary>Hàm làm gì: dòng nhật ký của THÊM — MỘT dòng thao tác (R-10-09-19). Tham số: <paramref name="data"/> — ca vừa thêm. Trả về: chữ nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="data">Ca vừa thêm.</param>
    /// <returns>Dòng nhật ký.</returns>
    private static string BuildCreateLine(ShiftDefinition data)
        => $"Thêm ca {ChangeLogText.Quote(data.Name)}: {ShiftDefinitionRules.FormatTime(data.StartTime)} → {ShiftDefinitionRules.FormatTime(data.EndTime)}, thứ tự {data.Order}, {ChangeLogText.FlagText(data.IsActive, "Đang dùng", "Ngừng dùng")}";

    /// <summary>
    /// Hàm làm gì: dòng nhật ký của SỬA — MỘT dòng mỗi trường ĐỔI «trường: cũ → mới» (R-10-09-19, A-67). Tham số: <paramref name="before"/> — ca trước khi sửa; ba giá trị mới + Thứ tự mới đã chuẩn hoá. Trả về: các dòng (rỗng khi không có gì đổi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Ca trước khi sửa.</param>
    /// <param name="name">Tên mới.</param>
    /// <param name="start">Giờ bắt đầu mới.</param>
    /// <param name="end">Giờ kết thúc mới.</param>
    /// <param name="order">Thứ tự mới.</param>
    /// <returns>Các dòng nhật ký.</returns>
    private static List<string> BuildChangeLines(ShiftDefinition before, string name, TimeOnly start, TimeOnly end, int order)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Name, name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(name)}");
        if (before.StartTime != start)
            lines.Add($"Giờ bắt đầu: {ShiftDefinitionRules.FormatTime(before.StartTime)} → {ShiftDefinitionRules.FormatTime(start)}");
        if (before.EndTime != end)
            lines.Add($"Giờ kết thúc: {ShiftDefinitionRules.FormatTime(before.EndTime)} → {ShiftDefinitionRules.FormatTime(end)}");
        if (before.Order != order)
            lines.Add($"Thứ tự: {before.Order} → {order}");
        return lines;
    }

    /// <summary>Hàm làm gì: dòng nhật ký của Ngừng dùng / Dùng lại — MỘT dòng «Trạng thái: cũ → mới» (R-10-09-19). Tham số: <paramref name="before"/> — cờ trước; <paramref name="after"/> — cờ sau. Trả về: chữ nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="before">Cờ IsActive trước.</param>
    /// <param name="after">Cờ IsActive sau.</param>
    /// <returns>Dòng nhật ký.</returns>
    private static string BuildActiveLine(bool before, bool after)
        => $"Trạng thái: {ChangeLogText.FlagText(before, "Đang dùng", "Ngừng dùng")} → {ChangeLogText.FlagText(after, "Đang dùng", "Ngừng dùng")}";
}
