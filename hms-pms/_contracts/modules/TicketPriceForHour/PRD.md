---
module: TicketPriceForHour
moduleName: Main
status: reviewed
version: 1
sources: [F-04-02, prep-prompt.md (dev chốt 2026-11-27), A-98, sql-table/TicketPriceForHour.sql, sql-table/TicketPriceForHourItem.sql, sql-table/TicketPriceHourSetting.sql]
---

# PRD — TicketPriceForHour (Giá theo giờ)

> Nguồn chuẩn của quy tắc và giao diện: `_architecture/features/F-04-02-gia-theo-gio.md` (R-04-02-1…47, bảng «Ngoại lệ & mã lỗi», mục «Giao diện»). Tài liệu này chỉ ghi cách module cài đặt; không chép lại quy tắc.

## 1. Mục đích
Quản lý khách sạn khai giá thuê phòng theo giờ: tiêu đề theo (loại phòng, nhóm nguồn khách), mốc giờ với bảy giá theo thứ, tham số giá giờ của khách sạn; module khác tra giá giờ qua dịch vụ nội bộ (phần giá giờ của VW-08).

## 2. Schema attributes
- Dữ liệu vận hành (Operational), THEO KHÁCH SẠN (`HotelId` từ vai trò — A-10, A-83; R-04-02-1).
- Audit AUD4 ở tiêu đề và tham số (R-04-02-44); mốc không có cột kiểm toán, không `HotelId` (R-04-02-20).
- Khối lượng nhỏ: tối đa 25 mốc mỗi tiêu đề (R-04-02-26); tham số tối đa một dòng mỗi khách sạn (R-04-02-30).
- Quyền: `TicketPriceForHour/Index · Edit · Delete` (A-09).

## 3. SQL DDL
Chép nguyên ở `_architecture/sql-table/`: `TicketPriceForHour.sql` (model + repository đã có), `TicketPriceForHourItem.sql` (tạo mới), `TicketPriceHourSetting.sql` (model + repository đã có). Bảng ngoài chỉ đọc: `RoomType`, `PartnerGroup`, `Hotel`, `TicketPriceForDay`, `TicketPriceEALCheckIn`, `TicketPriceEALCheckInItem`.

## 4. Entity tree
- `TicketPriceForHour` (gốc) → `TicketPriceForHourItem` (1-N, API riêng — R88).
- `TicketPriceHourSetting` (một dòng mỗi khách sạn, module này sở hữu).
- Tra cứu: `RoomType`, `PartnerGroup`, `Hotel.MinutesBlock`, `TicketPriceForDay`, `TicketPriceEALCheckIn` / `...Item`.

## 5. Chức năng
| Chức năng | Quy tắc |
|---|---|
| Danh sách, lọc, chip trạng thái, ô chọn | R-04-02-24/25/29 |
| Thêm / Sửa tiêu đề, bật / tắt | R-04-02-1…13, 48 |
| Mốc giờ (xem, thêm, sửa, xoá), cảnh báo thiếu mốc | R-04-02-14…20, 23, 26, 28 |
| Xoá tiêu đề | R-04-02-21/22 |
| Hàng loạt Ngừng hoạt động / Xoá | R-04-02-46/47 |
| Tham số giá giờ (đọc, lưu, cảnh báo mềm) | R-04-02-30…33 |
| Tra giá giờ (dịch vụ nội bộ `IHourPriceLookup`) | R-04-02-34…40 |
| Sự kiện EV-22, nhật ký, kiểm toán | R-04-02-41…44 |

## 6. Validation rules
- Name: cắt khoảng trắng đầu / cuối; "Bạn chưa nhập tên" / "Tên tối đa 200 ký tự" (R-04-02-5); duy nhất trong khách sạn: "Tên đã tồn tại" (R-04-02-6).
- RoomTypeId, PartnerGroupId: bắt buộc khi thêm; cùng khách sạn (R-04-02-2/7); đổi khi sửa bị từ chối (R-04-02-8) — câu "Không thể đổi loại phòng sau khi đã lưu" / "Không thể đổi nhóm nguồn khách sau khi đã lưu" và câu thiếu / sai tham chiếu [AI-PROPOSED].
- Hour: số nguyên 0..24 "Số giờ phải là số nguyên từ 0 đến 24" (R-04-02-14); trùng trong tiêu đề "Mốc giờ đã tồn tại" (R-04-02-15).
- Giá: bảy ô bắt buộc riêng; nguyên đồng 0..9999999999999 "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999" (R-04-02-16/17). Giá 0 và giá bất thường: cảnh báo mềm ở giao diện, máy chủ không chặn (R-04-02-17/18).
- Tham số: `HourTierMode` 0 / 1 "Cách chọn mốc không hợp lệ"; `HourToDayAfterHours` trống hoặc 1..24 "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24" (R-04-02-31). Lệnh lưu luôn gửi đủ hai trường (trống = không chuyển).

