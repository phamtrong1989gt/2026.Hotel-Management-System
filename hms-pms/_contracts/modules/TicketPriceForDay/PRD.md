---
module: TicketPriceForDay
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-27
generator: /spec-prep (pt-dev, gen-module #21)
status: reviewed
---

# PRD — TicketPriceForDay (Giá theo ngày) — MOD-04 · F-04-01

> Nguồn chuẩn (KHÔNG chép lại — trích mã): `_architecture/features/F-04-01-gia-theo-ngay.md` (R-04-01-1…51, bảng «Ngoại lệ & mã lỗi», «Giao diện») · `prep-prompt.md` (dev chốt 2026-11-27) · `_session/decisions.md` (DEV CHỐT 1–5; dev chốt 2026-11-28: R-04-01-51 và các điểm giao diện khác bản duyệt) · A-98 · DDL `_architecture/sql-table/TicketPriceForDay.sql`.

## 0. Executive Summary
- **Mục đích:** Quản lý khách sạn xem và sửa hàng loạt giá từng đêm của từng loại phòng cho MỘT nhóm nguồn khách (Tìm kiếm → gõ giá, lưới xem trước ngay → Áp dụng), Xoá giá, Sao chép giá có xem trước; công bố tra giá ngày (VW-08) cho module khác dưới dạng dịch vụ nội bộ.
- **Độ phức tạp:** Complex — không có CRUD theo Id; mọi lệnh ghi theo lô ô trong MỘT giao dịch, chống lệch dữ liệu bằng giá lúc Tìm kiếm (R-04-01-25) và `PreviewDigest` (R-04-01-37).

## 1. Schema (đã có, dùng nguyên)
`dbo.TicketPriceForDay` 11 cột: Id, HotelId, PartnerGroupId, RoomTypeId, Date, Price, IsNET, CreatedDate, CreatedUser, UpdatedDate, UpdatedUser. Duy nhất (HotelId, PartnerGroupId, RoomTypeId, Date) (R-04-01-7). Không cột Status (xoá thật). Đọc: `RoomType`, `PartnerGroup` (chỉ đọc, R-04-01-4).

## 2. Schema attributes
Theo khách sạn (H1) · audit AUD4 (R-04-01-48) · không soft-delete · không danh sách phân trang cho lưới (R-04-01-17) · không Xuất / Nhập Excel (DEV CHỐT 2).

## 3. SQL DDL
`_architecture/sql-table/TicketPriceForDay.sql` (không đổi; lượt này không có script DDL).

## 4. Entity tree
`TicketPriceForDay` (root) · lookup `RoomType`, `PartnerGroup`. Model + EF + repository đã có; cấu hình EF thêm `Price` làm concurrency token (R-04-01-25; không đổi lược đồ CSDL).

## 5. Functions / Endpoints (`api/main/TicketPriceForDay`)
| Action | Quyền | Quy tắc |
|---|---|---|
| `Options` (GET) | Index | R-04-01-3, 39a |
| `Grid` (POST, chỉ đọc) | Index | R-04-01-14…18, 39b |
| `Apply` (POST) | Edit | R-04-01-2, 7…9, 19, 23…26, 45…48, 51 |
| `DeletePrices` (POST) | Delete | R-04-01-27, 28, 45, 46, 51 |
| `CopyPreview` (POST, chỉ đọc) | Edit | R-04-01-29…35, 51 |
| `CopyApply` (POST) | Edit | R-04-01-36…38, 45, 46, 51 |

### 5.1 Apply — thứ tự xử lý
1. Ngữ cảnh: đủ Từ ngày, Đến ngày, ≥ 1 loại phòng, một nhóm; Từ ≤ Đến; ≤ 92 ngày (R-04-01-14/15).
2. Không có ô nào → NO_CHANGE (R-04-01-23).
3. Mỗi ô nằm trong ngữ cảnh (ngày, loại phòng), không lặp (R-04-01-19); giá mới và giá lúc Tìm kiếm (khi có) là số nguyên đồng 0..9999999999999, sai ⇒ PRICE_INVALID (R-04-01-8).
4. MỞ giao dịch: nhóm + mọi loại phòng cùng khách sạn (R-04-01-2) → một loại phòng được gửi (kể cả loại không có ô nào trong lệnh) đã Ngừng sử dụng ⇒ ROOM_TYPE_INACTIVE, không ghi ô nào, không nhật ký, không EV-22 (R-04-01-51).
5. Trong cùng giao dịch: nạp ô hiện có → ô lệch (đã đổi / đã xoá / đã có người tạo) ⇒ PRICE_CHANGED, huỷ cả lệnh → cập nhật / tạo (IsNET true) → lưu (UPDATE kèm điều kiện giá cũ; trùng khoá ⇒ PRICE_CHANGED) → `adm.Log` mỗi trường một dòng → MỘT dòng nhật ký thao tác tổng (R-04-01-47) → một EV-22.
6. Ô có giá mới bằng giá hiện có và IsNET đã true: không ghi (đếm `SkippedCount`); không ô nào đổi ⇒ NO_CHANGE, không EV-22 (R-04-01-45).

### 5.2 DeletePrices
Ngữ cảnh + thứ đã tick (≥ 1) → trong một giao dịch: nhóm + loại phòng cùng khách sạn → một loại phòng được gửi đã Ngừng sử dụng ⇒ ROOM_TYPE_INACTIVE, không xoá ô nào (R-04-01-51) → chọn ô đang có giá trong ngữ cảnh có thứ khớp (R-04-01-19, 27) → không có ô ⇒ NOTHING_TO_DELETE → số ô đang có khác `ExpectedCount` (số ô hộp xác nhận đã nêu) ⇒ PRICE_CHANGED, không xoá ô nào → đếm tham chiếu DC-12 theo lô ≤ 100 (R-04-01-28; `IDayPriceReferenceCounter`, giai đoạn 1 không bảng nào tham chiếu) → > 0 ⇒ IN_USE, không xoá ô nào → xoá thật, nhật ký giá cũ, MỘT dòng nhật ký thao tác tổng, một EV-22. Giao diện chỉ gửi `RoomTypeIds` là hàng của lưới.

### 5.3 CopyPreview / CopyApply
- Điều kiện R-04-01-30; khoảng đích TRÙNG khoảng nguồn và hai nhóm khác nhau (dev chốt 2026-12-13); điều chỉnh R-04-01-32; trạng thái ô theo thứ tự R-04-01-34: `BO_QUA_NGUON_TRONG` → `BO_QUA_DICH_CO_GIA` → `LOI_GIA_AM` / `LOI_VUOT_TRAN` → `BO_QUA_KHONG_DOI` → `TAO_MOI` / `CAP_NHAT`.
- Mỗi cặp (loại phòng, ngày nguồn) là một dòng; xếp `RoomTypeId` rồi ngày đích tăng dần [AI-PROPOSED: «xếp theo loại phòng» = theo Id để mã băm không đổi khi đổi mã / thứ tự]. `PreviewDigest` = SHA-256 trên toàn bảng + nhóm nguồn / đích.
- CopyPreview và CopyApply: một loại phòng được gửi đã Ngừng sử dụng (ngừng sau khi mở hộp, giữa Xem trước và xác nhận, hoặc Id gửi thẳng) ⇒ ROOM_TYPE_INACTIVE, không trả bảng / không ghi (R-04-01-51), kiểm trước khi so `PreviewDigest`.
- CopyApply: tính lại trong giao dịch → digest khác ⇒ PREVIEW_STALE → còn ô lỗi ⇒ từ chối → không có ô cần ghi ⇒ NO_CHANGE → ghi, nhật ký từng trường, MỘT dòng nhật ký thao tác tổng (R-04-01-47), MỘT EV-22.

### 5.4 VW-08 (dịch vụ nội bộ `IDayPriceLookup`, không API — DEV CHỐT 3)
Một ngày: R-04-01-40, 41. Khoảng ngày ≤ 720: R-04-01-42…44. Chỉ đọc; sai đầu vào ⇒ từ chối cả lời gọi (`INPUT_INVALID` / `RANGE_TOO_LARGE_720`).

## 6. Validation rules (ngoại lệ & mã lỗi — F-04-01)
Câu chữ BE nguyên văn bảng «Ngoại lệ & mã lỗi» của F-04-01. Câu thêm [AI-PROPOSED] (nguồn không có chữ):
| Tình huống | Câu |
|---|---|
| CONTEXT_MISMATCH | «Dữ liệu gửi lên không khớp lần tìm kiếm gần nhất, hãy tìm kiếm lại» |
| ROOM_TYPE_INACTIVE (R-04-01-51; `Field` = `RoomTypeIds`) | Áp dụng / Xoá giá: «Loại phòng {mã, …} đã ngừng sử dụng nên không thực hiện được, chưa có giá nào thay đổi. Hãy chọn lại loại phòng rồi tìm kiếm lại» · Sao chép giá: cùng câu, kết bằng «… rồi xem trước lại» |
| REF_INVALID | «Loại phòng hoặc nhóm đối tác không tồn tại» · nhóm sao chép ngừng dùng: «Nhóm đối tác đã ngừng sử dụng» |
| Sao chép: ngày đầu đích khác ngày đầu nguồn (`Field` = `TargetFromDate`) | «Khoảng ngày đích phải trùng khoảng ngày nguồn» |
| Sao chép: hai nhóm trùng nhau (`Field` = `TargetPartnerGroupId`) | «Nguồn và đích trùng nhau» |
| Còn ô lỗi khi Áp dụng sao chép | «Còn {N} ô lỗi, hãy sửa giá trị điều chỉnh» |
| Điều chỉnh / Hướng / Ô đích thiếu hoặc ngoài miền | «Lựa chọn điều chỉnh không hợp lệ» |

## 7. Permission matrix
`TicketPriceForDay/Index` (xem) · `/Edit` (Áp dụng, Sao chép giá — COPY_PRICE kế thừa APPLY) · `/Delete` (Xoá giá). Không Detail / Export / Import. Đăng ký ở SSO bằng `scripts/sql/…sso-083_ticket-price-for-day.sql` (dev chạy; không cấp cho vai trò).

## 8. State machine
Không có.

## 9. Edge cases
- Giá 0 hợp lệ, khác ô chưa có giá (R-04-01-9, 16).
- Cảnh báo giá bất thường chỉ ở giao diện (R-04-01-10, 11): > 50,000,000; giá mới > 3 × giá hiện có (> 0) hoặc 3 × giá mới < giá hiện có.
- Xem trước trên lưới chỉ ở giao diện (không có nút Lưu tạm), tính lại từ giá lúc Tìm kiếm (R-04-01-20, 21, 22).
- Khách sạn khác: truy vấn lọc; khoá ngoại khách sạn khác ⇒ 403 (R-04-01-1, 2).
- Loại phòng đã Ngừng sử dụng: ẩn ở ô chọn và lưới (Tìm kiếm chỉ đọc nên bỏ hàng, không từ chối), giá giữ nguyên, VW-08 vẫn tra được (R-04-01-3, 43); Áp dụng, Xoá giá, Xem trước và Áp dụng sao chép từ chối CẢ lệnh khi nó được gửi (R-04-01-51, dev chốt 2026-11-28). Giao diện sau khi bị từ chối: M1 xoá lưới và các ô đang đổi, nạp lại ô chọn và bỏ loại đã ngừng; M2 xoá bảng xem trước, nạp lại ô chọn, bỏ loại đã ngừng, giữ câu báo dưới ô Loại phòng, hộp không đóng. Nhóm đã Ngừng sử dụng: Áp dụng / Xoá giá không chặn thêm [NEEDS CONFIRMATION]; Sao chép giá chặn nhóm ngừng (R-04-01-30).

## 10. Notes
- EV-22: `RatePriceChangedEvent` (tệp dùng chung #21 / #22 / #23), phát qua `IEventPublisher` trong giao dịch; chưa có bên nhận (A-55).
- `IDayPriceReferenceCounter` bản mặc định trả rỗng, đăng ký `TryAdd` để module sau thay.
- Nhật ký đổi trường tới ~2 dòng × (số loại phòng × 92) mỗi lệnh — ĐÃ GỘP: ghi MỘT lần lưu qua `ILogService.AddLogsAsync` của lõi (`TicketPriceForDayService.Helpers`; số đo trước khi gộp ở `_session/backlog.md`). Thêm MỘT dòng thao tác tổng mỗi lệnh ghi (`ObjectId` 0).
- Tranh chấp ghi (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): Áp dụng / Xoá giá / Áp dụng sao chép bị chọn làm nạn nhân deadlock 1205 ⇒ CONCURRENT_WRITE («thử lại»), không ghi. Áp dụng / Xoá giá GIỮ mức ReadCommitted; bản đọc lại trạng thái loại phòng (R-04-01-51) trong giao dịch ReadCommitted có cửa sổ hẹp (loại phòng ngừng chen giữa lúc đọc lại và lúc commit vẫn ghi được) — chấp nhận, xem decisions #15.
- Hộp Sao chép giá: đổi khách sạn khi hộp mở ⇒ bỏ bảng xem trước, khoá Áp dụng, chặn Xem trước / Áp dụng kèm câu `hotelChanged` (A-142).
- Màn M1 khi lõi báo `account` (A-145): CÙNG khách sạn (làm mới tài khoản / quyền) ⇒ giữ lưới, giá đã gõ, chỉ nạp lại ô chọn; khách sạn THẬT SỰ đổi ⇒ tăng lượt, bỏ lưới + giá đã gõ + ô chọn của khách sạn cũ. Khách sạn đổi trong lúc hộp M3 / M4 mở ⇒ không gửi lệnh, báo `hotelChanged`; trả lời của lệnh gửi ở lượt cũ chỉ báo kết quả, không đụng lưới mới.

## 11. CategoryData
Không (entity theo khách sạn — ô chọn nạp qua `Options`).

## 12. Screen inventory
| Màn | Loại | Chức năng | uses |
|---|---|---|---|
| `TicketPriceForDayBoard` (M1) | analytics-dashboard | hàng lọc, thanh «Giá mới», lưới loại phòng × ngày có cột nhập giá; đầu trang Sao chép giá · Lịch sử · trợ giúp | Options, Grid, Apply, DeletePrices |
| `TicketPriceForDayCopyForm` (M2) | form-dialog xl | tham số 3 nhóm + bảng xem trước | Options, CopyPreview, CopyApply |
| M3 / M4 / M5 | confirm | áp dụng · xoá giá · sao chép | Apply · DeletePrices · CopyApply |
