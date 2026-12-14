---
module: TicketPriceForHour
moduleName: Main
status: reviewed
version: 1
sources: [F-04-02, prep-prompt.md (dev chốt 2026-11-27), A-98, sql-table/TicketPriceForHour.sql, sql-table/TicketPriceForHourItem.sql, sql-table/TicketPriceHourSetting.sql]
---

# PRD — TicketPriceForHour (Giá theo giờ)

> Nguồn chuẩn của quy tắc và giao diện: `_architecture/features/F-04-02-gia-theo-gio.md` (R-04-02-1…48, bảng «Ngoại lệ & mã lỗi», mục «Giao diện»). Tài liệu này chỉ ghi cách module cài đặt; không chép lại quy tắc.

## 1. Mục đích
Quản lý khách sạn khai giá thuê phòng theo giờ: tiêu đề theo (loại phòng, nhóm nguồn khách), mốc giờ với bảy giá theo thứ (một trang, lưu cả bảng), tham số giá giờ của khách sạn; module khác tra giá giờ qua dịch vụ nội bộ (phần giá giờ của VW-08).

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
| Đọc bảng giá theo nhóm nguồn khách (loại phòng, bảng, mốc, số loại phòng đã có giá) | R-04-02-24/25/29 |
| Lưu cả bảng một lần: thêm mới / sửa tên / bật, tắt / thêm, sửa, xoá mốc | R-04-02-1…20, 23, 26, 28, 48 |
| Xoá bảng giá (xoá luôn mốc) | R-04-02-21/22 |
| Tham số giá giờ (đọc, lưu, cảnh báo mềm) | R-04-02-30…33 |
| Tra giá giờ (dịch vụ nội bộ `IHourPriceLookup`) | R-04-02-34…40 |
| Sự kiện EV-22, nhật ký, kiểm toán | R-04-02-41…44 |

## 6. Validation rules
- Name: cắt khoảng trắng đầu / cuối; tối đa 200 ký tự (R-04-02-5); duy nhất trong khách sạn: "Tên đã tồn tại" (R-04-02-6). Thêm bảng mới để trống tên ⇒ máy chủ đặt "{loại phòng} · {nhóm}" (thêm " (n)" khi trùng); Sửa để trống ⇒ "Bạn chưa nhập tên".
- RoomTypeId, PartnerGroupId: bắt buộc; cùng khách sạn (R-04-02-2/7); đổi khi sửa bị từ chối (R-04-02-8).
- Items: tối đa 25 mốc (R-04-02-26); Hour số nguyên 0..24 (R-04-02-14); trùng giờ trong một bảng "Mốc giờ đã tồn tại" (R-04-02-15).
- Giá: bảy ô bắt buộc; nguyên đồng 0..9999999999999 (R-04-02-16/17). Ô trống được giao diện tự điền từ giá cùng mốc; giá 0 và giá bất thường là cảnh báo mềm ở giao diện, máy chủ không chặn (R-04-02-17/18).
- IsActive: bật khi bảng không có mốc nào bị từ chối (R-04-02-10).
- Tham số: `HourTierMode` 0 / 1 "Cách chọn mốc không hợp lệ"; `HourToDayAfterHours` trống hoặc 1..24 "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24" (R-04-02-31). Lệnh lưu luôn gửi đủ hai trường (trống = không chuyển).

## 7. Permission matrix
| Action | Quyền |
|---|---|
| GetBoard, GetSetting | Index |
| SaveTable, SaveSetting | Edit (SaveTable bỏ bớt mốc đang có ⇒ thêm quyền Delete) |
| DeleteTable | Delete |

## 8. State machine
Không có vòng đời trạng thái. `IsActive` là cờ gửi kèm lệnh lưu bảng: bật khi bảng có mốc, tự tắt bảng đang bật khác của cùng (loại phòng, nhóm); tắt không điều kiện (R-04-02-9…13). Bảng mới trên màn bật sẵn khi chưa có bảng đang áp dụng.

