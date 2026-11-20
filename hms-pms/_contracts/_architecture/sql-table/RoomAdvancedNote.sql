-- RoomAdvancedNote — Ghi chú nâng cao gắn phòng (MOD-02, F08).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F08_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần: KHÔNG có Id, HotelId, cột kiểm toán (BR-M02-013). AdvancedNoteId thuộc bảng AdvancedNote của MOD-01; chỉ nhãn Sử dụng được gán (BR-M02-053). Công bố qua VW-07.
CREATE TABLE dbo.RoomAdvancedNote (
    RoomId                        int             NOT NULL,
    AdvancedNoteId                int             NOT NULL,
    CONSTRAINT PK_RoomAdvancedNote PRIMARY KEY CLUSTERED (RoomId, AdvancedNoteId)
);
CREATE NONCLUSTERED INDEX IX_RoomAdvancedNote_AdvancedNoteId ON dbo.RoomAdvancedNote (AdvancedNoteId);
