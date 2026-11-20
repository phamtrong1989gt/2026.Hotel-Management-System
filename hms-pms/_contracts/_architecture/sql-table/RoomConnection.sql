-- RoomConnection — Phòng thông nhau (MOD-02, F07).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F07_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần, không định hướng: KHÔNG có Id, HotelId, cột kiểm toán (BR-M02-013). Mỗi cặp một dòng, ghi cặp có RoomId nhỏ hơn đứng trước (BR-M02-049); CHECK chặn cả cặp ngược lẫn tự nối với chính mình (BR-M02-050, INV-16).
-- Hai phòng cùng khách sạn: máy chủ kiểm (BR-M02-003). Xoá phòng thì xoá các dòng của nó (BR-M02-011).
CREATE TABLE dbo.RoomConnection (
    RoomId                        int             NOT NULL,
    ConnectedRoomId               int             NOT NULL,
    CONSTRAINT PK_RoomConnection PRIMARY KEY CLUSTERED (RoomId, ConnectedRoomId),
    CONSTRAINT CK_RoomConnection_Order CHECK (RoomId < ConnectedRoomId)
);
CREATE NONCLUSTERED INDEX IX_RoomConnection_ConnectedRoomId ON dbo.RoomConnection (ConnectedRoomId);
