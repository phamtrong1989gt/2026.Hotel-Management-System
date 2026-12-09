---
module: AdvancedNote
modulePrefix: App
dataContext: B
version: 2
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — AdvancedNote (Ghi chú nâng cao)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-21 + khối «DEV CHỐT 2026-11-22» đè lên phần Xuất / Nhập Excel; KHÔNG sửa) · chức năng `_architecture/features/F-01-05-ghi-chu-nang-cao.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M2 + M5–M6; R-01-05-1…23) · DDL `_architecture/sql-table/AdvancedNote.sql` (+ `RoomAdvancedNote.sql` chỉ đọc) · `_architecture/enums.md` (`EAdvancedNoteType`) · `_plan/prompts/04-AdvancedNote.md` · `MODULES.md` §9.4 · quy ước dự án `_architecture/_session/conventions.md`.
> **v2 (2026-11-26, A-97):** danh mục chuyển từ DÙNG CHUNG sang THEO KHÁCH SẠN theo `F-01-05` mới và `_architecture/sql-table/AdvancedNote.sql`; các mục §0–§7, §9–§12 đã sửa theo. Chỗ nào còn trái thì theo `F-01-05`.
> `status: reviewed` vì dev đã nói "chốt" cho mọi điểm của prep-prompt (2026-11-21, «chốt hết nhé») và chốt thêm 2026-11-22; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> **DEV CHỐT 2026-11-22 (đè):** KHÔNG xuất Excel, KHÔNG nhập Excel (dev: «Đồng ý và ko có xuất nhập excel») ⇒ `listStandard.exclude: [export, import]`; KHÔNG endpoint Export / ImportTemplate / Import, KHÔNG nút Xuất / Nhập ở M1, KHÔNG mục «Xuất đã chọn», KHÔNG màn M5, KHÔNG quyền `Export`, KHÔNG `AdvancedNoteImportService`, KHÔNG `Export/AdvancedNote/export.json`. R-01-05-19 và R-01-05-20 của F-01-05 KHÔNG sinh mã. CÒN: ô chọn dòng + hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt).
> Mẫu cùng loại đã sinh để đối chiếu cấu trúc: `BookingStatus` (#3, cùng khuôn danh mục + hàng loạt). KHÁC #3: (1) có cột `Type` (enum, cho trống) + lọc theo Loại; (2) có «Lưu và tạo mới tiếp» khi THÊM (R-01-05-13); (3) KHÔNG dữ liệu khởi tạo; (4) KHÔNG Xuất / Nhập Excel; (5) bảng chi-doc là `RoomAdvancedNote` (khoá chính ghép) — đếm theo `AdvancedNoteId`.

## 0. Executive Summary

- **Mục đích module:** danh mục THEO KHÁCH SẠN (A-97) gồm các nhãn ghi chú nâng cao gắn vào phòng của khách sạn đó (ví dụ «Phòng hướng biển», «Cần dọn kỹ»); mỗi nhãn có thể phân loại hiển thị cho khách hoặc chỉ nhân viên (F-01-05 "Mục tiêu").
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Cấu hình khách sạn MOD-02 F08 (`RoomAdvancedNote.AdvancedNoteId`, gắn nhãn cho phòng — đếm tham chiếu).
- **Giá trị:** mỗi khách sạn tự quản bộ nhãn của mình; giai đoạn 1 MOD-01 chỉ LƯU và CÔNG BỐ `Type`, không tự ẩn / hiện nhãn theo `Type` (R-01-05-10).
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 4 cột nghiệp vụ gồm 1 enum cho trống + 4 cột kiểm toán, không bảng con); có thao tác hàng loạt (đặt Sử dụng · đặt Ngừng sử dụng · xoá) và hai kiểu đếm tham chiếu (một dòng; nhiều dòng cho hộp xác nhận chung M6). KHÔNG Excel.
- **Rủi ro chính:** (1) danh sách tham chiếu logic (DC-12) chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (2) bảng `RoomAdvancedNote` thuộc MOD-02, CHƯA có model / repository trong mã khi cài MOD-01 (xem 9.12); (3) nhật ký thao tác hàng loạt: nguồn đòi mỗi dòng ghi như thao tác đơn (R-01-05-21) còn bộ thực thi lô của khung ghi MỘT dòng tổng kết (dev chốt 2026-11-22 — xem 9.15); (4) giá trị TRỐNG «Chưa phân loại» của cột `Type` chưa có chỗ trong từ vựng khung (lọc / nhãn lưới / ô chọn — xem 9.17, GAP G6).
- **Ngoài phạm vi:** Xuất / Nhập Excel (dev chốt 2026-11-22); màn xem riêng (danh mục, D11); dữ liệu khởi tạo (R-01-05-14); công bố VW-10 bằng giao diện DI (xem §10); việc gắn nhãn cho phòng (MOD-02); đổi Loại hàng loạt (R-01-05-21).

## 1. Mục đích

Quản lý danh mục ghi chú nâng cao gắn vào phòng. Quản trị viên thêm / sửa / xoá và thao tác nhiều dòng một lần (đặt Sử dụng / Ngừng sử dụng / xoá); `RoomAdvancedNote.AdvancedNoteId` tham chiếu danh mục này theo `Id`. Danh mục thuộc riêng khách sạn đang mở: bảng có `HotelId int NOT NULL`, máy chủ suy khách sạn từ đơn vị của vai trò (A-83), client KHÔNG gửi, không có ô chọn khách sạn; `HotelId` ghi lúc tạo và bất biến (R-01-05-17; A-97 thay BR-M01-015 và phần danh mục của A-10). Phòng chỉ gắn được nhãn của chính khách sạn đó (R-01-05-18). Nhãn Ngừng sử dụng bị ẩn khỏi ô chọn khi gắn mới nhưng vẫn hiện đúng ở dữ liệu lịch sử (R-01-05-7).

> Cột `Type` (Loại) cho phép TRỐNG: trống = «Chưa phân loại»; 0 = «Khách thấy được» (giai đoạn 1 chưa có màn hình cho khách); 1 = «Chỉ nhân viên thấy» (R-01-05-10, BR-M01-026).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-01-05-15, A-59)
naturalKey: (không dùng shorthand Code)   # luật mã khác vocabulary.naturalKey.Code → xem §10
permission: standard       # Index / Edit / Delete (+ Detail seed theo bộ mặc định, không endpoint nào dùng); KHÔNG Export (dev chốt 2026-11-22); hàng loạt theo quyền hành động đơn (R-01-05-21)
volume: small              # vài chục bản ghi mỗi khách sạn; theo khách sạn nên KHÔNG categoryData sqlCache (§11, A-97)
crud: standard             # + Count (hàng chip) + CountReferences / CountReferencesBatch (đếm tham chiếu) + BatchDelete / BatchActivate / BatchDeactivate; KHÔNG Export / Import
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — nơi khác tham chiếu theo Id, không tra theo Code (R-01-05-6) `[AI-PROPOSED]`; `Edit{Entity}StatusCommand` KHÔNG sinh — `Status` là bit bật / tắt đi cùng form sửa, không phải enum (A-60); bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate` (5.10, 5.11).

