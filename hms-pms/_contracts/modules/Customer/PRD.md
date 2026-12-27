---
module: Customer
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-26
generator: /spec-prep
status: reviewed
---

# PRD — Customer (Khách hàng — MOD-03, đợt 1: F-03-03 + F-03-04; đợt 2: F-03-05 + F-03-07 + F-03-08 — §13)

> Đầu vào: `prep-prompt.md` (DEV CHỐT 2026-11-26, KHÔNG sửa; thắng prompt module và mục Giao diện cũ) · chức năng `_architecture/features/F-03-03-khach-hang.md` (R-03-03-1…64) + `F-03-04-dong-y-nhan-thong-bao.md` (R-03-04-1…22) — nguồn chuẩn của mọi quy tắc, KHÔNG chép nguyên văn ở đây · DDL `_architecture/sql-table/`.
> `status: reviewed` vì dev «chốt hết theo đề xuất» (2026-11-26); điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`. Quyết định của lượt sinh: `_session/decisions.md`.

## 0. Executive Summary

- **Mục đích:** hồ sơ khách (người thực sự ở phòng) của MỘT khách sạn: xem, tìm, lọc, thêm kèm cảnh báo trùng, sửa, xoá hồ sơ tạo nhầm, đồng ý nhận thông báo theo kênh, xuất / nhập Excel, tạo đối tác từ khách; công bố lệnh CMD-04 / CMD-09 và hợp đồng đọc VW-09 / VW-18 cho module khác.
- **Độ phức tạp:** Cao (2 entity sở hữu, dữ liệu cá nhân, đọc chéo khách sạn, chống gửi trùng, 16 endpoint, 3 hợp đồng DI).
- **Rủi ro chính:** (1) dữ liệu cá nhân — nhật ký / câu lỗi / log kỹ thuật không chứa giá trị (R-03-03-61); (2) cách ly khách sạn fail-closed, đọc chéo CHỈ ĐỌC (R-03-03-5); (3) hạng khách là danh mục THEO KHÁCH SẠN (A-97): mọi đường ghi chỉ nhận hạng CÙNG khách sạn với hồ sơ (R-03-03-16), nên module GuestClass đếm `Customer.GuestClassId` trong khách sạn là đúng (nợ A-84 mục 6b đã đóng 2026-11-26).
- **Ngoài phạm vi (HOÃN — DEV CHỐT 1):** ẩn danh hoá (F-03-05), gộp khách (F-03-07), sao chép hồ sơ (F-03-08): không model `BatchOperation*`, không endpoint, không quyền `Anonymize` / `Merge` / `Copy`. Không xoá hàng loạt, không chip trạng thái (R-03-03-64, R-03-03-41). FE: lượt sau.

## 1. Mục đích

Lễ tân quản lý hồ sơ khách của khách sạn của vai trò đang dùng; xem (CHỈ ĐỌC) hồ sơ khách sạn khác (R-03-03-4/5); ghi / đổi đồng ý nhận thông báo Email, SMS (F-03-04); MOD-06 / 07 / 09 / 14 / 15 đọc và tạo khách qua hợp đồng nội bộ.

## 2. Schema attributes (vocabulary)

- `audit: AUD4` (CreatedDate, CreatedUser, UpdatedDate, UpdatedUser) — A-59.
- `naturalKey: none` (R-03-03-17: không `Code`, không ràng buộc duy nhất).
- `softDelete: none` (xoá thật khi không còn tham chiếu — R-03-03-36/37).
- `scope: hotel` (H1 — A-10, A-83, A-84).
- `volume: high` (hồ sơ khách tăng theo thời gian) [AI-PROPOSED].

## 3. SQL DDL

`dbo.Customer` — `_architecture/sql-table/Customer.sql` (21 cột; model + repository ĐÃ CÓ từ module #1, dùng nguyên; chuyển sang `IHotelScoped` + `HotelScopedRepository` — A-84, `UpdatedDate` làm mốc đồng thời — R-03-03-32).
`dbo.CustomerChannelConsent` — `_architecture/sql-table/CustomerChannelConsent.sql` (9 cột, khoá chính tổ hợp `CustomerId, Channel`; TẠO MỚI).

### Bảng dùng chung (luật B1–B2)

| Bảng | Vai | Việc làm ở lượt này |
|---|---|---|
| Partner, PartnerGroup | đọc-ghi / đọc | dùng nguyên; ghi đối tác qua `IPartnerService.Create` |
| CommandRequest | đọc-ghi | dùng nguyên qua `CommandRequestGuard` (CMD-04, CMD-09) |
| GuestClass, Hotel, Reservation, StayDeclaration | chỉ đọc | dùng nguyên |
| ReservationRoomCustomer, NotificationLog | chỉ đọc (đếm DC-12) | TẠO model + repository tối thiểu |
| Quốc tịch, người dùng (lõi) | chỉ đọc | `INationalityRepository`, `IUserRepository` (A-58) |
| BatchOperation, BatchOperationItem | thuộc F-03-05 | KHÔNG tạo (DEV CHỐT 1) |

## 4. Entity tree

```
Customer (root, IAggregateRoot, IHotelScoped)
└── CustomerChannelConsent (con, IHotelScoped; (CustomerId, Channel); không endpoint riêng kiểu CRUD — R-03-04-22)
(đọc) GuestClass, Hotel, PartnerGroup, Reservation.OrdererCustomerId, ReservationRoomCustomer.CustomerId,
      StayDeclaration.CustomerId, NotificationLog.CustomerId, Customer.MergedIntoId
