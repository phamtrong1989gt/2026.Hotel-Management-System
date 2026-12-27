using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="WarehouseService"/> (chỉ hàm riêng — không phải API công khai): nhận biết Kho chính / mã dành riêng, kiểm định dạng, câu báo chặn, ánh xạ DTO, đếm tham chiếu năm bảng, kiểm chặn Ngừng sử dụng của Sửa,
/// dựng dòng nhật ký «trường: cũ → mới» (A-67). Chữ nhật ký dùng <see cref="ChangeLogText"/> của lõi (không chép <c>Quote</c> / <c>FlagText</c> như các module cũ).
/// </summary>
public partial class WarehouseService
{
    /// <summary>Chữ của cờ <c>IsActive</c> = true trong nhật ký / câu báo.</summary>
    private const string TextActive = "Sử dụng";

    /// <summary>Chữ của cờ <c>IsActive</c> = false trong nhật ký / câu báo.</summary>
    private const string TextInactive = "Ngừng sử dụng";

    /// <summary>
    /// Hàm làm gì: cho biết một Mã có phải mã dành riêng của Kho chính (<c>KHO_CHINH</c>) hay không — KHÔNG phân biệt hoa thường, bỏ khoảng trắng đầu / cuối (R-02-16-5; decisions.md #5).
    /// </summary>
    /// <param name="code">Mã cần kiểm (có thể null).</param>
    /// <returns><c>true</c> khi trùng <see cref="Warehouse.MainWarehouseCode"/> không phân biệt hoa thường.</returns>
    private static bool IsMainCode(string? code)
        => string.Equals(code?.Trim(), Warehouse.MainWarehouseCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Hàm làm gì: kiểm bắt buộc + độ dài của Mã, Tên ở máy chủ (R-02-16-2) — che đường gọi trực tiếp dịch vụ không qua MVC (đường API đã bị <c>[Required]</c> / <c>[MaxLength]</c> của lệnh chặn). Câu chữ khớp lệnh.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi lỗi.</typeparam>
    /// <param name="code">Mã đã cắt khoảng trắng.</param>
    /// <param name="name">Tên đã cắt khoảng trắng.</param>
    /// <returns>Phản hồi lỗi kèm khoá trường (<c>Code</c> / <c>Name</c>), hoặc <c>null</c> = hợp lệ.</returns>
    private static APIResponse<T>? ValidateFormat<T>(string code, string name)
    {
        if (string.IsNullOrEmpty(code))
            return APIResponseWith<T>.WithMessage(false, "Mã không được để trống", nameof(Warehouse.Code));
        if (code.Length > 50)
            return APIResponseWith<T>.WithMessage(false, "Mã tối đa 50 ký tự", nameof(Warehouse.Code));
        if (string.IsNullOrEmpty(name))
            return APIResponseWith<T>.WithMessage(false, "Tên không được để trống", nameof(Warehouse.Name));
        if (name.Length > 200)
            return APIResponseWith<T>.WithMessage(false, "Tên tối đa 200 ký tự", nameof(Warehouse.Name));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: dựng phản hồi từ chối Mã dành riêng <c>KHO_CHINH</c> với kho thường — CÙNG chữ với câu trùng Mã của <c>DuplicateValidator</c> lõi («Mã kho 'X' đã tồn tại») và cùng khoá trường <c>Code</c>, để FE đặt lỗi dưới đúng ô (R-02-16-5; decisions.md #6 / #16).
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi lỗi.</typeparam>
    /// <param name="code">Mã người dùng gõ (đã cắt khoảng trắng) — hiện nguyên chữ trong câu báo.</param>
    /// <returns>Phản hồi lỗi có khoá trường <c>Code</c>.</returns>
    private static APIResponse<T> ReservedCodeResponse<T>(string code)
        => APIResponseWith<T>.WithMessage(false, $"{LabelCode} '{code}' đã tồn tại", nameof(Warehouse.Code));

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn tham chiếu (IN_USE; R-02-16-14) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu (cộng năm bảng).</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>
    /// Hàm làm gì: dựng câu báo chặn Ngừng sử dụng khi kho là kho xuất của dịch vụ đang Sử dụng (USED_BY_ACTIVE_SERVICE; R-02-16-11b) — nêu TỐI ĐA 10 mã dịch vụ đầu theo Mã (phân tách bằng dấu phẩy), vượt thì thêm «và N dịch vụ khác»;
    /// KHÔNG kèm lối chuyển màn Dịch vụ (UI-02-16-3). Dùng chung cho Sửa và Ngừng sử dụng hàng loạt. Câu chữ theo F-02-16.
    /// </summary>
    /// <param name="activeCount">Tổng số dịch vụ đang Sử dụng dùng kho làm kho xuất.</param>
    /// <param name="codes">Các mã dịch vụ đã lấy (≤ 10, theo Mã tăng dần).</param>
    /// <returns>Câu báo "Kho đang là kho xuất của dịch vụ A, B và N dịch vụ khác; hãy đổi kho của dịch vụ trước".</returns>
    private static string UsedByActiveServiceMessage(int activeCount, IReadOnlyList<string> codes)
    {
        var list = string.Join(", ", codes);
        if (activeCount > codes.Count)
            list += $" và {activeCount - codes.Count} dịch vụ khác";
        return $"Kho đang là kho xuất của dịch vụ {list}; hãy đổi kho của dịch vụ trước";
    }

    /// <summary>
    /// Hàm làm gì: có phải nạn nhân bế tắc 1205 (giao dịch SERIALIZABLE của Sửa / Xoá tranh khoá khoảng với lượt ghi khác) không — dùng <see cref="SqlConcurrencyErrors.IsDeadlock"/> của lõi (không tự dò mã lỗi); huỷ yêu cầu KHÔNG tính (A-145).
    /// </summary>
    /// <param name="ex">Ngoại lệ bắt được.</param>
    /// <returns><c>true</c> khi là bế tắc và không phải huỷ yêu cầu.</returns>
    private static bool IsDeadlockVictim(Exception ex) => ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex);

    /// <summary>
    /// Hàm làm gì: phản hồi «thử lại» cho nạn nhân bế tắc — SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ <see cref="ResponseMessages.ConcurrentWrite"/>, không phải lỗi hệ thống. Tác dụng phụ: một dòng log mức Information.
    /// </summary>
    /// <param name="id">Id kho.</param>
    /// <param name="action">Chữ thao tác cho log («sửa» / «xoá»).</param>
    /// <returns>Phong bì lỗi ConcurrentWrite.</returns>
    private APIResponse<WarehouseDTO> DeadlockResponse(int id, string action)
    {
        _logger.LogInformation("Bế tắc khi {Action} kho {WarehouseId} — giao dịch đã huỷ, báo người dùng thử lại.", action, id);
        return APIResponseWith<WarehouseDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
    }

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="WarehouseDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<WarehouseDTO> ToDtoAsync(Warehouse entity)
    {
        var dto = _mapper.Map<WarehouseDTO>(entity);
        await _userMapping.MapUserObjectAsync<WarehouseDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu các kho của một lô theo từng bảng — dùng chung cho <see cref="CountReferences"/>, <see cref="CountReferencesBatch"/> (cho giao diện), <see cref="Delete"/> và các <c>Validate</c> hàng loạt (đếm lại ở máy chủ).
    /// SÁU bảng: <c>StockReceipt.WarehouseId</c> (phiếu nhập — A-238, K1-9) cùng <c>Service.WarehouseId</c>, <c>TransactionItem.WarehouseId</c>, <c>StockMovement.WarehouseId</c>, <c>StockCount.WarehouseId</c>, <c>StockTransfer.FromWarehouseId</c> + <c>ToWarehouseId</c> (R-02-16-11/12/14, DC-12);
    /// danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT repository ở đây + MỘT dòng ở <see cref="WarehouseReferenceCounts"/>.
    /// </summary>
    /// <param name="warehouseIds">Các Id kho cần đếm.</param>
    /// <param name="maxServiceCodes">Số mã dịch vụ tối đa cần lấy cho mỗi kho (0 = không lấy mã — Xoá / hàng loạt không cần).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bộ số đếm theo từng bảng (hỏi tổng / số dịch vụ đang Sử dụng / danh sách theo kho).</returns>
    private async Task<WarehouseReferenceCounts> CountAllReferencesAsync(IReadOnlyCollection<int> warehouseIds, int maxServiceCodes, CancellationToken ct)
    {
        var services = await _serviceRepository.CountByWarehouseAsync(warehouseIds, maxServiceCodes, ct);
        var items = await _transactionItemRepository.CountByWarehouseAsync(warehouseIds, ct);
        var movements = await _stockMovementRepository.CountByWarehouseAsync(warehouseIds, ct);
        var counts = await _stockCountRepository.CountByWarehouseAsync(warehouseIds, ct);
        var transfers = await _stockTransferRepository.CountByWarehouseAsync(warehouseIds, ct);
        var receipts = await _stockReceiptRepository.CountByWarehouseAsync(warehouseIds, ct);
        return new WarehouseReferenceCounts(services, items, movements, counts, transfers, receipts);
    }

    /// <summary>
    /// Hàm làm gì: kiểm hai luật CHẶN Ngừng sử dụng của Sửa — gọi TRONG giao dịch ghi SERIALIZABLE (A-145), TRƯỚC khi ánh xạ lệnh đè lên <paramref name="existing"/> (cần trạng thái CŨ). Chỉ chạy khi đổi true → false; bật lại (false → true) không điều kiện (R-02-16-13).
    /// Thứ tự (R-02-16-11): (a) Kho chính ⇒ MAIN_WAREHOUSE_NO_DEACTIVATE (không đếm gì thêm); (b) kho xuất của ≥ 1 dịch vụ ĐANG Sử dụng ⇒ USED_BY_ACTIVE_SERVICE nêu ≤ 10 mã; đều đặt lỗi dưới ô Trạng thái (<c>IsActive</c>).
    /// Cảnh báo (c) «còn tham chiếu khác» KHÔNG chặn ở máy chủ — là bước M4 của giao diện (R-02-16-12) [AI-PROPOSED; NEEDS CONFIRMATION: Q2].
    /// </summary>
    /// <param name="existing">Kho hiện có (chưa đổi).</param>
    /// <param name="newActive">Trạng thái mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi lỗi kèm khoá trường, hoặc <c>null</c> = cho qua.</returns>
    private async Task<APIResponse<WarehouseDTO>?> CheckDeactivateGuardsAsync(Warehouse existing, bool newActive, CancellationToken ct)
    {
        if (!existing.IsActive || newActive)
            return null;

        // [Guard] (a) Kho chính luôn Sử dụng — không ngừng được (R-02-16-8, R-02-16-11a).
        if (IsMainCode(existing.Code))
            return APIResponseWith<WarehouseDTO>.WithMessage(false, MSG_MAIN_NO_DEACTIVATE, nameof(EditWarehouseCommand.IsActive));

        // [Guard] (b) Kho là kho xuất của dịch vụ ĐANG Sử dụng ⇒ chặn, nêu ≤ 10 mã (R-02-16-11b). Chỉ cần đếm dịch vụ — không đụng bốn bảng còn lại.
        var usage = (await _serviceRepository.CountByWarehouseAsync([existing.Id], MaxServiceCodesShown, ct)).GetValueOrDefault(existing.Id);
        if (usage is { Active: > 0 })
            return APIResponseWith<WarehouseDTO>.WithMessage(false, UsedByActiveServiceMessage(usage.Active, usage.ActiveCodes), nameof(EditWarehouseCommand.IsActive));

        return null;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(Warehouse data)
        =>
        [
            $"Mã: {ChangeLogText.Empty} → {ChangeLogText.Quote(data.Code)}",
            $"Tên: {ChangeLogText.Empty} → {ChangeLogText.Quote(data.Name)}",
            $"Trạng thái: {ChangeLogText.Empty} → {ChangeLogText.FlagText(data.IsActive, TextActive, TextInactive)}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới; Trạng thái đã được kiểm khác null ở đầu Edit).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(Warehouse before, EditWarehouseCommand after)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (after.IsActive is { } newActive && before.IsActive != newActive)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.IsActive, TextActive, TextInactive)} → {ChangeLogText.FlagText(newActive, TextActive, TextInactive)}");
        return lines;
    }
}
