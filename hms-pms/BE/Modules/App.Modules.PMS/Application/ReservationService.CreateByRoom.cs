using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// CMD-01 chế độ THEO PHÒNG — điểm nối HẸP <see cref="IReservationByRoomCreator"/> cho MOD-05 (F-05-04 K02; module #29, A-119 DEV CHỐT 3). TỆP MỚI của lượt #29: KHÔNG sửa tệp nào của module Đặt phòng;
/// chỉ thêm phần «theo phòng» quanh luật tạo đơn K01 có sẵn (<c>RunCreateAsync</c> — người đặt, đối tác, giá, BookingReference, nhật ký Create, EV-01, CommandRequest) để không viết lại luật.
/// </summary>
public partial class ReservationService : IReservationByRoomCreator
{
    /// <summary>Mã từ chối: lệnh theo phòng có tiền cọc mà người gọi không giữ quyền <c>Reservation/Create</c> (R-05-04-38).</summary>
    public const string CodeByRoomDepositForbidden = "DEPOSIT_FORBIDDEN";

    /// <summary>Câu từ chối đi cùng <see cref="CodeByRoomDepositForbidden"/>.</summary>
    public const string MsgByRoomDepositForbidden = "Bạn không có quyền ghi tiền đặt cọc. Bỏ số tiền cọc, hoặc nhờ người có quyền «Tạo đơn đặt phòng».";

    /// <summary>Mục theo phòng trỏ phòng không nằm trong danh sách đã chọn, hoặc hai mục cùng một phòng.</summary>
    public const string MsgByRoomLinesMismatch = "Thông tin theo phòng không khớp danh sách phòng đã chọn. Đóng hộp và chọn lại phòng.";

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự (R-05-04-21…23, 26, 32): RequestId (phát lại ⇒ ERR-DUP) → CF-10 (ERR-LIMIT, trước khi đọc / khoá) → phòng cùng khách sạn (403) → kiểm đầu vào của K01 TRƯỚC khoá → TX-01 { khoá chia sẻ <c>TimeSystem</c> → khoá Tồn của khách sạn
    /// → khoá <c>Room</c> theo Id TĂNG DẦN → đọc lại phòng dưới khoá (đang Sử dụng) → từng phòng: khoá hiệu lực / phòng-đơn khác giao khoảng (ERR-ROOM, không tạo gì)
    /// → <c>RunCreateAsync</c> với MỖI phòng một dòng <c>Count = 1</c> (loại phòng suy từ phòng — R-05-04-8) → gán <c>RoomId</c> cho phòng-đơn + dòng giá, Childrens / Babies → nhật ký + EV-02 }.
    /// ĐỔI 2026-12-08 theo dev: số khách / giá tay theo TỪNG PHÒNG (<c>Rooms</c>); nhóm đối tác, hồ sơ khách, khách đoàn, tạm giữ, đặt cọc đi vào CÙNG lệnh K01 (cùng luật, cùng giao dịch);
    /// tiền cọc cần thêm quyền <c>Reservation/Create</c>, thiếu ⇒ <c>DEPOSIT_FORBIDDEN</c> TRƯỚC mọi đọc phòng / khoá / ghi.
    /// Mọi từ chối trả về TRƯỚC khi ghi (giao dịch rỗng). [Side-effect] như K01 + UPDATE <c>RoomId</c> của chính các dòng vừa thêm trong cùng giao dịch.
    /// SỬA 2026-12-04 (review độc lập, dev chốt — decisions #106 mục 4, đóng #96 (1) phần «backlog MOD-05»): giá tay cần CÙNG quyền <c>Reservation/SetManualPrice</c> như Tạo đơn theo loại
    /// (controller Sơ đồ phòng đọc bằng <c>PermissionFilter.Holds</c>); thiếu quyền mà lệnh có <c>UseManualPrice</c> ⇒ <c>MANUAL_PRICE_FORBIDDEN</c> TRƯỚC mọi khoá / ghi.
    /// </remarks>
    public Task<APIResponse<ReservationSaveResultDTO>> CreateByRoomAsync(CreateReservationByRoomCommand model, bool canSetManualPrice, bool canPostDeposit = false, CancellationToken ct = default)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCreateByRoomAsync(requestId, model, canSetManualPrice, canPostDeposit, timeout, ct), null, ct);

    /// <inheritdoc />
    public async Task<APIResponse<ReservationSaveResultDTO>?> ReplayByRoomAsync(string? requestId, CancellationToken ct = default)
    {
        var id = CommandRequestGuard.Normalize(requestId);
        return CommandRequestGuard.ValidateRequestId<ReservationSaveResultDTO>(id) is null
            ? await _guard.ReplayAsync<ReservationSaveResultDTO>(id, ReservationRules.MsgStateChanged, null, ct)
            : null;
    }

