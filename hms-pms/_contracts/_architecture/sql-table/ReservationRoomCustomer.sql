-- ReservationRoomCustomer — Khách trong phòng: mỗi lần gán một khách vào một phòng-đơn là một dòng (MOD-06, M06-F09; nhập từ file ở F13). Bảng NHẬT KÝ AUD2: chỉ CreatedDate, CreatedUser.
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F09_*.md, 04_F13_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3 (GAP-27, D88). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không enum.
-- KHÔNG có ràng buộc duy nhất ở DB (05_du-lieu.md ghi "Không có"): một khách có nhiều dòng sau khi đã rời, và "khách đang ở (chưa có CheckOutTime) không gán lần hai vào chính phòng-đơn đó" (BR-M06-098) do máy chủ kiểm trong TX-10 dưới khoá ReservationRoom độc quyền. Gỡ khách là ghi CheckOutTime, không xoá dòng (BR-M06-101).
-- Không có cột người sửa nên mỗi lần sửa giờ hoặc đổi NoIdDocument ghi AuditLog / nhật ký thao tác của core (BR-M06-010, BR-M06-183). HotelId chép từ đơn, bất biến, cùng HotelId của CustomerId (INV-37): máy chủ kiểm, không khoá ngoại. Số giấy tờ, họ tên, ngày sinh KHÔNG lưu ở đây (thuộc hồ sơ khách của MOD-03, BR-M06-018, BR-M06-201).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): CK_ReservationRoomCustomer_CheckOutTime (một dòng, BR-M06-216); hai chỉ mục thường IX_ReservationRoomCustomer_*.
CREATE TABLE dbo.ReservationRoomCustomer (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationRoomId             int             NOT NULL, -- phòng-đơn Booked hoặc Checkin của đơn đang mở (BR-M06-096, BR-M06-098)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của đơn, bất biến (cột mới GAP-27, BR-M06-002)
    CustomerId                    int             NOT NULL, -- khách (MOD-03), chưa ẩn danh hoá, cùng HotelId của đơn (INV-37, BR-M06-173); đổi sang mã khách giữ khi nhận EV-30 (BR-M06-127)
    CheckInTime                   datetime2       NOT NULL, -- giờ vào riêng của khách (UTC+7); khách gán lúc Booked được đặt bằng ActualCheckInTime khi Check-in, gán lúc Checkin mặc định giờ máy chủ (BR-M06-098, BR-M06-216)
    CheckOutTime                  datetime2       NULL,     -- giờ rời riêng của khách; trống nghĩa là đang ở (BR-M06-101, BR-M06-216)
    NoIdDocument                  bit             NOT NULL CONSTRAINT DF_ReservationRoomCustomer_NoIdDocument DEFAULT (0), -- ô tick "Không có giấy tờ" (D88): true cho phép Check-in khi khách chưa có số và loại giấy tờ; giá trị lưu true mà khách đã đủ giấy tờ thì bị bỏ qua và công bố false (BR-M06-182, BR-M06-183); dòng cũ coi như false
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_ReservationRoomCustomer PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ReservationRoomCustomer_CheckOutTime CHECK (CheckOutTime IS NULL OR CheckOutTime >= CheckInTime) -- ◐ "Giờ rời không được nhỏ hơn giờ vào" (BR-M06-216); các cận theo giờ hiện tại và giờ trả dự kiến cần đồng hồ hoặc bảng khác nên máy chủ kiểm
);
CREATE NONCLUSTERED INDEX IX_ReservationRoomCustomer_ReservationRoomId_CustomerId ON dbo.ReservationRoomCustomer (ReservationRoomId, CustomerId); -- ◐ khách của phòng-đơn và kiểm "đang ở chưa rời" (BR-M06-098); VW-21
CREATE NONCLUSTERED INDEX IX_ReservationRoomCustomer_CustomerId ON dbo.ReservationRoomCustomer (CustomerId); -- ◐ đếm tham chiếu khách (MOD-03, DC-12), bộ xử lý EV-30 và GATE-11 tìm theo mã khách (BR-M06-104, BR-M06-127)
