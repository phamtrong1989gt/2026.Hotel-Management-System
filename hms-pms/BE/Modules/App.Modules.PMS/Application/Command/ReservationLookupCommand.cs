namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tra cứu ô chọn (SearchPartners, SearchPartnerGroups, SearchCustomers): từ khoá tối đa 100 ký tự, trả tối đa 20 dòng.</summary>
public class ReservationLookupCommand
{
    /// <summary>Từ khoá.</summary>
    public string? Key { get; set; }

    /// <summary>
    /// (A-146) <c>true</c> ⇒ chỉ bản ghi đang Sử dụng (<c>Status</c> = true) — ô chọn của FORM ghi; <c>false</c> / bỏ trống (mặc định, hành vi cũ) ⇒ cả bản ghi Ngừng — ô LỌC lưới.
    /// Áp cho SearchPartners và SearchPartnerGroups; SearchCustomers bỏ qua.
    /// </summary>
    public bool ActiveOnly { get; set; }

    /// <summary>
    /// (dev chốt 2026-12-03 — nhóm đối tác chọn TRƯỚC, thay R-06-02-5) Có giá trị ⇒ SearchPartners CHỈ trả đối tác thuộc nhóm này (ghép với từ khoá và <c>ActiveOnly</c>, lọc TRƯỚC khi cắt 20);
    /// bỏ trống ⇒ hành vi cũ (mọi nhóm). SearchPartnerGroups và SearchCustomers bỏ qua.
    /// </summary>
    public int? PartnerGroupId { get; set; }
}
