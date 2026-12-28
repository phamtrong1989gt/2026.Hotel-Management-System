using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục dòng thời gian Lịch sử của đơn — BE đã tách chuỗi nhật ký (giao diện KHÔNG tự phân tích chuỗi).</summary>
public class ReservationHistoryItemDTO
{
    /// <summary>Khoá duy nhất trong dòng thời gian (vd «LOG-123», «MOVE-7», «BATCH-15»).</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Thời điểm (giờ máy chủ UTC+7).</summary>
    public DateTime At { get; set; }

    /// <summary>Loại: LOG (thao tác đơn) · MONEY (tiền) · PRICE (giá) · MOVE (đổi phòng) · BATCH (hàng loạt).</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Mã hành động (vd EditRoomPrice, ChangePriceGroup, CheckIn, ChangeRoom, M06-BATCH_CHECKIN…).</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Tiêu đề đọc được (vd «Sửa giá theo đêm», «Đổi phòng», «Check-in hàng loạt»).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Phòng-đơn liên quan (nếu có).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Nhãn phòng-đơn: «P.301»; chưa xếp phòng ⇒ «Chưa xếp · Deluxe · 2» (tên loại phòng, số thứ tự trong đơn); phòng không còn trong đơn ⇒ null.</summary>
    public string? RoomLabel { get; set; }

    /// <summary>Nội dung (đã bỏ tiền tố hành động / phòng-đơn và phần lý do).</summary>
    public string Detail { get; set; } = string.Empty;

    /// <summary>Các thay đổi «trường: cũ → mới» tách được (rỗng khi câu không theo mẫu).</summary>
    public List<ReservationHistoryChangeDTO> Changes { get; set; } = [];

    /// <summary>Lý do (nếu câu nhật ký có «lý do '…'» / lý do đổi phòng).</summary>
    public string? Reason { get; set; }

    /// <summary>Người làm (Id; 0 = hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người làm (tên — IUserMappingService).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Lô (mục BATCH) — mở hộp kết quả lô bằng GetBatch/{batchId}.</summary>
    public int? BatchId { get; set; }

    /// <summary>Trạng thái lô (mục BATCH; EBatchStatus).</summary>
    public int? BatchStatus { get; set; }

    /// <summary>Số dòng / đã xử lý / lỗi của lô (mục BATCH).</summary>
    public int? BatchTotal { get; set; }

    /// <summary>Số dòng đã xử lý của lô.</summary>
    public int? BatchProcessed { get; set; }

    /// <summary>Số dòng lỗi của lô.</summary>
    public int? BatchErrors { get; set; }
}
