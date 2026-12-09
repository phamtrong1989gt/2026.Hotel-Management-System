---
module: TicketPriceEarlyLate
moduleName: Main
status: reviewed
version: 1
sources: [F-04-03, prep-prompt.md (dev chốt 2026-11-27), A-98, sql-table/TicketPriceEALCheckIn.sql, sql-table/TicketPriceEALCheckInItem.sql, sql-table/TicketPriceHourSetting.sql]
---

# PRD — TicketPriceEarlyLate (Phụ phí đến sớm và về muộn)

> Nguồn chuẩn của quy tắc và giao diện: `_architecture/features/F-04-03-phu-phi-den-som-va-ve-muon.md` (R-04-03-1…46, bảng «Ngoại lệ & mã lỗi», mục «Giao diện»). Tài liệu này chỉ ghi cách module cài đặt; không chép lại quy tắc.

## 1. Mục đích
Quản lý khách sạn khai phụ phí khi khách nhận phòng sớm hoặc trả phòng muộn: tiêu đề theo (loại phòng, nhóm nguồn khách), mốc giờ lệch hai loại với bảy giá theo thứ; module khác tra phụ phí qua dịch vụ nội bộ (phần phụ phí của VW-08).

## 2. Schema attributes
- Dữ liệu vận hành (Operational), THEO KHÁCH SẠN (`HotelId` từ vai trò — A-10, A-83).
- Audit AUD4 ở tiêu đề (R-04-03-43); mốc không có cột kiểm toán (R-04-03-21).
- Khối lượng nhỏ: tối đa 25 mốc mỗi loại cho một tiêu đề (R-04-03-27).
- Quyền: `TicketPriceEarlyLate/Index · Edit · Delete` (A-09).

