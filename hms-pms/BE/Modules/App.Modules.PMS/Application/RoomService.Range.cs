using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần TẠO THEO DẢI của <see cref="RoomService"/> (R-02-05-21…27; luồng LF-M02-06): <c>PreviewRange</c> dựng bảng từng mã Hợp lệ / Bỏ qua / Chặn KHÔNG ghi gì; <c>CreateRange</c> KIỂM LẠI ở máy chủ rồi ghi từng phòng một giao dịch riêng (theo lô con),
/// phát EV-31 <c>THEM_PHONG</c> cho mỗi phòng (<c>BatchId</c> trống), một phòng lỗi ghi KHÔNG làm hoàn lại phòng khác. Đây chỉ là cách chạy — KHÔNG phải khung lô DC-13 (không <c>BatchOperation</c>, không <c>RequestId</c> / Thử lại — R-02-05-27).
/// </summary>
public partial class RoomService
{
    /// <summary>Số phòng tối đa một lần tạo theo dải (R-02-05-22).</summary>
    private const int RangeMaxCount = 1000;

    /// <summary>
    /// Cỡ lô con khi ghi (CF-11 = <c>Hotel.BatchChunkSize</c>, mặc định 50) [AI-PROPOSED: dùng hằng bằng mặc định của cột — mỗi phòng một giao dịch riêng nên giá trị này chỉ là nhịp kiểm huỷ yêu cầu, không đổi kết quả; ghi ở <c>_session/decisions.md</c>].
    /// </summary>
    private const int RangeChunkSize = 50;

    /// <summary>Lý do dòng Bỏ qua khi mã đã có ở khách sạn (kể cả phòng Ngừng sử dụng — R-02-05-24).</summary>
    private const string ReasonCodeExists = "Mã đã tồn tại";

    /// <summary>Lý do dòng Bỏ qua khi mã trùng một mã đứng trước trong cùng dải (R-02-05-24).</summary>
    private const string ReasonCodeRepeated = "Mã trùng trong file hoặc dải";

    /// <summary>Lý do dòng Chặn khi Order tự tăng vượt 9999 (R-02-05-23).</summary>
    private const string ReasonOrderTooBig = "Thứ tự vượt 9999";

