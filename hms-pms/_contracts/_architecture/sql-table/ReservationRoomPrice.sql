-- ReservationRoomPrice — Giá chốt từng đêm của phòng-đơn thuê theo ngày; sổ cái giá CHỈ GHI THÊM (MOD-06, M06-F02; cắt đêm ở F04, F07).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F02_*.md, 04_F04_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3 (GAP-27, OQ-M06-003). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EReservationRoomStatus (enums.md).
-- Duy nhất: MỘT dòng IsEffective = 1 cho mỗi (ReservationRoomId, Date) (OQ-M06-003) — chỉ mục duy nhất LỌC theo IsEffective = 1 vì đêm bị cắt giữ lại dòng với IsEffective = 0 (không xoá, INV-01); ngoại lệ có chủ đích của quy ước "không lọc" ở A-60. Bảng nhật ký AUD2: chỉ CreatedDate, CreatedUser; không có cột người sửa nên mỗi lần đổi Price / RoomId / IsEffective ghi AuditLog (INV-21).
-- Chỉ phòng-đơn RentalType ngày có dòng giá (BR-M06-050). Date là ngày thuần, giờ 00:00:00 (F02). Không có thao tác xoá. RoomId của dòng giá trống khi phòng-đơn chưa xếp phòng (XF-02 bước 3, từ điển dữ liệu cũ ghi bắt buộc); HotelId chép từ đơn, bất biến, cùng HotelId của RoomId (BR-M06-002, INV-16).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): CK_ReservationRoomPrice_Date (chỉ ngày thuần, như TicketPriceForDay / TimeSystem), CK_ReservationRoomPrice_Price (nguyên đồng 0..9999999999999, như MOD-04); chỉ mục thường IX_ReservationRoomPrice_*.
CREATE TABLE dbo.ReservationRoomPrice (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationRoomId             int             NOT NULL, -- phòng-đơn (cùng HotelId)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến, chép từ đơn lúc ghi (cột mới GAP-27, BR-M06-002)
    RoomId                        int             NULL,     -- phòng (MOD-02); trống khi chưa xếp phòng; theo phòng của phòng-đơn: đổi khi gán phòng (BR-M06-042) và Đổi phòng, chỉ các đêm từ ngày hệ thống trở đi (BR-M06-071, BR-M06-072)
    [Date]                        datetime2       NOT NULL, -- ngày của đêm; ngày thuần giờ 00:00:00 (◐ CK_ReservationRoomPrice_Date)
    Price                         decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (DC-11); giá chốt của đêm, đã gồm thuế phí khi nhập tay (BR-M06-204); 0 là giá hợp lệ; đổi chỉ từ ngày hệ thống trở đi (BR-M06-053, BR-M06-054)
    IsEffective                   bit             NOT NULL CONSTRAINT DF_ReservationRoomPrice_IsEffective DEFAULT (1), -- true; false khi đêm bị cắt do sửa ngày, rời sớm hoặc ra trong ngày nhận phòng, không xoá dòng (BR-M06-050, BR-M06-159, BR-M06-179)
    IsNET                         bit             NULL,     -- giá đã gồm thuế phí; sao từ dòng giá ngày của MOD-04 lúc chốt; trống = theo IsNET của dịch vụ ROOM_DAY (CR-14); giá nhập tay luôn true (BR-M06-204, D66, D91)
    Status                        tinyint         NOT NULL, -- EReservationRoomStatus: đồng bộ theo phòng-đơn cha (BR-M06-064, BR-M06-080, BR-M06-092); đêm mới ghi cùng trạng thái phòng-đơn (1 Booked khi tạo)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    IsManual                      bit             NOT NULL CONSTRAINT DF_ReservationRoomPrice_IsManual DEFAULT (0), -- ĐỔI 2026-12-03 theo dev (UI-06-01-14, R-06-04-17): đêm có giá NHẬP TAY (tạo đơn / thêm phòng giá tay, đêm kéo dài của phòng-đơn giá tay, sửa giá theo đêm); R-06-04-16 / -18 / -20 bỏ qua đêm này; «tra lại bảng giá» đặt 0. Thêm bằng scripts/sql/2026-12-03_reservation-room-price-is-manual.sql (dòng của phòng-đơn IsDefaultPrice = 0 được điền 1)
    RatePlanId                    int             NULL,     -- gói giá của đêm; CỘT CHỜ để trống (A-237 (8), K6-3): NULL = gói mặc định, phần mềm chưa ghi và chưa đọc
    CONSTRAINT PK_ReservationRoomPrice PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ReservationRoomPrice_Date CHECK ([Date] = CAST(CAST([Date] AS date) AS datetime2)),
    CONSTRAINT CK_ReservationRoomPrice_Price CHECK (Price BETWEEN 0 AND 9999999999999 AND Price = FLOOR(Price)),
    CONSTRAINT CK_ReservationRoomPrice_Status CHECK (Status IN (0, 1, 2, 3, 4))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ReservationRoomPrice_ReservationRoomId_Date_Effective ON dbo.ReservationRoomPrice (ReservationRoomId, [Date]) WHERE IsEffective = 1; -- một dòng hiệu lực mỗi đêm (OQ-M06-003, mục 2.3 hợp đồng); lọc vì đêm bị cắt giữ dòng cũ
CREATE NONCLUSTERED INDEX IX_ReservationRoomPrice_ReservationRoomId ON dbo.ReservationRoomPrice (ReservationRoomId); -- ◐ nạp mọi dòng giá của phòng-đơn kể cả đêm bị cắt (BR-M06-017, VW-03)
CREATE NONCLUSTERED INDEX IX_ReservationRoomPrice_RoomId ON dbo.ReservationRoomPrice (RoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)
