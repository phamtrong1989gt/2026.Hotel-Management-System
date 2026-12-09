using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái lô thao tác hàng loạt (<c>BatchOperation.Status</c>, <c>tinyint</c>; SM-09, enums.md; CK 0..4) — bảng NỀN TẢNG dùng chung, giá trị mới chỉ thêm ở cuối (CR-02).</summary>
[CategoryEnum]
public enum EBatchStatus : byte
{
    /// <summary>Chờ xác nhận (đã xem trước, chưa ghi dữ liệu nghiệp vụ).</summary>
    [Display(Name = "Chờ xác nhận")]
    AwaitingConfirm = 0,

    /// <summary>Đang chạy.</summary>
    [Display(Name = "Đang chạy")]
    Running = 1,

    /// <summary>Hoàn tất (không còn dòng Lỗi / Chưa xử lý).</summary>
    [Display(Name = "Hoàn tất")]
    Completed = 2,

    /// <summary>Hoàn tất có lỗi (còn ít nhất một dòng Lỗi).</summary>
    [Display(Name = "Hoàn tất có lỗi")]
    CompletedWithErrors = 3,

    /// <summary>Dừng do <c>ERR-DAY</c> (ngày hệ thống đổi giữa chừng).</summary>
    [Display(Name = "Dừng do đổi ngày")]
    StoppedByDayError = 4,
}
