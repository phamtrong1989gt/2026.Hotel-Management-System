using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Gán dịch vụ cấu hình (MOD-02 · F-02-12, module HotelServiceBinding) — MỖI khách sạn gán tối đa MỘT dịch vụ cho từng mã trong sáu mã cố định (<see cref="HotelServiceBindingCodes"/>, R-02-12-2/3). Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>,
/// repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> (A-84 mục 4). Khoá chính TỔ HỢP <c>(HotelId, BindingCode)</c> — KHÔNG có cột <c>Id</c> (DDL <c>sql-table/HotelServiceBinding.sql</c>) nên KHÔNG dùng hàm theo Id của repository.
/// Duy nhất <c>(HotelId, ServiceId)</c> — mỗi dịch vụ gán tối đa một mã (R-02-12-3, BR-M02-147). Bảng KHÔNG có khoá ngoại vật lý (A-60). Module Dịch vụ dùng nó để chặn Ngừng sử dụng / xoá / đổi BillType / đổi IsNET khi đang gán (R-02-10-18/20/36).
/// </summary>
public class HotelServiceBinding : IAggregateRoot, IHotelScoped
{
    /// <summary>Khách sạn (A-10) — thành phần khoá chính; repository đặt từ ngữ cảnh; bất biến (R-02-12-1).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã cấu hình — thành phần khoá chính, một trong sáu mã <see cref="HotelServiceBindingCodes.All"/> (CHECK <c>CK_HotelServiceBinding_BindingCode</c>).</summary>
    [MaxLength(20)]
    public string BindingCode { get; set; } = string.Empty;

    /// <summary>Dịch vụ được gán (<see cref="Service.Id"/>) cùng khách sạn; không khoá ngoại; duy nhất theo <c>(HotelId, ServiceId)</c>. Cột được đếm bởi hàm tham chiếu DC-12 của Dịch vụ.</summary>
    public int ServiceId { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày đổi gán gần nhất — NULL tới lần đổi đầu.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người đổi gán gần nhất — NULL tới lần đổi đầu.</summary>
    public int? UpdatedUser { get; set; }
}
