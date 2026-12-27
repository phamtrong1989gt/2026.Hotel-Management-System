using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.RegularExpressions;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    private static readonly Regex PhonePattern = new(@"^[0-9+\s\-]*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex NonDigitPattern = new(@"[\s\-]", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] F-08-01 (R-08-01-21…26, TX-26): kiểm sáu ô độc lập giao diện (sai ⇒ từ chối theo ô, không ghi, không lưu theo <c>RequestId</c>) → tra <c>RequestId</c> → TX { khoá <c>Reservation</c> CHIA SẺ (loại trừ Check-out) → Folio của bill chưa đóng sổ (đóng ⇒ ERR-STATE, dòng đã lưu giữ nguyên)
    /// → so <c>ExpectedUpdatedDate</c> (người khác sửa / xoá, hoặc bill chưa có dòng lúc mở mà nay đã có ⇒ ERR-STATE) → thêm / cập nhật dòng; cả sáu ô trống ⇒ KHÔNG tạo dòng và dòng đã có bị xoá; sáu ô y nguyên ⇒ thành công, không nhật ký }.
    /// KHÔNG lấy khoá <c>TimeSystem</c>, KHÔNG <c>ExpectedDate</c>. Nhật ký chỉ «Tên trường: đã đổi» (bản sao dữ liệu cá nhân — R-08-01-29); bản lưu ở <c>CommandRequest</c> KHÔNG chứa giá trị cá nhân (dựng lại khi phát lại).
    /// [Side-effect] INSERT / UPDATE / DELETE <c>FolioPageInfo</c>, <c>adm.Log</c>, <c>CommandRequest</c> — một giao dịch.
    /// </remarks>
    public Task<APIResponse<FolioPageInfoSaveResultDTO>> SavePageInfo(SaveFolioPageInfoCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPageInfoSaveResultDTO>(model.RequestId, () => ValidatePageInfo(model), timeout => RunSavePageInfoAsync(model, timeout, ct), ct, result => RebuildPageInfoAsync(result, ct));

    private static APIResponse<FolioPageInfoSaveResultDTO>? ValidatePageInfo(SaveFolioPageInfoCommand m)
    {
        APIResponse<FolioPageInfoSaveResultDTO> Field(string name, string message) => RejectField<FolioPageInfoSaveResultDTO>(name, message);
        var name = FolioRules.Clean(m.ReceiverName);
        var address = FolioRules.Clean(m.ReceiverAddress);
        var tax = FolioRules.Clean(m.ReceiverTaxCode);
        var phone = FolioRules.Clean(m.ReceiverPhone);
        var email = FolioRules.Clean(m.ReceiverEmail);
        var note = FolioRules.Clean(m.Note);
        if (name is { Length: > 200 })
            return Field(nameof(m.ReceiverName), "Tên tối đa 200 ký tự");
        if (address is { Length: > 500 })
            return Field(nameof(m.ReceiverAddress), "Địa chỉ tối đa 500 ký tự");
        if (tax is { Length: > 20 })
            return Field(nameof(m.ReceiverTaxCode), "Mã số thuế tối đa 20 ký tự");
        if (phone is { Length: > 20 })
            return Field(nameof(m.ReceiverPhone), "Số điện thoại tối đa 20 ký tự");
        if (phone is not null && !PhonePattern.IsMatch(phone))
            return Field(nameof(m.ReceiverPhone), "Số điện thoại không đúng định dạng");
        if (email is { Length: > 100 })
            return Field(nameof(m.ReceiverEmail), "Email tối đa 100 ký tự");
        if (email is not null && !new EmailAddressAttribute().IsValid(email))
            return Field(nameof(m.ReceiverEmail), "Email không đúng định dạng");
        if (note is { Length: > 500 })
            return Field(nameof(m.Note), "Ghi chú tối đa 500 ký tự");
        return null;
    }

    private async Task<FolioAttempt<FolioPageInfoSaveResultDTO>> RunSavePageInfoAsync(SaveFolioPageInfoCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var reservationId = m.ReservationId!.Value;
        var page = m.Page!.Value;
        FolioAttempt<FolioPageInfoSaveResultDTO> Done(APIResponse<FolioPageInfoSaveResultDTO> response) => FolioAttempt<FolioPageInfoSaveResultDTO>.Done(response);

        await _reservations.RequireSameHotelAsync(reservationId, ct);
        if (m.FolioReservationRoomId is { } roomId)
            await _reservationRooms.RequireSameHotelAsync(roomId, ct);
        if (!await _rowLock.LockReservationAsync(reservationId, exclusive: false, timeout, ct))   // chia sẻ: loại trừ Check-out, KHÔNG khoá TimeSystem (R-08-01-26)
            return Done(Reject<FolioPageInfoSaveResultDTO>(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound));
        var ctx = await LoadContextAsync(reservationId, ct);
        if (ctx is null || (m.FolioReservationRoomId is { } folio && ctx.Rooms.All(x => x.Id != folio)))
            return Done(Reject<FolioPageInfoSaveResultDTO>(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound));
        var (maxPage, _) = await LimitsAsync(ct);
        if (page < 1 || page > maxPage || page == FolioRules.CancelledPage)
            return Done(Reject<FolioPageInfoSaveResultDTO>("PAGE_INVALID", FolioRules.MsgPageInvalid));

        var bills = await _transactions.SumByBillAsync(reservationId, ct);
        if (IsFolioClosed(ctx, m.FolioReservationRoomId, bills))
            return FolioAttempt<FolioPageInfoSaveResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgPageInfoFolioClosed);

        await _rowLock.LockPageInfoAsync(reservationId, m.FolioReservationRoomId, page, timeout, ct);   // đọc – so – ghi nguyên tử: người sau chờ người trước rồi nhận ERR-STATE
        var row = await _pageInfos.FirstOrDefaultAsync(x => x.ReservationId == reservationId && x.FolioReservationRoomId == m.FolioReservationRoomId && x.Page == page, asNoTracking: false, cancellationToken: ct);
        if (row is null ? m.ExpectedUpdatedDate is not null : m.ExpectedUpdatedDate != (row.UpdatedDate ?? row.CreatedDate))
            return FolioAttempt<FolioPageInfoSaveResultDTO>.State(FolioRules.ReasonPageInfoChanged, FolioRules.MsgPageInfoChanged);

        var after = new FolioPageInfo
        {
            ReceiverName = FolioRules.Clean(m.ReceiverName), ReceiverAddress = FolioRules.Clean(m.ReceiverAddress), ReceiverTaxCode = FolioRules.Clean(m.ReceiverTaxCode),
            ReceiverPhone = FolioRules.Clean(m.ReceiverPhone), ReceiverEmail = FolioRules.Clean(m.ReceiverEmail), Note = FolioRules.Clean(m.Note),
        };
        var allEmpty = after.ReceiverName is null && after.ReceiverAddress is null && after.ReceiverTaxCode is null && after.ReceiverPhone is null && after.ReceiverEmail is null && after.Note is null;
        var before = row ?? new FolioPageInfo();
        var lines = FolioChangeLog.PageInfoChanged(before, after);
        var now = AppClock.Now;
        var changed = lines.Count > 0;
        var deleted = false;
        int objectId = row?.Id ?? 0;

        if (allEmpty)
        {
            deleted = true;
            if (row is not null)
            {
                _pageInfos.Delete(row);
                await _pageInfos.SaveChangesAsync(ct);
            }
        }
        else if (row is null)
        {
            row = new FolioPageInfo
            {
                HotelId = ctx.Reservation.HotelId, ReservationId = reservationId, FolioReservationRoomId = m.FolioReservationRoomId, Page = page,
                ReceiverName = after.ReceiverName, ReceiverAddress = after.ReceiverAddress, ReceiverTaxCode = after.ReceiverTaxCode, ReceiverPhone = after.ReceiverPhone,
                ReceiverEmail = after.ReceiverEmail, Note = after.Note, CreatedDate = now, CreatedUser = _currentUser.UserId,
            };
            await _pageInfos.AddAsync(row, ct);
            await _pageInfos.SaveChangesAsync(ct);
            objectId = row.Id;
        }
        else if (changed)
        {
            row.ReceiverName = after.ReceiverName; row.ReceiverAddress = after.ReceiverAddress; row.ReceiverTaxCode = after.ReceiverTaxCode;
            row.ReceiverPhone = after.ReceiverPhone; row.ReceiverEmail = after.ReceiverEmail; row.Note = after.Note;
            row.UpdatedDate = now;
            row.UpdatedUser = _currentUser.UserId;
            _pageInfos.Update(row);
            await _pageInfos.SaveChangesAsync(ct);
        }

        if (changed)
            await LogAsync("FolioPageInfo", objectId, deleted ? "SavePageInfo: xoá thông tin khách của bill" : "SavePageInfo", lines);

        // Bản LƯU ở CommandRequest là bản MỎNG — chỉ khoá bill và phiên bản, KHÔNG có giá trị cá nhân; bản trả ra / phát lại dựng lại từ CSDL (RebuildPageInfoAsync).
        var slim = new FolioPageInfoSaveResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, Changed = changed, Deleted = deleted,
            Info = new FolioPageInfoDTO { HasRow = !deleted, ReservationId = reservationId, FolioReservationRoomId = m.FolioReservationRoomId, Page = page, Version = deleted ? null : row!.UpdatedDate ?? row.CreatedDate },
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(slim), ct);
        await RebuildPageInfoAsync(slim, ct);
        return Done(APIResponseWith<FolioPageInfoSaveResultDTO>.StatusOk(slim));
    }

    /// <summary>Dựng lại phần KHÔNG lưu của kết quả lưu thông tin khách (giá trị cá nhân, cảnh báo mã số thuế) từ CSDL — dùng cả khi trả lần đầu lẫn khi phát lại cùng <c>RequestId</c>.</summary>
    private async Task RebuildPageInfoAsync(FolioPageInfoSaveResultDTO result, CancellationToken ct)
    {
        if (result.Info is not { } info)
            return;
        var row = await _pageInfos.FirstOrDefaultAsync(x => x.ReservationId == info.ReservationId && x.FolioReservationRoomId == info.FolioReservationRoomId && x.Page == info.Page, cancellationToken: ct);
        result.Info = ToPageInfoDto(row, info.ReservationId, info.FolioReservationRoomId, info.Page);
    }

    private static FolioPageInfoDTO ToPageInfoDto(FolioPageInfo? row, int reservationId, int? folioRoomId, int page) => row is null
        ? new FolioPageInfoDTO { ReservationId = reservationId, FolioReservationRoomId = folioRoomId, Page = page }
        : new FolioPageInfoDTO
        {
            HasRow = true, ReservationId = reservationId, FolioReservationRoomId = folioRoomId, Page = page, ReceiverName = row.ReceiverName, ReceiverAddress = row.ReceiverAddress,
            ReceiverTaxCode = row.ReceiverTaxCode, ReceiverPhone = row.ReceiverPhone, ReceiverEmail = row.ReceiverEmail, Note = row.Note, Version = row.UpdatedDate ?? row.CreatedDate,
            TaxCodeWarning = TaxCodeWarning(row.ReceiverTaxCode),
        };

    /// <summary>Cảnh báo mềm mã số thuế (R-08-01-23): bỏ khoảng trắng và dấu gạch nối rồi KHÔNG đúng 10 hoặc 13 chữ số ⇒ cảnh báo; vẫn lưu.</summary>
    private static string? TaxCodeWarning(string? taxCode)
    {
        if (string.IsNullOrWhiteSpace(taxCode))
            return null;
        var compact = NonDigitPattern.Replace(taxCode, string.Empty);
        return compact.Length is 10 or 13 && compact.All(char.IsDigit) ? null : "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra";
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] XF-24 (R-08-01-27, 30, TX-27): lý do 1..500 → TX { khoá <c>Reservation</c> ĐỘC QUYỀN → đơn còn dòng (không ⇒ «Đơn không có thông tin khách của bill») → xoá MỌI dòng của đơn (mọi bill, kể cả sổ quỹ chung) }; mở cho mọi đơn của khách sạn kể cả đã hoàn tất và Folio đã đóng sổ.
    /// Nhật ký: ai, khi nào, đơn nào, số bill đã xoá, lý do — KHÔNG ghi giá trị cũ. [Side-effect] DELETE <c>FolioPageInfo</c> của đơn, <c>adm.Log</c>.
    /// </remarks>
    public async Task<APIResponse<FolioClearResultDTO>> ClearPageInfo(ClearFolioPageInfoCommand model, CancellationToken ct = default)
    {
        try
        {
            if (CheckReason(model.Reason, FolioRules.MsgReasonRequired, FolioRules.MsgReasonTooLong) is { } reasonError)
                return APIResponseWith<FolioClearResultDTO>.WithMessage(false, reasonError, nameof(model.Reason));
            var reason = FolioRules.Clean(model.Reason)!;
            var reservationId = model.ReservationId!.Value;
            var timeout = await LockTimeoutAsync(ct);

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _reservations.RequireSameHotelAsync(reservationId, ct);
                if (!await _rowLock.LockReservationAsync(reservationId, exclusive: true, timeout, ct))
                    return APIResponseWith<FolioClearResultDTO>.WithMessage(false, FolioRules.MsgNotFound);
                var rows = await _pageInfos.SearchAsync(asNoTracking: false, predicate: x => x.ReservationId == reservationId, cancellationToken: ct);   // THEO DÕI để Delete không gắn thực thể rời trùng khoá
                if (rows.Count == 0)
                    return APIResponseWith<FolioClearResultDTO>.WithMessage(false, FolioRules.MsgNoPageInfo);
                foreach (var row in rows)
                    _pageInfos.Delete(row);
                await _pageInfos.SaveChangesAsync(ct);
                await LogAsync("Reservation", reservationId, "ClearPageInfo", [$"Đơn {(await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct))?.BookingReference}: đã xoá thông tin khách của {rows.Count} bill, lý do: {ChangeLogText.Quote(reason)}"]);
                return APIResponseWith<FolioClearResultDTO>.StatusOk(new FolioClearResultDTO { Deleted = rows.Count });
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (FolioLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Folio: chờ khoá xoá thông tin khách quá hạn");
            return APIResponseWith<FolioClearResultDTO>.WithMessage(false, FolioRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogWarning(ex, "Folio: xoá thông tin khách bị chọn làm nạn nhân bế tắc");
            return APIResponseWith<FolioClearResultDTO>.WithMessage(false, FolioRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<FolioClearResultDTO>.WithMessage(false, FolioRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioClearResultDTO>(ex); }
    }
}
