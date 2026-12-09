namespace App.Modules.PMS.Domain;

/// <summary>Báo cáo của lệnh Xuất / In (MOD-15, module #48 — A-133). KHÔNG lưu CSDL; FE gắn nhãn bằng i18n.</summary>
public enum EGuestReportKind : byte
{
    /// <summary>F-15-14 Khách theo quốc tịch và hạng khách (M1).</summary>
    GuestsByNationality = 0,

    /// <summary>F-15-15 Tỷ lệ huỷ và NoShow (M2).</summary>
    CancelNoShow = 1,

    /// <summary>F-15-16 Số đêm lưu trú trung bình và số khách (M3).</summary>
    StayLength = 2,

    /// <summary>F-15-17 Danh sách dịch vụ sử dụng (M4).</summary>
    ServiceUsage = 3,

    /// <summary>F-15-18 Báo cáo thanh toán của khách (M5).</summary>
    GuestPayments = 4,

    /// <summary>F-15-19 Báo cáo theo đơn (M6).</summary>
    Orders = 5,
}