## 3. SQL DDL

**Bảng sở hữu:** `AdvancedNote` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/AdvancedNote.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. AdvancedNote — Ghi chú nâng cao (root, THEO KHÁCH SẠN: HotelId NOT NULL, bất biến; A-97 thay BR-M01-015)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.AdvancedNote (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-97); không khoá ngoại (A-60)
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Type          tinyint        NULL,   -- EAdvancedNoteType (enums.md): trống; 0 GuestFacing; 1 InternalOnly (BR-M01-026)
    Status        bit            NOT NULL CONSTRAINT DF_AdvancedNote_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_AdvancedNote PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_AdvancedNote_Type CHECK (Type IS NULL OR Type IN (0, 1)),
    CONSTRAINT CK_AdvancedNote_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_AdvancedNote_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_HotelId_Code ON dbo.AdvancedNote (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_HotelId_Name ON dbo.AdvancedNote (HotelId, Name);
-- Không có dữ liệu khởi tạo (quản trị viên tự tạo) — R-01-05-14.
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên "a1" trùng "A1" và bản ghi Ngừng sử dụng vẫn giữ chỗ TRONG khách sạn đó; khách sạn khác dùng cùng Mã / Tên được (R-01-05-3, R-01-05-4). `CK_AdvancedNote_Type` là lưới an toàn (máy chủ vẫn kiểm miền Loại — R-01-05-10).

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `RoomAdvancedNote` | `(lookup, external)` — chỉ đọc, MOD-02 (F08) sở hữu | `{app_contracts}/_architecture/sql-table/RoomAdvancedNote.sql` | model + repository (B2; ĐÃ có từ lượt sinh module) | CHỈ đếm `RoomAdvancedNote.AdvancedNoteId` của nhãn thuộc khách sạn đang mở (R-01-05-11, DC-12; cột `int NOT NULL`; có `IX_RoomAdvancedNote_AdvancedNoteId`). Bảng nối thuần: khoá chính GHÉP `(RoomId, AdvancedNoteId)`, KHÔNG `Id`, KHÔNG `HotelId`, KHÔNG cột kiểm toán (BR-M02-013) — model khai khoá ghép, repository theo khuôn junction (generate-module «N-N junction: vẫn sinh repo»). KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
AdvancedNote (root, IAggregateRoot, IHotelScoped) — no children (single-entity); module = controller = entity = AdvancedNote
└── (đọc) RoomAdvancedNote@Main                   — lookup, external, chỉ đếm RoomAdvancedNote.AdvancedNoteId (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `AdvancedNote` (+ nhật ký từng trường); `HotelId` do máy chủ gán
- Edit → UPDATE `AdvancedNote` (+ nhật ký MỘT dòng mỗi trường đổi); `Status` true → false: xem 9.6
- Delete → REJECT khi còn `RoomAdvancedNote` tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-01-05-9, R-01-05-11)
- BatchDelete → như Delete nhưng TỪNG dòng: dòng còn tham chiếu bị loại (IN_USE), các dòng khác vẫn xoá (R-01-05-22)
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng (R-01-05-21, R-01-05-23)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit](#55-edit) · [Delete](#56-delete) · [CountReferences ⭐](#57-countreferences) · [CountReferencesBatch ⭐](#58-countreferencesbatch) · [BatchDelete ⭐](#59-batchdelete) · [BatchActivate](#510-batchactivate) · [BatchDeactivate ⭐](#511-batchdeactivate)

> KHÔNG có Export / ImportTemplate / Import (dev chốt 2026-11-22 — xem hộp đầu PRD); R-01-05-19, R-01-05-20 không sinh mã.

---

### 5.1 SearchPaged
**`GET /api/main/AdvancedNote/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-01-05-18, BR-M01-040) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.13 |
| SortBy / SortType | string | no | `Id` / giảm dần | cho phép sắp theo: Id, Code, Name, Type, Status, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã — UI-01-05-1) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Type | danh sách Loại | no | — | chọn MỘT hoặc NHIỀU giá trị (ô tìm ở tiêu đề cột Loại — UI-01-05-4, R-01-05-12), kể cả «Chưa phân loại» (= Loại trống) — cơ chế ở 9.17 `[AI-PROPOSED; NEEDS CONFIRMATION: Q1]` |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Phạm vi (mọi endpoint):** chỉ bản ghi của khách sạn đang mở (R-01-05-17); thao tác theo `Id` với bản ghi khách sạn khác ⇒ máy chủ từ chối (403); thao tác hàng loạt chỉ xử lý dòng của khách sạn đang mở (R-01-05-21); đơn vị chưa gán khách sạn ⇒ bị chặn.

**Business behavior — Filter:**
1. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
2. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
3. Lọc theo Loại: bản ghi có Loại thuộc tập đã chọn; lựa chọn «Chưa phân loại» khớp bản ghi có Loại trống; bỏ trống = Tất cả.
4. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả).
5. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-01-05-1, luật L4); "tìm theo `Code` hoặc `Name`" của luồng Xem vẫn làm được bằng hai ô ở tiêu đề cột.
6. Luôn lọc theo khách sạn của vai trò (R-01-05-17) — không phải ô lọc của người dùng.

**Business behavior — Sort:** mặc định `Id` giảm dần (R-01-05-18); cột cho phép sắp như bảng trên; `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang.
- Cột hiển thị: Mã · Tên · Loại · Trạng thái · Ngày tạo · Ngày sửa (F-01-05, bảng Tác động bảng — SELECT).

**Edge cases:** [9.13](#913-cỡ-trang-mặc-định-50-tối-đa-100) · [9.17](#917-lọc-và-hiển-thị-chưa-phân-loại-cho-loại-trống)

---

### 5.2 Count
**`GET /api/main/AdvancedNote/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái "Tất cả · Sử dụng · Không sử dụng" kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged (Mã, Tên, Loại), TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên / Loại đang có (nếu người dùng đã gõ / chọn ở tiêu đề cột) — dựng bằng CÙNG hàm với SearchPaged.
2. Đếm số bản ghi theo Sử dụng, Không sử dụng; "Tất cả" = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Không sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/AdvancedNote/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-01-05 — luồng Sửa bước 1); bản ghi khách sạn khác ⇒ 403 (R-01-05-17).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Loại (có thể trống), Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo "Dữ liệu không tồn tại" (bảng Ngoại lệ của F-01-05, tình huống NOT_FOUND).

---

### 5.4 Create
**`POST /api/main/AdvancedNote/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; chỉ chữ không dấu, chữ số, `_`, `-`; duy nhất | R-01-05-1, BR-M01-001/047/048 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ **200** (tính sau khi bỏ khoảng trắng); duy nhất | R-01-05-2, BR-M01-003/047 |
| Type | EAdvancedNoteType? | no | trống / 0 (GuestFacing) / 1 (InternalOnly); giá trị khác ⇒ "Loại không hợp lệ" | R-01-05-10, BR-M01-026 |
| Status | bool | no | mặc định bật (Sử dụng) | R-01-05-7, BR-M01-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, tập ký tự của Mã (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm Loại (nếu có giá trị) thuộc {0, 1}; Loại trống KHÔNG là lỗi (R-01-05-10).
3. Kiểm trùng Mã rồi trùng Tên với MỌI bản ghi CỦA KHÁCH SẠN đang mở, kể cả bản ghi Ngừng sử dụng, không phân biệt hoa thường.
4. Ghi `HotelId` của khách sạn đang mở (client không gửi); điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-01-05-15).
5. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-01-05-16, A-67).
6. Giao diện: `Lưu` ⇒ đóng hộp thoại và nạp lại danh sách (UI-01-05-3); `Lưu và tạo mới tiếp` (CHỈ khi thêm) ⇒ ghi như trên, nạp lại danh sách, làm trống form và GIỮ hộp mở (R-01-05-13) — là việc của giao diện, máy chủ không phân biệt hai nút (xem 9.16).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → "Mã không được để trống" / "Tên không được để trống" dưới đúng ô (REQUIRED).
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" (LENGTH).
- Mã sai tập ký tự → "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" (CODE_CHARSET).
- Mã trùng → "Mã đã tồn tại"; Tên trùng → "Tên đã tồn tại" (DUPLICATE; dưới đúng ô, không ghi — R-01-05-5).
- Loại ngoài {trống, 0, 1} → "Loại không hợp lệ" (TYPE_INVALID), không ghi.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã-hoặc-tên-rỗng--vượt-độ-dài--sai-tập-ký-tự) · [9.4](#94-loại-trống-và-loại-ngoài-tập-cho-phép) · [9.16](#916-lưu-và-tạo-mới-tiếp)

---

### 5.5 Edit
**`PUT /api/main/AdvancedNote/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc). KHÔNG có trường xác nhận phụ (F-01-05 không có luật xác nhận đổi tên).

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create (kể cả Loại); kiểm trùng trong khách sạn, LOẠI TRỪ chính bản ghi đang sửa (R-01-05-5); `HotelId` không đổi. Không trường nào bị khoá sau khi tạo, kể cả Mã (R-01-05-6, BR-M01-008).
3. Đổi `Code` hoặc `Name` KHÔNG kèm cảnh báo (bản ghi khác tham chiếu theo `Id`; nguồn không đặt luật xác nhận đổi tên — prep-prompt) `[AI-PROPOSED]`. Đổi `Type` cũng không kèm cảnh báo (giai đoạn 1 chưa có màn nào dùng Loại — R-01-05-10).
4. Ghi người sửa / ngày sửa (R-01-05-15); ghi nhật ký MỘT dòng cho mỗi trường đổi (A-67).
5. Việc cảnh báo khi `Status` đổi true → false (M4, R-01-05-8) là bước ĐẶT TRƯỚC khi gọi Lưu, ở giao diện; máy chủ Edit KHÔNG đòi cờ xác nhận cho việc này `[AI-PROPOSED; NEEDS CONFIRMATION: Q3 — mặc định KHÔNG, như #3 / #5 / #6]`.
6. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại" (NOT_FOUND).
- Trùng / sai định dạng / Loại không hợp lệ → như Create.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.4](#94-loại-trống-và-loại-ngoài-tập-cho-phép) · [9.5](#95-đổi-mã-khi-bản-ghi-khác-đang-tham-chiếu) · [9.6](#96-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.8](#98-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.6 Delete
**`DELETE /api/main/AdvancedNote/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Đếm bản ghi `RoomAdvancedNote` đang tham chiếu `AdvancedNoteId` của nhãn đó, trong khách sạn đang mở (DC-12, R-01-05-9, R-01-05-11).
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (R-01-05-9, R-01-05-11).
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-01-05-16).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-01-05-4).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE; N = số `RoomAdvancedNote`).
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** [9.7](#97-xoá-khi-còn-tham-chiếu) · [9.8](#98-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.7 CountReferences ⭐
**`GET /api/main/AdvancedNote/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q3

**Why exist:** F-01-05 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp xác nhận: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — đếm > 0 thì hiện cảnh báo M4 kèm số theo từng bảng (R-01-05-8, BR-M01-039). Máy chủ Delete vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Kiểm ghi chú thuộc khách sạn đang mở (khách sạn khác ⇒ 403; không còn ⇒ danh sách rỗng), rồi đếm `RoomAdvancedNote` có `AdvancedNoteId` = id (bảng nối không có `HotelId` — nhãn chỉ gắn cho phòng cùng khách sạn; DC-12, R-01-05-11, A-97). Mỗi hàng nối (một phòng gắn nhãn) = một tham chiếu.
2. Trả danh sách (tên bảng, số lượng) — một phần tử cho mỗi bảng có số đếm > 0 (hiện chỉ `RoomAdvancedNote`); danh sách rỗng = không bị cản; tổng N = cộng các số đếm `[AI-PROPOSED — cùng hình dạng với #3 / #5 / #6]`.
3. Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 nghĩa là xoá / ngừng sử dụng không bị cản và không cảnh báo.

**Performance:** một phép đếm có chỉ mục `IX_RoomAdvancedNote_AdvancedNoteId` (đã có trong DDL).
**Security:** chỉ đọc, không lộ dữ liệu phòng — chỉ số đếm. **Edge cases:** [9.6](#96-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.7](#97-xoá-khi-còn-tham-chiếu) · [9.12](#912-đếm-tham-chiếu-khi-bảng-roomadvancednote-chưa-có-trong-csdl)

---

### 5.8 CountReferencesBatch ⭐
**`POST /api/main/AdvancedNote/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q3

**Why exist:** M6 (R-01-05-23) cần MỘT hộp xác nhận chung nêu TỔNG số bản ghi đang tham chiếu và số của TỪNG dòng đã chọn; hàm `CountReferences/{id}` đếm một dòng, gọi N lần (≤ 100 dòng một trang) là N cuộc gọi — nên khai một hàm đếm theo lô `[AI-PROPOSED — prep-prompt chỉ nêu hành vi, không nêu hàm]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài.

**Business behavior:**
1. Nạp dòng đã chọn theo Id (có Id của khách sạn khác ⇒ 403, không trả một phần); chỉ xét các dòng đang `Status = true` trong số đó (R-01-05-23: "đếm tham chiếu các dòng đang Sử dụng đã chọn"); dòng đã Ngừng sử dụng hoặc không còn bị bỏ qua.
2. Một truy vấn gom `RoomAdvancedNote` theo `AdvancedNoteId` cho cả lô (không N truy vấn).
3. Trả danh sách (Id, Mã, Tên, số lượng) — một phần tử cho mỗi dòng có số đếm > 0; tổng N = cộng số đếm. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác.
**Performance:** một COUNT … GROUP BY có chỉ mục `IX_RoomAdvancedNote_AdvancedNoteId`. **Security:** chỉ số đếm theo dòng, không lộ dữ liệu phòng.

---

### 5.9 BatchDelete ⭐
**`POST /api/main/AdvancedNote/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (Id đã chọn, chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô "Tôi hiểu…" của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì (R-01-05-22: hộp xác nhận có ô "Tôi hiểu…").
2. Kiểm TỪNG dòng độc lập (R-01-05-21): không còn hoặc thuộc khách sạn khác ⇒ NOT_FOUND (giữ nguyên); còn `RoomAdvancedNote` tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng" (R-01-05-9, R-01-05-22) — kiểm bằng MỘT truy vấn gom cho cả lô (cùng luật với Delete đơn, đối xứng child-guard R57).
3. Dòng hợp lệ (không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi (R-01-05-21).

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do).
**Nhật ký:** xem 9.15 (bộ thực thi lô ghi MỘT dòng tổng kết). **Edge cases:** [9.7](#97-xoá-khi-còn-tham-chiếu) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá) · [9.15](#915-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.10 BatchActivate
**`POST /api/main/AdvancedNote/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = true` cho TỪNG dòng của khách sạn đang mở; không còn / khách sạn khác ⇒ NOT_FOUND (ghi lý do vào kết quả dòng đó, các dòng khác vẫn xử lý — R-01-05-21).
2. Dòng đã Sử dụng ⇒ coi là xong (không đổi, không ghi lại).
3. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi (R-01-05-15).
4. KHÔNG cần xác nhận (R-01-05-23). Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.15](#915-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.11 BatchDeactivate ⭐
**`POST /api/main/AdvancedNote/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = false` cho TỪNG dòng của khách sạn đang mở; không còn / khách sạn khác ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.8 trước; tổng đếm > 0 ⇒ hiện MỘT hộp xác nhận chung (tổng số bản ghi đang tham chiếu + số từng dòng, R-01-05-23, R-01-05-8); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn (kể cả dòng còn tham chiếu — AdvancedNote không có «con đang dùng chặn»); Từ chối ⇒ KHÔNG gọi, không ghi gì. Tổng = 0 ⇒ gọi thẳng, không hộp.
3. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.5 bước 5; NEEDS CONFIRMATION: Q3]`.
4. Điền `UpdatedDate` / `UpdatedUser`. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.6](#96-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.14](#914-ngừng-sử-dụng-hàng-loạt-khi-còn-tham-chiếu) · [9.15](#915-nhật-ký-của-thao-tác-hàng-loạt)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · chỉ chữ không dấu (a–z, A–Z), chữ số, `_`, `-`, không khoảng trắng giữa · duy nhất TRONG khách sạn (`HotelId`, `Code`) không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-01-05-1, R-01-05-3, R-01-05-6; BR-M01-001/002/005/008/047/048; DDL `CK_AdvancedNote_Code`, `UX_AdvancedNote_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ **200** (đếm sau khi bỏ khoảng trắng) · duy nhất như Code | R-01-05-2, R-01-05-4; BR-M01-003/004/005/047; DDL `CK_AdvancedNote_Name`, `UX_AdvancedNote_HotelId_Name` |
| Type | KHÔNG bắt buộc · trống / 0 (GuestFacing, «Khách thấy được») / 1 (InternalOnly, «Chỉ nhân viên thấy») · ngoài tập ⇒ "Loại không hợp lệ" · trống KHÔNG là lỗi, hiện «Chưa phân loại» · không đổi Loại hàng loạt | R-01-05-10, R-01-05-21; BR-M01-026; enums.md; DDL `CK_AdvancedNote_Type` |
| Status | bit · mặc định true (Sử dụng) · phân loại bật / tắt, KHÔNG vòng đời | R-01-05-7, BR-M01-009; A-60; DDL `DF_AdvancedNote_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo; dữ liệu nạp ghi `CreatedUser = 0` (module này không có dữ liệu nạp) | R-01-05-15, R-01-05-14, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-01-05-15, R-01-05-23 |
| HotelId | bắt buộc · máy chủ gán từ vai trò (client không gửi) · bất biến sau khi tạo · không khoá ngoại | R-01-05-17; A-83, A-84, A-97; DDL |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-01-05 (rỗng, vượt độ dài, sai tập ký tự, trùng, không còn, còn tham chiếu, Loại không hợp lệ) — câu cụ thể ở 5.4 / 5.6 / 5.9. Tên mã (REQUIRED, LENGTH, CODE_CHARSET, DUPLICATE, NOT_FOUND, IN_USE, TYPE_INVALID) là tên GỢI Ý `[AI đề xuất]` của F-01-05 — "mã lỗi kỹ thuật chốt ở GĐ 6"; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10). Hai mã IMPORT_ROW_INVALID / IMPORT_FILE_INVALID của F-01-05 KHÔNG áp dụng (không Nhập Excel).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M01-F05-VIEW/-ADD/-EDIT/-DELETE/-SAVE_AND_NEW` của SRS chỉ là cột truy vết (hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy; script dự kiến `scripts/sql/2026-11-22_sso-069_advanced-note.sql`, khuôn `sso-register-functions.sql` — việc của bước BE): `AdvancedNote/Index`, `AdvancedNote/Detail`, `AdvancedNote/Edit`, `AdvancedNote/Delete`. KHÔNG `AdvancedNote/Export` (dev chốt 2026-11-22; khác prompt `04-AdvancedNote.md` "Quyền cần seed" còn ghi Export). `Detail` được seed theo bộ mặc định nhưng KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11) `[AI-PROPOSED]`.

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt chỉ kèm bước cảnh báo tham chiếu (9.6, 9.14); đổi tắt → bật không điều kiện. `Type` là phân loại, không phải vòng đời — mọi chuyển giữa {trống, 0, 1} đều được phép. Các bộ đặt sẵn `Activate / Deactivate` của khung dành cho cờ trạng thái enum nên không dùng nguyên (xem §10).

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa với Mã (hoặc Tên) đã có — kể cả khác hoa thường ("a1" ↔ "A1"), kể cả bản ghi đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã, trùng Tên (loại trừ chính bản ghi khi sửa) (trong khách sạn đang mở) + DB UNIQUE `UX_AdvancedNote_HotelId_Code`, `UX_AdvancedNote_HotelId_Name` bắt race condition. Khách sạn khác dùng cùng Mã / Tên được.
- **Handling:** Reject với message "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng ô; không ghi (R-01-05-5).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Mã / Tên của bản ghi chỉ ngừng sử dụng KHÔNG được dùng lại; của bản ghi đã xoá thật thì được (R-01-05-4).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo ghi chú mới trùng Mã / Tên với ghi chú đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại của cùng khách sạn.
- **Handling:** cho phép (R-01-05-4).
- **Confidence:** ✅ Cert

### 9.3 Mã hoặc Tên rỗng / vượt độ dài / sai tập ký tự
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); Mã có khoảng trắng giữa, dấu tiếng Việt hoặc ký tự khác `_` `-`; gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_AdvancedNote_Code` / `CK_AdvancedNote_Name` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" · "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối".
- **Confidence:** ✅ Cert

### 9.4 Loại trống và Loại ngoài tập cho phép
- **Trigger:** thêm / sửa với Loại trống; hoặc gọi thẳng API với Loại là số ngoài {0, 1} (số nguyên vẫn đọc được vào kiểu enum).
- **Detection:** Validator-layer kiểm `Enum.IsDefined` khi có giá trị + DB CHECK `CK_AdvancedNote_Type` làm lưới an toàn.
- **Handling:** Loại trống ⇒ chấp nhận, lưu NULL, hiện «Chưa phân loại» (KHÔNG là lỗi — R-01-05-10); giá trị ngoài tập ⇒ Reject "Loại không hợp lệ" (TYPE_INVALID) dưới ô Loại, không ghi.
- **Confidence:** ✅ Cert

### 9.5 Đổi Mã khi bản ghi khác đang tham chiếu
- **Trigger:** sửa Mã của ghi chú đã gắn cho phòng.
- **Detection:** không phát hiện — `RoomAdvancedNote` lưu `AdvancedNoteId`, không lưu Mã.
- **Handling:** cho phép, KHÔNG cảnh báo; liên kết không vỡ (R-01-05-6, BR-M01-008). Đổi Tên / Loại cũng không cảnh báo — nguồn KHÔNG đặt luật xác nhận đổi tên cho module này (prep-prompt).
- **Confidence:** ✅ Cert

### 9.6 Ngừng sử dụng khi còn tham chiếu (một dòng)
- **Trigger:** sửa, công tắc Trạng thái đổi từ bật sang tắt, bấm Lưu.
- **Detection:** giao diện gọi đếm tham chiếu (5.7); tổng > 0.
- **Handling:** hiện cảnh báo M4 "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng (Phòng gắn ghi chú); Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-01-05-8, BR-M01-039). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận ngừng sử dụng — chỉ giao diện chặn; xem 5.5 bước 5)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ (an toàn hơn khi gọi thẳng API) cần thêm trường lệnh — nguồn không yêu cầu `[NEEDS CONFIRMATION: Q3 — mặc định KHÔNG]`.

### 9.7 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn `RoomAdvancedNote` trỏ tới ghi chú (còn phòng gắn nhãn).
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá (R-01-05-9, R-01-05-11, BR-M01-011/012/027). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá (R-01-05-22).
- **Confidence:** ✅ Cert

### 9.8 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message "Dữ liệu không tồn tại"; ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý (R-01-05-21).
- **Xoá đơn gặp ghi chen (review A-140 nhóm 2, điều phối chốt):** bản ghi bị SỬA chen giữa lúc nạp và lúc xoá ⇒ KHÔNG xoá, ERR-STATE "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại"; bị XOÁ chen ⇒ "Dữ liệu không tồn tại"; nạn nhân bế tắc 1205 ⇒ "Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại." (lô: dòng CONCURRENT_WRITE / ERR-STATE; bật / tắt hàng loạt gặp ghi chen ⇒ dòng ERR-STATE, mốc UpdatedDate luôn tăng).
- **Biến thể «bản ghi CÒN nhưng đã bị người khác ghi» (A-140 C2):** lệnh Sửa mang `ExpectedUpdatedDate` = `UpdatedDate ?? CreatedDate` lúc mở hộp (bắt buộc); lệch theo tick (người khác Sửa / bật-tắt hàng loạt) ⇒ từ chối "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại" (`Field = ExpectedUpdatedDate`, ERR-STATE), không ghi, không nhật ký; giao diện nạp lại bản ghi. Ghi chen giữa lúc nạp và lúc lưu: `UpdatedDate` là concurrency token ⇒ cùng ERR-STATE (hàng đã xoá ⇒ "Dữ liệu không tồn tại") (R-01-05-15).
- **Confidence:** ✅ Cert

### 9.9 Chưa có dữ liệu (không dữ liệu khởi tạo)
- **Trigger:** cài đặt lần đầu — bảng `AdvancedNote` rỗng.
- **Detection:** SearchPaged trả 0 dòng, không có bộ lọc nào đang áp.
- **Handling:** KHÔNG nạp dữ liệu khởi tạo, KHÔNG `SeedLedger` (R-01-05-14, D88; khách sạn mới có danh mục trống — A-97); danh sách hiện trạng thái rỗng «Chưa có ghi chú nâng cao» + nút «Thêm ghi chú nâng cao»; quản trị viên tự tạo. Khác `BookingStatus` (4 dòng khởi tạo).
- **Confidence:** ✅ Cert

### 9.10 Ghi chú Ngừng sử dụng trong module khác
- **Trigger:** ô chọn ghi chú nâng cao khi GẮN MỚI cho phòng ở MOD-02 (F08).
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi gắn mới (BR-M02-053); vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó (R-01-05-7, BR-M01-010). Ô chọn của module Phòng nạp qua API có phạm vi (§11; chỉ nhãn đang Sử dụng của khách sạn đang mở — R-02-08-1, R-02-05-38); nhãn của khách sạn khác không chọn được và bị máy chủ từ chối. `Type` đi kèm; MOD-01 KHÔNG tự ẩn / hiện nhãn theo `Type` (R-01-05-10).
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách lọc phía module dùng (không phải module này).

### 9.11 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** phòng mới được gắn nhãn (`RoomAdvancedNote`) ngay sau lần đếm, trước khi Xoá / Xoá hàng loạt.
- **Detection:** máy chủ đếm lại ngay trước khi xoá, TRONG giao dịch xoá mức `Serializable` (khoá khoảng đọc giữ tới khi commit) — Xoá đơn: đếm + xoá cùng một giao dịch; Xoá hàng loạt: phép đếm gom cả lô chạy trong giao dịch của lô (`ValidateInTransaction` của bộ chạy lô, chỉ lô Atomic) (A-140 C3, lessons #26).
- **Handling:** nếu lúc đếm lại đã > 0 ⇒ chặn như 9.7 (lô: dòng đó IN_USE, các dòng khác vẫn xoá). `RoomAdvancedNote` mới không chen được giữa lúc đếm và lúc xoá (không cần khoá ngoại vật lý — A-60). Hai lượt tranh chấp có thể bế tắc ⇒ lượt thua LÙI CẢ LƯỢT (xoá đơn: lỗi chung; lô: cả lô rollback), không ghi dòng nào — người dùng thực hiện lại.
- **Confidence:** ✅ Cert (dev «chốt hết theo đề xuất» — A-140)

### 9.12 Đếm tham chiếu khi bảng RoomAdvancedNote chưa có trong CSDL
- **Trigger:** triển khai MOD-01 trước khi bảng `RoomAdvancedNote` (MOD-02) được tạo.
- **Detection:** bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của `RoomAdvancedNote` do module này tạo (chỉ đọc ở module này); bảng vật lý do script cài đặt của MOD-02. Thứ tự cài đặt: tạo bảng `RoomAdvancedNote` trước khi bật Xoá / Ngừng sử dụng `[AI-PROPOSED]`. Lưu ý bảng KHÔNG có cột `Id` (khoá ghép) — repository đọc đếm không dùng `Id`.
- **Confidence:** ⚠️ Verify

### 9.13 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-01-05-18, BR-M01-040, F-01-05 luồng Xem). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8): FE đọc `default`, BE đọc `default` + `max`. Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert

### 9.14 Ngừng sử dụng hàng loạt khi còn tham chiếu
- **Trigger:** chọn ≥ 1 dòng đang Sử dụng → `Đặt Ngừng sử dụng`.
- **Detection:** giao diện gọi 5.8; tổng đếm > 0.
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số bản ghi đang tham chiếu và số của từng dòng (R-01-05-23; UI-01-05-5); Xác nhận ⇒ áp cho MỌI dòng đã chọn; Từ chối ⇒ không ghi gì. Tổng = 0 ⇒ ghi thẳng. Phương án khác (xác nhận từng dòng, hoặc bỏ qua dòng còn tham chiếu) KHÔNG chọn — dev chốt MỘT hộp chung. Luồng giao diện theo recipe B24 (đếm trước, fail-closed) bằng helper lõi.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ không ép xác nhận — Q3)

### 9.15 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** nguồn (R-01-05-21): "mỗi dòng đổi ghi nhật ký như thao tác đơn".
- **Handling:** dev chốt 2026-11-22 (prep-prompt mục 3): nhật ký thao tác hàng loạt = MỘT dòng tổng kết (số dòng, số thành công / lỗi) do bộ thực thi lô của khung ghi (như #8 / #10 / #13); khung cấm ghi nhật ký từng dòng trong bước xử lý dòng ⇒ nhật ký từng trường theo từng dòng (A-67) KHÔNG làm được `[DEVIATION D2 — đã chốt 2026-11-22]`.
- **Confidence:** ✅ Cert (đã chốt)

### 9.16 Lưu và tạo mới tiếp
- **Trigger:** ở hộp THÊM, người dùng bấm `Lưu và tạo mới tiếp` thay cho `Lưu` (R-01-05-13).
- **Detection:** nút chỉ hiện ở chế độ thêm; khoá khi form chưa hợp lệ hoặc đang xử lý.
- **Handling:** ghi như `Lưu` (5.4), nạp lại danh sách, rồi làm trống form và GIỮ hộp mở để nhập tiếp; ở chế độ sửa KHÔNG có nút này. Khung đã có nút «Lưu và thêm mới» ở chân hộp (`mode: dual`, chế độ thêm) — nhãn lõi KHÁC chữ «Lưu và tạo mới tiếp» và đặt lại TOÀN form về giá trị lúc mở (Mã, Tên, Loại trống; Trạng thái bật) chứ không chỉ Mã + Tên `[DEVIATION D4; AI-PROPOSED; NEEDS CONFIRMATION: Q2]`.
- **Confidence:** ⚠️ Verify

### 9.17 Lọc và hiển thị «Chưa phân loại» cho Loại trống
- **Trigger:** mở danh sách có bản ghi Loại trống; chọn bộ lọc Loại có «Chưa phân loại»; mở hộp thêm / sửa.
- **Detection:** cột `Type` NULL không thuộc enum `EAdvancedNoteType` (chỉ 0 / 1) — danh mục enum của khung chỉ phát hai giá trị.
- **Handling:** (a) ô lưới Loại trống hiện chữ «Chưa phân loại»; (b) ô chọn Loại ở M2 cho bỏ chọn (trống sẵn khi thêm), chữ gợi ý của ô trống «Chưa phân loại», gửi null; (c) ô lọc cột Loại có thêm lựa chọn «Chưa phân loại», máy chủ dịch lựa chọn đó thành `Type IS NULL` (OR với các giá trị còn lại) bằng CÙNG hàm dựng điều kiện của SearchPaged / Count (R-01-05-12). Khung chưa có khoá khai «ô chọn / ô lọc enum cho phép giá trị trống» ⇒ làm bằng tay ở FE / BE `[GAP G6; AI-PROPOSED; NEEDS CONFIRMATION: Q1]`.
- **Confidence:** ⚠️ Verify — nghiệp vụ rõ (R-01-05-12, UI-01-05-4), cách làm là hướng đề xuất

### 9.18 Không xuất / nhập Excel
- **Trigger:** người dùng hoặc client gọi `Export` / `ImportTemplate` / `Import` của module này.
- **Detection:** endpoint không tồn tại (không khai ở api.yaml; `listStandard.exclude: [export, import]`).
- **Handling:** không có nút Xuất / Nhập ở M1, không mục «Xuất đã chọn», không quyền `Export`; dữ liệu cần xuất do dev lấy theo đường khác. R-01-05-19, R-01-05-20 của F-01-05 KHÔNG sinh mã (dev chốt 2026-11-22: «Đồng ý và ko có xuất nhập excel», đảo UI-01-05-2).
- **Confidence:** ✅ Cert (đã chốt)

## 10. Notes

- **Nguồn quy tắc:** `F-01-05-ghi-chu-nang-cao.md` R-01-05-1…23 (dẫn BR-M01-xxx ở cột nguồn từng dòng §6 / §9), TRỪ R-01-05-19 và R-01-05-20 (không sinh mã — dev chốt 2026-11-22). Tệp F-01-05, prompt `04-AdvancedNote.md` và `MODULES.md` còn ghi Xuất / Nhập / quyền `Export` / màn M5 — tệp kiến trúc do điều phối / dev cập nhật, spec này KHÔNG sửa (DEVIATION D1).
- **Tên module = tên entity = `AdvancedNote`**: không cần `rootEntity` riêng; controller `AdvancedNoteController` (route `api/main/AdvancedNote`, tên quyền `AdvancedNote/…`); dịch vụ / DTO / lệnh theo entity (`IAdvancedNoteService`, `AdvancedNoteDTO`, `CreateAdvancedNoteCommand`…).
- **Code là khoá tự nhiên NHƯNG KHÔNG dùng shorthand `naturalKey: Code`:** vocabulary ép `^[a-z0-9-]+$` và `GetByCode`; luật thật khác (cho chữ HOA, `_`; không tra theo Code — R-01-05-1, R-01-05-6). Regex khai tay ở `model.yaml` (`pattern` + `patternMessage`) vì nguồn nêu rõ định dạng (BR-M01-048).
- **KHÔNG có luật xác nhận đổi tên:** không `ConfirmXxxRename`, không `commandOnly`; lệnh Create / Edit suy từ `model.yaml` (`Type` là `EAdvancedNoteType?` — null hợp lệ).
- **Enum `EAdvancedNoteType`:** tên theo R5 (`E{Entity}{Concept}` = `AdvancedNote` + `Type`), khớp enums.md ⇒ KHÔNG cần đổi tên như `ServiceType` (D1 ở đó). Khai inline trong `Domain/AdvancedNote.cs` (R64), `[CategoryEnum]` (R63) ⇒ khoá FE `advancedNoteTypes`; `idType: byte`.
- **Mã lỗi** (REQUIRED, LENGTH, … IN_USE, TYPE_INVALID): tên gợi ý của F-01-05; khung KHÔNG có sổ mã lỗi chuỗi cho module — `APIResponse.ErrorCode` là enum đóng của lõi, FE phân biệt lỗi nghiệp vụ bằng `Status` + `Message`. Hợp đồng ghi đúng CÂU báo; tên mã giữ làm nhãn truy vết (GAP G1, cùng điểm với #3).
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Lịch sử` (nút lõi), trợ giúp — KHÔNG Xuất / Nhập; ô chọn dòng ĐẦU TIÊN (trước STT); chọn xong hiện menu `Hành động (N)` + `✕ Bỏ chọn`; hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-01-05-1); trạng thái hiện bằng cột icon (xem §12); rỗng chưa có dữ liệu: "Chưa có ghi chú nâng cao" + nút "Thêm ghi chú nâng cao"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại" (F-01-05 mục Giao diện M1).
- **`listStandard`:** `exclude: [export, import]` + `reason` «Dev duyệt 2026-11-22 (chốt)…» (R83 LS3w WARN: tắt xuất chỉ khi dev duyệt — đã có, ghi `_session/decisions.md` #1; WARN vẫn hiện vì probe luôn báo khi `exclude` chứa `export`); `pageSize: { default: 50, max: 100 }` (R83 LS8; R-01-05-18). `bulk` KHÔNG thuộc tập `exclude` (chỉ {export, import}) nên ô chọn dòng + hàng loạt vẫn khai bình thường — tổ hợp «tắt Excel, giữ hàng loạt» chưa có tiền lệ trong PMS (GuestClass / MeasureUnit tắt cả hàng loạt).
- **Thao tác hàng loạt (R-01-05-21…23):** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, kiểm tham chiếu từng dòng bằng `Validate` một truy vấn gom); `BatchActivate` / `BatchDeactivate` (quyền Edit, như bản đơn — chuẩn khung cho bật / tắt hàng loạt) khai ở `model.yaml → root.batchActions.actions` kiểu tuỳ chỉnh (tầng 3) với đột biến `Status` kiểu bool — bộ đặt sẵn `Activate / Deactivate` của khung đòi cờ trạng thái enum 2 giá trị (GAP G2, cùng #3). `bulkActions: [custom, delete]` — KHÔNG `export`. Bước xác nhận theo số tham chiếu của bật / tắt hàng loạt = hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) gọi `CountReferencesBatch` rồi `BatchDeactivate`, luồng recipe B24 + helper lõi `createGuardedBulkConfirm` (khung ĐÃ có phương án — không còn là điểm kẹt như #3 G3).
- **Không `AdvancedNoteImportService`, không `Export/AdvancedNote/export.json` / `export.xlsx`:** theo dev chốt 2026-11-22.
- **Công bố cho module khác (VW-10):** lời gọi mang khách sạn, chỉ trả bản ghi của khách sạn đó (R-01-05-18); hiện thực bằng API có phạm vi của module dùng (Phòng) — hai ô chọn đó đang sắp theo Mã, thứ tự Name tăng dần theo bảng so sánh tiếng Việt CHƯA áp `[AI-PROPOSED]`; giao diện DI `VW-10` giữa các module BE (A-08) KHÔNG nằm trong 4 tệp spec ⇒ `[NEEDS CONFIRMATION: VW-10 là interface DI riêng khi module dùng tiếp theo sinh]`.
- **Hàm đếm tham chiếu DC-12:** hiện biết đúng một tham chiếu `RoomAdvancedNote.AdvancedNoteId` (R-01-05-11); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-…` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67); thêm, sửa, xoá đều ghi cùng giao dịch (R-01-05-16); thao tác hàng loạt: xem 9.15.
- **Giờ hệ thống:** ngày kiểm toán lấy từ đồng hồ ứng dụng (module không có dữ liệu nạp ⇒ không có `CreatedUser = 0`).
- **Quyền SSO & script SQL:** seed quyền (`AdvancedNote/Index · Detail · Edit · Delete`) là việc chạy tay của dev (script `scripts/sql/2026-11-22_sso-069_advanced-note.sql`, khuôn `sso-register-functions.sql`, `@AppCode = hms`; việc của bước BE); không chạy trên CSDL thật khi chưa duyệt (`04-AdvancedNote.md`).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** `EAdvancedNoteType` → key `AdvancedNoteTypes` (`idType: byte`; nhãn Khách thấy được · Chỉ nhân viên thấy) — nuôi ô lọc cột Loại, ô chọn Loại ở M2 và nhãn cột Loại. Giá trị TRỐNG «Chưa phân loại» không thuộc enum (9.17, GAP G6).
- **sqlCache:** KHÔNG (A-97, R-01-05-17: entity theo khách sạn không dùng cache danh mục chung — cache lõi theo tên kiểu, chung mọi khách sạn; A-84 mục 4). Không còn khoá `categoryData.AdvancedNotes`.
- **Đường nạp ô chọn:** API có phạm vi của module dùng — `Room/SearchAdvancedNotes` (gán hàng loạt) và `RoomAdvancedNote/SearchNotes` (gắn một nhãn), cả hai chỉ nhãn đang Sử dụng của khách sạn đang mở.

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-01-05; M5 bỏ theo dev chốt 2026-11-22): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp xoá hàng loạt / kết quả là hộp của LÕI (không khai thành màn). Màn RIÊNG trong menu, feature dựng ở `features/main/advanced-note` (route FE `advanced-note`, route BE `api/main/AdvancedNote`) — dev chốt 2026-11-22. Mã M1–M4, M6 giữ như F-01-05 để truy vết (không có M5).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `AdvancedNoteList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Loại — chọn một hoặc nhiều, có «Chưa phân loại», Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); sắp theo Id giảm dần; nút trang: `Thêm mới`, `Lịch sử` (lõi); nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI) | SearchPaged, Count, BatchDelete, BatchActivate, BatchDeactivate | — |
| `AdvancedNoteForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa. Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Loại (ô chọn: Chưa phân loại · Khách thấy được · Chỉ nhân viên thấy; trống sẵn) · Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính), `Lưu và tạo mới tiếp` (CHỈ khi thêm — nút mặc định của lõi, D4), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, Create, Edit, Delete | — |
| `AdvancedNoteDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá — CHỈ hiện khi đếm tham chiếu = 0; còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `AdvancedNoteDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; nút `Xác nhận` / `Từ chối`; Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt |
| `AdvancedNoteDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số bản ghi đang tham chiếu + số của từng dòng; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi tổng > 0 | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Bố cục form (bằng lời):** bốn hàng xếp dọc như hình phác M2 — Mã, Tên, Loại (ô chọn), Trạng thái (công tắc) — MỘT khối `kind: form` không tiêu đề nhóm. Form có 4 ô (< 5) nên luật chia nhóm C30 (SLS 3.4.0, từ 5 ô) KHÔNG áp dụng. `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** ô chọn dòng · STT · Mã (đậm, tìm) · Tên (tìm) · Loại (tìm — chọn nhiều; «Chưa phân loại» khi trống) · Trạng thái (tìm; chip) · Ngày tạo · Ngày sửa. Cột Trạng thái là cột icon (`cell: status`, preset `active`: ✓ / ✗ — quy ước cờ bật / tắt, `find: bool`) — dev chốt (như #8 / #10 / #13); F-01-05 M1 viết "pill có viền «Sử dụng» / «Ngừng sử dụng»" (DEVIATION D3). Cột Loại: enum object-backed ⇒ `cell: category` + key `advancedNoteTypes` cùng khoá với ô lọc (RD-01, C15 / C16).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2). Loại là phân loại, không phải trạng thái nên không làm chip.

**Danh sách (R83):** `exclude: [export, import]` có lý do «dev chốt 2026-11-22»; cỡ trang 50 / 100 ở `pageSize` (9.13).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-21 + 2026-11-22)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard, KHÔNG Export · volume small)
- [x] Không Xuất / Nhập Excel; giữ ô chọn dòng + hàng loạt (dev chốt 2026-11-22)
- [ ] **«Chưa phân loại»** (9.17, Q1): chấp nhận cơ chế đề xuất — ô lọc có lựa chọn riêng dịch sang `Type IS NULL`, ô chọn M2 cho bỏ chọn, lưới hiện chữ khi trống?
- [ ] **«Lưu và tạo mới tiếp»** (9.16, Q2): dùng nút «Lưu và thêm mới» mặc định của lõi (đặt lại cả Loại + Trạng thái) hay tự dựng chỉ làm trống Mã + Tên?
- [ ] **CountReferences / CountReferencesBatch** (5.7, 5.8): quyền `Index`? Máy chủ có ép xác nhận khi ngừng sử dụng (9.6, 9.14) — mặc định KHÔNG? (Q3)
- [ ] **Tệp kiến trúc còn ghi Xuất / Nhập / Export / M5** (F-01-05 R-01-05-19, R-01-05-20, `04-AdvancedNote.md`, `MODULES.md`): ai cập nhật? (Q4)
- [ ] Edge cases ⚠️ Verify: 9.10, 9.11, 9.12, 9.16, 9.17
- [x] Danh mục theo khách sạn, không cache danh mục (A-97, dev chốt 2026-11-26)
- [ ] VW-10: hai ô chọn ở module Phòng sắp theo Mã; có cần đổi sang Name tăng dần theo bảng so sánh tiếng Việt (R-01-05-18)?

Đã `status: reviewed` (dev chốt 2026-11-21 và 2026-11-22) → chạy `/analyst Module:AdvancedNote`.