## 9. Edge cases
- Bật cùng lúc hai bảng của một bộ ba: chỉ mục duy nhất lọc; bên thua nhận câu R-04-02-12, rollback toàn bộ.
- Lưu không đổi giá trị nào: không ghi, không nhật ký, không EV-22 (R-04-02-41/42). Lần lưu tham số đầu tiên (chưa có dòng) luôn tạo dòng, kể cả khi bằng mặc định (R-04-02-30).
- Mốc nạp từ nguồn ngoài có `IsNET` trống: lần lưu đổi mốc đó ghi `IsNET` = true (R-04-02-19).
- Bỏ mốc cuối cùng của bảng đang bật: được (R-04-02-23); bảng vẫn bật, tra giá trả `THIEU_MOC_GIO` (R-04-02-38).
- Đổi giờ giữa hai mốc trong một lần lưu: xoá rồi ghi lại để không vướng chỉ mục duy nhất theo giờ.
- Hai người cùng lưu tham số lần đầu: chỉ mục duy nhất theo khách sạn; bên thua nhận "Tham số giá giờ vừa được người khác lưu, hãy tải lại và thử lại" [AI-PROPOSED].
- Máy chủ KHÔNG từ chối thêm bảng cho loại phòng / nhóm đã Ngừng sử dụng (chỉ ô chọn lọc) — giữ như vậy (dev chốt 2026-11-28; cùng điểm với #23).
- DC-12: giai đoạn 1 không bảng nào tham chiếu ⇒ bộ đếm mặc định trả rỗng (R-04-02-22).
- KHOÁ LẠC QUAN — cả bảng (R-04-02-48, dev chốt 2026-12-13): Sửa / Xoá mang `ExpectedUpdatedDate` = `UpdatedDate ?? CreatedDate` của lần đọc; lệch, id mốc không còn hoặc bị ghi chen ⇒ ERR-STATE (Field `ExpectedUpdatedDate`), không ghi; màn nạp lại.
- CÔ LẬP / TRANH CHẤP: Lưu và Xoá đọc + ghi trong MỘT giao dịch SERIALIZABLE; nạn nhân deadlock 1205 ⇒ CONCURRENT_WRITE «thử lại», không ghi.
- ĐỔI KHÁCH SẠN khi màn / hộp đang mở (A-142; lessons #25): màn bỏ dữ liệu khách sạn cũ và nạp lại; trả lời của lượt cũ bị bỏ qua.
- THAM SỐ GIÁ GIỜ (A-142, A-143 — Dev chốt theo đề xuất reviewer 2026-12-03): hộp chặn Lưu + báo khi khách sạn đổi lúc hộp mở. SaveSetting mang `HotelId` của hộp (BẮT BUỘC, chỉ để đối chiếu — A-83) và `ExpectedUpdatedDate` (đã có dòng mà mốc trống / lệch ⇒ ERR-STATE); `UpdatedDate` là concurrency token. Cảnh báo sau lưu (a) đếm cặp thiếu giá ngày bằng MỘT truy vấn DISTINCT.

## 10. Notes
- Tra giá giờ: đầu vào `HotelId, RoomTypeId, PartnerGroupId, Minutes, Date, RatePlanId, EalType`; thiếu loại phòng / nhóm / số phút / ngày, `Minutes` âm, `RatePlanId` hoặc `EalType` khác trống, `HotelId` khác khách sạn đang mở ⇒ `INPUT_INVALID`; loại phòng / nhóm không thuộc khách sạn ⇒ `REF_INVALID` (R-04-02-39). Từ chối mọi `EalType` có giá trị vì tra phụ phí là dịch vụ riêng của #23 [AI-PROPOSED].
- Số phút tính = max(0, `Minutes` − `Hotel.MinutesBlock`) đọc mỗi lần tra; số giờ tính làm tròn lên (R-04-02-34); chọn mốc R-04-02-35; giá theo thứ của `Date` (R-04-02-36); vượt mốc / chuyển giá ngày R-04-02-37; thiếu mốc R-04-02-38. Tham số dùng mặc định khi chưa có dòng (R-04-02-30).
- Cảnh báo sau lưu tham số: (a) đếm cặp có bảng giá giờ bật chưa có ô giá ngày nào, kèm 10 cặp đầu sắp theo tên loại phòng rồi tên nhóm [AI-PROPOSED thứ tự]; (b) chế độ 1: bảng giá giờ và phụ phí đang bật có mốc nhỏ nhất lớn hơn 1 (R-04-02-33).
- Nhật ký tham số ghi dưới đối tượng `TicketPriceForHour`, Id 0; nhật ký bảng và mốc ghi dưới id bảng (R-04-02-42).
- EV-22 qua `IEventPublisher` (chưa có bên nhận — DEV CHỐT 4).

## 11. CategoryData
Chỉ enum `HourTierModes` (đã có từ #23 qua `[CategoryEnum]`). Không cache danh mục theo khách sạn (A-84).

## 12. Screen inventory
| Màn | Loại | Nội dung | API |
|---|---|---|---|
| M1 TicketPriceForHourBoard | trang hai cột | chọn nhóm nguồn khách; cột loại phòng (đã có / chưa có giá); lưới giá nhập thẳng; Lưu / Hoàn tác cả bảng; chọn bảng khác, thêm, xoá bảng; lịch sử | GetBoard, SaveTable, DeleteTable, GetSetting |
| M8 TicketPriceHourSettingForm | form-dialog md | «Cách tính giờ» | GetSetting, SaveSetting |
| confirm | confirm | giá bất thường, bật thay bảng đang áp dụng, bỏ thay đổi chưa lưu, xoá bảng, cảnh báo sau lưu tham số | như screens.yaml |

Nợ UI/UX (DEV CHỐT 5) đã trả 2026-12-13: thiết kế ở `ui-design.md`.
