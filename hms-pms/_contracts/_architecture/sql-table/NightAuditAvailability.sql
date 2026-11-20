-- NightAuditAvailability — Số phòng khả dụng theo loại phòng, chốt lúc Đóng ngày (MOD-11, F02). CHỈ GHI THÊM trong TX-08, không sửa, không xoá (INV-01, BR-M11-060).
-- Nguồn: doc/modules/MOD-11_dong-ngay/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60 (decisions.md).
-- Duy nhất: (NightAuditLogId, RoomTypeId) — mỗi loại phòng một dòng cho mỗi dòng Close. Không có enum. KHÔNG có bốn cột kiểm toán, KHÔNG có Status, KHÔNG có HotelId (SRS không nêu; khách sạn suy ra từ dòng nhật ký Close mang NightAuditLogId).
-- Dòng Close trước bản 0.4.0 không có dòng ở bảng này (báo cáo tính trực tiếp). AvailableRooms bằng 0 vẫn ghi dòng. NightAuditLogId là mã dòng Close của nhật ký đóng ngày; RoomTypeId là mã loại phòng cùng khách sạn (kiểm ở máy chủ, không khoá ngoại).
-- ◐ [CẦN XÁC NHẬN] Khoá chính TỔ HỢP (NightAuditLogId, RoomTypeId) theo SRS ("đề xuất") thay cho Id IDENTITY của A-60 (đã có tiền lệ khoá chính tổ hợp ở các bảng nội bộ khác); CK_NightAuditAvailability_AvailableRooms và IX_NightAuditAvailability_RoomTypeId (cột tham chiếu cho đếm tham chiếu DC-12, A-62 điểm 7) do AI đặt.
CREATE TABLE dbo.NightAuditAvailability (
    NightAuditLogId  int  NOT NULL, -- mã dòng Close của nhật ký đóng ngày vừa ghi trong cùng giao dịch (BR-M11-060)
    RoomTypeId       int  NOT NULL, -- loại phòng của khách sạn có ít nhất một phòng thuộc khu vực cho thuê phòng
    AvailableRooms   int  NOT NULL, -- số phòng đang sử dụng, thuộc khu vực cho thuê phòng, không có khoá hiệu lực tại ngày vừa đóng; từ 0 trở lên, không sửa sau khi ghi
    CONSTRAINT PK_NightAuditAvailability PRIMARY KEY CLUSTERED (NightAuditLogId, RoomTypeId),
    CONSTRAINT CK_NightAuditAvailability_AvailableRooms CHECK (AvailableRooms >= 0)
);
CREATE NONCLUSTERED INDEX IX_NightAuditAvailability_RoomTypeId ON dbo.NightAuditAvailability (RoomTypeId);
