---
module: PartnerGroup
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-23
generator: /spec-prep
status: reviewed
---

# PRD — PartnerGroup (Nhóm đối tác / nhóm nguồn khách)

> Đầu vào: `prep-prompt.md` (DEV CHỐT 2026-11-23, KHÔNG sửa; THẮNG prompt module và mục Giao diện cũ) · chức năng `_architecture/features/F-03-01-nhom-nguon-khach.md` (R-03-01-1…22 — nguồn chân lý, KHÔNG chép lại, chỉ trích mã) · `_architecture/_session/decisions.md` A-93 / A-88 / A-84 · DDL `_architecture/sql-table/PartnerGroup.sql` (+ `Partner.sql`, `Reservation.sql`, `TicketPriceForDay|ForHour|EALCheckIn.sql`, `Hotel.sql` chỉ đọc).
> `status: reviewed` vì dev «hốt hết theo đề xuất» (2026-11-23); điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`. Khuôn cùng loại đã chạy: `Zone` (#8: danh mục THEO KHÁCH SẠN, bool `Status`, list chuẩn đầy đủ, đếm tham chiếu) — KHÁC Zone: không enum `Type`, có cờ `IsOta`, sắp mặc định `Id` giảm dần, Ngừng sử dụng KHÔNG chặn / KHÔNG cảnh báo, và ĐỌC CHÉO khách sạn CHỈ-ĐỌC ở ô lọc Khách sạn.

## 0. Executive Summary

- **Mục đích:** danh mục nhóm đối tác (kênh bán: Khách lẻ, Đại lý, OTA…) của MỘT khách sạn; khoá tra bảng giá khi đặt phòng (MOD-04) và nhóm mà mỗi đối tác (F-03-02) thuộc về; cờ `IsOta` cho MOD-09 (R-03-01-16, R-03-01-17).
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 4 cột nghiệp vụ + `HotelId` + 4 cột kiểm toán). Điểm khó DUY NHẤT: ô lọc **Khách sạn = ĐỌC CHÉO tường minh CHỈ-ĐỌC** (R-03-01-2; A-93 mục 1).
- **Rủi ro chính:** (1) đọc chéo phải đi bằng `ICrossHotelReadRepository.GetAllFromHotelAsync` (đường TƯỜNG MINH có sẵn của H1), KHÔNG nới repository mặc định / `HotelContext`; (2) mọi lệnh GHI chỉ ở khách sạn của vai trò — lệnh mang `HotelId` khác ⇒ 403 (A-84); (3) `Partner` CHƯA có model ⇒ tạo tối thiểu chỉ để đếm (module #19 sẽ sở hữu).
- **Ngoài phạm vi:** controller / dịch vụ / DTO của `Partner` (module #19); ô chọn nhóm cho đối tác / bảng giá (module đó nạp qua API có phạm vi, chỉ nhóm `Status = true` — R-03-01-11); VW-09 cho MOD-09 (giai đoạn sau).

## 1. Mục đích

Quản lý nhóm đối tác của khách sạn đang làm việc: thêm / sửa / xoá thật, ngừng sử dụng, nhập / xuất Excel, thao tác nhiều dòng. `HotelId` KHÔNG do giao diện chọn để GHI — máy chủ suy từ vai trò (A-83); lệnh Thêm / Sửa có thể mang `HotelId` (= khách sạn giao diện đang xem) chỉ như LỰA CHỌN để đối chiếu, khác khách sạn của vai trò ⇒ 403 (R-03-01-1, A-88 cùng khuôn). Màn là MÀN RIÊNG trong menu (route `partner-group`). Ô lọc Khách sạn cho XEM nhóm của khách sạn khác (mỗi lần MỘT khách sạn Sử dụng) ở chế độ CHỈ ĐỌC (R-03-01-2).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-03-01-18, A-59)
naturalKey: (không dùng shorthand Code)   # Code sửa được sau khi tạo (R-03-01-9) → xem §10
permission: standard+export  # Index / Edit / Delete + Export; Import dùng Edit (R67); hàng loạt theo quyền hành động đơn
volume: small              # vài nhóm / khách sạn — KHÔNG categoryData (entity theo khách sạn, A-84 mục 4)
scope: hotel               # IHotelScoped (HotelId từ vai trò — A-83); đọc chéo CHỈ qua ICrossHotelReadRepository
```

