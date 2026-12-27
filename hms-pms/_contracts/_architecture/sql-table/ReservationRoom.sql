-- ReservationRoom — Phòng-đơn: một dòng cho MỖI phòng trong đơn; ĐỐI TƯỢNG GIỮ TRẠNG THÁI của luồng 1 (RR.Booked, RR.Checkin, RR.Checkout, RR.Cancel, RR.NoShow; K01–K12) (MOD-06, M06-F02; xếp phòng F03, sửa F04, Check-in F05, Đổi phòng F06, Check-out F07, Huỷ / NoShow F08, hoàn tác F10, F14, F15).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F02_*.md, 04_F04_*.md, 04_F05_*.md, 04_F07_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3, INV-15, GAP-46. Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EReservationRoomStatus, ERentalType (enums.md).
-- Duy nhất: một phòng tối đa MỘT phòng-đơn Checkin (BR-M06-163, INV-15) — chỉ mục duy nhất LỌC theo Status = 3, ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 (SRS đòi rõ, như RoomBlock). Phần còn lại của INV-15 (hai phòng-đơn Booked / Checkin cùng RoomId không giao khoảng chiếm) KHÔNG biểu diễn được ở DB: máy chủ khoá Room và kiểm (BR-M06-165).
-- Nights, GuestCount, họ tên khách đại diện, số dư Folio là cột TÍNH RA, không lưu (F04, OQ-M06-041). ExpectedStatus, ExpectedRoomId, ExpectedDate, ExpectedUpdatedDate, RequestId, các Reason là tham số lệnh, không phải cột (BR-M06-206; RequestId lưu ở bảng khoá chống lặp của nền tảng). Không có thao tác xoá (BR-M06-005).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): DEFAULT (1) của Status; StdCheckInTime / StdCheckOutTime kiểu time(0); CK_ReservationRoom_Dates, CK_ReservationRoom_RoomId_Checkin; chỉ mục thường IX_ReservationRoom_*.
CREATE TABLE dbo.ReservationRoom (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationId                 int             NOT NULL, -- đơn cha; HotelId kế thừa của đơn (BR-M06-002)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến, chép từ đơn lúc ghi (BR-M06-002); RoomTypeId và RoomId phải cùng HotelId (BR-M06-001): máy chủ kiểm
    RoomTypeId                    int             NOT NULL, -- loại phòng (MOD-02); đổi qua Đổi phòng (Checkin, F06) và M06-F04-CHANGE_ROOM_TYPE (Booked, BR-M06-052)
    RoomId                        int             NULL,     -- phòng (MOD-02); trống tới khi xếp phòng; chỉ đổi qua gán phòng (Booked, F03), Đổi phòng (Checkin, F06) và hai trường hợp đặt về trống: đổi loại phòng ở Sửa đơn (F04) và Hoàn tác Huỷ / NoShow khi phòng đã bị giữ (F15) (INV-06); PHẢI có trước Check-in (BR-M06-061)
    Status                        tinyint         NOT NULL CONSTRAINT DF_ReservationRoom_Status DEFAULT (1), -- EReservationRoomStatus: 0 NoShow, 1 Booked, 2 Cancel, 3 Checkin, 4 Checkout (BR-M06-003); phòng-đơn mới luôn là Booked; ◐ DEFAULT theo "mặc định 1" của F02
    RentalType                    tinyint         NOT NULL, -- ERentalType: 0 Day (theo ngày), 1 Hour (theo giờ); bằng RentalType của đơn (F04)
    CheckInTime                   datetime2       NOT NULL, -- ngày giờ nhận dự kiến (Booked: không nhỏ hơn ngày hệ thống khi đổi, BR-M06-048); dữ liệu cũ dùng làm giờ nhận thực khi ActualCheckInTime trống
    CheckOutTime                  datetime2       NOT NULL, -- ngày giờ trả (dự kiến, cắt lại khi rời sớm hoặc ra trong ngày nhận phòng, BR-M06-159, BR-M06-179); ngày trả sau ngày nhận, riêng 0 đêm thì bằng ngày nhận (BR-M06-023, BR-M06-179)
    Adults                        int             NOT NULL, -- số khách người lớn mỗi phòng, 0 đến 100 (BR-M06-036, BR-M06-060); mặc định theo RoomType.GuestNumber do máy chủ điền
    Childrens                     int             NOT NULL CONSTRAINT DF_ReservationRoom_Childrens DEFAULT (0), -- trẻ em, 0 đến 100
    Babies                        int             NOT NULL CONSTRAINT DF_ReservationRoom_Babies DEFAULT (0), -- em bé, 0 đến 100
    IsBreakfast                   bit             NOT NULL CONSTRAINT DF_ReservationRoom_IsBreakfast DEFAULT (0), -- có bữa sáng; theo đơn khi thêm phòng (BR-M06-060)
    Note                          nvarchar(1000)  NULL,     -- 1000 ký tự theo từ điển dữ liệu (OQ-M06-018 còn mở: giao diện cũ cho 2000)
    IsDefaultPrice                bit             NOT NULL CONSTRAINT DF_ReservationRoom_IsDefaultPrice DEFAULT (1), -- true: giá lấy từ bảng giá; false: giá thủ công (nghĩa theo hợp đồng, OQ-M06-001 đã đóng)
    Price                         decimal(15,2)   NOT NULL CONSTRAINT DF_ReservationRoom_Price DEFAULT (0), -- VND, số nguyên đồng 0..9,999,999,999,999, LUÔN đã gồm thuế phí (BR-M06-204); chỉ là giá nhập MỘT giá cho mọi đêm khi IsDefaultPrice = 0, KHÔNG phải giá chốt (giá chốt từng đêm ở bảng dòng giá); nhập theo từng đêm thì để 0 (BR-M06-027, BR-M06-054)
    ActualCheckInTime             datetime2       NULL,     -- giờ vào thực UTC+7, ghi khi Check-in; trống = chưa xảy ra; xoá khi hoàn tác Check-in (BR-M06-068, BR-M06-110); sửa chỉ qua M06-F04-EDIT_ACTUAL_CHECKIN (BR-M06-121)
    ActualCheckOutTime            datetime2       NULL,     -- giờ rời thực UTC+7, ghi khi Check-out; trống = chưa xảy ra; xoá khi hoàn tác Check-out (BR-M06-124, BR-M06-148)
    StdCheckInTime                time(0)         NULL,     -- giờ chuẩn nhận phòng của khách sạn sao vào phòng-đơn lúc tạo (CF-07); trống = dùng giờ chuẩn hiện hành (CR-14); ◐ time(0): chỉ giờ phút như Hotel.SettingCheckInTime
    StdCheckOutTime               time(0)         NULL,     -- giờ chuẩn trả phòng, như StdCheckInTime
    StatusDateSystem              date            NULL,     -- ngày hệ thống lúc Status đổi lần gần nhất (Check-in, Check-out, Huỷ, NoShow, ba hoàn tác); Đổi phòng KHÔNG ghi; trống = chưa đổi lần nào (BR-M06-012, GAP-06)
    PrevStatusDateSystem          date            NULL,     -- giá trị cũ của StatusDateSystem ngay trước lần đổi, để hoàn tác khôi phục rồi về trống (BR-M06-012, GAP-43)
    StatusChangedAt               datetime2       NULL,     -- thời điểm UTC+7 Status đổi gần nhất, ghi cùng StatusDateSystem; hoàn tác Check-in đặt về trống; dùng cho thời hạn CF-48 (BR-M06-012, BR-M06-234, D93; OQ-M06-079 còn mở)
    PrevHousekeepingStatus        tinyint         NULL,     -- EHousekeepingStatus (0..4) của phòng ngay TRƯỚC khi Check-out đặt Dirty: Check-out đọc Room.HousekeepingStatus qua VW-07 dưới khoá Room độc quyền rồi ghi cột này cùng TX-04; hoàn tác Check-out (K11 → EV-27 → K67) mang giá trị này rồi đặt về trống; trống = chưa Check-out hoặc đã hoàn tác (A-81, Q-73 điểm 3; thêm cột nhờ script migration CR-01 khi sinh mã)
    CheckInUndoCount              int             NOT NULL CONSTRAINT DF_ReservationRoom_CheckInUndoCount DEFAULT (0), -- số lần hoàn tác Check-in, tăng 1 mỗi lần (BR-M06-110)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- cũng là mốc chống sửa đồng thời; mọi lệnh đổi trạng thái / phòng ghi UpdatedUser và UpdatedDate để MOD-08 lấy ActorUser, ActedAt qua VW-03 (BR-M06-162, BR-M06-206)
    UpdatedUser                   int             NULL,
    RatePlanId                    int             NULL,     -- gói giá của phòng-đơn; CỘT CHỜ để trống (A-237 (8), K6-3): NULL = gói mặc định, phần mềm chưa ghi và chưa đọc
    CONSTRAINT PK_ReservationRoom PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ReservationRoom_Status CHECK (Status IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_ReservationRoom_RentalType CHECK (RentalType IN (0, 1)),
    CONSTRAINT CK_ReservationRoom_Adults CHECK (Adults BETWEEN 0 AND 100),
    CONSTRAINT CK_ReservationRoom_Childrens CHECK (Childrens BETWEEN 0 AND 100),
    CONSTRAINT CK_ReservationRoom_Babies CHECK (Babies BETWEEN 0 AND 100),
    CONSTRAINT CK_ReservationRoom_Price CHECK (Price BETWEEN 0 AND 9999999999999 AND Price = FLOOR(Price)), -- số nguyên đồng (DC-11, BR-M06-027)
    CONSTRAINT CK_ReservationRoom_CheckInUndoCount CHECK (CheckInUndoCount >= 0),
    CONSTRAINT CK_ReservationRoom_PrevHousekeepingStatus CHECK (PrevHousekeepingStatus IS NULL OR PrevHousekeepingStatus BETWEEN 0 AND 4), -- cùng miền EHousekeepingStatus của Room (A-81)
    CONSTRAINT CK_ReservationRoom_Dates CHECK (CAST(CheckOutTime AS date) >= CAST(CheckInTime AS date)), -- ◐ chỉ so phần ngày: 0 đêm (ra trong ngày nhận phòng) và thuê giờ cùng ngày hợp lệ, giờ trả có thể nhỏ hơn giờ nhận (BR-M06-048, BR-M06-179)
    CONSTRAINT CK_ReservationRoom_RoomId_Checkin CHECK (Status <> 3 OR RoomId IS NOT NULL) -- ◐ phòng-đơn Checkin PHẢI có phòng (BR-M06-061)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ReservationRoom_RoomId_Checkin ON dbo.ReservationRoom (RoomId) WHERE Status = 3 AND RoomId IS NOT NULL; -- chốt cuối INV-15 / BR-M06-163, BR-M06-164: một phòng tối đa một phòng-đơn Checkin; người ghi sau nhận ERR-ROOM; áp cho mọi bản ghi hiệu lực, dọn dữ liệu trùng (NA-25) trước khi bật
CREATE NONCLUSTERED INDEX IX_ReservationRoom_ReservationId ON dbo.ReservationRoom (ReservationId); -- ◐ nạp các phòng-đơn của một đơn, tính lại Status của đơn (BR-M06-004, BR-M06-008)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_ReservationId_HotelId_CheckInTime ON dbo.ReservationRoom (ReservationId, HotelId, CheckInTime); -- ◐ sắp danh sách đơn theo ngày đến = giờ nhận sớm nhất của đơn (F-06-01; scripts/sql/2026-12-10_reservation-room-chi-muc-sap-ngay-den.sql)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_RoomTypeId ON dbo.ReservationRoom (RoomTypeId); -- ◐ đếm tham chiếu loại phòng (MOD-02, DC-12) và tồn theo loại phòng (VW-02, BR-M06-038)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_RoomId ON dbo.ReservationRoom (RoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_HotelId_RoomId_Status_CheckInTime_CheckOutTime ON dbo.ReservationRoom (HotelId, RoomId, Status, CheckInTime, CheckOutTime); -- ◐ phòng-đơn giữ phòng theo khoảng ngày (VW-02, VW-03; INV-15 kiểm khoảng chiếm)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_HotelId_Status_CheckOutTime ON dbo.ReservationRoom (HotelId, Status, CheckOutTime) INCLUDE (CheckInTime, RentalType); -- ◐ nạp phòng-đơn đang giữ chỗ khi kiểm phòng trống (VW-02, BR-M06-038; A-238, scripts/sql/2026-12-27_reservation-room-chi-muc-kiem-ton.sql)