    /// <summary>
    /// Hàm làm gì: XEM TRƯỚC tạo theo dải — dựng bảng từng mã với kết quả Hợp lệ / Bỏ qua / Chặn, KHÔNG ghi gì (R-02-05-24). Tham số: <paramref name="command"/> — thông số dải; <paramref name="ct"/> — token huỷ.
    /// Trả về: bảng (≤ 1000 dòng) + số đếm + <c>CanCreate</c>; hoặc lỗi dưới ô (số ngoài miền, khoá ngoại không còn). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Thông số dải.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng xem trước.</returns>
    /// <remarks>
    /// [Rule] Mã thứ k = tiền tố + (số bắt đầu + k × bước nhảy) đệm số 0 tới đủ số chữ số (R-02-05-21). Hợp lệ: mã chưa tồn tại. Bỏ qua: mã đã có ở khách sạn kể cả Ngừng sử dụng («Mã đã tồn tại»; so KHÔNG phân biệt hoa thường) hoặc trùng mã đứng trước trong dải.
    /// Chặn (ưu tiên hơn Bỏ qua): khu vực không phải loại Hotel / Ngừng sử dụng, tầng không thuộc khu vực / Ngừng sử dụng, loại phòng Ngừng sử dụng, mã quá 50 ký tự, Order tự tăng vượt 9999 (R-02-05-25). Order phòng thứ k (từ 0) = lớn nhất cùng tầng + 1 + k, KHÔNG phụ thuộc dòng Bỏ qua [AI-PROPOSED] (R-02-05-23).
    /// Khoá ngoại khách sạn khác ⇒ 403; không tồn tại ⇒ lỗi dưới ô.
    /// </remarks>
    public async Task<APIResponse<RoomRangeResultDTO>> PreviewRange(RoomRangeCommand command, CancellationToken ct = default)
    {
        try
        {
            var (error, result, _) = await BuildRangeAsync(command, ct);
            return error ?? APIResponseWith<RoomRangeResultDTO>.StatusOk(result!);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomRangeResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: TẠO phòng theo dải — kiểm lại xem trước ở máy chủ rồi ghi từng phòng Hợp lệ MỘT giao dịch riêng (R-02-05-26/27). Tham số: <paramref name="command"/> — thông số dải; <paramref name="ct"/> — token huỷ.
    /// Trả về: bảng kết quả từng mã (Đã tạo / Bỏ qua kèm lý do / Lỗi kèm lý do); hoặc lỗi «có dòng bị chặn» khi còn dòng Chặn (KHÔNG tạo phòng nào). Tác dụng phụ: ghi <c>dbo.Room</c> + MỘT dòng <c>adm.Log</c> mỗi trường + EV-31 <c>THEM_PHONG</c> mỗi phòng.
    /// </summary>
    /// <param name="command">Thông số dải.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    /// <remarks>
    /// [Rule] Có ít nhất một dòng Chặn ⇒ chặn cả lệnh, không tạo phòng nào; chỉ có dòng Bỏ qua ⇒ các mã Hợp lệ vẫn được tạo (R-02-05-26). Gửi lại cùng dải an toàn vì mã đã có là Bỏ qua. Mỗi phòng một giao dịch; vỡ ràng buộc duy nhất giữa chừng ⇒ dòng «Lỗi» «Mã đã tồn tại»,
    /// các phòng khác không bị hoàn lại. HousekeepingStatus = Dirty, Status = true (R-02-05-23).
    /// </remarks>
    public async Task<APIResponse<RoomRangeResultDTO>> CreateRange(RoomRangeCommand command, CancellationToken ct = default)
    {
        try
        {
            var (error, preview, parents) = await BuildRangeAsync(command, ct);
            if (error != null)
                return error;
            if (preview!.BlockedCount > 0)
                return APIResponseWith<RoomRangeResultDTO>.WithMessage(false, $"Có {preview.BlockedCount} dòng bị chặn; không tạo phòng nào");

            var result = new RoomRangeResultDTO { Items = preview.Items };
            foreach (var chunk in preview.Items.Where(x => x.Result == RoomRangeItemDTO.Valid).Chunk(RangeChunkSize))
            {
                ct.ThrowIfCancellationRequested();
                foreach (var item in chunk)
                    await CreateRangeItemAsync(item, command, parents!, ct);
            }

            result.ValidCount = result.Items.Count(x => x.Result == RoomRangeItemDTO.Created);
            result.SkippedCount = result.Items.Count(x => x.Result == RoomRangeItemDTO.Skipped);
            result.BlockedCount = result.Items.Count(x => x.Result == RoomRangeItemDTO.Failed);
            result.CanCreate = false;
            return APIResponseWith<RoomRangeResultDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomRangeResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: ghi MỘT phòng của dải trong giao dịch riêng (Room + nhật ký + EV-31) và ghi kết quả vào <paramref name="item"/> (Đã tạo / Lỗi). Lỗi KHÔNG ném ra ngoài (R-02-05-27): giao dịch rollback và lõi trả bộ theo dõi sạch nên KHÔNG kéo lỗi sang phòng kế tiếp.
    /// </summary>
    /// <param name="item">Dòng cần ghi (kết quả Hợp lệ lúc xem trước).</param>
    /// <param name="command">Thông số dải (khu vực, tầng, loại phòng).</param>
    /// <param name="parents">Bộ ba cha đã nạp (tên cho nhật ký).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task CreateRangeItemAsync(RoomRangeItemDTO item, RoomRangeCommand command, RoomParents parents, CancellationToken ct)
    {
        var data = new Room
        {
            ZoneId = command.ZoneId!.Value,
            FloorId = command.FloorId!.Value,
            RoomTypeId = command.RoomTypeId!.Value,
            Code = item.Code,
            Order = item.Order,
            Status = true,
            HousekeepingStatus = EHousekeepingStatus.Dirty,
            CreatedDate = AppClock.Now,
            CreatedUser = _currentUser.UserId,
        };
        try
        {
            // Mỗi phòng một giao dịch SERIALIZABLE và ĐỌC LẠI Status khu vực / tầng / loại phòng TRONG giao dịch (R-02-05-12, decisions #28, lessons #26; review Room 2026-12-02) — bản xem trước có thể đã cũ.
            // Cha ngừng sử dụng chen vào giữa lô ⇒ dòng này Lỗi «cha đã ngừng sử dụng», KHÔNG ghi; các phòng đã tạo / sẽ tạo không bị hoàn lại. CHƯA bắt Serializable cho CẢ lô (dev chốt).
            var parentBlock = await _transaction.ExecuteInTransactionAsync<string?>(async () =>
            {
                var (reError, current) = await LoadParentsAsync<RoomDTO>(data.ZoneId, data.FloorId, data.RoomTypeId, ct);
                if (reError != null)
                    return reError.Message;
                var inactive = CheckParentsActive<RoomDTO>(current!, zone: true, floor: true, roomType: true, reenable: false);
                if (inactive != null)
                    return inactive.Message;

                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data, parents))
                    await _logService.AddLogAsync(data.Id, line);
                await PublishAsync(data, RoomChangedEvent.Added, oldRoomTypeId: null, oldCode: null, ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);
            if (parentBlock != null)
            {
                item.Result = RoomRangeItemDTO.Failed;
                item.Reason = parentBlock;
                return;
            }

            item.Result = RoomRangeItemDTO.Created;
            item.Reason = string.Empty;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // KHÔNG tự tách / xoá thực thể lỗi ở đây: TransactionExecutor của lõi đã rollback và trả bộ theo dõi sạch (RejectPendingChanges); gọi Delete(data) còn gắn lại thực thể ở trạng thái Deleted và làm phòng KẾ TIẾP lỗi theo (đã gặp, test Tao_MotPhongVoRangBuocGiuaChung).
            item.Result = RoomRangeItemDTO.Failed;
            item.Reason = ex is DbUpdateException dbEx && dbEx.IsUniqueViolation() ? ReasonCodeExists
                : IsDeadlockVictim(ex) ? ResponseMessages.ConcurrentWrite   // nạn nhân deadlock 1205: giao dịch phòng này đã rollback, báo «thử lại» (gửi lại cùng dải an toàn — mã đã có là Bỏ qua)
                : "Không ghi được phòng này";
            _logger.LogWarning(ex, "Tạo theo dải: phòng {Code} ghi lỗi — các phòng khác không bị hoàn lại (R-02-05-27)", item.Code);
        }
    }

    /// <summary>
    /// Hàm làm gì: kiểm thông số dải, nạp cha, tính mã + Order từng dòng và phân loại Hợp lệ / Bỏ qua / Chặn (R-02-05-21…25) — dùng chung cho Xem trước và Tạo. Tham số: <paramref name="command"/> — thông số; <paramref name="ct"/> — token huỷ.
    /// Trả về: (lỗi, bảng, bộ ba cha) — hoặc lỗi dưới ô, hoặc bảng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Thông số dải.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(lỗi, bảng, bộ ba cha).</returns>
    private async Task<(APIResponse<RoomRangeResultDTO>? Error, RoomRangeResultDTO? Result, RoomParents? Parents)> BuildRangeAsync(RoomRangeCommand command, CancellationToken ct)
    {
        // [Guard] Che đường gọi trực tiếp dịch vụ (đường API đã bị chặn bởi [Required] / [Range] ở lệnh) — R-02-05-22.
        if (command.Count is not (>= 1 and <= RangeMaxCount))
            return (APIResponseWith<RoomRangeResultDTO>.WithMessage(false, "Tối đa 1000 phòng mỗi lần", nameof(RoomRangeCommand.Count)), null, null);
        if (command.StartNumber is not >= 0)
            return (APIResponseWith<RoomRangeResultDTO>.WithMessage(false, "Số bắt đầu phải từ 0", nameof(RoomRangeCommand.StartNumber)), null, null);
        if (command.Step is not >= 1)
            return (APIResponseWith<RoomRangeResultDTO>.WithMessage(false, "Bước nhảy phải từ 1", nameof(RoomRangeCommand.Step)), null, null);
        if (command.Digits is not (>= 1 and <= 20))
            return (APIResponseWith<RoomRangeResultDTO>.WithMessage(false, "Số chữ số phải từ 1 đến 20", nameof(RoomRangeCommand.Digits)), null, null);
        if (command.Prefix.Length > 40)
            return (APIResponseWith<RoomRangeResultDTO>.WithMessage(false, "Tiền tố tối đa 40 ký tự", nameof(RoomRangeCommand.Prefix)), null, null);
        var missing = RequireForeignKeys<RoomRangeResultDTO>(command.ZoneId, command.FloorId, command.RoomTypeId);
        if (missing != null)
            return (missing, null, null);

        var zoneId = command.ZoneId!.Value;
        var floorId = command.FloorId!.Value;
        var (error, parents) = await LoadParentsAsync<RoomRangeResultDTO>(zoneId, floorId, command.RoomTypeId!.Value, ct, requireFloorInZone: false);
        if (error != null)
            return (error, null, null);

        // Lý do CHẶN cấp cha — áp cho MỌI dòng (R-02-05-25): tầng không thuộc khu vực, khu vực không phải Hotel / Ngừng sử dụng, tầng / loại phòng Ngừng sử dụng.
        var parentReason = parents!.Floor.ZoneId != zoneId
            ? "Tầng không thuộc khu vực đã chọn"
            : CheckParentsActive<RoomRangeResultDTO>(parents, zone: true, floor: true, roomType: true, reenable: false)?.Message;

        var count = command.Count.Value;
        var start = (long)command.StartNumber.Value;
        var step = (long)command.Step.Value;
        var maxOrder = await _repository.GetMaxOrderByFloorAsync(floorId, ct) ?? 0;
        var rows = new List<RoomRangeItemDTO>(count);
        for (var k = 0; k < count; k++)
        {
            var number = (start + k * step).ToString(CultureInfo.InvariantCulture).PadLeft(command.Digits.Value, '0');
            rows.Add(new RoomRangeItemDTO { Index = k + 1, Code = command.Prefix + number, Order = maxOrder + 1 + k });
        }

        var lowered = rows.Where(x => x.Code.Length <= CodeMaxLength).Select(x => x.Code.ToLower()).Distinct().ToList();
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (lowered.Count > 0)
            existing.UnionWith(await _repository.SearchAsync(x => lowered.Contains(x.Code.ToLower()), select: x => x.Code, cancellationToken: ct));
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var reason = parentReason
                ?? (row.Code.Length > CodeMaxLength ? $"Mã vượt {CodeMaxLength} ký tự" : null)
                ?? (row.Order > OrderMax ? ReasonOrderTooBig : null);
            if (reason != null)
            {
                row.Result = RoomRangeItemDTO.Blocked;
                row.Reason = reason;
            }
            else if (existing.Contains(row.Code))
            {
                row.Result = RoomRangeItemDTO.Skipped;
                row.Reason = ReasonCodeExists;
            }
            else if (!seen.Add(row.Code))
            {
                row.Result = RoomRangeItemDTO.Skipped;
                row.Reason = ReasonCodeRepeated;
            }
            else
            {
                row.Result = RoomRangeItemDTO.Valid;
            }
        }

        var result = new RoomRangeResultDTO
        {
            Items = rows,
            ValidCount = rows.Count(x => x.Result == RoomRangeItemDTO.Valid),
            SkippedCount = rows.Count(x => x.Result == RoomRangeItemDTO.Skipped),
            BlockedCount = rows.Count(x => x.Result == RoomRangeItemDTO.Blocked),
        };
        result.CanCreate = result.BlockedCount == 0 && result.ValidCount > 0;
        return (null, result, parents);
    }
}