## 3. SQL DDL
Chép nguyên ở `_architecture/sql-table/`: `TicketPriceEALCheckIn.sql` (model + repository đã có), `TicketPriceEALCheckInItem.sql` (tạo mới), `TicketPriceHourSetting.sql` (tạo model + repository, chủ là #22). Bảng ngoài chỉ đọc: `RoomType`, `PartnerGroup`, `Hotel`.

## 4. Entity tree
- `TicketPriceEALCheckIn` (gốc) → `TicketPriceEALCheckInItem` (1-N, API riêng — R88).
- Tra cứu: `RoomType`, `PartnerGroup`, `Hotel.MinutesBlock`, `TicketPriceHourSetting.HourTierMode`.

## 5. Chức năng
| Chức năng | Quy tắc |
|---|---|
| Danh sách, lọc, chip trạng thái | R-04-03-25/26/30 |
| Thêm / Sửa tiêu đề, bật / tắt | R-04-03-1…13, 47 |
| Mốc giờ lệch (xem, thêm, sửa, xoá) | R-04-03-14…21, 24, 27 |
| Xoá tiêu đề | R-04-03-22/23 |
| Hàng loạt Ngừng hoạt động / Xoá | R-04-03-45/46 |
| Tra phụ phí (dịch vụ nội bộ `IEarlyLatePriceLookup`) | R-04-03-32…39 |
| Sự kiện EV-22, nhật ký | R-04-03-40…43 |

## 6. Validation rules
- Name: cắt khoảng trắng đầu / cuối; "Bạn chưa nhập tên" / "Tên tối đa 200 ký tự" (R-04-03-5); duy nhất trong khách sạn: "Tên đã tồn tại" (R-04-03-6).
- RoomTypeId, PartnerGroupId: bắt buộc khi thêm; cùng khách sạn (R-04-03-2/7); đổi khi sửa bị từ chối (R-04-03-8) — câu "Không thể đổi loại phòng sau khi đã lưu" / "Không thể đổi nhóm nguồn khách sau khi đã lưu" [AI-PROPOSED].
- Hour: số nguyên 0..24 "Số giờ phải là số nguyên từ 0 đến 24" (R-04-03-15); trùng (tiêu đề, loại) "Mốc giờ đã tồn tại" (R-04-03-16).
- Giá: bảy ô bắt buộc riêng; nguyên đồng 0..9999999999999 "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999" (R-04-03-17/18).
- Type của mốc: 0 hoặc 1; không đổi sau khi lưu (R-04-03-14).

## 7. Permission matrix
| Action | Quyền |
|---|---|
| SearchPaged, Count, GetById, 4 ô chọn, Item SearchPaged / GetById | Index |
| Create, Edit, BatchDeactivate, Item Create / Edit | Edit |
| Delete, BatchDelete, Item Delete | Delete |

## 8. State machine
Không có vòng đời trạng thái. `IsActive` là cờ: thêm = tắt; bật khi có mốc (tự tắt tiêu đề đang bật khác của bộ ba); tắt không điều kiện (R-04-03-9…13).

## 9. Edge cases
- Bật cùng lúc hai tiêu đề của một bộ ba: chỉ mục duy nhất lọc; bên thua nhận câu R-04-03-12, rollback toàn bộ.
- Không đổi giá trị nào: không ghi, không nhật ký, không EV-22 (R-04-03-40/41).
- Xoá mốc cuối cùng của tiêu đề đang bật: được (R-04-03-24); tiêu đề vẫn bật, tra phụ phí trả `THIEU_MOC_GIO` (R-04-03-36).
- Loại phòng / nhóm đã Ngừng sử dụng: giá đã lưu giữ nguyên và vẫn tra được (R-04-03-2). Máy chủ KHÔNG từ chối thêm tiêu đề cho loại phòng / nhóm đã ngừng (chỉ ô chọn lọc) — giữ như vậy (dev chốt 2026-11-28).
- Tiêu đề cha của mốc thuộc khách sạn khác: "Dữ liệu không tồn tại" (R-04-03-21).
- DC-12: giai đoạn 1 không bảng nào tham chiếu ⇒ bộ đếm mặc định trả rỗng (R-04-03-23).

- KHOÁ LẠC QUAN — tiêu đề (A-141; A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): lệnh Sửa mang `ExpectedUpdatedDate` = mốc lúc mở hộp (`UpdatedDate ?? CreatedDate`, bắt buộc); lệch ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (Field `ExpectedUpdatedDate`), không ghi; `UpdatedDate` là concurrency token — người khác ghi chen ⇒ cùng ERR-STATE (tiêu đề cùng bộ ba vừa bị đổi khi đang tắt nó ⇒ câu R-04-03-12); mốc mới = `CatalogEditStamp.Next` (không lùi). Giao diện gửi mốc của bản LÚC MỞ (không phải bản vừa đọc lại) — thay quyết định cũ «chỉ giao diện đọc lại».
- KHOÁ LẠC QUAN — mốc (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): bảng mốc không có `UpdatedDate` ⇒ lệnh Sửa mốc mang `Expected` = giờ + bảy giá LÚC MỞ hộp; lệch giá trị đang lưu ⇒ ERR-STATE; giờ + bảy giá là concurrency token (người khác ghi chen ⇒ ERR-STATE). Giao diện báo câu và nạp lại mốc.
- CÔ LẬP / TRANH CHẤP (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): Xoá tiêu đề nạp + đếm + xoá trong MỘT giao dịch SERIALIZABLE (nạp lại sau khi khoá); Xoá mốc SERIALIZABLE (trước là RepeatableRead mặc định). Nạn nhân deadlock 1205 ở Sửa (không bật) / Xoá tiêu đề, Thêm / Sửa / Xoá mốc ⇒ CONCURRENT_WRITE «thử lại», không ghi. Hai lô: `MapFailure = HotelCatalogWriteErrors.MapBatchFailure` (deadlock ⇒ CONCURRENT_WRITE, ghi chen ⇒ ERR-STATE), mốc `CatalogEditStamp.Next(…, ctx.Now)`. Nhận diện xung đột dùng lõi (`SqlConcurrencyErrors.IsDeadlock` + `IsUniqueViolation` qua `RatePriceRules.IsWriteConflict`) — bỏ helper tự viết `ConcurrentWriteConflict` ở module này.
- ĐỔI KHÁCH SẠN khi màn / hộp đang mở (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03; lessons #25): lưới tăng lượt `hotelTurn`, bỏ dữ liệu + bộ lọc của khách sạn cũ; lô bắt đầu ở lượt cũ báo `ticket-price-early-late.hotelChanged` và không gửi; hộp tiêu đề chặn Lưu / Xoá (`hotelChanged`); hai lưới mốc (nút Thêm / Sửa / Xoá mốc) và hộp mốc đối chiếu cùng đơn vị LÚC MỞ hộp tiêu đề ⇒ chặn + báo `ticket-price-early-late.hotelChanged` (Dev chốt theo đề xuất reviewer 2026-12-03, A-143). Xoá mốc mà DELETE chạm 0 dòng: mốc còn ⇒ ERR-STATE, mốc mất ⇒ «Dữ liệu không tồn tại» (A-143).
- Thêm mốc ĐỌC LẠI tiêu đề cha SAU khi ghi (như giá theo giờ — A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): tiêu đề bị xoá chen giữa lúc kiểm và lúc ghi ⇒ huỷ giao dịch, «Dữ liệu không tồn tại» (không để mốc mồ côi vì không có khoá ngoại).
## 10. Notes
- Tra phụ phí: đầu vào `HotelId, RoomTypeId, PartnerGroupId, EalType, Minutes, Date, RatePlanId`; số phút tính = `Minutes − Hotel.MinutesBlock` (≤ 0 ⇒ `INPUT_INVALID`); `ChargedHours` = làm tròn lên số phút / 60 (R-04-03-33); chọn mốc R-04-03-34/35/36; giá theo thứ của `Date` (R-04-03-37). Tham chiếu không thuộc khách sạn ⇒ `REF_INVALID`.
- Tìm Tên không phân biệt dấu: collation `Latin1_General_100_CI_AI` + REPLACE đ→d ở repository (R-04-03-26). Hành vi trên SQL Server thật chưa kiểm bằng test tự động.
- EV-22 qua `IEventPublisher` (chưa có bên nhận — DEV CHỐT 4).
- Thêm tiêu đề đọc lại loại phòng / nhóm TRONG giao dịch Serializable cùng INSERT, bế tắc ⇒ CONCURRENT_WRITE; lô Xoá từ chối dòng bằng `BatchRowException` (A-145 — `flow.md`).

## 11. CategoryData
Chỉ enum: `TicketPriceEALCheckInItemTypes`, `HourTierModes`. Không cache danh mục theo khách sạn (A-84).

## 12. Screen inventory
| Màn | Loại | Nội dung | API |
|---|---|---|---|
| M1 TicketPriceEarlyLateList | list | cột, lọc tiêu đề cột, chip, hàng loạt | SearchPaged, Count, SearchRoomTypes, SearchPartnerGroups, BatchDeactivate, BatchDelete |
| M2 TicketPriceEarlyLateForm | master-detail-dialog xl | phần cha + hai lưới con | GetById, Create, Edit, Delete, SearchActive*, Item SearchPaged / Delete |
| M3 TicketPriceEALCheckInItemForm | form-dialog lg | giờ + bảy giá | Item GetById / Create / Edit |
| M4–M7 | confirm | bật tiêu đề, giá bất thường, xoá mốc, xoá tiêu đề | như screens.yaml |

Nợ UI/UX (DEV CHỐT 5): M2 hai lưới con trong tab — sinh bản cơ bản, thiết kế sau.
