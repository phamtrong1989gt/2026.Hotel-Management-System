---
module: Partner
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-26
generator: /spec-prep
status: reviewed
---

# PRD — Partner (Đối tác)

> Đầu vào: `prep-prompt.md` (DEV CHỐT 2026-11-26, KHÔNG sửa; thắng prompt module và mục Giao diện cũ) · chức năng `_architecture/features/F-03-02-doi-tac.md` (R-03-02-1…36 — nguồn chân lý, KHÔNG chép lại, chỉ trích mã) · `F-03-03` R-03-03-55/56 (module #20 gọi đường Thêm của module này) · `conventions.md` §3 (H1, A-83 / A-84) · DDL `_architecture/sql-table/Partner.sql`.
> `status: reviewed` vì dev «chốt hết theo đề xuất» (2026-11-26); điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`. Khuôn cùng loại đã chạy: `PartnerGroup` (#18 — danh mục THEO KHÁCH SẠN, list chuẩn, đọc chéo CHỈ-ĐỌC).

## 0. Executive Summary

- **Mục đích:** đối tác (bên đặt / bên chịu trách nhiệm giá, người mua hoá đơn) của MỘT khách sạn, kèm đối tác mặc định «Khách lẻ».
- **Độ phức tạp:** Trung bình về luật (1 entity, 8 cột nghiệp vụ + `HotelId` + `IsDefault` + 4 cột kiểm toán). Điểm khó: cảnh báo trùng mềm hai bước (R-03-02-8…10), đối tác mặc định (R-03-02-22/24), Email cũ sai dạng (R-03-02-12), Nhập Excel có CẢNH BÁO (R-03-02-34).
- **Rủi ro chính:** (1) đọc chéo khách sạn chỉ đi `GetAllFromHotelAsync`; mọi lệnh ghi / xuất tới khách sạn khác bị từ chối 403; (2) `IsDefault` chỉ hệ thống đặt; (3) một đường Thêm DUY NHẤT (`IPartnerService.Create`) dùng chung cho form, Nhập Excel và module #20 Customer.
- **Ngoài phạm vi:** tra cứu mã số thuế (R-03-02-14…16 — HOÃN, R-03-02-36); FE (lượt sau); tạo sẵn đối tác «Khách lẻ» (R-03-02-23).

## 1. Mục đích

Thêm / sửa / xoá thật / ngừng sử dụng đối tác của khách sạn đang làm việc; nhập / xuất Excel; thao tác nhiều dòng; xem (CHỈ ĐỌC) đối tác khách sạn khác (R-03-02-2). `HotelId` do máy chủ suy từ vai trò (A-83); lệnh ghi mang `HotelId` khác ⇒ 403 (R-03-02-1). Công bố VW-09 cho module khác (R-03-02-25/26).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-03-02-29)
naturalKey: (không dùng shorthand Code)   # Code sửa được (R-03-02-5)
permission: standard+export  # Index / Edit / Delete + Export; Import dùng Edit (R67)
volume: medium             # nhiều đối tác mỗi khách sạn — KHÔNG categoryData (entity theo khách sạn, A-84)
scope: hotel               # IHotelScoped; đọc chéo CHỈ qua ICrossHotelReadRepository
```

## 3. SQL DDL

Nguồn: `_architecture/sql-table/Partner.sql` (KHÔNG dán lại; bảng do script cài đặt của dự án tạo). Kiểu cột chép ở `model.yaml`. Chỉ mục `UX_Partner_HotelId_Code`, `UX_Partner_HotelId_IsDefault` (lọc `IsDefault = 1`); CHECK `IsDefault = 0 OR Status = 1`.

### Bảng dùng chung (luật B1–B2)

| Bảng | Vai trò | Hiện trạng | Việc |
|---|---|---|---|
| `Partner` | chu-dinh-nghia | ĐÃ có model + EF + repository (#18) | dùng nguyên; repository THÊM `ICrossHotelReadRepository<Partner>` + `CountByStatusAsync` |
| `PartnerGroup` | chi-doc (ô chọn, tên nhóm, kiểm nhóm) | ĐÃ có | dùng nguyên |
| `Hotel` | chi-doc (ô lọc Khách sạn) | ĐÃ có | dùng nguyên |
| `Reservation` | chi-doc (đếm `PartnerId` — R-03-02-20) | ĐÃ có | repository THÊM `CountByPartnerAsync` |
| `PartnerReceipt` | chi-doc (đếm `PartnerId` — DC-12) | ĐÃ có | repository THÊM `CountByPartnerAsync` [AI-PROPOSED, DEVIATION D1] |

## 4. Entity tree

```
Partner (root, IAggregateRoot, IHotelScoped)   — sở hữu; KHÔNG con
├── (đọc) PartnerGroup@Main   — nhóm nguồn khách cùng khách sạn (R-03-02-3)
├── (đọc) Reservation@Main    — đếm PartnerId (R-03-02-20)
├── (đọc) PartnerReceipt@Main — đếm PartnerId (DC-12)
└── (lookup) Hotel@Main       — ô lọc Khách sạn (VW-07)
```

## 5. Functions / Endpoints (mức nghiệp vụ)

18 endpoint (≤ 25, R35). Mỗi action đúng MỘT quyền: đọc ⇒ `Index`; Thêm / Sửa / Đặt Sử dụng / Ngừng sử dụng / Nhập ⇒ `Edit`; Xoá / Xoá hàng loạt ⇒ `Delete`; Xuất ⇒ `Export`. Không có quyền `Detail` (đã bỏ khỏi sso-079 2026-12-03 — không endpoint nào dùng).

### 5.1 SearchPaged
Lọc: Mã / MST (một ô, khớp `Code` HOẶC `TaxCode`), Tên, Mã số thuế, Điện thoại, Email, Địa chỉ (chứa chuỗi), Trạng thái, Khách sạn (`HotelId`, trống = khách sạn của vai trò). KHÔNG lọc theo nhóm (R-03-02-31). 50 dòng, tối đa 100, `Id` giảm dần. Khách sạn khác ⇒ đọc chéo CHỈ-ĐỌC (R-03-02-2), sắp + cắt trang trong bộ nhớ [AI-PROPOSED]. Mỗi dòng kèm tên khách sạn, tên nhóm, `IsDefault`, cờ `EmailInvalid` (email đã lưu sai dạng).

### 5.2 Count
Hàng chip Tất cả · Sử dụng · Không sử dụng theo cùng bộ lọc (bỏ cột Trạng thái), cùng quy tắc đọc chéo.

### 5.3 GetById
Nạp bản ghi mới nhất trước khi mở hộp sửa; không còn ⇒ «Dữ liệu không tồn tại»; khách sạn khác ⇒ 403. `EmailInvalid = true` ⇒ giao diện hiện «Email cũ sai dạng, hãy sửa hoặc xoá» (R-03-02-12).

### 5.4 SearchHotels
Mọi khách sạn đang Sử dụng + khách sạn của vai trò (`IsCurrent`), tối đa 10 mục khớp từ khoá (R-03-02-2, VW-07).

### 5.5 SearchGroups
Nhóm nguồn khách đang Sử dụng của khách sạn của vai trò, tối đa 10 mục khớp Mã / Tên (R-03-02-3). Giao diện lấy tên nhóm đang gắn (kể cả đã Ngừng) từ DTO khi sửa. Danh sách rỗng ⇒ ghi chú «Khách sạn chưa có nhóm nguồn khách; hãy tạo nhóm trước» (UI M2).

### 5.6 GetDefaultStatus
Khách sạn đang xem đã có đối tác mặc định chưa — nuôi dải cảnh báo R-03-02-27 (cả chế độ chỉ đọc).

### 5.7 FindDuplicates
Nhập: `Name`, `TaxCode`, `Phone`, `Id` (đang sửa). Trả đối tác CÙNG khách sạn (kể cả Ngừng sử dụng) trùng MỘT trong ba (R-03-02-8), kèm cờ cột nào trùng, `Id` giảm dần, tối đa 100 [AI-PROPOSED: trần]. Khi `Id` có: loại trừ chính nó, và chỉ tìm khi một trong ba giá trị ĐỔI so với đang lưu (R-03-02-10).

### 5.8 Create
Nhập: Nhóm*, Mã*, Tên*, Mã số thuế, Điện thoại, Email, Địa chỉ, Trạng thái (mặc định true — R-03-02-18), `HotelId` (tuỳ chọn, đối chiếu), `ConfirmWarnings`. Thứ tự: khách sạn của lệnh (403) → bắt buộc / độ dài (R-03-02-4/6/11) → Email (R-03-02-12) → nhóm cùng khách sạn đang Sử dụng (R-03-02-3) → trùng Mã «Mã đã tồn tại» (R-03-02-5) → đối tác mặc định (R-03-02-22/24) → trùng mềm: chưa xác nhận ⇒ không ghi, trả `Field = ConfirmWarnings` kèm câu đếm (R-03-02-9) → ghi + nhật ký một dòng mỗi trường cùng giao dịch SERIALIZABLE; nhóm được ĐỌC LẠI trong giao dịch ghi (bị Ngừng / xoá chen ⇒ cùng lỗi nhóm, không ghi; bế tắc 1205 ⇒ CONCURRENT_WRITE — A-145) (R-03-02-29/30). ĐÂY LÀ ĐƯỜNG THÊM DUY NHẤT (form, Nhập Excel, module #20).

### 5.9 Edit
Như Create, loại trừ chính nó; `ExpectedUpdatedDate` bắt buộc — mốc khoá lạc quan của bản ghi lúc mở hộp (thiếu ⇒ «Thiếu mốc thời gian…»; lệch, hoặc người khác sửa / bật-tắt hàng loạt / xoá chen giữa lúc nạp và lúc lưu — `UpdatedDate` là concurrency token ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại», không ghi; A-140 C2, A-141); `Status` bắt buộc gửi; đối tác mặc định không tắt được (R-03-02-24); Email chỉ kiểm khi ĐỔI (R-03-02-12); nhóm: giữ nguyên nhóm đang gắn thì không đòi còn Sử dụng, đổi nhóm thì nhóm mới phải đang Sử dụng [AI-PROPOSED — DDL «nhóm đang Sử dụng khi chọn mới»] — nhóm ĐỌC LẠI trong giao dịch ghi SERIALIZABLE (A-145); trùng mềm chỉ khi đổi Tên / MST / Điện thoại (R-03-02-10); đổi nhóm không đổi đơn đã có (R-03-02-17); không trường nào đổi ⇒ không ghi.

### 5.10 Delete
Đối tác mặc định ⇒ từ chối «Đối tác mặc định không xoá được» (R-03-02-24). Nạp bản ghi + đếm lại `Reservation` + `PartnerReceipt` + xoá trong MỘT giao dịch SERIALIZABLE (§9.7; bế tắc ⇒ CONCURRENT_WRITE); > 0 ⇒ «Không thể xoá vì đã có N bản ghi khác sử dụng» (R-03-02-20); = 0 ⇒ xoá thật + nhật ký (R-03-02-21: hộp xác nhận ở giao diện).

### 5.11 CountReferences · 5.12 CountReferencesBatch
Số tham chiếu theo bảng (một dòng) / theo dòng đã chọn, cho hộp đếm-trước.

### 5.13 BatchDelete · 5.14 BatchActivate · 5.15 BatchDeactivate
Từng dòng, tối đa 100 (R-03-02-35). Xoá: dòng mặc định ⇒ `DEFAULT_PROTECTED`, dòng còn tham chiếu ⇒ `IN_USE`. Ngừng: dòng mặc định ⇒ `DEFAULT_PROTECTED`. Dòng không còn / khách sạn khác ⇒ `NOT_FOUND`. Nhật ký lô: một dòng tổng kết (DEVIATION D2). Xoá lô đếm tham chiếu TRONG giao dịch lô SERIALIZABLE (`ValidateInTransaction`); bật / tắt đặt mốc `CatalogEditStamp.Next(…, ctx.Now)`; bế tắc ⇒ `CONCURRENT_WRITE`, token ⇒ `ERR-STATE` theo dòng (A-141).

### 5.16 Export
Quyền `Export`, CHỈ khách sạn của vai trò (khách sạn khác ⇒ 403, cả hai chế độ); toàn bộ theo bộ lọc hoặc đã chọn; cột Mã · Tên · Nhóm nguồn khách · Mã số thuế · Điện thoại · Email · Địa chỉ · Trạng thái · Ngày tạo · Ngày sửa (R-03-02-33).

### 5.17 ImportTemplate · 5.18 Import
Quyền `Edit`, chỉ THÊM mới vào khách sạn của vai trò; cột Mã* · Tên* · Mã nhóm nguồn khách* · Mã số thuế · Điện thoại · Email · Địa chỉ · Trạng thái (R-03-02-34). Mỗi dòng ghi qua `Create` (cùng luật). Trùng Mã (CSDL hoặc tệp) = LỖI dòng. Trùng Tên / MST / Điện thoại và thiếu MST / Địa chỉ, MST không đủ 10 hoặc 13 chữ số = CẢNH BÁO nối vào lời nhắn của dòng hợp lệ, vẫn nhập [AI-PROPOSED: cách hiển thị; khung nhập không có mức cảnh báo riêng].

### 5.19 VW-09 (hợp đồng nội bộ, không endpoint) — R-03-02-25/26
`IPartnerDirectory` qua DI: tìm nhanh (≤ 20 đối tác đang Sử dụng khớp `Code`, `Name`, `Email`, `Phone`, `Address`; kèm nhóm, `TaxCode`, `IsDefault`), liệt kê phân trang 50 / 100 mọi trạng thái, tra theo `Id`. Bắt buộc `HotelId`; khác khách sạn của vai trò ⇒ 403 [AI-PROPOSED: giai đoạn 1 bên gọi luôn ở khách sạn đang mở]; chỉ cột nhóm (a) (không cột kiểm toán).

## 6. Validation rules

Trích mã: bắt buộc / độ dài / cắt khoảng trắng R-03-02-4/6/11 («Bắt buộc nhập», «Tối đa N ký tự») · Mã duy nhất R-03-02-5 · Email R-03-02-12 («Email không hợp lệ», định dạng theo `PTCore.Common.EmailRules` — DEVIATION D3) · nhóm R-03-02-3 («Nhóm nguồn khách không hợp lệ» [AI-PROPOSED câu chữ]) · MST 10 / 13 chữ số CHỈ cảnh báo R-03-02-13 · sắp / trang R-03-02-31. Giá trị rỗng sau khi cắt ⇒ lưu NULL (`TaxCode`, `Phone`, `Email`, `Address`) [AI-PROPOSED]. Lệnh Sửa: `Status` là `bool?` + `[Required]` (lessons #13).

## 7. Permission matrix

`Partner/Index` (SearchPaged · Count · GetById · SearchHotels · SearchGroups · GetDefaultStatus · FindDuplicates · CountReferences · CountReferencesBatch) · `Edit` (Create · Edit · BatchActivate · BatchDeactivate · ImportTemplate · Import) · `Delete` (Delete · BatchDelete) · `Export` (Export). Không đăng ký `Detail` (bỏ 2026-12-03, dev chốt). Script SSO `scripts/sql/2026-11-26_sso-079_partner.sql` (menu «Đối tác»). SRS mã `M03-F02-*` chỉ để truy vết (A-09).

## 8. State machine

Không có. `Status` là cờ sử dụng.

## 9. Edge cases

### 9.1 Trùng Mã
Theo khách sạn, không phân biệt hoa thường, sau khi cắt khoảng trắng, kể cả Ngừng sử dụng (R-03-02-5). Hai khách sạn được trùng mã.
### 9.2 Đối tác mặc định
Chỉ tạo Mã `KHACH_LE` (mọi kiểu hoa thường / khoảng trắng) khi khách sạn chưa có đối tác mặc định ⇒ `IsDefault` true (R-03-02-22). Tạo `KHACH_LE` với Trạng thái tắt trong tình huống đó ⇒ từ chối «Đối tác mặc định không ngừng sử dụng được» (CHECK DB) [AI-PROPOSED]. Sửa Mã của đối tác khác thành `KHACH_LE` KHÔNG bật cờ; sửa Mã của đối tác mặc định không tắt cờ. Hai request tạo đồng thời ⇒ chỉ mục duy nhất chặn, báo «Mã đã tồn tại hoặc khách sạn đã có đối tác mặc định».
### 9.3 Module #20 Customer
«Tạo đối tác từ khách này» gọi `IPartnerService.Create`; luật riêng R-03-03-56 (từ chối `KHACH_LE`, `Status` true) do #20 kiểm TRƯỚC bằng `PartnerRules.IsDefaultCode`.
### 9.4 Đọc chéo khách sạn
Chỉ SearchPaged · Count · GetDefaultStatus; khách sạn xem phải đang Sử dụng. GetById / FindDuplicates / CountReferences không đọc chéo. SearchPaged / Count: trần 1000 đối tác khớp bộ lọc (như PartnerGroup — dev chốt 2026-12-03); quá ⇒ «… hãy lọc hẹp hơn …» (field `HotelId`). Hàm đọc chéo không phân trang ở CSDL — backlog.
### 9.5 Ghi vào khách sạn khác
Create / Edit mang `HotelId` khác ⇒ 403; theo Id khách sạn khác ⇒ 403; hàng loạt ⇒ NOT_FOUND từng dòng; Xuất ⇒ 403; `PartnerGroupId` của khách sạn khác ⇒ 403.
### 9.6 Email cũ sai dạng
Lưu được khi `Email` không đổi (so sau khi cắt khoảng trắng); đổi sang giá trị sai ⇒ chặn (R-03-02-12).
### 9.7 Xoá khi có tham chiếu phát sinh giữa lúc đếm và ghi
Xoá đơn và Xoá lô đếm lại trong giao dịch xoá ở mức SERIALIZABLE (khoá khoảng của phép đếm giữ tới khi commit) — KHÔNG còn «khe chấp nhận» (dev chốt 2026-12-03, A-141 / A-142). Bế tắc 1205 ⇒ «ghi cùng lúc, thử lại» (CONCURRENT_WRITE), không ghi gì.
### 9.8 Bản ghi không còn
«Dữ liệu không tồn tại».
### 9.9 Nhập Excel
Ô MST / Điện thoại nên định dạng Văn bản (ô số mất số 0 đầu — ghi ở ghi chú mẫu). Lượt Kiểm tra và lượt Nhập dùng chung bộ giải ô, cùng kiểm tra và cùng cảnh báo (lessons #15).
### 9.10 Không có dữ liệu khởi tạo
Không seed (R-03-02-23, R-03-02-29).

## 10. Notes

- Soát chéo với #20: `IPartnerService.Create(CreatePartnerCommand, ct)` + `PartnerRules`.
- Không ẩn danh hoá đối tác (R-03-02-28); không cột Ghi chú (R-03-02-32); `Reservation.PartnerGroupId` giữ nguyên khi đổi nhóm (R-03-02-17); ẩn đối tác Ngừng khỏi ô chọn ở đơn mới là việc của MOD-06 (R-03-02-19, VW-09 tìm nhanh chỉ trả `Status` true).

## 11. CategoryData

KHÔNG enum, KHÔNG sqlCache (entity theo khách sạn — A-84). Ô chọn nạp qua API có phạm vi.

## 12. Screen inventory

Giao diện đã `[dev duyệt 2026-11-21]` (mục Giao diện F-03-02; chỗ trái R-03-02-33…36 thì theo quy tắc). Feature `features/main/partner`.

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `PartnerList` (M1) | `list` | 50 / 100 dòng; ô chọn dòng; cột Khách sạn (lọc chọn MỘT) · Nhóm nguồn khách (KHÔNG lọc) · Mã / MST (một ô hai dòng) · Tên (pill «Mặc định») · Điện thoại · Email · Trạng thái; Địa chỉ, Ngày tạo, Ngày sửa ẩn mặc định; chip trạng thái; dải cảnh báo R-03-02-27 (kèm «Thêm đối tác», không có khi chỉ đọc); Thêm mới · Xuất Excel · Nhập Excel · Lịch sử; `Hành động (N)`: Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt. Khách sạn khác ⇒ CHỈ ĐỌC: khoá Thêm mới · Sửa · hàng loạt · Nhập · XUẤT | SearchPaged, Count, SearchHotels, GetDefaultStatus, Export, ImportTemplate, Import, CountReferencesBatch, BatchDelete, BatchActivate, BatchDeactivate | mở M2 |
| `PartnerForm` (M2) | `form-dialog` · dual · `lg` | 2 nhóm: «Thông tin chính» Nhóm nguồn khách* (đầu tiên), Mã*, Tên*, Mã số thuế; «Liên hệ và trạng thái» Điện thoại, Email, Địa chỉ, Trạng thái (khoá với đối tác mặc định + ghi chú); cảnh báo mềm dưới ô R-03-02-13; KHÔNG nút tra cứu; Xoá chỉ khi sửa, ẩn với đối tác mặc định | GetById, SearchGroups, FindDuplicates, Create, Edit, Delete | mở từ M1 |
| `PartnerDeleteConfirm` (M3) | `confirm` · `sm` | Đếm trước; > 0 ⇒ báo chặn + gợi ý tắt Trạng thái; = 0 ⇒ «Xoá đối tác [Tên]?» | CountReferences, Delete | từ M2 |
| `PartnerDuplicateConfirm` (M4) | `confirm` tự dựng · `lg` | Bảng đối tác trùng (Mã · Tên · MST · Điện thoại · Ngày tạo, cột trùng in đậm); Thêm: «Dùng đối tác này» / «Vẫn tạo mới»; Sửa: «Quay lại» / «Vẫn lưu»; Esc / nền không đóng | FindDuplicates, Create, Edit | từ M2 |
| (Nhập Excel · xoá hàng loạt) | hộp của LÕI | `GImportDialog` · `createGuardedBulkConfirm` | ImportTemplate, Import, BatchDelete | từ M1 |

**Luồng lưu M2/M4:** Lưu ⇒ gửi `Create` / `Edit` trước (chưa xác nhận): máy chủ kiểm lỗi cứng (bắt buộc, Email, nhóm, trùng Mã) rồi mới tìm trùng mềm (F-03-02 luồng Thêm bước 3–4, Sửa bước 3). Chỉ khi phản hồi `Field = ConfirmWarnings` mới gọi `FindDuplicates` ⇒ M4; đồng ý ⇒ gửi lại `ConfirmWarnings = true`. Danh sách trùng trả về rỗng (dữ liệu đổi giữa hai lượt) ⇒ hiện câu của máy chủ, không ghi.
**Hàng chip:** cột Trạng thái (bool, chọn đơn). **Danh sách (R83):** không `exclude`.

## Truy vết

| R | Ở đâu |
|---|---|
| R-03-02-1/2/33 | 5.1, 5.16, 9.4, 9.5 |
| R-03-02-3…12 | 5.5, 5.7–5.9, §6 |
| R-03-02-13 | form (cảnh báo FE), 5.18 (cảnh báo nhập) |
| R-03-02-14…16, 36 | HOÃN |
| R-03-02-17…19 | §10 |
| R-03-02-20/21 | 5.10–5.13 |
| R-03-02-22…24, 27 | 5.6, 5.8–5.10, 9.2 |
| R-03-02-25/26 | 5.19 |
| R-03-02-28…32 | 5.8, 5.1, §10 |
| R-03-02-34/35 | 5.13–5.18 |

## 📋 Dev verify checklist

- [ ] D1: xoá đếm cả `PartnerReceipt` ngoài `Reservation`?
- [x] D2: thao tác hàng loạt chỉ ghi MỘT dòng nhật ký tổng kết của khung — ngoại lệ của R-03-02-30 (dev chốt 2026-11-26).
- [ ] D3: định dạng Email theo `EmailRules` của lõi (chặt hơn chữ R-03-02-12)?
- [ ] Giữ nguyên nhóm đã Ngừng sử dụng khi sửa đối tác (5.9)?
- [ ] `KHACH_LE` + Trạng thái tắt khi chưa có mặc định ⇒ từ chối (9.2)?

Đã `status: reviewed` (dev chốt 2026-11-26) → chạy `/analyst Module:Partner`.