    private async Task<Attempt<ReservationSaveResultDTO>> RunCreateByRoomAsync(string requestId, CreateReservationByRoomCommand model, bool canSetManualPrice, bool canPostDeposit, TimeSpan timeout, CancellationToken ct)
    {
        // ── 0. Giá nhập tay và tiền cọc cần quyền RIÊNG (giá tay: cùng luật RunCreateAsync bước 0) — chặn TRƯỚC mọi đọc phòng / khoá / ghi ──
        var perRoom = model.Rooms ?? [];
        if (!canSetManualPrice && (model.UseManualPrice || perRoom.Any(x => x is { UseManualPrice: true })))
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeManualPriceForbidden, ReservationRules.MsgManualPriceForbidden);
        if (!canPostDeposit && model.DepositAmount is { } depositAmount && depositAmount != 0)
            return Stop<ReservationSaveResultDTO>(CodeByRoomDepositForbidden, MsgByRoomDepositForbidden);
        var roomIds = (model.RoomIds ?? []).Where(x => x > 0).Distinct().Order().ToList();
        if (roomIds.Count == 0)
            return StopAt<ReservationSaveResultDTO>(nameof(model.RoomIds), ReservationRules.MsgRoomRequired);
        if (perRoom.Any(x => x is null || !roomIds.Contains(x.RoomId)) || perRoom.Select(x => x.RoomId).Distinct().Count() != perRoom.Count)
            return StopAt<ReservationSaveResultDTO>(nameof(model.Rooms), MsgByRoomLinesMismatch);

