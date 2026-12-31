using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using App.Modules.PMS.Application.Command;

namespace App.Modules.PMS.Application;

/// <summary>Phần GHI công tắc kênh bán của <see cref="HotelService"/> — dùng chung cho <see cref="ChannelSync"/> và cổng <see cref="IHotelChannelSwitch"/>.</summary>
public partial class HotelService : IHotelChannelSwitch
{
    public async Task<APIResponse<HotelDTO>> SetAsync(int hotelId, bool enabled, string reason, CancellationToken ct = default)
    {
        var existing = await _repository.GetSingleAsync(false, x => x.Id == hotelId, ct);   // TRACKED
        if (existing == null)
            return APIResponseWith<HotelDTO>.WithMessage(false, ResponseMessages.NotFound);

        return await ApplyChannelSyncAsync(existing, enabled, reason, underHotelObject: true, ct);
    }

    /// <summary>Luật và lần ghi của công tắc: trùng giá trị · chưa nối được kênh (R-16-01-3) · khách sạn Ngừng sử dụng · ghi + nhật ký trong một giao dịch.</summary>
    /// <param name="existing">Khách sạn ĐANG THEO DÕI.</param>
    /// <param name="enabled">Giá trị mới.</param>
    /// <param name="reason">Lý do đã cắt khoảng trắng.</param>
    /// <param name="underHotelObject">true = gọi từ màn khác nên ghi rõ dưới đối tượng «Hotel»; false = theo hàm của request (đường <c>Hotel/ChannelSync</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn sau khi ghi hoặc câu từ chối (chưa ghi gì).</returns>
    private async Task<APIResponse<HotelDTO>> ApplyChannelSyncAsync(Hotel existing, bool enabled, string reason, bool underHotelObject, CancellationToken ct)
    {
        var current = existing.ChannelSyncEnabled ?? false;   // cột trống đọc là Tắt (R-02-01-40)
        // [Guard] Giá trị BẰNG giá trị hiện có ⇒ thành công, không ghi gì, không nhật ký, không đổi ChannelSyncChangedAt (NO_CHANGE).
        if (current == enabled)
            return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(existing, ct));

        // [Guard] Máy chủ chưa có tài khoản Hotel Link ⇒ KHÔNG cho BẬT (A-251, R-16-01-3): bật lúc này chỉ làm hàng đợi ChannelChange dài ra mà không có gì đẩy đi. TẮT vẫn được.
        if (enabled && !_channelAvailable)
            return APIResponseWith<HotelDTO>.WithMessage(false, HotelRules.ChannelSyncUnavailableMessage, nameof(HotelChannelSyncCommand.ChannelSyncEnabled));

        // [Guard] Khách sạn Ngừng sử dụng: CHỈ để TẮT (PRD 5.6, R-02-01-38, OQ-M02-040; A-145) ⇒ BẬT bị từ chối dưới ô công tắc, không ghi, không nhật ký.
        if (enabled && !existing.Status)
            return APIResponseWith<HotelDTO>.WithMessage(false, HotelRules.ChannelSyncInactiveMessage, nameof(HotelChannelSyncCommand.ChannelSyncEnabled));

        var oldChangedAt = existing.ChannelSyncChangedAt;
        existing.ChannelSyncEnabled = enabled;
        existing.ChannelSyncChangedAt = VietnamNow();   // giờ Việt Nam của lần đổi — một lần mỗi lần đổi, cả bật lẫn tắt (R-02-01-42)
        existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc LUÔN tăng — hộp Sửa đang mở với mốc cũ sẽ nhận ERR-STATE thay vì đè (A-142)
        existing.UpdatedUser = _currentUser.UserId;

        var lines = new List<string>
        {
            $"Kết nối kênh bán: {HotelChangeLog.Flag(current)} → {HotelChangeLog.Flag(enabled)}. Lý do: {reason}",
            $"Thời điểm đổi kết nối kênh bán: {ShowStamp(oldChangedAt)} → {ShowStamp(existing.ChannelSyncChangedAt)}",
        };

        // MỘT giao dịch: hai dòng nhật ký (mỗi AddLogAsync tự lưu) TRƯỚC SaveChanges cuối (luật L1, R-02-01-42).
        await _transaction.ExecuteInTransactionAsync(async () =>
        {
            _repository.Update(existing);
            foreach (var line in lines)
            {
                if (!underHotelObject)
                    await _logService.AddLogAsync(existing.Id, line);
                else
                    await _logService.AddLogAsync("Hotel", existing.Id, line);
            }
            await _repository.SaveChangesAsync(ct);
        }, cancellationToken: ct);

        return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(existing, ct));
    }
}
