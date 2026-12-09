---
module: RoomConnection
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep (pt-dev, gen-module #11)
status: reviewed
---

# PRD — RoomConnection (Phòng thông nhau) — MOD-02 · F-02-07 (Quản lý khách sạn) — module anh em của #11 Room

> Đầu vào: prep-prompt Room «DEV CHỐT 2026-11-22» mục 1 / 10 · `_architecture/features/F-02-07-phong-thong-nhau.md` (R-02-07-1…11 — KHÔNG chép lại, trích mã) · DDL `sql-table/RoomConnection.sql` · decisions A-90.
> Tách khỏi module `Room` (A-90 mục 1): R35 (> 25 endpoint) và quyền theo tác nhân (Quản lý khách sạn). KHÔNG route / menu FE riêng — khối nằm trong hộp Sửa phòng.

## 0. Executive Summary
- **Mục đích:** các phòng có cửa thông nhau — thông tin ưu tiên khi xếp phòng cho đơn đoàn (R-02-07-6: KHÔNG chặn thao tác nào).
- **Độ phức tạp:** Simple (1 bảng nối 2 cột, khoá ghép, không `Id` / `HotelId`).
- **Rủi ro chính:** thứ tự cặp (RoomId nhỏ trước) và kiểm trùng theo cặp không thứ tự; phạm vi khách sạn thừa hưởng từ `Room` (bảng không có `HotelId`) — dịch vụ PHẢI nạp cả hai phòng bằng repository có phạm vi.

## 1. Schema
`RoomConnection(RoomId, ConnectedRoomId)` — PK ghép; `CK_RoomConnection_Order` (RoomId < ConnectedRoomId); `IX_RoomConnection_ConnectedRoomId` (đọc chiều ngược). Model + EF + `IRoomConnectionRepository` TẠO MỚI ở lượt #11 (repository thường; thêm `GetByRoomAsync` đọc cả hai chiều).

## 5. Functions / Endpoints (4 action)
| Action | Quyền | Luật |
|---|---|---|
| GetByRoom | Index | R-02-07-9 (hai chiều), «Xem danh sách» |
| SearchRooms | Index | R-02-07-5, 11 (đang Sử dụng, cùng khách sạn, khác chính nó, chưa nối; phân trang 50 / 100) |
| Create | Edit | R-02-07-1…5, 10 |
| Delete | Delete | R-02-07-7, 10 |

## 6. Validation / 9. Edge cases
- Nối phòng với chính nó ⇒ `SELF_CONNECT` «Một phòng không thể thông nhau với chính nó» (R-02-07-3). Cặp đã có (kể cả thứ tự ngược) ⇒ `DUPLICATE` «Hai phòng này đã thông nhau» (R-02-07-1). Phòng được chọn Ngừng sử dụng ⇒ `ROOM_INACTIVE` «Chỉ chọn được phòng đang sử dụng» (R-02-07-5). Phòng CHỦ (phòng đang mở hộp) Ngừng sử dụng cũng bị máy chủ chặn, cùng câu, lỗi gắn ô `RoomId` (A-141 (6), decisions #7); nút «Thêm phòng thông nhau» KHÔNG khoá ở FE (decisions #8).
- Phòng khác khách sạn ⇒ 403; không tồn tại ⇒ lỗi dưới ô (R-02-07-4). Xoá cặp không còn (kể cả bị gỡ chen giữa lúc nạp và lúc xoá — DELETE 0 dòng) ⇒ «Dữ liệu không tồn tại». Hai request thêm cùng cặp đua nhau ⇒ khoá chính ghép chặn ⇒ `DUPLICATE`. Đồng thời (decisions #13, A-140 C3): Thêm kiểm trước ngoài giao dịch rồi ĐỌC LẠI hai phòng + trùng TRONG giao dịch SERIALIZABLE ngay trước khi ghi — Xoá / Ngừng phòng chen vào phải chờ hoặc làm lượt Thêm thấy phòng đã mất / đã Ngừng, không để dòng nối mồ côi; nạn nhân bế tắc 1205 ⇒ `ConcurrentWrite` «thử lại». Xoá thật phòng ở Room xoá luôn các dòng nối của phòng (cả hai chiều) — không đếm vào DC-12.
- Nhật ký ghi theo PHÒNG ĐANG MỞ (đối tượng `Room`) — bảng nối không có `Id` riêng (R-02-07-10). KHÔNG sự kiện.

## 7. Permission matrix
`RoomConnection/Index · Detail · Edit · Delete` (mỗi action ĐÚNG MỘT quyền; `Detail` đăng ký nhưng không endpoint dùng). KHÔNG menu riêng — script `2026-11-22_sso-073_room.sql` đăng ký chức năng ẨN (IsShow = 0) dưới «Thiết lập ▸ Khách sạn và phòng» (cấu trúc hai vùng sso-096, A-140 C1). Nút Thêm / Gỡ trong hộp Sửa phòng hiện theo quyền Edit / Delete của controller này.

## 12. Screen inventory
| Màn | Loại | uses |
|---|---|---|
| RoomConnectionForm (M6) | form-dialog `dialog-sm` compact, ô chọn phòng phân trang | GetByRoom · SearchRooms · Create |
| Xác nhận gỡ (M7) | confirm `dialog-sm` (extraScreens) | Delete |

Lưới nhỏ «Phòng thông nhau» (cột Mã · Khu vực · Tầng · Loại phòng + Gỡ) nằm trong RoomForm của module Room; UI/UX HOÃN (ui-debt).
