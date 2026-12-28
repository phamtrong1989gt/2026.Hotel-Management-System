namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng ở bảng «Thanh toán» của Phiếu thanh toán (R-08-07-8): đúng MỘT trong hai số có giá trị, cả hai không âm.</summary>
public class FolioReceiptPaymentDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Ngày hệ thống của giao dịch.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Hình thức thanh toán (tên dịch vụ lúc ghi); dòng đảo mà dòng gốc không cùng trang có thêm «Huỷ khoản thu: …», «Huỷ khoản hoàn: …», «Huỷ ghi nợ công ty: …» ở đầu.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>«Số tiền»: khách trả, đặt cọc, công ty trả sau; trống ở dòng hoàn.</summary>
    public decimal? Amount { get; set; }

    /// <summary>«Hoàn lại khách»: hoàn tiền, hoặc khoản thu / công nợ bị huỷ; trống ở dòng thu.</summary>
    public decimal? RefundAmount { get; set; }

    /// <summary>Dòng «Huỷ …»: chỉ bỏ một khoản đã ghi, không có tiền trao tay ⇒ cột «Hoàn lại khách» đổi tên thành «Hoàn / huỷ».</summary>
    public bool IsVoid { get; set; }
}