## 3. SQL DDL

Nguồn: `_architecture/sql-table/PartnerGroup.sql` (KHÔNG dán lại). Kiểu cột chép nguyên văn ở `model.yaml`: `Code nvarchar(50)`, `Name nvarchar(200)`, `Status bit DEFAULT 1`, `IsOta bit DEFAULT 0`, audit 4 cột; duy nhất `(HotelId, Code)` và `(HotelId, Name)` — chỉ mục thường, KHÔNG lọc `Status`.

### Bảng dùng chung (tự tạo nếu thiếu — luật B1–B2)

| Bảng | Vai trò | Hiện trạng | Việc |
|---|---|---|---|
| `Partner` | chi-doc (đếm `PartnerGroupId`) | CHƯA có model | TẠO tối thiểu: entity + EF + repository + `DbSet` (đủ cột theo DDL để #19 dùng nguyên); KHÔNG controller / dịch vụ / DTO |
| `Reservation` | chi-doc | ĐÃ có (repository thường — không `IHotelScoped`) | THÊM `CountByPartnerGroupAsync` |
| `TicketPriceForDay` · `TicketPriceForHour` · `TicketPriceEALCheckIn` | chi-doc | ĐÃ có (có phạm vi khách sạn) | THÊM `CountByPartnerGroupAsync` mỗi repository |
| `Hotel` | lookup (ô chọn Khách sạn) | ĐÃ có (`IHotelRepository`, KHÔNG `HotelId`) | dùng nguyên |

## 4. Entity tree

```
PartnerGroup (root, IAggregateRoot, IHotelScoped)   — sở hữu; KHÔNG con
├── (đọc) Partner@Main            — đếm Partner.PartnerGroupId (R-03-01-13, DC-12)
├── (đọc) Reservation@Main        — đếm Reservation.PartnerGroupId
├── (đọc) TicketPriceForDay / TicketPriceForHour / TicketPriceEALCheckIn — đếm PartnerGroupId
└── (lookup) Hotel@Main           — ô lọc Khách sạn (chỉ Status = true — VW-07)
```

## 5. Functions / Endpoints (mức nghiệp vụ)

Số endpoint = 15 (≤ 25, R35). Mọi action đúng MỘT quyền (R67/R73): đọc / đếm / danh sách khách sạn ⇒ `Index`; Thêm / Sửa / Đặt Sử dụng / Ngừng sử dụng hàng loạt / Nhập ⇒ `Edit`; Xoá / Xoá hàng loạt ⇒ `Delete`; Xuất ⇒ `Export`. KHÔNG đăng ký quyền `Detail` (không endpoint nào dùng — bỏ 2026-12-03, A-145; decisions #12).

### 5.1 SearchPaged
Nhập: Mã, Tên (chứa, không phân biệt hoa thường), Nhóm OTA (có / không), Trạng thái, Khách sạn (`HotelId`, trống = khách sạn của vai trò), phân trang, sắp xếp. Hành vi: (1) khách sạn xem = khách sạn của vai trò ⇒ đọc bằng repository có phạm vi; (2) khác ⇒ kiểm khách sạn tồn tại và đang Sử dụng (không thì từ chối «Khách sạn không hợp lệ»), rồi ĐỌC CHÉO tường minh bằng `GetAllFromHotelAsync` kèm cùng bộ lọc, sắp + cắt trang trong bộ nhớ (số nhóm mỗi khách sạn rất ít) [AI-PROPOSED: `GetAllFromHotelAsync` không có phân trang]. Mặc định 50 dòng, tối đa 100, `Id` giảm dần (R-03-01-20). Kết quả kèm tên khách sạn đang xem. Quyền Index (cũng là quyền đọc chéo — prep-prompt mục 1).

### 5.2 Count
Hàng chip Tất cả · Sử dụng · Ngừng sử dụng kèm số đếm, theo cùng bộ lọc (bỏ cột Trạng thái); cùng quy tắc đọc chéo như 5.1.

### 5.3 GetById
Nạp bản ghi mới nhất theo Id trước khi mở hộp sửa; không còn ⇒ «Dữ liệu không tồn tại»; của khách sạn khác ⇒ 403 (hàm THEO ID — A-84 mục 5). Không dùng cho đọc chéo (chế độ chỉ đọc không mở hộp sửa).

### 5.4 SearchHotels
Danh sách khách sạn cho ô lọc: MỌI khách sạn đang Sử dụng (VW-07), tối đa 10 mục khớp `key` (Mã / Tên, trống = 10 đầu theo Mã); mục `IsCurrent = true` là khách sạn của vai trò (luôn có mặt dù ở trạng thái nào). Khách sạn Ngừng sử dụng KHÔNG có trong danh sách (R-03-01-2). Quyền Index.

### 5.5 Create
Nhập: Mã, Tên, Nhóm OTA (mặc định false), Trạng thái (mặc định true), `HotelId` (tuỳ chọn — hộp FE gửi khách sạn ĐÃ BIẾT lúc mở: đang xem, hoặc khách sạn của vai trò; khác null — A-145). Hành vi: `HotelId` mang theo khác khách sạn của vai trò ⇒ 403 (HOTEL_MISMATCH); bỏ khoảng trắng đầu / cuối Mã + Tên rồi kiểm bắt buộc, độ dài (R-03-01-3/4); trùng Mã rồi Tên trong khách sạn, không phân biệt hoa thường, kể cả Ngừng sử dụng ⇒ lỗi dưới đúng ô (R-03-01-5/6/8); ghi kèm `HotelId` từ vai trò, `CreatedDate`, `CreatedUser` (R-03-01-18) + nhật ký MỘT dòng mỗi trường cùng giao dịch (R-03-01-19). Đây cũng là đường ghi MỖI DÒNG của Nhập Excel.

### 5.6 Edit
Nhập: Id, Mã, Tên, Nhóm OTA, Trạng thái (cả hai cờ BẮT BUỘC — không mặc định, lessons #13), `ExpectedUpdatedDate` (mốc lúc mở hộp = `UpdatedDate ?? CreatedDate`, bắt buộc — A-140 C2), `HotelId` tuỳ chọn. Thứ tự kiểm: khách sạn lệnh ⇒ NOT_FOUND / khách sạn khác (403) ⇒ mốc (thiếu ⇒ từ chối; lệch / người khác ghi chen ⇒ ERR-STATE `field = ExpectedUpdatedDate`, không ghi) ⇒ bắt buộc cờ ⇒ định dạng ⇒ trùng loại trừ chính nó. Mã sửa được (R-03-01-9); `HotelId` bất biến (R-03-01-1); đổi cờ `IsOta` luôn được (R-03-01-16); tắt Trạng thái KHÔNG bị chặn, KHÔNG đếm, KHÔNG cảnh báo (R-03-01-12). Nhật ký MỘT dòng mỗi trường đổi cũ → mới, kể cả `IsOta`; không trường nào đổi ⇒ không ghi.

### 5.7 Delete
Đếm lại tham chiếu ở máy chủ (DC-12) trong giao dịch xoá: `Partner`, `Reservation`, `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceEALCheckIn`; tổng > 0 ⇒ chặn «Không thể xoá vì đã có N bản ghi khác sử dụng» (R-03-01-13); = 0 ⇒ xoá thật + nhật ký (R-03-01-14). Mã / Tên của nhóm đã xoá thật dùng lại được (R-03-01-7).

### 5.8 CountReferences · 5.9 CountReferencesBatch
Trả số tham chiếu theo bảng (CountReferences/{id}) hoặc theo từng dòng đã chọn (CountReferencesBatch, MỌI trạng thái) để giao diện chặn / cảnh báo TRƯỚC khi Xoá / Xoá hàng loạt (recipe B24). KHÔNG dùng cho Ngừng sử dụng (R-03-01-12). Id khách sạn khác ⇒ 403 (hàm THEO ID).

### 5.10 BatchDelete · 5.11 BatchActivate · 5.12 BatchDeactivate
Từng dòng độc lập, tối đa 100 dòng / lô. BatchDelete (cần xác nhận không hoàn tác): dòng còn tham chiếu ⇒ IN_USE (cùng câu 5.7), dòng không còn / thuộc khách sạn khác ⇒ NOT_FOUND (bộ lọc phạm vi — A-84 mục 5, cùng khuôn Zone), dòng hợp lệ vẫn xoá. BatchActivate / BatchDeactivate: đặt `Status`, bỏ qua dòng đã ở đúng trạng thái; Ngừng sử dụng hàng loạt KHÔNG chặn, KHÔNG cảnh báo (R-03-01-12). Nhật ký lô = MỘT dòng tổng kết của executor (xem DEVIATION D2).

### 5.13 Export · 5.14 ImportTemplate · 5.15 Import
Export: chế độ bộ lọc (kể cả đang xem khách sạn khác — chỉ ĐỌC) và «Xuất đã chọn» (chỉ khách sạn của vai trò); cột Mã · Tên · Nhóm OTA · Trạng thái · Ngày tạo · Ngày sửa. Import: khung lõi `CatalogImportBase`, bốn cột Mã · Tên · Nhóm OTA · Trạng thái (trống ⇒ 0 / 1), mỗi dòng ghi qua `Create` (HotelId = vai trò; tệp KHÔNG có cột khách sạn); kiểm trùng trong khách sạn của vai trò và giữa các dòng tệp (R85).

## 6. Validation rules

Trích mã, không chép: bắt buộc / độ dài / bỏ khoảng trắng R-03-01-3, 4 · trùng Mã / Tên R-03-01-5, 6, 7, 8 · `Status` mặc định R-03-01-10 · `IsOta` R-03-01-16 · sắp / trang R-03-01-20. Lệnh Sửa: `IsOta` và `Status` kiểu `bool?` + `[Required]` (lessons #13). `HotelId` ở lệnh Thêm / Sửa: `int?`, KHÔNG ghi vào entity.

## 7. Permission matrix

`PartnerGroup/Index` (SearchPaged · Count · GetById · SearchHotels · CountReferences · CountReferencesBatch) · `Edit` (Create · Edit · BatchActivate · BatchDeactivate · ImportTemplate · Import) · `Delete` (Delete · BatchDelete) · `Export` (Export) — KHÔNG `Detail` (bỏ 2026-12-03, A-145). Script SSO `scripts/sql/2026-11-23_sso-076_partner-group.sql` (menu «Nhóm đối tác»).

## 8. State machine

Không có. `Status` là cờ sử dụng, không vòng đời.

## 9. Edge cases

### 9.1 Trùng Mã hoặc Tên
Theo khách sạn, không phân biệt hoa thường, kể cả Ngừng sử dụng (R-03-01-5/6/8); hai khách sạn khác nhau được trùng mã. Câu báo là câu của `DuplicateValidator` lõi «Mã nhóm đối tác 'X' đã tồn tại» đặt dưới đúng ô — khác chữ rút gọn của R-03-01-8, cùng ý (như Zone).
### 9.2 Dùng lại Mã / Tên sau khi xoá
Nhóm xoá thật dùng lại được; nhóm chỉ Ngừng sử dụng thì không (R-03-01-7).
### 9.3 Đọc chéo khách sạn ⚠️ Verify
Chọn khách sạn khác ở ô lọc ⇒ lưới hiện nhóm của khách sạn đó CHỈ ĐỌC; chọn lại khách sạn đang mở ⇒ mở lại nút ghi. Khách sạn Ngừng sử dụng không có trong danh sách chọn; gọi thẳng `HotelId` của khách sạn Ngừng sử dụng / không tồn tại ⇒ từ chối. Đổi ô lọc không đổi `HotelId` của bản ghi nào.
### 9.4 Ghi vào khách sạn khác
Lệnh Thêm / Sửa mang `HotelId` khác khách sạn của vai trò ⇒ 403; Sửa / Xoá / GetById / CountReferences theo Id của khách sạn khác ⇒ 403; hàng loạt với Id khách sạn khác ⇒ từng dòng NOT_FOUND (không ghi); Nhập Excel luôn ghi vào khách sạn của vai trò. Đổi vai trò sang khách sạn khác khi hộp Thêm / Sửa đang mở: hộp gửi khách sạn lúc mở ⇒ máy chủ 403; hộp tự chặn Lưu / Xoá («Khách sạn đang làm việc đã đổi…», kiểm lại sau mỗi lượt chờ máy chủ) — chỉ khi khách sạn ĐỔI THẬT, làm mới tài khoản cùng khách sạn không chặn (A-145).
### 9.5 Đơn vị chưa gán khách sạn
Fail-closed (400 `HOTEL_NOT_ASSIGNED`) do bộ lọc toàn cục.
### 9.6 Ngừng sử dụng khi còn tham chiếu
KHÔNG chặn, KHÔNG cảnh báo (R-03-01-12); nhóm Ngừng sử dụng bị ẩn khỏi ô chọn mới ở module khác (R-03-01-11 — việc của module đó).
### 9.7 Xoá khi còn tham chiếu / có tham chiếu mới giữa lúc đếm và ghi
Đếm lại TRONG giao dịch xoá: xoá đơn ở mức SERIALIZABLE; xoá hàng loạt đếm ở bước `ValidateInTransaction` của lô (giao dịch SERIALIZABLE của lõi) — tham chiếu thêm vào giữa lúc kiểm và lúc ghi bị chặn (IN_USE), không lọt; hai lượt tranh chấp có thể bế tắc ⇒ lượt sau bị huỷ cả lượt, người dùng làm lại (A-140 C3, lessons #26; không khoá ngoại vật lý — A-60).
### 9.8 Sửa hoặc xoá bản ghi không còn
«Dữ liệu không tồn tại». Sửa: người khác ghi / xoá chen giữa lúc nạp và lưu ⇒ ERR-STATE (nạp lại). Xoá: DELETE chạm 0 dòng ⇒ đọc lại — còn ⇒ ERR-STATE, mất ⇒ «Dữ liệu không tồn tại»; bế tắc 1205 ở Xoá đơn / lô ⇒ «ghi cùng lúc, thử lại» (A-145).
### 9.9 Cờ `IsOta`
Đổi mọi lúc, không hộp xác nhận, không đổi đơn / giá đã có (R-03-01-16).
### 9.10 Không có dữ liệu khởi tạo
KHÔNG seed (R-03-01-21); khách sạn rỗng ⇒ «Chưa có nhóm đối tác» + nút «Thêm nhóm đối tác».
### 9.11 Cỡ trang
Mặc định 50, tối đa 100 (R-03-01-20); sắp mặc định `Id` giảm dần.
### 9.12 Xuất / Nhập Excel
Xuất theo bộ lọc + thứ tự đang sắp, hoặc theo dòng đã chọn; Nhập chỉ THÊM mới, dòng lỗi báo theo số dòng.
### 9.13 Nhật ký lô
MỘT dòng tổng kết cho cả lô (khung `BatchActionExecutor`); nguồn đòi từng dòng như thao tác đơn (A-67) ⇒ DEVIATION D2 [NEEDS CONFIRMATION].

## 10. Notes

- **Cách đọc chéo:** `IPartnerGroupRepository` khai thêm `ICrossHotelReadRepository<PartnerGroup>`; dịch vụ gọi `GetAllFromHotelAsync(viewHotelId, predicate)` CHỈ khi `viewHotelId` ≠ khách sạn của vai trò và khách sạn đó đang Sử dụng. Nợ bảo mật đã ghi ở lõi (A-84 vòng ba mục 6a: hàm không kiểm quyền ở khách sạn nguồn — hợp lệ giai đoạn 1, D12 luồng phẳng) — nhắc lại ở `backlog.md`.
- **HotelId ở lệnh ghi:** theo khuôn A-88 (`hotelId` chỉ là LỰA CHỌN; khác khách sạn của vai trò ⇒ ghi `Violation` + `HotelAccessDeniedException` ⇒ 403). Máy chủ KHÔNG bao giờ ghi giá trị này vào entity.
- Mã sửa được: module khác tham chiếu theo `Id`.

## 11. CategoryData

KHÔNG enum, KHÔNG sqlCache (entity theo khách sạn — A-84 mục 4). Ô lọc Khách sạn nạp qua API `SearchHotels` (select-api).

## 12. Screen inventory

**4 màn** (giao diện đã `[dev duyệt 2026-11-21]` + khác biệt chốt ở prep-prompt 2026-11-23): 2 màn top-level + 1 hộp xác nhận bespoke (extraScreens, STUB) + hộp Nhập Excel và hộp xoá hàng loạt / kết quả của LÕI (không khai thành màn). Feature dựng ở `features/main/partner-group` — route FE `partner-group` (route BE `api/main/PartnerGroup`). Mọi màn ĐƠN GIẢN ⇒ KHÔNG nợ UI/UX, KHÔNG CSS riêng.

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `PartnerGroupList` (G1) | `list` | Danh sách 50 dòng (tối đa 100); ô chọn dòng đầu tiên (trang hiện tại); tìm ở tiêu đề cột: Khách sạn (chọn MỘT; để trống = khách sạn đang mở, máy chủ suy ra từ vai trò), Mã, Tên, Nhóm OTA (có / không), Trạng thái; chip trạng thái; sắp `Id` giảm dần; nút trang Thêm mới · Xuất Excel · Nhập Excel · Lịch sử; nút dòng Sửa; menu `Hành động (N)`: Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (cuối). Chọn khách sạn khác ⇒ CHẾ ĐỘ CHỈ ĐỌC: dải «Đang xem khách sạn <tên> (chỉ đọc)», khoá Thêm mới · Sửa · hàng loạt · Nhập Excel; Xuất Excel theo bộ lọc vẫn dùng được | SearchPaged, Count, SearchHotels, Export, ImportTemplate, Import, CountReferencesBatch, BatchDelete, BatchActivate, BatchDeactivate | mở G2 / G3 |
| `PartnerGroupForm` (G2) | `form-dialog` · dual · `md` | Thêm / sửa: Mã* (≤ 50) · Tên* (≤ 200) · Nhóm OTA (ô tick, chú thích «Chỉ ảnh hưởng hoá đơn lập sau…») · Trạng thái (công tắc, bật sẵn); Xoá chỉ khi sửa; 4 ô ⇒ MỘT khối form không chia nhóm | GetById, Create, Edit, Delete | mở từ G1 |
| `PartnerGroupDeleteConfirm` (G3) | `confirm` · `sm` | Đếm tham chiếu TRƯỚC (`createCountConfirm.deleteGate`): tổng > 0 ⇒ toast «Không thể xoá vì đã có N bản ghi khác sử dụng», KHÔNG hiện hộp; = 0 ⇒ «Xoá nhóm đối tác [Tên]?» | CountReferences, Delete | mở từ nút Xoá của G2 |
| (G4) Nhập Excel | hộp của LÕI (`GImportDialog`) | Tệp mẫu (Mã · Tên · Nhóm OTA · Trạng thái) · kiểm lỗi theo số dòng | ImportTemplate, Import | mở từ G1 |
| (xoá hàng loạt) | hộp của LÕI + `createGuardedBulkConfirm` (đếm trước) | Hộp «Tôi hiểu…» + bảng kết quả từng dòng; đếm trước nêu số dòng còn tham chiếu (sẽ bị chặn) | CountReferencesBatch, BatchDelete | mở từ menu hàng loạt |

**Cột lưới G1:** ô chọn dòng · STT · Khách sạn (ô lọc `select-api` ở tiêu đề — khung không có ô lọc ngoài cột nên ô lọc gắn cột này; prep-prompt G1 không liệt kê cột Khách sạn ⇒ DEVIATION D6) · Mã (đậm, tìm) · Tên (tìm) · Nhóm OTA (pill «OTA» khi true; lọc có / không) · Trạng thái (chip) · Ngày tạo · Ngày sửa.
**Hàng chip trạng thái:** MỘT cột chính = Trạng thái (bool, chọn đơn).
**Danh sách (R83):** KHÔNG khai `exclude`; cỡ trang 50 / 100 ở `listStandard.pageSize`.

## 📋 Dev verify checklist

- [x] Mục đích đúng? (dev chốt prep-prompt 2026-11-23)
- [ ] **Đọc chéo** (9.3): cột «Khách sạn» ở lưới vì khung không có ô lọc ngoài cột (D6) — chấp nhận?
- [ ] **Nhật ký lô** (9.13): MỘT dòng tổng kết cho cả lô (D2)?
- [ ] **Hàng loạt Id khách sạn khác** ⇒ từng dòng NOT_FOUND (khung lô lọc theo phạm vi) thay vì 403 cả lô (D5)?
- [ ] Quyền `CountReferences*` = Index?

Đã `status: reviewed` (dev chốt 2026-11-23) → chạy `/analyst Module:PartnerGroup`.
