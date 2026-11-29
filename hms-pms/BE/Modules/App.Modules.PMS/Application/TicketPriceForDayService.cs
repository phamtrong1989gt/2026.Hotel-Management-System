using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="ITicketPriceForDayService"/> trên database Operational. Khách sạn suy từ vai trò (H1): mọi đọc / ghi đi qua repository có phạm vi, khoá ngoại tới loại phòng / nhóm kiểm cùng khách sạn (R-04-01-1, 2).
/// <para>Phụ thuộc: <see cref="ITicketPriceForDayRepository"/>; <see cref="IRoomTypeRepository"/>, <see cref="IPartnerGroupRepository"/> (CHỈ ĐỌC); <see cref="IDayPriceReferenceCounter"/> (DC-12); <see cref="IEventPublisher"/> (EV-22);
/// <see cref="IHotelContext"/>; <see cref="ILogService"/> (A-67); <see cref="ITransactionExecutor"/>.</para>
/// Chia tệp: đọc (<c>.Read.cs</c>), Áp dụng / Xoá giá (<c>.Write.cs</c>), Sao chép giá (<c>.Copy.cs</c>), hàm dùng chung (<c>.Helpers.cs</c>).
/// </summary>
public partial class TicketPriceForDayService : ITicketPriceForDayService
{
    private readonly ILogger _logger;
    private readonly ITicketPriceForDayRepository _repository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPartnerGroupRepository _partnerGroupRepository;
    private readonly IDayPriceReferenceCounter _referenceCounter;
    private readonly IEventPublisher _eventPublisher;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ. Tham số: các phụ thuộc nêu ở mô tả lớp. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository giá theo ngày.</param>
    /// <param name="roomTypeRepository">Repository loại phòng (chỉ đọc).</param>
    /// <param name="partnerGroupRepository">Repository nhóm nguồn khách (chỉ đọc).</param>
    /// <param name="referenceCounter">Hàm đếm tham chiếu DC-12.</param>
    /// <param name="eventPublisher">Cửa phát sự kiện.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="logService">Nhật ký đổi giá trị.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public TicketPriceForDayService(
        ILogger<TicketPriceForDayService> logger,
        ITicketPriceForDayRepository repository,
        IRoomTypeRepository roomTypeRepository,
        IPartnerGroupRepository partnerGroupRepository,
        IDayPriceReferenceCounter referenceCounter,
        IEventPublisher eventPublisher,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _roomTypeRepository = roomTypeRepository;
        _partnerGroupRepository = partnerGroupRepository;
        _referenceCounter = referenceCounter;
        _eventPublisher = eventPublisher;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
    }

    /// <summary>Hàm làm gì: dựng phản hồi từ chối có thông điệp, kèm khoá trường để giao diện đặt lỗi dưới đúng ô (khi có).</summary>
    private static APIResponse<T> Reject<T>(string message, string? field = null)
        => field is null
            ? APIResponseWith<T>.WithMessage(false, message)
            : APIResponseWith<T>.WithMessage(false, message, field);
}
