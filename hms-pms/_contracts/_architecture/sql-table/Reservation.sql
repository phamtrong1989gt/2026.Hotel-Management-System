-- Reservation — Đơn đặt phòng: phần đầu của đơn (người đặt, đối tác, nhóm nguồn khách, hình thức thanh toán, tạm giữ) (MOD-06, M06-F02; sửa ở F04, ẩn danh người đặt ở F09). Gồm nhiều phòng-đơn (ReservationRoom).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F02_*.md, 04_F04_*.md (bảng Trường dữ liệu); hợp đồng DC-06, INV-30, mục 2.3. Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EReservationRoomStatus, ERentalType (enums.md).
-- Duy nhất: BookingReference toàn hệ thống (DC-06); (HotelId, OnlineCode) khi OnlineCode khác trống (INV-30, BR-M06-170) — chỉ mục LỌC theo SRS (ngoại lệ có chủ đích của quy ước "không lọc" ở A-60, như RoomBlock). KHÔNG có thao tác xoá (BR-M06-005) nên KHÔNG có cột Status kiểu bit.
-- Status KHÔNG phải cờ sử dụng: là trạng thái của đơn, luôn bằng hàm của các phòng-đơn (BR-M06-004, INV-11), cùng enum với ReservationRoom.Status (BR-M06-003). Chỉ HotelId, PartnerId, PartnerGroupId, OrdererCustomerId trỏ tới bản ghi cùng khách sạn (INV-37): máy chủ kiểm, không khoá ngoại.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): DEFAULT (1) của Status; PaymentId cho trống; IsBreakfast (cột của đơn theo bảng Trường F02/F04, 05_du-lieu.md không liệt kê); CK_Reservation_OrdererFullName, CK_Reservation_OnlineCode, CK_Reservation_HoldUntil; chỉ mục thường IX_Reservation_*.
CREATE TABLE dbo.Reservation (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M06-002)
    BookingReference              nvarchar(20)    NOT NULL, -- mã đặt phòng BK-<năm>-<số 5 chữ số>, máy chủ cấp, duy nhất toàn hệ thống, mã mờ không ai phân tích (DC-06, BR-M06-028)
    Status                        tinyint         NOT NULL CONSTRAINT DF_Reservation_Status DEFAULT (1), -- EReservationRoomStatus: 0 NoShow, 1 Booked, 2 Cancel, 3 Checkin, 4 Checkout; hàm của các phòng-đơn (BR-M06-004); ◐ DEFAULT 1 vì đơn mới luôn là Booked
    PartnerId                     int             NOT NULL, -- đối tác (MOD-03), cùng HotelId (INV-37); đổi chỉ qua M06-F04-CHANGE_PARTNER (BR-M06-118)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách (MOD-03), cùng HotelId (INV-37); áp giá cho toàn đơn; đổi chỉ qua M06-F04-CHANGE_PRICE_GROUP (BR-M06-053)
    PaymentId                     int             NULL,     -- hình thức thanh toán dự kiến, nhãn tham khảo (MOD-01, D15, BR-M06-033); bắt buộc khi tạo ở form, trống với dữ liệu nhập từ nguồn khác (mục 2.3 hợp đồng) ◐
    BookingStatusId               int             NULL,     -- nguồn đặt phòng (MOD-01), nhãn tham khảo, không phải trạng thái đơn (BR-M06-033, OQ-M06-004)
    OrdererCustomerId             int             NULL,     -- khách người đặt (MOD-03), cùng HotelId (INV-37); giữ nguyên khi ẩn danh hoá, đổi khi nhận EV-30 (BR-M06-105, BR-M06-127)
    OrdererFullName               nvarchar(100)   NOT NULL, -- họ tên người đặt; bị ghi đè bằng hằng "ĐÃ ẨN DANH" khi nhận EV-24 (BR-M06-105)
    OrdererPhone                  nvarchar(20)    NULL,     -- lưu nguyên văn; "ít nhất một trong điện thoại và email" kiểm ở lệnh, không ở cột (D88, BR-M06-185, BR-M06-186); trống khi ẩn danh hoá
    OrdererEmail                  nvarchar(100)   NULL,     -- như OrdererPhone
    IsVisitors                    bit             NOT NULL CONSTRAINT DF_Reservation_IsVisitors DEFAULT (0), -- true là khách đoàn, ưu tiên phòng thông nhau khi xếp phòng
    BookingName                   nvarchar(100)   NULL,     -- tên đoàn hoặc sự kiện
    ColorVisitors                 nvarchar(20)    NULL,     -- màu hiển thị lịch, không phải dữ liệu nghiệp vụ
    OnlineCode                    nvarchar(100)   NULL,     -- mã đặt phòng bên ngoài / ChannelOrderCode của CMD-08; cắt khoảng trắng đầu cuối, rỗng thì lưu NULL (BR-M06-170, BR-M06-171)
    RentalType                    tinyint         NOT NULL, -- ERentalType: 0 Day (theo ngày), 1 Hour (theo giờ); đổi chỉ giờ sang ngày, một chiều, qua M06-F04-CHANGE_RENTAL_TYPE (BR-M06-120)
    AutoMoveToMain                bit             NOT NULL CONSTRAINT DF_Reservation_AutoMoveToMain DEFAULT (0), -- true: mọi ghi tiền của đơn điền sẵn sổ quỹ chung; false: Folio của phòng-đơn (DC-17, BR-M06-116)
    IsHold                        bit             NOT NULL CONSTRAINT DF_Reservation_IsHold DEFAULT (0), -- tạm giữ phòng (D93): vẫn giữ phòng như Booked nhưng bị chặn Check-in tới khi Xác nhận đặt phòng; chỉ bật được lúc tạo đơn (BR-M06-227)
    HoldUntil                     datetime2       NULL,     -- hạn nhắc quá hạn của đơn tạm giữ, giờ UTC+7, không tự nhả phòng; chỉ có nghĩa khi IsHold = 1, bỏ cờ thì xoá (BR-M06-227)
    IsBreakfast                   bit             NOT NULL CONSTRAINT DF_Reservation_IsBreakfast DEFAULT (0), -- ◐ có bữa sáng của đơn; sao sang ReservationRoom.IsBreakfast khi tạo hoặc thêm phòng (BR-M06-029)
    Note                          nvarchar(2000)  NULL,
    CreatedDate                   datetime2       NOT NULL, -- ghi một lần lúc tạo đơn; công bố qua VW-04 (BR-M06-177)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59), vd. đơn do CMD-08 của kênh bán tạo
    UpdatedDate                   datetime2       NULL,     -- cũng là mốc chống sửa đồng thời ExpectedUpdatedDate (BR-M06-206)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Reservation PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Reservation_Status CHECK (Status IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_Reservation_RentalType CHECK (RentalType IN (0, 1)),
    CONSTRAINT CK_Reservation_OrdererFullName CHECK (LEN(OrdererFullName) > 0 AND OrdererFullName = LTRIM(RTRIM(OrdererFullName))), -- ◐ lưới an toàn của BR-M06-021 (họ tên người đặt có giá trị)
    CONSTRAINT CK_Reservation_OnlineCode CHECK (OnlineCode IS NULL OR (LEN(OnlineCode) > 0 AND OnlineCode = LTRIM(RTRIM(OnlineCode)))), -- ◐ "trống" luôn là NULL, để chỉ mục duy nhất lọc đúng (BR-M06-170)
    CONSTRAINT CK_Reservation_HoldUntil CHECK (HoldUntil IS NULL OR IsHold = 1) -- ◐ bỏ cờ IsHold thì xoá HoldUntil (BR-M06-227)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Reservation_BookingReference ON dbo.Reservation (BookingReference); -- duy nhất toàn hệ thống (DC-06); tìm đơn theo mã đặt phòng (BR-M06-014)
CREATE UNIQUE NONCLUSTERED INDEX UX_Reservation_HotelId_OnlineCode ON dbo.Reservation (HotelId, OnlineCode) WHERE OnlineCode IS NOT NULL; -- chốt cuối INV-30 / BR-M06-170: mỗi mã đơn kênh tối đa một đơn trong khách sạn; so hoa thường theo collation CSDL (_config.json); nhiều đơn OnlineCode trống là bình thường
CREATE NONCLUSTERED INDEX IX_Reservation_HotelId_Status ON dbo.Reservation (HotelId, Status); -- ◐ danh sách đơn theo trạng thái, VW-04 (BR-M06-014)
CREATE NONCLUSTERED INDEX IX_Reservation_HotelId_CreatedDate ON dbo.Reservation (HotelId, CreatedDate); -- ◐ lọc VW-04 theo khoảng ngày tạo đơn (BR-M06-177)
CREATE NONCLUSTERED INDEX IX_Reservation_PartnerId ON dbo.Reservation (PartnerId); -- ◐ đếm tham chiếu khi xoá hoặc ngừng đối tác (MOD-03, DC-12) và bộ lọc Đối tác (BR-M06-014)
CREATE NONCLUSTERED INDEX IX_Reservation_PartnerGroupId ON dbo.Reservation (PartnerGroupId); -- ◐ đếm tham chiếu nhóm nguồn khách (MOD-03, DC-12)
CREATE NONCLUSTERED INDEX IX_Reservation_PaymentId ON dbo.Reservation (PaymentId); -- ◐ đếm tham chiếu hình thức thanh toán (MOD-01, DC-12)
CREATE NONCLUSTERED INDEX IX_Reservation_BookingStatusId ON dbo.Reservation (BookingStatusId); -- ◐ đếm tham chiếu nguồn đặt phòng (MOD-01, DC-12)
CREATE NONCLUSTERED INDEX IX_Reservation_OrdererCustomerId ON dbo.Reservation (OrdererCustomerId); -- ◐ đếm tham chiếu khách (MOD-03, DC-12) và bộ xử lý EV-24, EV-30 tìm đơn theo mã khách (BR-M06-105, BR-M06-127)