## 7. Permission matrix
| Action | Quyền |
|---|---|
| SearchPaged, Count, GetById, 4 ô chọn, GetSetting, Item SearchPaged / GetById | Index |
| Create, Edit, BatchDeactivate, SaveSetting, Item Create / Edit | Edit |
| Delete, BatchDelete, Item Delete | Delete |

## 8. State machine
Không có vòng đời trạng thái. `IsActive` là cờ: thêm = tắt; bật khi có mốc (tự tắt tiêu đề đang bật khác của bộ ba); tắt không điều kiện (R-04-02-9…13).

## 9. Edge cases
- Bật cùng lúc hai tiêu đề của một bộ ba: chỉ mục duy nhất lọc; bên thua nhận câu R-04-02-12, rollback toàn bộ.
- Không đổi giá trị nào (tiêu đề, mốc, tham số đã có dòng): không ghi, không nhật ký, không EV-22 (R-04-02-41/42). Lần lưu tham số đầu tiên (chưa có dòng) luôn tạo dòng, kể cả khi bằng mặc định (R-04-02-30).
- Mốc nạp từ nguồn ngoài có `IsNET` trống: lưu lại (kể cả không đổi giá) ghi `IsNET` = true (R-04-02-19).
- Xoá mốc cuối cùng của tiêu đề đang bật: được (R-04-02-23); tiêu đề vẫn bật, tra giá trả `THIEU_MOC_GIO` (R-04-02-38).
- Thêm mốc đúng lúc tiêu đề cha bị xoá: đọc lại cha sau khi ghi, mất cha ⇒ huỷ giao dịch, "Dữ liệu không tồn tại" (không để mốc mồ côi vì không có khoá ngoại) [AI-PROPOSED].
- Hai người cùng lưu tham số lần đầu: chỉ mục duy nhất theo khách sạn; bên thua nhận "Tham số giá giờ vừa được người khác lưu, hãy tải lại và thử lại" [AI-PROPOSED].
- Máy chủ KHÔNG từ chối thêm tiêu đề cho loại phòng / nhóm đã Ngừng sử dụng (chỉ ô chọn lọc) — giữ như vậy (dev chốt 2026-11-28; cùng điểm với #23).
- DC-12: giai đoạn 1 không bảng nào tham chiếu ⇒ bộ đếm mặc định trả rỗng (R-04-02-22).

- KHOÁ LẠC QUAN — tiêu đề (A-141; A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): lệnh Sửa mang `ExpectedUpdatedDate` = mốc lúc mở hộp (`UpdatedDate ?? CreatedDate`, bắt buộc); lệch ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (Field `ExpectedUpdatedDate`), không ghi; `UpdatedDate` là concurrency token — người khác ghi chen ⇒ cùng ERR-STATE (tiêu đề cùng bộ ba vừa bị đổi khi đang tắt nó ⇒ câu R-04-02-12); mốc mới = `CatalogEditStamp.Next` (không lùi). Giao diện gửi mốc của bản LÚC MỞ (không phải bản vừa đọc lại) — thay quyết định cũ «chỉ giao diện đọc lại».
- KHOÁ LẠC QUAN — mốc (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): bảng mốc không có `UpdatedDate` ⇒ lệnh Sửa mốc mang `Expected` = giờ + bảy giá LÚC MỞ hộp; lệch giá trị đang lưu ⇒ ERR-STATE; giờ + bảy giá là concurrency token (người khác ghi chen ⇒ ERR-STATE). Giao diện báo câu và nạp lại mốc.
- CÔ LẬP / TRANH CHẤP (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): Xoá tiêu đề nạp + đếm + xoá trong MỘT giao dịch SERIALIZABLE (nạp lại sau khi khoá); Xoá mốc SERIALIZABLE (trước là RepeatableRead mặc định). Nạn nhân deadlock 1205 ở Sửa (không bật) / Xoá tiêu đề, Thêm / Sửa / Xoá mốc ⇒ CONCURRENT_WRITE «thử lại», không ghi. Hai lô: `MapFailure = HotelCatalogWriteErrors.MapBatchFailure` (deadlock ⇒ CONCURRENT_WRITE, ghi chen ⇒ ERR-STATE), mốc `CatalogEditStamp.Next(…, ctx.Now)`. Nhận diện xung đột dùng lõi (`SqlConcurrencyErrors.IsDeadlock` + `IsUniqueViolation` qua `RatePriceRules.IsWriteConflict`) — bỏ helper tự viết `ConcurrentWriteConflict` ở module này.
- ĐỔI KHÁCH SẠN khi màn / hộp đang mở (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03; lessons #25): lưới tăng lượt `hotelTurn`, bỏ dữ liệu + bộ lọc của khách sạn cũ; lô bắt đầu ở lượt cũ báo `ticket-price-for-hour.hotelChanged` và không gửi; hộp tiêu đề chặn Lưu / Xoá (`hotelChanged`); lưới mốc trong hộp (nút Thêm / Sửa / Xoá mốc) và hộp mốc đối chiếu cùng đơn vị LÚC MỞ hộp tiêu đề ⇒ chặn + báo `ticket-price-for-hour.hotelChanged` (Dev chốt theo đề xuất reviewer 2026-12-03, A-143). Xoá mốc mà DELETE chạm 0 dòng: mốc còn ⇒ ERR-STATE, mốc mất ⇒ «Dữ liệu không tồn tại» (A-143).
- THAM SỐ GIÁ GIỜ (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): hộp chặn Lưu + báo khi khách sạn đổi lúc hộp mở (trước đây lưu vào khách sạn MỚI — ghi nhầm). SaveSetting mang `HotelId` của hộp — BẮT BUỘC, chỉ để đối chiếu, không chọn phạm vi (A-83): trống hoặc khác khách sạn đang làm việc ⇒ từ chối, Field `HotelId`, không ghi (chốt thứ hai ở máy chủ: A-142(4) — Dev chốt; bắt buộc: Dev chốt theo đề xuất reviewer 2026-12-03, A-143) và `ExpectedUpdatedDate` (đã có dòng mà mốc trống / lệch ⇒ ERR-STATE «Tham số giá giờ vừa được người khác lưu…», không ghi đè — thay «người ghi sau thắng»); `UpdatedDate` là concurrency token. Cảnh báo sau lưu (a) đếm cặp thiếu giá ngày bằng MỘT truy vấn DISTINCT (trước là một truy vấn mỗi cặp).
## 10. Notes
- Tra giá giờ: đầu vào `HotelId, RoomTypeId, PartnerGroupId, Minutes, Date, RatePlanId, EalType`; thiếu loại phòng / nhóm / số phút / ngày, `Minutes` âm, `RatePlanId` hoặc `EalType` khác trống, `HotelId` khác khách sạn đang mở ⇒ `INPUT_INVALID`; loại phòng / nhóm không thuộc khách sạn ⇒ `REF_INVALID` (R-04-02-39). Từ chối mọi `EalType` có giá trị vì tra phụ phí là dịch vụ riêng của #23 [AI-PROPOSED].
- Số phút tính = max(0, `Minutes` − `Hotel.MinutesBlock`) đọc mỗi lần tra; số giờ tính làm tròn lên (R-04-02-34); chọn mốc R-04-02-35; giá theo thứ của `Date` (R-04-02-36); vượt mốc / chuyển giá ngày R-04-02-37; thiếu mốc R-04-02-38. Tham số dùng mặc định khi chưa có dòng (R-04-02-30).
- Tìm Tên không phân biệt dấu: hàm chung của module (`AccentInsensitiveSearch`, collation `Latin1_General_100_CI_AI` + REPLACE đ→d) (R-04-02-25). Hành vi trên SQL Server thật chưa kiểm bằng test tự động.
- Cảnh báo sau lưu tham số: (a) đếm cặp có tiêu đề bật chưa có ô giá ngày nào, kèm 10 cặp đầu sắp theo tên loại phòng rồi tên nhóm [AI-PROPOSED thứ tự]; (b) chế độ 1: tiêu đề giá giờ và phụ phí đang bật có mốc nhỏ nhất lớn hơn 1 (R-04-02-33).
- Nhật ký tham số ghi dưới đối tượng `TicketPriceForHour`, Id 0 (hiện ở Lịch sử của màn danh sách, không lẫn vào lịch sử một tiêu đề) [AI-PROPOSED]; mốc ghi dưới tiêu đề cha (R-04-02-42).
- EV-22 qua `IEventPublisher` (chưa có bên nhận — DEV CHỐT 4).
- Thêm tiêu đề đọc lại loại phòng / nhóm TRONG giao dịch Serializable cùng INSERT, bế tắc ⇒ CONCURRENT_WRITE; lô Xoá từ chối dòng bằng `BatchRowException` (A-145 — `flow.md`).

## 11. CategoryData
Chỉ enum `HourTierModes` (đã có từ #23 qua `[CategoryEnum]`). Không cache danh mục theo khách sạn (A-84).

## 12. Screen inventory
| Màn | Loại | Nội dung | API |
|---|---|---|---|
| M1 TicketPriceForHourList | list | cột, lọc tiêu đề cột, chip, hàng loạt, dải tóm tắt tham số | SearchPaged, Count, SearchRoomTypes, SearchPartnerGroups, BatchDeactivate, BatchDelete, GetSetting |
| M2 TicketPriceForHourForm | master-detail-dialog xl | phần cha + lưới mốc | GetById, Create, Edit, Delete, SearchActive*, Item SearchPaged / Delete |
| M3 TicketPriceForHourItemForm | form-dialog lg | giờ + bảy giá | Item GetById / Create / Edit |
| M8 TicketPriceHourSettingForm | form-dialog md | tham số giá giờ | GetSetting, SaveSetting |
| M4–M7, M9 | confirm | bật tiêu đề, giá bất thường, xoá mốc, xoá tiêu đề, cảnh báo sau lưu tham số | như screens.yaml |

Nợ UI/UX (DEV CHỐT 5): M2 hộp tiêu đề có lưới con — sinh bản cơ bản, thiết kế sau.