(ghi qua module khác) Partner — IPartnerService.Create
```

## 5. Functions / Endpoints (mức nghiệp vụ)

Route `api/main/Customer`. Chi tiết chữ ký: `api.yaml`.

### 5.1 SearchPaged
Danh sách phân trang 50 / tối đa 100, `Id` giảm dần (R-03-03-43). Ô tìm nhanh (tham số `fullName`) khớp họ tên, email, điện thoại chuẩn hoá, số giấy tờ (R-03-03-40/12). Lọc: Khách sạn, Nhân viên chăm sóc, Hạng khách, Quốc tịch (nhiều), Giới tính, Đồng ý email, Đồng ý SMS (R-03-03-41). `hotelId` khác ⇒ đọc chéo CHỈ ĐỌC, khách sạn phải đang Sử dụng (R-03-03-4); quá 1 000 khách khớp bộ lọc ⇒ lỗi «hãy lọc hẹp hơn» (Field `HotelId`, trần như PartnerGroup — Dev chốt theo đề xuất reviewer 2026-12-03, A-142) [AI-PROPOSED: số 1 000]. Khách ẩn danh / đã gộp hiện «ĐÃ ẨN DANH» / «ĐÃ GỘP VÀO <tên>» (R-03-03-35). `nationalityId` nhận «1,2» và lặp khoá (binder dấu phẩy của lõi — A-131(1), có test bind qua controller).

### 5.2 GetById
Nạp mới nhất (kèm `hotelId` khi đang xem khách sạn khác ⇒ chỉ đọc); không còn ⇒ «Dữ liệu không tồn tại»; `hotelId` trống mà bản ghi khách sạn khác ⇒ 403. Quyền Detail, số giấy tờ đủ, ghi nhật ký xem (R-03-03-20, A-237); các bảng nhiều dòng trả số đã che.

### 5.3 SearchHotels · 5.4 SearchCareStaff · 5.4b SearchGuestClasses
Ô lọc Khách sạn (≤ 10, đang Sử dụng + khách sạn của vai trò). Ô chọn Nhân viên chăm sóc: ≤ 10 người dùng chưa khoá, chỉ `Id` + tên hiển thị [AI-PROPOSED]. Hạng khách (`GET SearchGuestClasses?hotelId=`, quyền Index): TOÀN BỘ hạng của khách sạn của vai trò hoặc của khách sạn đang xem (đọc chéo chỉ đọc, khách sạn phải đang Sử dụng), kể cả hạng Ngừng sử dụng kèm `Status`, sắp theo Tên tăng dần bảng so sánh tiếng Việt; không cache danh mục dùng chung (R-03-03-16, R-01-02-18, A-97) [AI-PROPOSED].

### 5.5 FindDuplicates
Khách trùng cùng khách sạn (không ẩn danh, không gộp), nhãn theo R-03-03-24; chế độ thêm đánh dấu chặn cho «Trùng giấy tờ và quốc tịch» (R-03-03-26); chế độ sửa: dòng «Trùng giấy tờ và quốc tịch» cũng là CHẶN khi cặp giấy tờ + quốc tịch đổi (A-142), trùng mềm chỉ khi số giấy tờ hoặc điện thoại đổi (R-03-03-31), luôn loại trừ chính hồ sơ. Tối đa 100 dòng [AI-PROPOSED].

### 5.6 CountReferences
Đếm DC-12 theo bảng (R-03-03-36).

### 5.7 CreateCustomer (K68)
Thứ tự: `hotelId` của lệnh (403) → bắt buộc / độ dài / miền (R-03-03-6…11, 14, 22) → quốc tịch, hạng khách đang Sử dụng, nhân viên tồn tại → chặn trùng giấy tờ + quốc tịch (R-03-03-26) → cảnh báo mềm khi chưa `confirmWarnings` (R-03-03-25) → MỘT giao dịch Serializable (kiểm chặn + cảnh báo + ghi): khách + hai dòng đồng ý mặc định + một dòng nhật ký (R-03-03-27/58); bế tắc 1205 ⇒ «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì…» (`ResponseMessages.ConcurrentWrite`, A-142) → sau commit, nếu tick: CMD-09 Email rồi SMS, lỗi kênh nào báo kênh đó, không hoàn tác (R-03-03-28/29).

### 5.8 Edit
`hotelId` (403) → NOT_FOUND / 403 → hồ sơ chỉ đọc (R-03-03-35) → mốc `expectedUpdatedDate` BẮT BUỘC = `UpdatedDate`, chưa sửa lần nào thì `CreatedDate` (thiếu ⇒ «Thiếu mốc thời gian…»; lệch ⇒ ERR-STATE `Field = ExpectedUpdatedDate`, giao diện nạp lại — R-03-03-32, `CatalogEditStamp`, A-142) → kiểm như thêm (email chỉ khi đổi — R-03-03-15; quốc tịch / hạng / nhân viên chỉ khi đổi [AI-PROPOSED]) → MỘT giao dịch Serializable: **chặn trùng giấy tờ + quốc tịch như Thêm** khi cặp đó đổi, loại trừ chính hồ sơ, kể cả có `confirmWarnings` (ĐỔI LUẬT — Dev chốt 2026-12-03, A-142; hồ sơ cũ đã trùng sẵn mà giữ nguyên cặp vẫn sửa được ô khác [AI-PROPOSED]) → cảnh báo trùng mềm khi giấy tờ / điện thoại đổi (R-03-03-31) → mốc mới `CatalogEditStamp.Next` (luôn tăng); bế tắc 1205 ⇒ `ConcurrentWrite` → nhật ký một dòng mỗi trường (R-03-03-58/61); đổi một trong năm trường định danh ⇒ `IdDocRevision` + 1 và EV-29 trong cùng giao dịch (R-03-03-33/34). Không trường nào đổi ⇒ không ghi.

### 5.9 Delete (K70)
Hồ sơ `KH.BinhThuong` (R-03-03-39) → còn tham chiếu ⇒ «Không thể xoá vì đã có N bản ghi khác sử dụng» → giao dịch Serializable: xoá (giữ khoá hàng) rồi ĐẾM LẠI; có tham chiếu mới ⇒ huỷ, ERR-STATE (R-03-03-38); bế tắc 1205 ⇒ `ConcurrentWrite` (A-142) → xoá khách + dòng đồng ý + một dòng nhật ký (R-03-03-37).

### 5.10 CreatePartner
«Tạo đối tác từ khách này» (R-03-03-55…57): quyền `Partner/Edit` (kế thừa quyền thêm đối tác); kiểm khách cùng khách sạn, chưa ẩn danh / gộp; từ chối mã KHACH_LE; ghi bằng `IPartnerService.Create` (`Status = true`, `ConfirmWarnings` khi «Vẫn tạo mới»); một dòng nhật ký `CreateCustomer` ở khách; không đổi hồ sơ khách. Nhật ký của đối tác vừa tạo CHỈ ghi «Tên trường: đã đổi» (R-03-03-58, dev chốt 2026-11-26). Giao diện: nút đòi CẢ `Partner/Edit` và `Partner/Index`; hộp có cảnh báo mềm MST / Địa chỉ như form đối tác (R-03-02-13).

### 5.11 GetConsents · 5.12 SaveConsents (F-03-04)
Hộp đồng ý: mỗi kênh một dòng (thiếu dòng = chưa đồng ý), người / giờ đổi, nguồn; khách chỉ đọc ⇒ không kênh (R-03-04-8). Lưu: giao dịch đọc lại khách, chỉ ghi kênh đổi, bật ⇒ `HOP_THOAI`, tắt ⇒ nguồn trống (R-03-04-9/11/14); nhật ký mỗi trường đổi (R-03-04-13).

### 5.13 Export (R-03-03-62/64)
Quyền `Customer/Export`; CHỈ khách sạn của vai trò (`search.hotelId` khác ⇒ 403); bỏ khách đã ẩn danh hoá; theo bộ lọc hoặc đã chọn; 11 cột, KHÔNG số giấy tờ, KHÔNG ngày sinh (dòng xuất không có hai thuộc tính này); nhật ký mỗi lần: khách sạn, bộ lọc (không giá trị cá nhân), số dòng.

### 5.14 ImportTemplate · 5.15 Import (R-03-03-63)
Quyền `Edit`; chỉ THÊM vào khách sạn của vai trò qua đúng đường `CreateCustomer`; trùng số giấy tờ / điện thoại với CSDL hoặc dòng trên trong tệp = LỖI dòng; hai lượt cùng kết quả; ô số của Số giấy tờ / Điện thoại bị từ chối để không mất số 0 đầu [AI-PROPOSED].

### 5.16 Hợp đồng nội bộ (không endpoint)
- **CMD-04** `ICustomerCommands.FindOrCreateAsync` (R-03-03-44…49): `Mode` trống = `Check` [AI-PROPOSED].
- **CMD-09** `ICustomerCommands.GrantConsentAsync` (R-03-04-15…20).
- **VW-09** `ICustomerDirectory.SearchAsync` / `GetByIdsAsync` (R-03-03-50…53, R-03-04-4/7/21).
- **VW-18** `ICustomerDirectory.GetIdentityNumbersAsync` (R-03-03-54).
`hotelId` của mọi hợp đồng PHẢI bằng khách sạn của ngữ cảnh (khác ⇒ 403) [AI-PROPOSED — như `IPartnerDirectory`].

## 6. Validation rules

| Trường | Luật | Nguồn |
|---|---|---|
| FullName | bắt buộc; cắt + gộp khoảng trắng; ≤ 100 | R-03-03-6/9 |
| Sex | bắt buộc ∈ 0, 1, 2 | R-03-03-7 |
| NationalityId | bắt buộc; chọn mới phải đang Sử dụng | R-03-03-8 |
| IdentificationCard | chuẩn hoá (hoa, bỏ trắng và `-`); ≤ 50 | R-03-03-19 |
| IdentificationType | đi cùng số giấy tờ; 0, 1, 2, 3, 9 | R-03-03-22 |
| Phone | ≤ 20; lưu nguyên văn (chỉ khoảng trắng ⇒ trống [AI-PROPOSED]); không chặn định dạng | R-03-03-11 |
| Email | ≤ 100; đúng dạng theo `PTCore.Common.EmailRules` (chặt hơn R-03-03-14 — như module Partner) | R-03-03-14/15 |
| Address / Note | ≤ 200 / ≤ 2000 | R-03-03-9 |
| Birthday | không trước 1900-01-01, không sau hôm nay UTC+7 | R-03-03-10 |
| GuestClassId | tuỳ chọn; PHẢI cùng khách sạn với hồ sơ ở MỌI đường ghi (form, CMD-04, nhập Excel, gọi thẳng API — khác khách sạn 403, không tồn tại «Hạng khách không hợp lệ»); chọn mới phải đang Sử dụng | R-03-03-16, A-97, A-84 |
| CareStaffId | tuỳ chọn; người dùng lõi tồn tại | R-03-03-16 |

Cảnh báo MỀM (mẫu số giấy tờ theo loại, số chữ số điện thoại, gợi ý đầu số) do giao diện tính, không chặn (R-03-03-11/13/21).

## 7. Permission matrix

| Endpoint | Quyền |
|---|---|
| GetById | Customer/Detail (A-237) |
| SearchPaged, SearchHotels, SearchCareStaff, SearchGuestClasses, FindDuplicates, CountReferences, GetConsents | Customer/Index |
| CreateCustomer | Customer/Create (K68) |
| Edit, SaveConsents, ImportTemplate, Import | Customer/Edit |
| Delete | Customer/Delete (K70) |
| Export | Customer/Export |
| CreatePartner | **Partner/Edit** (kế thừa quyền thêm đối tác — R-03-03-55, SRS `inherit_from M03-F02-ADD`); nút ở giao diện đòi thêm `Partner/Index` (dev chốt 2026-11-26) |

CMD-04 không có endpoint ⇒ quyền `Customer/FindOrCreate` KHÔNG đăng ký ở lượt này (MOD-06 gác ở endpoint của nó). Quyền `Customer/Detail` KHÔNG đăng ký (không endpoint nào dùng — bỏ khỏi `sso-081`, Dev chốt theo đề xuất reviewer 2026-12-03, A-142).

## 8. State machine

Không cột trạng thái (R-03-03-2): `KH.BinhThuong` → (K70) `KH.Bo`. `KH.AnDanh`, `KH.DaGop` chỉ đọc (do chức năng hoãn đặt). Không khai `stateMachine`.

## 9. Edge cases

### 9.1 Hai người sửa cùng lúc
Lệch mốc hoặc mất cuộc đua cập nhật ⇒ ERR-STATE, không ghi, không tăng `IdDocRevision`.
### 9.2 Hai lệnh thêm cùng số giấy tờ đồng thời
Giao dịch Serializable bao lần kiểm chặn + ghi (cả Thêm, Sửa và CMD-04 Apply); lệnh thua nhận lỗi chặn trùng hoặc — khi SQL Server chọn làm nạn nhân bế tắc 1205 — «ghi cùng lúc» (`ConcurrentWrite`, gửi lại được); CMD-04 tra kết quả theo RequestId TRƯỚC khi báo (lần song song cùng RequestId đã thắng ⇒ trả kết quả đó). Không tạo hồ sơ thứ hai (A-142). [Chưa kiểm trên SQL Server thật — test giả lập lỗi 1205]
### 9.3 Xoá khi MOD-06 vừa gán khách
Đếm lại sau khi giữ khoá hàng ⇒ ERR-STATE.
### 9.4 Đồng ý ghi lỗi sau khi đã thêm khách
Khách giữ nguyên; trả câu R-03-03-29.
### 9.5 CMD gửi lại cùng RequestId
Trả kết quả lần đầu (chỉ Id + trường nghiệp vụ, không dữ liệu cá nhân trong `CommandRequest.ResultJson`).
### 9.6 Đơn vị chưa gán khách sạn
Mọi đọc / ghi bị chặn (400 `HOTEL_NOT_ASSIGNED`).
### 9.7 Đọc chéo
Sắp + cắt trang trong bộ nhớ (đường đọc chéo chưa phân trang ở CSDL — nợ H1), trần 1 000 dòng khớp bộ lọc, quá ⇒ lỗi «hãy lọc hẹp hơn» (A-142; phân trang ở CSDL — backlog).
### 9.8 Nhật ký đối tác tạo từ khách
Dòng nhật ký của module Partner ghi với `Object = "Partner"` (không lẫn vào lịch sử khách) và CHỈ còn «Tên trường: đã đổi», không giá trị nào (R-03-03-58/61, dev chốt 2026-11-26; nên hỏi thêm pháp chế). Đường thêm đối tác thường (module Partner) giữ nguyên, vẫn ghi giá trị [NEEDS CONFIRMATION: Q-62 cho đối tác cá nhân].

## 10. Notes

- Q-05 (ẩn danh hoá vs nhật ký bất biến) vẫn mở — chức năng liên quan hoãn.
- EV-29 phát qua `IEventPublisher` (đồng bộ, chưa outbox — A-55).
- Nợ UI/UX: hộp M2 13 ô (DEV CHỐT 6).

## 11. CategoryData

Enum: `ESex`, `EIdentificationType`, `EConsentSource`, `ENotificationChannel` (`[CategoryEnum]`). KHÔNG `[CategorySql]` cho `Customer` (entity theo khách sạn). Ô chọn / ô lọc Hạng khách nạp qua `SearchGuestClasses` (danh mục theo khách sạn — A-97, KHÔNG `categoryData`); tên hạng trên lưới là `GuestClassName` máy chủ gắn theo khách sạn đang xem; Nhập Excel khớp Mã / Tên hạng trong khách sạn đang mở (R-03-03-63). Quốc tịch dùng danh mục lõi.

## 12. Screen inventory

| # | Màn | Loại | Chức năng | API |
|---|---|---|---|---|
| M1 | CustomerList | list | danh sách, tìm, lọc, ô chọn dòng, xuất / nhập | SearchPaged, SearchHotels, SearchCareStaff, SearchGuestClasses, Export, ImportTemplate, Import |
| M2 | CustomerForm | form-dialog `lg` | thêm / sửa / chỉ đọc (13 ô, 4 nhóm); nợ UI/UX | GetById, SearchCareStaff, SearchGuestClasses, CreateCustomer, Edit, CountReferences, Delete, FindDuplicates |
| M3 | CustomerDuplicateConfirm | confirm `lg` | cảnh báo trùng (hai chế độ) | FindDuplicates |
| M4 | CustomerDeleteConfirm | confirm `sm` | xác nhận xoá | CountReferences, Delete |
| M5 | CustomerPartnerForm | form-dialog `lg` | tạo đối tác từ khách (7 ô) | CreatePartner (+ API Partner: SearchGroups, FindDuplicates) |
| M6 | CustomerConsentForm | form-dialog `md` | đồng ý nhận thông báo | GetConsents, SaveConsents |

M3 – M6 là các hộp trong prompt (M3 cảnh báo, hộp xác nhận, đối tác, đồng ý). KHÔNG dựng nút / hộp của F-03-05 / 07 / 08.

## 13. Đợt 2 — F-03-05 · F-03-07 · F-03-08 (A-121, dev chốt 2026-12-01; prep-prompt-dot2.md)

Cập nhật TẠI CHỖ, không đổi hợp đồng đợt 1 (16 action giữ nguyên; `CustomerSearchPagedCommand` chỉ THÊM cờ tuỳ chọn `ExcludeReadOnly`). Quy tắc nguồn: `_architecture/features/F-03-05…`, `F-03-07…`, `F-03-08…` (không chép).

| Action | Quyền (tệp luồng §3) | Key | Quy tắc chính |
|---|---|---|---|
| CheckAnonymize · Anonymize | Customer/Anonymize | K71 | R-03-05-1…21: GATE-11, che 7 cột, xoá đồng ý, nhật ký không giá trị, EV-24, RequestId |
| PreviewAnonymizeBatch · AnonymizeBatch · RetryAnonymizeBatch | Customer/Anonymize (kế thừa) | K71 (thao tác con) | R-03-05-29…36: quét theo Id, BatchOperation ANONYMIZE_CUSTOMER, mỗi dòng một giao dịch, EV-26 |
| CheckMerge · Merge | Customer/Merge | K72 (CMD-07) | R-03-07-1…32: cùng khách sạn, chọn hồ sơ giữ, đồng ý chặt nhất, che hồ sơ bị gộp, EV-30, RequestId |
| PreviewCopy · Copy | Customer/Copy | K69 | R-03-08-1…26: nguồn khác đích + đang Sử dụng, trần CF-11, 10 cột, hạng theo Code, nhật ký không số giấy tờ, RequestId |

- GATE-11 (`ICustomerGate`) là hợp đồng DI do MOD-03 làm chủ; bên đăng ký cài `ICustomerGateCheck` trong module của mình (EP-12). Đợt này đăng ký MOD-13 (`ComplaintCustomerGateCheck`, chỉ cảnh báo) và bên nhận EV-24 của MOD-13 (`ComplaintCustomerAnonymizedHandler`, K56 — OQ-M13-009). MOD-06 / 07 / 09 chưa đăng ký (backlog).
- Sự kiện EV-24 / EV-26 / EV-30 phát qua `IEventPublisher` đồng bộ trong giao dịch (A-55 chờ lõi); F-07-06 (MOD-07, chuỗi #37) cắm bộ nhận của họ — MOD-03 không sửa tệp Declaration.
- Khoá độc quyền hàng (TX-09 / TX-20) và khoá chia sẻ (sao chép): khung không có API khoá hàng ⇒ giao dịch Serializable + đọc lại + `UpdatedDate` concurrency token (GAP khung, decisions #37).
- Khách sạn của ẩn danh hoá = khách sạn của vai trò (A-83); ô chọn khách sạn kể cả khách sạn Ngừng sử dụng (R-03-05-27) KHÔNG làm — decisions #36 [chờ dev].
- Q-05 / OQ-M03-023 / OQ-M03-040 / OQ-M03-049 vẫn mở (pháp chế) — mã theo mặc định của tệp chức năng.
