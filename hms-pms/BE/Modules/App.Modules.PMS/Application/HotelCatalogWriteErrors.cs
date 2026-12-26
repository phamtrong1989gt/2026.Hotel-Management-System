using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch lỗi ghi TRANH CHẤP của thao tác hàng loạt danh mục theo khách sạn Zone #8 · Floor #9 · RoomType #10 · ServiceType #13 (review sau A-140, N1 / N9) thành câu cho người dùng thay vì «Lỗi xử lý bản ghi» chung của lõi:
/// nạn nhân deadlock 1205 (giao dịch SERIALIZABLE mới của Xoá / Sửa / Thêm tầng tranh khoá với nhau) ⇒ <c>CONCURRENT_WRITE</c> «Dữ liệu vừa được người khác đổi cùng lúc…» (<see cref="ResponseMessages.ConcurrentWrite"/>);
/// concurrency token <c>UpdatedDate</c> chạm 0 dòng (người khác sửa / xoá chen) ⇒ <c>ERR-STATE</c> với câu của <see cref="CatalogEditStamp"/>.
/// Từ 2026-12-26 (đề bài «tồn phòng»; R-02-05-37, R-02-06-26): chờ khoá tồn / khoá hàng phòng quá hạn (<see cref="ReservationLockTimeoutException"/>) ⇒ <c>ERR-BUSY</c> «Hệ thống đang đóng ngày, thử lại sau ít phút.» (<see cref="ReservationRules.MsgBusy"/>); giao dịch bị CSDL huỷ khi lấy khoá
/// (<see cref="ReservationTransactionAbortedException"/>) ⇒ như bế tắc (<c>CONCURRENT_WRITE</c>). Dùng cho lô Phòng / Loại phòng / Khoá phòng. Dùng làm <c>BatchActionConfig.MapFailure</c> (hàm không ném, không ghi CSDL).
/// </summary>
public static class HotelCatalogWriteErrors
{
    /// <summary>Mã lỗi dòng khi bị chọn làm nạn nhân deadlock.</summary>
    public const string CodeConcurrentWrite = "CONCURRENT_WRITE";

    /// <summary>Mã lỗi dòng khi bản ghi đã bị người khác đổi / xoá giữa lúc nạp và lúc lưu.</summary>
    public const string CodeErrState = "ERR-STATE";

    /// <summary>Hàm làm gì: dịch ngoại lệ lúc ghi lô. Tham số: <paramref name="exception"/> — ngoại lệ bất kỳ (không phải <see cref="BatchRowException"/>). Trả về: lỗi dòng đã dịch, hoặc null ⇒ lõi xử lý như cũ. Tác dụng phụ: không.</summary>
    /// <param name="exception">Ngoại lệ bắt được.</param>
    /// <returns>Lỗi dòng hoặc null.</returns>
    public static BatchRowException? MapBatchFailure(Exception exception)
    {
        // Chờ khoá tồn / khoá hàng phòng quá hạn (lệnh làm GIẢM phòng bán — đề bài «tồn phòng» 2026-12-26) ⇒ ERR-BUSY «thử lại sau ít phút», phòng khác vẫn chạy; giao dịch đã bị CSDL huỷ khi lấy khoá ⇒ như bế tắc.
        if (exception is ReservationLockTimeoutException)
            return new BatchRowException(ReservationRules.MsgBusy, ReservationRules.CodeErrBusy);
        if (exception is ReservationTransactionAbortedException || SqlConcurrencyErrors.IsDeadlock(exception))
            return new BatchRowException(ResponseMessages.ConcurrentWrite, CodeConcurrentWrite);
        for (var e = exception; e is not null; e = e.InnerException)
            if (e is DbUpdateConcurrencyException)
                return new BatchRowException(CatalogEditStamp.StateChangedMessage, CodeErrState);
        return null;
    }
}