        // ── 1. Trần CF-10 TRƯỚC mọi lần đọc phòng / khoá (lệnh gọi thẳng API mang hàng nghìn Id không chạm CSDL — review #29) ──
        var hotel = (await CurrentHotelAsync(ct))!;
        if (roomIds.Count > hotel.MaxRoomsPerReservation)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeErrLimit,
                $"Vượt giới hạn: một đơn tối đa {hotel.MaxRoomsPerReservation} phòng-đơn. Giảm số lượng hoặc liên hệ quản lý để đổi giới hạn.");

        // ── 2. Phòng cùng khách sạn (GetByIdsAsync của kho theo khách sạn ném 403 với Id khách sạn khác — H1), dựng lệnh K01 rồi kiểm đầu vào TRƯỚC khoá ──
        var draft = await _rooms.GetByIdsAsync(roomIds, ct);
        if (draft.Count != roomIds.Count)
            return StopAt<ReservationSaveResultDTO>(nameof(model.RoomIds), ReservationRules.MsgRoomOtherHotel);
        var create = ToCreateCommand(model, draft.OrderBy(x => x.Id).ToList());
        ValidateCreate(create, (await BusinessClockAsync(ct)).Now, out var failure);
        if (failure is not null)
            return ToByRoomField(failure, model, roomIds);

        // ── 3. TX-01: TimeSystem (chia sẻ) → Tồn của khách sạn → Room theo Id tăng dần (cùng thứ tự K01 / K04 — không khoá vòng) ──
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        await _rowLock.LockAvailabilityAsync(timeout, ct);
        await _rowLock.LockRoomsAsync(roomIds, RowLockMode.Exclusive, timeout, ct);

        // Lần gửi lại tới khi lần đầu còn chạy: lần đầu commit trong lúc chờ khoá ⇒ trả kết quả đã lưu (ERR-DUP), không để bước 4 đụng chính đơn vừa tạo (ERR-ROOM) — R-05-04-26.
        if (await _guard.ReplayAsync<ReservationSaveResultDTO>(requestId, ReservationRules.MsgStateChanged, null, ct) is { } stored)
            return new Attempt<ReservationSaveResultDTO>(stored);

        var rooms = (await _rooms.GetByIdsAsync(roomIds, ct)).OrderBy(x => x.Id).ToList();   // đọc lại DƯỚI khoá
        if (rooms.Count != roomIds.Count)
            return StopAt<ReservationSaveResultDTO>(nameof(model.RoomIds), ReservationRules.MsgRoomOtherHotel);
        if (rooms.FirstOrDefault(x => !x.Status) is { } inactive)
            return StopAt<ReservationSaveResultDTO>(nameof(model.RoomIds), string.Format(ReservationRules.MsgRoomInactive, inactive.Code));

        // ── 4. Chặn cứng INV-15 từng phòng: một phòng bị khoá / bị giữ ⇒ ERR-ROOM, KHÔNG đơn nào được tạo (R-05-04-23) ──
        // Thuê NGÀY: kiểm khoá / trùng lịch theo giờ client gửi (thiếu giờ ⇒ giờ CHUẨN CF-07 — ĐỔI 2026-12-04 theo dev, decisions #103 thay #98).
        var standard = ReservationRules.StandardTimes(hotel.SettingCheckInTime, hotel.SettingCheckOutTime);
        var rental = model.RentalType ?? ERentalType.Day;
        var checkIn = ReservationRules.StayStamp(rental, model.CheckInTime!.Value, standard.In);
        var checkOut = ReservationRules.StayStamp(rental, model.CheckOutTime!.Value, standard.Out);
        foreach (var room in rooms)
        {
            if (await _availability.FindBlockAsync(room.Id, checkIn, checkOut, systemDate, ct) is { } block)
                return Stop<ReservationSaveResultDTO>(ReservationRules.CodeErrRoom,
                    string.Format(ReservationRules.MsgRoomBlocked, room.Code, block.Reason, ReservationRules.ShowDate(checkIn), ReservationRules.ShowDate(checkOut)));
            if (await _availability.FindConflictAsync(room.Id, checkIn, checkOut, 0, hotel.CleaningBufferMinutes, ct) is { } conflict)
            {
                var holder = await _reservations.FirstOrDefaultAsync(x => x.Id == conflict.ReservationId, cancellationToken: ct);
                return Stop<ReservationSaveResultDTO>(ReservationRules.CodeErrRoom, $"Phòng {room.Code}: {ReservationRules.MsgRoomTaken} ({holder?.BookingReference})");
            }
        }

        // ── 5. Luật tạo đơn K01 (không viết lại): dòng thứ i ↔ phòng thứ i (Id tăng dần) ──
        // Quyền giá tay: CÙNG Reservation/SetManualPrice như Tạo đơn theo loại (decisions #106 mục 4 — thay «giữ như trước» của #96 (1)); đã chặn ở bước 0, truyền tiếp cho luật K01.
        var attempt = ToByRoomField(await RunCreateAsync(requestId, ToCreateCommand(model, rooms), canSetManualPrice, timeout, ct), model, roomIds);
        if (attempt.Response is { Status: false, Data: { ResultCode: ReservationRules.CodeNoRooms } noRooms } rejected)
        {
            // Tồn THẬT (ĐỔI 2026-12-04 theo dev — decisions #95): phòng trống vật lý (INV-15 ở bước 4) chưa đủ khi phòng-đơn CHƯA xếp cùng loại đã giữ hết Tồn ⇒ HET_PHONG gắn ô RoomIds (lệnh theo phòng không có Lines).
            rejected.Field = nameof(model.RoomIds);
            foreach (var shortage in noRooms.StockShortages ?? [])
                (shortage.Field, shortage.LineIndex) = (nameof(model.RoomIds), null);
            return attempt;
        }

        if (attempt.Response is not { Status: true, Data: { } result })
            return attempt;

        // ── 6. Gán phòng ngay lúc tạo + số trẻ em / em bé (K01 ghi 0). Các dòng vừa thêm ĐANG được theo dõi trong DbContext này ⇒ lấy đúng thể hiện đó bằng FindAsync (không gắn bản rời trùng khoá) ──
        var created = new List<ReservationRoom>();
        for (var i = 0; i < result.ReservationRoomIds.Count && i < rooms.Count; i++)
        {
            var line = (await _reservationRooms.FindAsync(result.ReservationRoomIds[i], ct))!;
            line.RoomId = rooms[i].Id;
            line.Childrens = model.Childrens ?? 0;
            line.Babies = model.Babies ?? 0;
            created.Add(line);
        }

        await _reservationRooms.SaveChangesAsync(ct);
        var roomOf = created.ToDictionary(x => x.Id, x => x.RoomId);
        var priceIds = (await _prices.GetAllAsync(x => result.ReservationRoomIds.Contains(x.ReservationRoomId), ct)).Select(x => x.Id).ToList();
        foreach (var priceId in priceIds)
        {
            var price = (await _prices.FindAsync(priceId, ct))!;
            price.RoomId = roomOf[price.ReservationRoomId];
        }

        if (priceIds.Count > 0)
            await _prices.SaveChangesAsync(ct);

        // Giá tay theo phòng: dòng nhật ký của K01 chỉ nêu LOẠI phòng ⇒ nêu thêm mã phòng kèm giá (hai phòng cùng loại, hai giá — R-05-04-19).
        var manual = rooms.Select(x => (x.Code, Line: ToRoomLine(model, x))).Where(x => x.Line.UseManualPrice)
            .Select(x => $"phòng {ChangeLogText.Quote(x.Code)} {ReservationEditRules.Money(x.Line.ManualPrice ?? 0)}").ToList();
        var manualText = manual.Count == 0 ? string.Empty : $"; giá nhập tay mỗi đêm: {string.Join(", ", manual)}";
        await LogAsync(result.ReservationId, $"Create: tạo từ sơ đồ phòng, gán phòng {string.Join(", ", rooms.Select(x => ChangeLogText.Quote(x.Code)))} cho {rooms.Count} phòng-đơn{manualText}");
        foreach (var line in created)
            await _events.PublishAsync(new ReservationRoomAssignedEvent(hotel.Id, result.ReservationId, line.Id, line.RoomId!.Value, line.CheckInTime, line.CheckOutTime), ct);
        return attempt;
    }

    /// <summary>
    /// Hàm làm gì: đổi trường lỗi theo dòng «Lines[i].<Thuộc tính>» của K01 (review Tạo đơn #5) về tên của lệnh theo phòng: Count / RoomTypeId ⇒ RoomIds; thuộc tính khác ⇒ «Rooms[j].<Thuộc tính>»
    /// khi phòng của dòng i có mục thứ j trong <c>Rooms</c>, không thì tên PHẲNG. Tham số: kết quả của K01; lệnh; Id phòng theo thứ tự dòng (tăng dần). Trả về: chính kết quả đó. Tác dụng phụ: sửa Field.
    /// </summary>
    private static Attempt<ReservationSaveResultDTO> ToByRoomField(Attempt<ReservationSaveResultDTO> attempt, CreateReservationByRoomCommand model, IReadOnlyList<int> roomIds)
    {
        if (attempt.Response is not { Status: false } response || ReservationRules.LineProperty(response.Field) is not { } property)
            return attempt;
        if (property is nameof(CreateReservationRoomLine.Count) or nameof(CreateReservationRoomLine.RoomTypeId))
        {
            response.Field = nameof(CreateReservationByRoomCommand.RoomIds);
            return attempt;
        }

        var line = Enumerable.Range(0, roomIds.Count).Where(i => response.Field == ReservationRules.LineField(i, property)).Select(i => (int?)i).FirstOrDefault();
        var entry = line is { } index ? model.Rooms?.FindIndex(x => x.RoomId == roomIds[index]) ?? -1 : -1;
        response.Field = entry >= 0 ? $"{nameof(CreateReservationByRoomCommand.Rooms)}[{entry}].{property}" : property;
        return attempt;
    }

    /// <summary>
    /// Hàm làm gì: dựng lệnh K01 tương ứng — MỖI phòng một dòng <c>Count = 1</c> (loại phòng của phòng), cùng khoảng ngày; số khách và giá thủ công lấy theo mục của CHÍNH phòng đó trong <c>Rooms</c>,
    /// phòng không có mục lấy giá trị chung (R-05-04-16, 19). Dòng thứ i ↔ <paramref name="rooms"/>[i]. Tham số: lệnh theo phòng; phòng theo Id tăng dần. Tác dụng phụ: không.
    /// </summary>
    private static CreateReservationCommand ToCreateCommand(CreateReservationByRoomCommand model, IReadOnlyList<Room> rooms) => new()
    {
        PartnerId = model.PartnerId, PartnerGroupId = model.PartnerGroupId, PaymentId = model.PaymentId, BookingStatusId = model.BookingStatusId, OrdererCustomerId = model.OrdererCustomerId,
        OrdererFullName = model.OrdererFullName, OrdererPhone = model.OrdererPhone, OrdererEmail = model.OrdererEmail, IsVisitors = model.IsVisitors, BookingName = model.BookingName,
        ColorVisitors = model.ColorVisitors, OnlineCode = model.OnlineCode, RentalType = model.RentalType, CheckInTime = model.CheckInTime, CheckOutTime = model.CheckOutTime, IsHold = model.IsHold,
        HoldUntil = model.HoldUntil, IsBreakfast = model.IsBreakfast, Note = model.Note, DepositAmount = model.DepositAmount, DepositServiceId = model.DepositServiceId,
        DepositPaymentRef = model.DepositPaymentRef, RequestId = model.RequestId,
        Lines = rooms.Select(room => ToRoomLine(model, room)).ToList(),
    };

    /// <summary>Hàm làm gì: một dòng K01 của một phòng. Tham số: lệnh theo phòng; phòng. Trả về: dòng <c>Count = 1</c>. Tác dụng phụ: không.</summary>
    private static CreateReservationRoomLine ToRoomLine(CreateReservationByRoomCommand model, Room room)
    {
        var own = model.Rooms?.FirstOrDefault(x => x.RoomId == room.Id);
        return new CreateReservationRoomLine
        {
            RoomTypeId = room.RoomTypeId, Count = 1,
            Adults = own is null ? model.Adults : own.Adults,
            UseManualPrice = own?.UseManualPrice ?? model.UseManualPrice,
            ManualPrice = own is null ? model.ManualPrice : own.ManualPrice,
            ManualPriceReason = own is null ? model.ManualPriceReason : own.ManualPriceReason,
        };
    }
}
