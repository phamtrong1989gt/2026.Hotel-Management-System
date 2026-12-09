---
module: RoomAdvancedNote
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep (pt-dev, gen-module #11)
status: reviewed
---

# PRD — RoomAdvancedNote (Ghi chú nâng cao gắn phòng) — MOD-02 · F-02-08 (Quản lý khách sạn) — module anh em của #11 Room

> Đầu vào: prep-prompt Room «DEV CHỐT 2026-11-22» mục 1 / 10 · `_architecture/features/F-02-08-ghi-chu-nang-cao-gan-phong.md` (R-02-08-1…11 — KHÔNG chép lại, trích mã) · DDL `sql-table/RoomAdvancedNote.sql` · decisions A-90.
> Tách khỏi module `Room` (A-90 mục 1). KHÔNG route / menu FE riêng — khối nằm trong hộp Sửa phòng. Gán MỘT nhãn cho NHIỀU phòng là hàng loạt của Room (R-02-08-10).

## 0. Executive Summary
- **Mục đích:** gắn / gỡ nhãn ghi chú nâng cao (danh mục THEO KHÁCH SẠN của MOD-01 — A-97, 2026-11-26) cho một phòng; nhãn nuôi MOD-05 (buồng phòng) qua VW-07.
- **Độ phức tạp:** Simple (bảng nối 2 cột, khoá ghép, không `Id` / `HotelId`; model + repository ĐÃ CÓ từ module AdvancedNote #4).
- **Rủi ro chính:** phạm vi khách sạn thừa hưởng từ `Room`; hai câu SRS khác nhau cho gắn lẻ («Phòng đã có ghi chú này») và gán hàng loạt («Đã gắn ghi chú này») — không được gộp.

## 1. Schema
`RoomAdvancedNote(RoomId, AdvancedNoteId)` — PK ghép; `IX_RoomAdvancedNote_AdvancedNoteId` (đếm tham chiếu ở module AdvancedNote). Dùng nguyên model + `IRoomAdvancedNoteRepository`; THÊM `GetByRoomAsync` · `GetRoomIdsWithNoteAsync`.

## 5. Functions / Endpoints (4 action)
| Action | Quyền | Luật |
|---|---|---|
| GetByRoom | Index | R-02-08-3, 4 (nhãn đã gắn vẫn hiện kể cả khi Ngừng sử dụng; Type trống = «Chưa phân loại») |
| SearchNotes | Index | R-02-08-1 (chỉ nhãn đang Sử dụng, của khách sạn đang mở, chưa gắn) |
| Create | Edit | R-02-08-1, 2, 7, 9 |
| Delete | Delete | R-02-08-6, 9 |

## 6. Validation / 9. Edge cases
- Nhãn Ngừng sử dụng / không còn ⇒ `NOTE_INACTIVE` «Chỉ gắn được ghi chú đang sử dụng» (R-02-08-1). Gắn trùng ⇒ `DUPLICATE` «Phòng đã có ghi chú này» (R-02-08-2).
- Phòng HOẶC nhãn của khách sạn khác ⇒ 403, không ghi (R-02-08-1, R-02-08-7; A-97); phòng không tồn tại ⇒ lỗi dưới ô. Dòng nối cũ trỏ nhãn của khách sạn khác (dữ liệu chưa chuyển theo A-97) không hiện ở lưới; gỡ theo Id vẫn được `[AI-PROPOSED]`. Gỡ nhãn không còn gắn ⇒ «Dữ liệu không tồn tại»; gỡ KHÔNG đổi bản ghi `AdvancedNote` (R-02-08-6).
- MOD-02 KHÔNG suy diễn / ẩn nhãn theo `Type` (R-02-08-5). Xoá thật phòng ở Room xoá luôn các dòng nối của phòng.
- Đồng thời (decisions #7, A-140 C3, review danh mục đợt 2 Lô 5): Gắn kiểm trước ngoài giao dịch rồi ĐỌC LẠI phòng + nhãn (còn / Sử dụng) + trùng TRONG giao dịch SERIALIZABLE ngay trước khi ghi — Xoá nhãn (Serializable) / Xoá phòng chen vào phải chờ hoặc làm lượt Gắn thấy phòng / nhãn đã mất, không để dòng nối mồ côi; nạn nhân bế tắc 1205 ⇒ `ConcurrentWrite` «thử lại»; khoá chính ghép trùng khi hai request đua nhau ⇒ `DUPLICATE`; Gỡ gặp 0 dòng (bị gỡ chen) ⇒ «Dữ liệu không tồn tại».
- Nhật ký ghi theo PHÒNG (đối tượng `Room`) (R-02-08-9). KHÔNG sự kiện.

## 7. Permission matrix
`RoomAdvancedNote/Index · Detail · Edit · Delete` (mỗi action ĐÚNG MỘT quyền; `Detail` đăng ký nhưng không endpoint dùng). KHÔNG menu riêng — chức năng ẨN (IsShow = 0) dưới «Thiết lập ▸ Khách sạn và phòng» ở script `2026-11-22_sso-073_room.sql`. Nút Gắn / Gỡ trong hộp Sửa phòng hiện theo quyền Edit / Delete của controller này.

## 12. Screen inventory
| Màn | Loại | uses |
|---|---|---|
| RoomAdvancedNoteForm (M9) | form-dialog `dialog-sm` compact, ô chọn nhãn có tìm | GetByRoom · SearchNotes · Create |
| Xác nhận gỡ (M10) | confirm `dialog-sm` (extraScreens) | Delete |

Lưới nhỏ «Ghi chú nâng cao» (cột Mã · Tên · Loại + Gỡ) nằm trong RoomForm của module Room; UI/UX HOÃN (ui-debt).
