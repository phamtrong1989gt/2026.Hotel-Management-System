using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch lỗi ghi TRANH CHẤP của thao tác hàng loạt danh mục theo khách sạn Zone #8 · Floor #9 · RoomType #10 · ServiceType #13 (review sau A-140, N1 / N9) thành câu cho người dùng thay vì «Lỗi xử lý bản ghi» chung của lõi:
/// nạn nhân deadlock 1205 (giao dịch SERIALIZABLE mới của Xoá / Sửa / Thêm tầng tranh khoá với nhau) ⇒ <c>CONCURRENT_WRITE</c> «Dữ liệu vừa được người khác đổi cùng lúc…» (<see cref="ResponseMessages.ConcurrentWrite"/>);
/// concurrency token <c>UpdatedDate</c> chạm 0 dòng (người khác sửa / xoá chen) ⇒ <c>ERR-STATE</c> với câu của <see cref="CatalogEditStamp"/>. Dùng làm <c>BatchActionConfig.MapFailure</c> (hàm không ném, không ghi CSDL).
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
        if (SqlConcurrencyErrors.IsDeadlock(exception))
            return new BatchRowException(ResponseMessages.ConcurrentWrite, CodeConcurrentWrite);
        for (var e = exception; e is not null; e = e.InnerException)
            if (e is DbUpdateConcurrencyException)
                return new BatchRowException(CatalogEditStamp.StateChangedMessage, CodeErrState);
        return null;
    }
}
