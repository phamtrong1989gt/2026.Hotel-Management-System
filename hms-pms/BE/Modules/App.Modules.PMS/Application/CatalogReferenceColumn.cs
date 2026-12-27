namespace App.Modules.PMS.Application;

/// <summary>
/// Một cột tham chiếu logic (không khoá ngoại, A-60) mà bộ đếm «danh mục đang được dùng» ĐANG đếm. Mỗi danh mục khai danh sách <c>ReferenceColumns</c> đứng cạnh bộ đếm (A-238, K1-9):
/// test <c>CatalogReferenceColumnsTests</c> đòi danh sách phủ mọi cột trỏ về danh mục trong DDL, và gieo một dòng ở TỪNG cặp rồi gọi Xoá để chứng minh câu đếm thật sự đếm cặp đó.
/// </summary>
/// <param name="Table">Tên bảng tham chiếu.</param>
/// <param name="Column">Tên cột chứa Id của danh mục.</param>
public sealed record CatalogReferenceColumn(string Table, string Column);
