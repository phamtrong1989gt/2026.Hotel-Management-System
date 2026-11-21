-- NotificationAlertSeen — Mốc "đã xem tới" cảnh báo vận hành nội bộ của từng người dùng (MOD-14, M14-F06): để hiện huy hiệu "N cảnh báo mới". Mốc theo người dùng, KHÔNG đổi dòng cảnh báo (BR-M14-104, INV-01).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu, BR-M14-104). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Không có enum.
-- Duy nhất (HotelId, UserId): mỗi người dùng một dòng cho mỗi khách sạn; ghi đè được (nút Đánh dấu đã xem), nên KHÔNG có cột audit và KHÔNG có Status. Bảng nội bộ, không công bố qua khung nhìn nào (hợp đồng 0.4.41, OQ-M14-034).
-- [CẦN XÁC NHẬN: OQ-M14-034] cả bảng do bản 0.9 thêm. Không có điểm ◐ do AI tự đặt: LastSeenAt bắt buộc (dòng chỉ được tạo khi người dùng bấm Đánh dấu đã xem; người chưa có dòng được tính từ 7 ngày gần nhất).
CREATE TABLE dbo.NotificationAlertSeen (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc, bất biến; không khoá ngoại
    UserId                        int             NOT NULL, -- mã người dùng của core (không phải bảng PMS, không khoá ngoại)
    LastSeenAt                    datetime2       NOT NULL, -- giờ UTC+7 lúc người dùng bấm Đánh dấu đã xem; số cảnh báo mới = số dòng cảnh báo có CreatedDate sau mốc này (BR-M14-104)
    CONSTRAINT PK_NotificationAlertSeen PRIMARY KEY CLUSTERED (Id)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationAlertSeen_HotelId_UserId ON dbo.NotificationAlertSeen (HotelId, UserId);
