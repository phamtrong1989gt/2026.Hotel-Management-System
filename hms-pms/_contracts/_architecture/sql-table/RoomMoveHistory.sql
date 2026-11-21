-- RoomMoveHistory — Lịch sử đổi phòng của phòng-đơn đang ở: mỗi lần Đổi phòng một dòng (MOD-06, M06-F06). CHỈ GHI THÊM, không sửa, không xoá (INV-01, BR-M06-005, BR-M06-074).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3 (GAP-27, T37, OQ-M06-021). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không enum, không ràng buộc duy nhất.
-- Bảng nhật ký AUD2: chỉ CreatedDate, CreatedUser (không có UpdatedDate, UpdatedUser, không Status). HotelId chép từ đơn, bất biến (BR-M06-002); FromRoomId, ToRoomId, FromRoomTypeId, ToRoomTypeId phải cùng HotelId (INV-16): máy chủ kiểm, không khoá ngoại.
-- MovedDate là thời điểm thật của lần đổi (giờ UTC+7); MovedDateSystem là ngày hệ thống lúc đổi, chỉ để tra cứu — từ hợp đồng 0.4.43 (D91) GATE-06 không đọc cột này vì Đổi phòng không đổi Status hay số liệu tiền (BR-M06-012).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): tên và NULL của FromRoomTypeId, ToRoomTypeId (OQ-M06-021 còn mở: hợp đồng không đặt tên cột; dòng cũ trống theo CR-01); MovedDateSystem cho NULL (dòng cũ có thể trống, F06 "bắt buộc với dòng ghi mới" do máy chủ kiểm); CK_RoomMoveHistory_Reason, CK_RoomMoveHistory_Rooms; chỉ mục thường IX_RoomMoveHistory_*.
CREATE TABLE dbo.RoomMoveHistory (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationRoomId             int             NOT NULL, -- phòng-đơn được đổi
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của đơn, bất biến (cột mới GAP-27, BR-M06-002)
    FromRoomId                    int             NOT NULL, -- phòng cũ (MOD-02): bằng RoomId của phòng-đơn ngay trước khi đổi, không được trống (QĐ #33, BR-M06-071, BR-M06-074)
    ToRoomId                      int             NOT NULL, -- phòng mới (MOD-02): cùng hoặc khác loại phòng, khác phòng cũ (BR-M06-069)
    FromRoomTypeId                int             NULL,     -- ◐ [CẦN XÁC NHẬN: OQ-M06-021] loại phòng của phòng cũ lúc đổi (MOD-02); dòng cũ trống (CR-01)
    ToRoomTypeId                  int             NULL,     -- ◐ [CẦN XÁC NHẬN: OQ-M06-021] loại phòng của phòng mới lúc đổi (MOD-02); dòng cũ trống (CR-01)
    MovedDate                     datetime2       NOT NULL, -- thời điểm đổi theo đồng hồ giờ Việt Nam UTC+7 lúc ghi (BR-M06-071)
    MovedDateSystem               date            NULL,     -- ngày hệ thống lúc đổi (đọc dưới khoá chia sẻ TimeSystem), chỉ để tra cứu, bất biến; bắt buộc với dòng ghi mới (hợp đồng 0.4.40, T37) nhưng dòng cũ có thể trống (CR-01) ◐
    Reason                        nvarchar(500)   NOT NULL, -- lý do đổi phòng, bắt buộc ở mọi lần đổi (BR-M06-069, BR-M06-071)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi
    CreatedUser                   int             NOT NULL, -- người đổi phòng; 0 = Hệ thống (A-59)
    CONSTRAINT PK_RoomMoveHistory PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomMoveHistory_Reason CHECK (LEN(Reason) > 0 AND Reason = LTRIM(RTRIM(Reason))), -- ◐ "Lý do không được để trống" sau khi cắt khoảng trắng (BR-M06-069)
    CONSTRAINT CK_RoomMoveHistory_Rooms CHECK (FromRoomId <> ToRoomId) -- ◐ phòng mới khác phòng hiện tại (BR-M06-069)
);
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_ReservationRoomId ON dbo.RoomMoveHistory (ReservationRoomId); -- ◐ xem lịch sử đổi phòng của một phòng-đơn
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_FromRoomId ON dbo.RoomMoveHistory (FromRoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_ToRoomId ON dbo.RoomMoveHistory (ToRoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_FromRoomTypeId ON dbo.RoomMoveHistory (FromRoomTypeId); -- ◐ đếm tham chiếu loại phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_ToRoomTypeId ON dbo.RoomMoveHistory (ToRoomTypeId); -- ◐ đếm tham chiếu loại phòng (MOD-02, DC-12)
