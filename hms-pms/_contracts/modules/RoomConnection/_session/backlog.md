# Backlog — RoomConnection

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] [FE] Khối «Phòng thông nhau» trong RoomForm (lưới nhỏ + hộp chọn phòng phân trang + xác nhận gỡ), nút theo quyền RoomConnection/Edit · Delete. — XONG: `room-connection-block` + `room-connection-pick` (`FE/src/app/features/main/room/blocks/`), test node `room-block-wiring` / `room-block.util` (review lại đợt 2 Lô 5, 2026-12-03).
- [ ] [SPEC · đề nghị arch sửa] F-02-07 R-02-07-5 (`_architecture/features/F-02-07-phong-thong-nhau.md`) chỉ nói «phòng được chọn phải đang Sử dụng»; mã + module spec chặn CẢ phòng CHỦ Ngừng sử dụng (A-141 (6), decisions #7). Đề nghị kiến trúc sửa câu luật cho khớp — module KHÔNG tự sửa `_architecture` (review danh mục đợt 2 Lô 5, 2026-12-03).
