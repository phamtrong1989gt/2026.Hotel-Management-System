using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Đếm bản ghi đang tham chiếu MỘT khách (DC-12, R-03-03-36): <c>ReservationRoomCustomer.CustomerId</c>, <c>Reservation.OrdererCustomerId</c>, <c>StayDeclaration.CustomerId</c>, <c>NotificationLog.CustomerId</c>, <c>Customer.MergedIntoId</c>, <c>EInvoice</c> (người mua chọn từ danh mục khách: <c>BuyerSourceType</c> = 2 + <c>BuyerSourceId</c>; mọi trạng thái hoá đơn — dev 2026-12-09).
/// Tham chiếu hợp lệ luôn cùng khách sạn với khách (INV-37) nên đếm theo phạm vi khách sạn của request là đủ. Thêm bảng tham chiếu mới là thêm MỘT dòng ở đây [NEEDS CONFIRMATION: QP-5 — nơi giữ danh sách tham chiếu logic].
/// </summary>
public class CustomerReferenceCounter
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("ReservationRoomCustomer", "CustomerId"), new("Reservation", "OrdererCustomerId"), new("StayDeclaration", "CustomerId"), new("NotificationLog", "CustomerId"), new("Customer", "MergedIntoId"), new("EInvoice", "BuyerSourceId")];

    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly IReservationRepository _reservations;
    private readonly IStayDeclarationRepository _stayDeclarations;
    private readonly INotificationLogRepository _notificationLogs;
    private readonly ICustomerRepository _customers;
    private readonly IEInvoiceRepository _eInvoices;

    /// <summary>Hàm làm gì: khởi tạo bộ đếm. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="roomCustomers">Khách của phòng-đơn.</param>
    /// <param name="reservations">Đơn đặt phòng.</param>
    /// <param name="stayDeclarations">Khai báo lưu trú.</param>
    /// <param name="notificationLogs">Nhật ký gửi thông báo.</param>
    /// <param name="customers">Khách (hồ sơ bị gộp trỏ tới).</param>
    /// <param name="eInvoices">Hoá đơn điện tử (người mua chọn từ danh mục khách).</param>
    public CustomerReferenceCounter(
        IReservationRoomCustomerRepository roomCustomers,
        IReservationRepository reservations,
        IStayDeclarationRepository stayDeclarations,
        INotificationLogRepository notificationLogs,
        ICustomerRepository customers,
        IEInvoiceRepository eInvoices)
    {
        _roomCustomers = roomCustomers;
        _reservations = reservations;
        _stayDeclarations = stayDeclarations;
        _notificationLogs = notificationLogs;
        _customers = customers;
        _eInvoices = eInvoices;
    }

    /// <summary>
    /// Hàm làm gì: đếm tham chiếu của một khách theo bảng. Tham số: <paramref name="customerId"/> — khách đã xác nhận thuộc khách sạn của request; <paramref name="ct"/> — token huỷ.
    /// Trả về: chỉ các bảng có số &gt; 0. Tác dụng phụ: sáu lần đếm.
    /// </summary>
    /// <param name="customerId">Id khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Bảng, số).</returns>
    public async Task<List<CustomerReferenceCountDTO>> CountAsync(int customerId, CancellationToken ct)
    {
        var items = new List<CustomerReferenceCountDTO>();
        Add(items, "ReservationRoomCustomer", await _roomCustomers.CountAsync(x => x.CustomerId == customerId, ct));
        Add(items, "Reservation", await _reservations.CountAsync(x => x.OrdererCustomerId == customerId, ct));
        Add(items, "StayDeclaration", await _stayDeclarations.CountAsync(x => x.CustomerId == customerId, ct));
        Add(items, "NotificationLog", await _notificationLogs.CountAsync(x => x.CustomerId == customerId, ct));
        Add(items, "Customer", await _customers.CountAsync(x => x.MergedIntoId == customerId, ct));
        Add(items, "EInvoice", (await _eInvoices.CountByBuyerAsync(EInvoiceBuyerSourceType.Customer, [customerId], ct)).GetValueOrDefault(customerId));   // người mua của hoá đơn điện tử (R-03-03-36, dev 2026-12-09)
        return items;
    }

    private static void Add(List<CustomerReferenceCountDTO> items, string table, int count)
    {
        if (count > 0)
            items.Add(new CustomerReferenceCountDTO { TableName = table, Count = count });
    }
}
