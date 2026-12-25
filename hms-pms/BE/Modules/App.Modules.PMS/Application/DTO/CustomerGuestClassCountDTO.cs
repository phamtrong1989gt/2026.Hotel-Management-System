namespace App.Modules.PMS.Application.DTO;

/// <summary>Số khách của một chip hạng khách. <c>Status</c> = id hạng khách (tên trường theo hợp đồng hàng chip của lõi); null = «Tất cả».</summary>
public class CustomerGuestClassCountDTO
{
    /// <summary>Id hạng khách; null = «Tất cả» (gồm cả khách chưa gán hạng).</summary>
    public int? Status { get; set; }

    /// <summary>Số khách trong phạm vi và bộ lọc đang áp (trừ hạng khách).</summary>
    public int Count { get; set; }
}
