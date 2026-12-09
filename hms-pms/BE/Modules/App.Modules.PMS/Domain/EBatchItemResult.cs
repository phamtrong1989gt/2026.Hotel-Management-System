using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Domain;

/// <summary>Kết quả của MỘT dòng trong lô (<c>BatchOperationItem.Result</c>, <c>tinyint</c>; SM-09, enums.md; CK 0..3) — bảng NỀN TẢNG dùng chung.</summary>
[CategoryEnum]
public enum EBatchItemResult : byte
{
    /// <summary>Chưa xử lý (kèm mã, vd <c>ERR-DAY</c>; mã trống = chưa tới lượt).</summary>
    [Display(Name = "Chưa xử lý")]
    NotProcessed = 0,

    /// <summary>Đã xử lý.</summary>
    [Display(Name = "Đã xử lý")]
    Processed = 1,

    /// <summary>Bỏ qua kèm lý do (không cần xử lý).</summary>
    [Display(Name = "Bỏ qua")]
    Skipped = 2,

    /// <summary>Lỗi kèm mã — Thử lại được.</summary>
    [Display(Name = "Lỗi")]
    Error = 3,
}
