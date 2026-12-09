# UI/UX — Reservation · hộp «Khách cũ» / «Khách mới» (thêm khách vào phòng-đơn, F-06-09)

> **Trạng thái:** bản 1 của `pt-ui` 2026-12-05 — thiết kế lại theo yêu cầu dev 2026-12-05 «Cho thêm khách mới, khách cũ cần UX UI review form lại đi và lỗi ko sử dụng dc». AI toàn quyền TRONG luật lõi `ux/kinds` + `ux-global`; lệch ⇒ mục 5. Dev chốt trên MÀN THẬT (mục 10). Nguồn: `features/F-06-09` (R-06-09-…), `screens.yaml` (ReservationGuestPickForm / NewForm / TimeForm), `ui-review-ve-tinh-B.md` mục 4, `ui-design-detail.md` DT-18 / DT-19, decisions #93 / #96 / #102, mã FE + BE hiện tại, luật `_bmad/custom/fe/ux/**`, ví dụ doc-v3. **Nhìn ảnh: CÓ** — ảnh màn thật 1920 do điều phối đưa + ảnh tự chụp 1366 (mục 0c). Tệp này KHÔNG thay `ui-design.md` (hộp Tạo đơn) hay `ui-design-detail.md` (hộp Chi tiết đơn); chỉ phủ `guest/reservation-guest-form` (bốn chế độ `pick` · `new` · `time` · `remove`), trọng tâm `pick` / `new`.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí | Số đo |
|---|---|---|---|
| `pick` — Thêm khách cũ (M22 / F-06-09 M2) | nghiệp vụ — thiết kế ngay | dev yêu cầu + **không dùng được** (B-1) | 1 ô · 1 khối · `dialog-md` |
| `new` — Thêm khách mới (M23 + M24 bước hồ sơ trùng / F-06-09 M3, M4) | nghiệp vụ — thiết kế ngay | dev yêu cầu · 12 ô · 3 nhóm · ô phụ thuộc (Loại ← Số) | 12 ô · 3 khối · `dialog-lg` |
| `time` / `remove` (M25 / M27) | nghiệp vụ | dev yêu cầu xem để thống nhất | 4 / 2 ô · giữ bố cục |

## 0b. Yêu cầu UI của dev (tích luỹ) — BẮT BUỘC
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Mọi hộp khách có dải ngữ cảnh (phòng · loại · trạng thái · số khách) + tiêu đề có động từ + khách + phòng | decisions #93 (dev chốt 2026-12-03) | đạt — giữ; G-7 thêm mục «Giờ vào», G-12 đổi chữ tiêu đề cho khớp nút |
| 2 | Lỗi đỏ dưới ĐÚNG ô, không lỗi khi vừa mở | #93 (G6 review B); form-dialog «Validate chuẩn form» | **chưa đạt trên màn thật** (B-2, B-3) ⇒ G-2, G-3, G-4 |
| 3 | Hộp form ghi «Đóng», hộp gỡ ghi «Huỷ» | #93 (G8) | đạt — giữ |
| 4 | MỘT nút chính tô đặc ở cuối, mang động từ | #93 | đạt — giữ (pick thêm một nút viền «Khách mới», không phải nút chính) |
| 5 | Ô chọn khách cũ hiện «Họ tên · số giấy tờ · SĐT» (SearchGuestCustomers, quyền ManageGuest) | #93; R-06-09-5 | đạt ở máy chủ; **màn không bao giờ có kết quả** (B-1) ⇒ G-1 |
| 6 | Số giấy tờ TRƯỚC Loại; Loại khoá + xoá khi Số trống | #93 D5; R-06-09-13 | đạt — giữ (G-9 thêm tự điền Loại khi Loại trống) |
| 7 | ~~Giới tính = nhóm nút ẩn nhãn~~ ⇒ **#112 (dev 2026-12-05): Giới tính = Ô CHỌN bắt buộc** (có nhãn + *, lỗi dưới ô như mọi ô select), cạnh Họ tên | #93; E8 / U15 → #112 | đạt (mục 13) |
| 8 | Quốc tịch mặc định Việt Nam | #93 Q9 | đạt — giữ |
| 9 | Có Hạng khách + Ghi chú | #93 Q8 | đạt — giữ (chuyển sang nhóm «Thông tin thêm», G-8) |
| 10 | MỘT công tắc đồng ý Email + SMS | #93 Q5; R-06-09-15 | đạt — giữ |
| 11 | Hồ sơ trùng = BƯỚC riêng cùng hộp; «Quay lại sửa» · [Duplicate] «Vẫn tạo hồ sơ mới» · «Dùng hồ sơ này» | #93 (G7); R-06-09-10 / -11 | đạt — giữ; G-10 dùng lại bước này |
| 12 | Sửa giờ `dialog-lg`, cặp [Ngày][Giờ] → [Ngày][Giờ] một hàng | #93 D6 | đạt — giữ |
| 13 | Gỡ khách không có ô Giờ vào; giờ rời mặc định R-06-09-18 | #93 (G2); #102 mục 5 | đạt — giữ |
| 14 | Bảng điều khiển phòng: «Khách cũ» + «Khách mới» (chưa có khách ⇒ «Khách mới» là nút chính) | `ui-design-detail.md` DT-18 / DT-19 (dev vòng 7–8, 2026-12-03) | đạt — giữ hai lối vào; G-6 / G-10 nối hai hộp với nhau |
| 15 | Hai hộp «Khách cũ» / «Khách mới» phải dùng được, review lại form | dev 2026-12-05 (yêu cầu của lượt này) | mới — G-1…G-13 |
| 16 | Giải pháp ĐƠN GIẢN, dùng dữ liệu / chức năng / control đã có; lễ tân càng đơn giản càng tốt; thiếu control ⇒ phiếu lõi, không tự chế, không `::ng-deep` | dev 2026-12-05 (envelope) + nguyên tắc dev đã ghi | mới — mọi G dùng control / mẫu sẵn có (bảng mục 4.1 cột «dùng lại») |

## 0c. Nguồn đã nhìn
- Ảnh màn thật (dev / điều phối): `.local/ui-snap/20261205-0624/manage-quan-tri-2038-reservation-1920-click2.jpg` (Khách cũ) · `.local/ui-snap/20261205-0626/manage-quan-tri-2038-reservation-1920-click2.jpg` (Khách mới).
- Ảnh tự chụp 1366: `.local/ui-snap/20261205-pt-ui-pick/manage-quan-tri-2038-reservation-1366-click3.jpg` (bảng chọn của ô Khách đang MỞ) · `.local/ui-snap/20261205-pt-ui-new/manage-quan-tri-2038-reservation-1366-click2.jpg` (Khách mới ở 1366×768).
- doc-v3 đã chụp: `<lõi>/.local/ui-snap/20261205-pt-ui-guest/doc-v3-forms-1366-focus.png` (`form/form-standard-validation`).
- Ví dụ doc-v3 đã đọc mã: `ct-select/ct-field-select-api` (dòng 37: «[apiUrl] là URL TUYỆT ĐỐI … ct-select-for-api KHÔNG tự nối serverAPI») · `form/form-standard-validation` · `form/fg-toggle-header` · `form/form-group-pair` · `popover/popover-basic` (có) · `cards/cards-note` · `dialog-parts/dialog-parts-size` · `autocomplete-api/autocomplete-api-live`.
- Mẫu cùng phần mềm: hộp Tạo đơn — ô Đối tác dùng thẳng `ct-select-for-api` (`create/reservation-create-form.component.html:60`) và gợi ý «Khách có hồ sơ (n)» bằng `g-popover` (`…create-form.component.html:226-246`, `…create-form.component.ts:229-240`); hộp Check-in đóng với kết quả `'openGuests'` để hộp đơn mở việc tiếp (`check-in/reservation-check-in-form.component.ts:30,145`).

## 1. Người dùng và việc chính
- Actor: Lễ tân (`ManageGuest`). Việc: gán người ở thật vào phòng-đơn trước / lúc Check-in (Check-in bị chặn khi phòng chưa có khách hoặc khách thiếu giấy tờ — R-06-09-21, BR-M06-181). Tần suất: rất cao, ở quầy, thường có khách đứng chờ, nhập bằng bàn phím, đọc giấy tờ trên tay. Phòng gia đình = 2–4 khách liên tiếp.
- Lỗi hay gặp: tạo trùng hồ sơ (khách cũ mà bấm «Khách mới»), sai / thiếu loại giấy tờ, bấm nút không thấy phản hồi (B-2), tìm khách cũ gõ không dấu.

## 1b. Bối cảnh và chuẩn ngành `[AI-PROPOSED]`
| Mẫu thường gặp ở phần mềm khách sạn | Vì sao dễ dùng | Áp dụng được? | Cách áp dụng / vì sao không |
|---|---|---|---|
| Một ô tìm khách duy nhất (tên / SĐT / số giấy tờ), kết quả có thông tin phân biệt | Lễ tân gõ thứ đang cầm trên tay (giấy tờ, SĐT) | có | ô `ct-select-for-api` + nhãn mục «Họ tên · số giấy tờ · SĐT» (đã có ở máy chủ) — G-1, G-5 |
| «Không thấy? Tạo khách mới» ngay tại chỗ tìm | Không phải đóng / mở lại menu | một phần | nút «Khách mới» ở chân hộp (G-6); mang chữ đã gõ sang cần lõi (L-3) |
| Khi nhập khách mới, gợi ý hồ sơ đã có theo tên / SĐT / số giấy tờ | Chặn tạo trùng TRƯỚC khi lưu | có | dùng lại khuôn «Khách có hồ sơ (n)» của Tạo đơn (G-10) |
| Form khách mới tối thiểu: tên, giới tính, quốc tịch, giấy tờ; phần còn lại phụ | Nhập nhanh ở quầy | có | 2 nhóm: «Khách» (bắt buộc + cần cho Check-in) · «Thông tin thêm» (G-8) |
| Loại giấy tờ tự đoán theo quốc tịch / độ dài số | Bớt một lần chọn bắt buộc | có (mặc định, sửa được) | G-9, cần dev xác nhận (UI-06-09-12) |
| Thêm khách liên tiếp không đóng hộp | Phòng gia đình | để dev quyết | không áp mặc định (đơn giản, #93 «một nút chính») — UI-06-09-15 |

## 2. Chẩn đoán UX hiện tại (từng điểm)
| # | Hộp | Điểm | Bằng chứng | Mức |
|---|---|---|---|---|
| D-1 | pick | Ô «Khách» trông như ô gõ chữ (chữ mờ «Gõ họ tên, SĐT…») nhưng KHÔNG gõ được — phải bấm mở bảng chọn rồi gõ vào ô tìm thứ hai bên trong | ảnh 1920 Khách cũ; ảnh 1366-click3; `guest/…form.component.html:30-31` (ct-field select-api = `mat-select` + ô tìm trong bảng) | cao |
| D-2 | pick | Trong bảng chọn: ô tìm ghi «Tìm kiếm theo tên…» (máy chủ tìm cả SĐT / email / số giấy tờ — `CustomerQueries.cs:26-41`); mục đầu danh sách là câu hướng dẫn «Gõ họ tên, SĐT…» nhưng thực ra là mục RỖNG chọn được (chọn ⇒ ô trống ⇒ lỗi bắt buộc) | ảnh 1366-click3; lõi `ct-select-for-api.component.html` (mục `mat-option value=""` mang chữ `placeholder`), `placeholderLabel` mặc định `base.search-by-name` (`…ct-select-for-api.component.ts:42`); `ct-field` không chuyền `placeholderLabel` | vừa |
| D-3 | pick | Gõ 1 ký tự không có phản hồi (cần ≥ 2 ký tự, không câu gợi ý); không kết quả chỉ ghi «Không có kết quả» — không chỉ lối «Khách mới» | `…ct-select-for-api.component.ts:191,208`; html `noEntriesFoundLabel='base.no-results'` | vừa |
| D-4 | pick | ⓘ của ô Khách nói về GIỜ VÀO («Giờ vào ghi theo giờ nhận dự kiến…») — không giải thích ô đang có; người dùng không thấy giờ vào sẽ ghi là bao nhiêu | `…form.component.html:31`; i18n `reservation.guest.hint.pickTime` | thấp |
| D-5 | pick | Không có lối sang «Khách mới» khi tìm không thấy — phải Đóng, bấm lại nút khác trên bảng điều khiển | `…form.component.html:100-111` | vừa |
| D-6 | new | Giới tính bắt buộc nhưng KHÔNG có dấu * (ẩn nhãn) và KHÔNG bao giờ hiện lỗi; ba nút đều chưa chọn khi mở | ảnh 1920 / 1366 Khách mới; `…form.component.html:40`; `…form.component.ts:111`; xem B-2 | **cao** |
| D-7 | new | Ba nhóm có tiêu đề cho 12 ô: «Giấy tờ» chỉ 2 ô + 1 cột trống, «Thông tin chính» lẫn ô phụ (Hạng khách) với ô bắt buộc; ô cần cho Check-in (Số / Loại giấy tờ) nằm sau ô ít dùng | ảnh 1366; `…form.component.html:36-71` | vừa |
| D-8 | new | Ở 1366×768 thân hộp có thanh cuộn (công tắc đồng ý sát chân); dải ngữ cảnh dính tiêu đề nhóm đầu (~8 px, không phải 24 — U24) | ảnh 1366-click2 | thấp |
| D-9 | new | Họ tên + ĐT điền sẵn từ người đặt («fdfsdf» · 0987265582) mà không có dấu hiệu nào cho biết là điền sẵn; điền sẵn theo PHÒNG chứ không theo ĐƠN (B-6) | ảnh 1920 / 1366; `detail/reservation-detail.component.ts:1531,1537` | vừa |
| D-10 | new | Loại giấy tờ bắt buộc khi có Số nhưng phải tự chọn mỗi lần (≈ mọi khách Việt là CCCD) | `…form.component.ts:115`; R-06-09-13 | thấp |
| D-11 | new | Không gợi ý khách đã có hồ sơ khi gõ tên / SĐT — chỉ biết trùng SAU khi bấm lưu (bước hồ sơ trùng) | `…form.component.ts:339-347` | vừa |
| D-12 | chung | Câu lỗi ẩn, chỉ hiện khi rê chuột (thiếu `g-errors-inline` trên thân hộp nghiệp vụ) | `…form.component.html:5`; `kinds/form-dialog.md` dòng 42 | **cao** |
| D-13 | chung | Lỗi máy chủ (kể cả lỗi có `field` của CMD-04) hiện thành hộp ở ĐẦU thân — ở hộp «Khách mới» có cuộn thì người vừa bấm nút ở chân không thấy | `…form.component.html:6-10`; `…form.component.ts:361`; BE `ReservationService.Guests.cs:137` (trả `created.Field`) | vừa |
| D-14 | chung | Từ vựng lệch: nút trên bảng điều khiển là «Khách cũ» / «Khách mới», tiêu đề hộp lại là «Thêm khách có sẵn» | i18n `reservation.panel.guestOld` vs `reservation.guest.title.pick` | thấp |
| D-15 | time / remove | Bố cục đúng đặc tả #93; chỉ dính D-12, D-13 | `…form.component.html:73-95` | thấp |

## 3. Nghi lỗi chức năng («không sử dụng được») — xếp theo khả năng; KHÔNG sửa mã
| # | Nghi vấn | Bằng chứng (tệp:dòng) | Mức chắc chắn |
|---|---|---|---|
| **B-1** | **Ô tìm «Khách cũ» KHÔNG BAO GIỜ có kết quả.** `apiUrl="api/main/Reservation/SearchGuestCustomers"` là đường dẫn TƯƠNG ĐỐI; `ct-select-for-api` gọi thẳng `http.get(dataSource)` không nối `serverAPI` ⇒ yêu cầu đi tới máy chủ FE (`https://localhost:4900`) thay vì API (`https://localhost:5701`), nhận trang `index.html` (200 `text/html`) ⇒ lỗi đọc JSON bị `catchError` nuốt ⇒ danh sách rỗng «Không có kết quả». Đường dẫn này cũng không mang JWT (`jwtInterceptor` chỉ gắn cho URL bắt đầu bằng `serverAPI`) và không qua niêm phong mã hoá ⇒ ở môi trường nào cũng hỏng (prod `baseApiUrl` cũng khác gốc). Gốc ở đặc tả: `screens.yaml:199` ghi `apiUrl: api/main/Reservation/SearchGuestCustomers` và mã sinh chép nguyên. | FE `guest/reservation-guest-form.component.html:30`; lõi `ui/forms/ct-select-for-api/ct-select-for-api.component.ts:230-240`; doc-v3 `ct-select/ct-field-select-api/ct-field-select-api.example.ts:37`; lõi `core/http/jwt.interceptor.ts:56`; `FE/src/environments/environment.ts:9`; **đo 2026-12-05:** `curl -k https://localhost:4900/api/main/Reservation/SearchGuestCustomers?key=ab` ⇒ `200 text/html`; cùng đường ở API không thẻ ⇒ `401` (đúng là endpoint nằm ở 5701). Mẫu đúng: `customer/customer.service.ts:34` (`this.url + '/SearchCareStaff'`, `this.url` = `serverAPI + '/api/main/Customer'`). | **rất cao (đã đo)** |
| B-1b | Cùng gốc, NGOÀI phạm vi hộp khách (nên kiểm cùng lượt): ô Đối tác của Tạo đơn / hộp nhạy cảm dùng `RESERVATION_LOOKUP.partners = 'api/main/Reservation/SearchPartners'` (tương đối) — danh sách ban đầu lấy qua service (tuyệt đối) nên trông như chạy, nhưng GÕ TÌM thì hỏng như B-1; ô Đối tác của Sơ đồ phòng `apiUrl="api/main/RoomPlan/SearchPartners"`. | `reservation/reservation.ui.util.ts:127-130`; `create/reservation-create-form.component.html:60` + `.ts:115`; `sensitive/reservation-sensitive-form.component.ts:69`; `room-plan/create/room-plan-create.component.html:53` | cao (suy từ cùng mã, chưa đo riêng) |
| **B-2** | **«Thêm vào phòng» ở Khách mới như KHÔNG phản hồi khi chưa chọn Giới tính.** `sex` có `Validators.required`, nhưng `ct-choice-group` chỉ vẽ lỗi máy chủ (khoá `server`), không vẽ lỗi bắt buộc; nhóm ẩn nhãn nên không có dấu *. Bấm nút ⇒ `errorKey` = `sex` ⇒ `revealError` chỉ đặt con trỏ vào nút «Nam» (không chữ, không viền đỏ). Màn thật mở với ba nút đều chưa chọn. | FE `…form.component.ts:111` (required), `:48` (MODE_FIELDS), `:250-270` (errorKey / revealError / focusFirst chọn `button`); `…form.component.html:40`; lõi `ui/forms/ct-choice-group/ct-choice-group.component.html` (chỉ nhánh `serverError`); lõi `platform/CHANGELOG.md` 2.37.0 «Lỗi bắt buộc … không đổi» | **rất cao** |
| **B-3** | Câu lỗi của mọi ô chỉ là tooltip khi rê chuột (thân hộp thiếu `g-errors-inline`) ⇒ ở `pick` chưa chọn khách bấm nút chỉ thấy viền đỏ; cộng với B-2 tạo cảm giác «nút không chạy». | `…form.component.html:5` (`class="body-modal g-w-100"`); luật `kinds/form-dialog.md:42`, `ux-global.md:46` | cao |
| B-4 | Chọn nhầm mục rỗng đầu danh sách (chữ «Gõ họ tên, SĐT…») ⇒ `customerId = ""` ⇒ lỗi bắt buộc, không lời giải thích (B-3). | lõi `ct-select-for-api.component.html` (`<mat-option value="">`); ảnh 1366-click3 | vừa |
| B-5 | Lỗi CMD-04 có `field` (vd thiếu giới tính / quốc tịch sai miền) không về đúng ô; hiện ở hộp đầu thân, ngoài tầm mắt khi thân đã cuộn. | BE `ReservationService.Guests.cs:136-137`; FE `…form.component.ts:361`, `…form.component.html:6-10` | vừa |
| B-6 | Điền sẵn người đặt khi **PHÒNG** chưa có khách, đặc tả nói khi **ĐƠN** chưa có dòng khách nào ⇒ đơn 4 phòng: lần «Khách mới» đầu của mỗi phòng đều điền người đặt ⇒ dễ tạo hồ sơ trùng / gán sai người (bước hồ sơ trùng chỉ bắt được khi trùng số giấy tờ / SĐT). | `detail/reservation-detail.component.ts:1531` (`this.guests?.guests.length` = khách của phòng-đơn đang chọn), `:1537`; R-06-09-14 | vừa (lệch đặc tả rõ; tác hại tuỳ thói quen nhập) |
| B-7 | Sau khi sửa B-1: gõ tên KHÔNG dấu («nguyen») có thể không ra «Nguyễn» — `QuickSearch` dùng `FullName.ToLower().Contains(text)`, không dùng `AccentInsensitiveFilter` như ô đối tác cùng service; kết quả tuỳ collation CSDL (chưa đo). | BE `Application/CustomerQueries.cs:26-41` (đối chiếu `ReservationService.Lookup.cs:73`); kiểm bằng `SELECT DATABASEPROPERTYEX(DB_NAME(),'Collation')` (điều phối chạy) | thấp–vừa (chưa đo) |
| B-8 | «Phòng Chưa xếp bị máy chủ chặn» — **LOẠI TRỪ**: `AddGuestBodyAsync` / `AddNewGuest` chỉ kiểm trạng thái (Booked / Checkin) + `ExpectedStatus`, không đòi `RoomId`. | BE `ReservationService.Guests.cs:14,17-28,73-103,113-127` | thấp (đã đọc mã) |
| B-9 | «Ô bắt buộc ẩn chặn lưu» — **LOẠI TRỪ**: `errorKey` bỏ ô `disabled` (Loại giấy tờ khoá), `guestClassId` không có validator khi ẩn. | `…form.component.ts:250-253,107,111-118` | thấp |
| B-10 | «Nút ghi thoát im lặng vì quyền» — **LOẠI TRỪ thực tế**: `save()` có `return` im lặng khi thiếu `ManageGuest`, nhưng hộp chỉ mở được khi `guestWriteAllowed` (cùng mã quyền). | `…form.component.ts:307`; `detail/reservation-detail.component.ts:1516,1530` | thấp |

**Kết luận:** «Khách cũ» hỏng vì B-1 (chắc chắn); «Khách mới» «không dùng được» nhiều khả năng vì B-2 + B-3 (chưa chọn giới tính ⇒ bấm nút không thấy gì). Hai việc này là SỬA LỖI, làm trước mọi đổi bố cục (G-1 · G-2 · G-3).

## 4. Đề xuất thiết kế lại
### 4.1 Danh sách G (hiện tại → đề xuất → lý do)
| # | Hộp | Hiện tại | Đề xuất | Lý do · dùng lại | Loại |
|---|---|---|---|---|---|
| **G-1** | pick | `apiUrl` tương đối | URL TUYỆT ĐỐI lấy từ service: getter `guestSearchUrl` = `this.url + '/SearchGuestCustomers'` (như `customer.service.ts:34`) | B-1; luật lõi (doc-v3 `ct-field-select-api` dòng 37) | sửa lỗi |
| **G-2** | cả 4 | câu lỗi ẩn (tooltip) | `<form class="body-modal g-w-100 g-errors-inline">` — câu lỗi hiện sẵn dưới ô sau khi bấm nút | B-3; `form-dialog.md:42` (hộp NGHIỆP VỤ ⇒ `g-errors-inline`); ví dụ `form/form-standard-validation` | sửa lỗi |
| **G-3** | ~~new~~ ⇒ **#112** | Giới tính không có lỗi, không dấu * | ~~Dưới nhóm nút: dòng `g-field__note--warn` «Chọn giới tính» (khoá `reservation.guest.err.sex`)~~ ⇒ **ĐÃ THAY (#112, dev 2026-12-05): Giới tính = ô chọn bắt buộc** (`ct-field type="select"`, có nhãn + dấu *, lỗi «bắt buộc» do ô lõi hiện dưới ô như mọi ô select) — không còn dòng cảnh báo riêng; khoá `reservation.guest.err.sex` (cùng `err.fullName` / `err.nationality` / `err.checkIn` / `err.checkOut`) ĐÃ XOÁ khỏi i18n (2026-12-09, decisions #128 — 0 tham chiếu trong mã) | B-2; mục 13 (#112) | đạt (mục 13) |
| **G-4** | cả 4 | lỗi máy chủ ở hộp đầu thân | Lỗi có `field` ⇒ `placeServerFieldError(form, field, message)` (lõi, đã dùng ở Tạo đơn `create…ts:1010`) rồi đặt con trỏ vào ô; không `field` / mất phản hồi / khách sạn đổi ⇒ `g-note` ở **CUỐI thân, sát chân hộp** (cùng chỗ «dải lỗi máy chủ ở CHÂN hộp» của Tạo đơn — #96) kèm `<!-- NOFIELD-OK -->` | B-5; `form-dialog.md:43` (3) | sửa lỗi |
| **G-5** | pick | ct-field select-api: ô tìm ghi «Tìm kiếm theo tên…», mục rỗng mang câu hướng dẫn | Dùng THẲNG `ct-select-for-api` (tiền lệ ô Đối tác `create…html:60`): `placeholder` = «Chọn khách» (ô đóng + mục rỗng), `placeholderLabel` = «Gõ họ tên, SĐT, email hoặc số giấy tờ (từ 2 ký tự)», `[required]`, `[errorText]` (câu `reservation.guest.err.customer` khi chạm), `[selectedValue]` / `(valueChange)` nối `customerId`; giữ `data-field="customerId"` | D-1…D-3, B-4; control lõi sẵn có; khi lõi có L-2 thì quay về `ct-field` | đổi trình bày |
| **G-6** | pick | không lối sang Khách mới | Chân hộp: «Đóng» · **«Khách mới»** (`g-button type="outlined" icon="person_add"`) · «Thêm vào phòng» (chính). «Khách mới» đóng hộp với kết quả `'new'`; hộp đơn nhận `afterClosed` rồi gọi `guestDialog('new')` cho CÙNG phòng (khuôn `CHECK_IN_OPEN_GUESTS`) | D-5; flow «tìm không thấy ⇒ tạo mới» bằng cái sẵn có; chữ đã gõ chưa mang sang được (lõi không phát chữ tìm — L-3) | đổi luồng nhỏ |
| **G-7** | pick, new | ⓘ «giờ vào» treo ở ô Khách; dải chỉ có loại · trạng thái · số khách | Dải ngữ cảnh thêm mục «Giờ vào: dd/MM HH:mm» = `room.checkInTime` khi Booked; khi Checkin ghi «Giờ vào: lúc thêm (ngày HT)» (R-06-09-8 / -18). Bỏ `labelTooltip` pickTime khỏi ô Khách. Booked ghi «n khách» thay «n khách đang ở» | D-4; dùng lại `app-reservation-context-band` (`items` nhãn / giá trị) | chữ / ngữ cảnh |
| **G-8** | new | 3 nhóm (Thông tin chính · Giấy tờ · Liên hệ), 12 ô, có cuộn | **2 nhóm `section.g-fg` có icon + tiêu đề:** ① **Khách** — [Họ tên* (g-col-2)] [Nam·Nữ·Khác*] / [Quốc tịch*] [Số giấy tờ] [Loại giấy tờ] / [Ngày sinh] [Điện thoại] [Email]; ② **Thông tin thêm** — [Địa chỉ (g-col-2)] [Hạng khách] / [Ghi chú (g-col-full, 2 dòng)] / [công tắc đồng ý]. Thứ tự Tab = thứ tự đọc (MODE_FIELDS đổi theo) | D-7, D-8; thứ tự như đọc CCCD / hộ chiếu (tên · giới tính · quốc tịch · số); ô cần cho Check-in (giấy tờ — R-06-09-20/21) nằm trong khung đầu; nhóm ② = ô ít dùng (ui-design.prompt bước 5); vừa 1366×768 phần ① không cuộn | bố cục |
| **G-9** | new | Loại giấy tờ phải tự chọn | Gõ Số giấy tờ khi Loại đang TRỐNG ⇒ tự điền: Quốc tịch Việt Nam + 12 chữ số ⇒ «Căn cước công dân» (0); Việt Nam + 9 chữ số ⇒ «Chứng minh nhân dân» (1); quốc tịch khác ⇒ «Hộ chiếu» (2); không khớp ⇒ để trống (vẫn lỗi «Hãy chọn loại giấy tờ»). Không bao giờ đè Loại người dùng đã chọn. Ô Số dùng `kind="idNumber" [idType]` của lõi (chữ hoa, bỏ khoảng trắng / gạch, cảnh báo mềm định dạng) | D-10; R-06-09-13 giữ nguyên (Loại vẫn bắt buộc khi có Số); control lõi sẵn có (`ct-textbox` kind idNumber) | `[AI-PROPOSED]` — UI-06-09-12 |
| **G-10** | new | Biết trùng chỉ sau khi lưu | Đầu nhóm ① có nút chữ «Khách có hồ sơ (n)» (`g-button type="text" size="sm" icon="person_search"`, chỗ LUÔN giữ bằng `is-invisible` — không nhảy) mở `g-popover` liệt kê ≤ 3 hồ sơ «Họ tên · số giấy tờ · SĐT» tìm bằng `SearchGuestCustomers` (khoá: số giấy tờ ≥ 4 ký tự, không thì SĐT ≥ 4 chữ số, không thì họ tên ≥ 2 ký tự; chờ 350 ms). Bấm một hồ sơ ⇒ chuyển sang BƯỚC «Hồ sơ trùng» SẴN CÓ với đúng hồ sơ đó đã chọn ⇒ «Dùng hồ sơ này» (gán bằng `AddGuest` — `useCandidate`) hoặc «Quay lại sửa» | D-11; khuôn y hệt Tạo đơn (`create…html:226-246`, `create…ts:229-240`, `customerKey`); bước hồ sơ trùng + `useCandidate` đã có; tránh tạo trùng hồ sơ ở quầy | dùng lại |
| **G-11** | new | Điền sẵn người đặt theo phòng, không báo | Chỉ điền khi CẢ ĐƠN chưa có khách (đếm khách của đơn — số `guestCount` của các phòng-đơn đã có ở hộp đơn), đúng R-06-09-14; khi đã điền sẵn, dải ngữ cảnh thêm mục «Điền sẵn từ người đặt» (icon `info`) | B-6, D-9 | sửa lệch đặc tả — UI-06-09-13 |
| **G-12** | pick, new | «Thêm khách có sẵn — phòng …» | Tiêu đề theo đúng chữ nút: «Thêm khách cũ — phòng ‹mã›» / «Thêm khách mới — phòng ‹mã›» (phòng chưa xếp giữ «phòng chưa xếp (‹loại›)») | D-14; một từ vựng | chữ (chi tiết — `/vibe`) |
| **G-13** | chung | dải dính tiêu đề nhóm (~8 px) | Khoảng dải ↔ nhóm đầu = 24 (`.body-modal > *`, U24) — tìm lớp / lề trên host `app-reservation-context-band` làm mất khoảng | D-8 | chi tiết — `/vibe` |
| G-14 | time / remove | — | GIỮ bố cục #93 (D6 / G2); chỉ nhận G-2 + G-4 | D-15 | — |

**Không làm (cân nhắc rồi bỏ, vì nguyên tắc đơn giản):** thẻ `ct-info` đối chiếu sau khi chọn khách cũ (nhãn mục đã có họ tên · số giấy tờ · SĐT); gộp hai nút thành một hộp «Thêm khách» (đổi bảng điều khiển dev đã chốt DT-18/19 — để dev quyết UI-06-09-11); nhóm «Thông tin thêm» thu gọn (ẩn ô làm khó tìm; nhóm ② vẫn vừa màn); «Thêm và thêm tiếp» (UI-06-09-15).

### 4.2 Hộp «Thêm khách cũ» — `pick` · `dialog-md` (giữ cỡ)
**Sơ đồ khối**
| Khối | Vị trí | Nội dung | Luôn thấy 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| A Dải ngữ cảnh | hàng 1, cả bề ngang | loại · pill trạng thái · «n khách» · «Giờ vào …» (G-7) | có | chỉ đọc | `dialog-parts/dialog-parts-summary-band` (khuôn dải) — dựng bằng `app-reservation-context-band` sẵn có |
| B Tìm khách | hàng 2 | ô `ct-select-for-api` «Khách*» (G-5); lỗi dưới ô (G-2) | có | rỗng: «Chọn khách» · đang tìm: vòng quay của ô · không kết quả: «Không có kết quả» (lõi) · lỗi máy chủ không field ⇒ khối C | `ct-select/ct-field-select-api` |
| C Lỗi không thuộc ô | cuối thân (chỉ khi có) | `g-note--error` / `--warn` (G-4) | có | — | `cards/cards-note` |
| Chân hộp | dính đáy | Đóng · Khách mới (viền) · **Thêm vào phòng** | có | đang ghi: nút quay, thân `inert` (giữ như nay) | `dialog-parts/dialog-parts-size` |

Thứ tự đọc = Tab: Khách → Đóng → Khách mới → Thêm vào phòng. Mở hộp ⇒ con trỏ ở ô Khách (Enter / Space / ↓ hoặc bấm ⇒ mở bảng chọn, con trỏ vào ô tìm). Ô bắt buộc trong khung đầu: Khách.
```
┌ 👤 Thêm khách cũ — phòng 203 ─────────────────────────── ✕ ┐
│ 🛏 Family · [Đã đặt] · 0 khách · Giờ vào 01/12 14:00        │ A
│                                                            │
│ Khách*                                                     │ B
│ [ Chọn khách                                          ▾ ]  │
│   ┌──────────────────────────────────────────────────────┐ │   bảng chọn khi bấm:
│   │ 🔍 Gõ họ tên, SĐT, email hoặc số giấy tờ (từ 2 ký tự) │ │
│   │ Nguyễn Văn A · 079123456789 · 0903111222             │ │
│   │ Nguyễn Văn An · 0988777666                           │ │
│   └──────────────────────────────────────────────────────┘ │
│ Chọn một khách                     ← lỗi dưới ô (sau khi bấm nút) │
│ (lỗi máy chủ không thuộc ô — g-note, chỉ khi có)            │ C
├────────────────────────────────────────────────────────────┤
│              ✕ Đóng    [👤+ Khách mới]    [✓ Thêm vào phòng] │
└────────────────────────────────────────────────────────────┘
```

### 4.3 Hộp «Thêm khách mới» — `new` · `dialog-lg` (giữ cỡ, 3 cột)
**Sơ đồ khối**
| Khối | Vị trí | Nội dung | Luôn thấy 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| A Dải ngữ cảnh | hàng 1 | loại · trạng thái · «n khách» · «Giờ vào …» · [«Điền sẵn từ người đặt»] (G-7, G-11) | có | chỉ đọc | `dialog-parts/dialog-parts-summary-band` |
| ① Khách | `section.g-fg`, 3 hàng × 3 cột | Họ tên* · Giới tính* · Quốc tịch* · Số giấy tờ · Loại giấy tờ · Ngày sinh · Điện thoại · Email; đầu nhóm bên phải: «Khách có hồ sơ (n)» (G-10) | **có (toàn bộ)** | Loại khoá khi Số trống (R-06-09-13); gợi ý: chỗ giữ sẵn, ẩn khi 0 | `form/form-group-card` · `form/fg-title-styles` · `form/form-group-action` (nút ở tiêu đề nhóm) · `popover/popover-basic` |
| ② Thông tin thêm | `section.g-fg`, 3 hàng | Địa chỉ · Hạng khách (ẩn khi không nạp được — như nay) · Ghi chú · công tắc đồng ý | một phần (có thể cuộn ngắn — không ô bắt buộc) | Hạng khách ẩn ⇒ Địa chỉ `g-col-full` | `form/form-group-card` · `form/form-toggle-field` |
| C Lỗi không thuộc ô | cuối thân | `g-note` (G-4) | khi có | — | `cards/cards-note` |
| Bước «Hồ sơ trùng» | THAY ①② trong cùng hộp | giữ nguyên #93 (radio ứng viên, «Quay lại sửa» · [Duplicate] «Vẫn tạo hồ sơ mới» · «Dùng hồ sơ này»); G-10 vào bước này với 1 hồ sơ đã chọn | — | — | đã có |
| Chân hộp | dính đáy | Đóng · **Thêm vào phòng** | có | — | — |

Thứ tự đọc = Tab: Họ tên → Giới tính → Quốc tịch → Số giấy tờ → Loại giấy tờ → Ngày sinh → Điện thoại → Email → (Khách có hồ sơ — chỉ khi hiện) → Địa chỉ → Hạng khách → Ghi chú → Đồng ý → Đóng → Thêm vào phòng. Mở hộp ⇒ con trỏ ở Họ tên. **Ô bắt buộc trong khung đầu:** Họ tên · Giới tính · Quốc tịch (+ Số / Loại giấy tờ cần cho Check-in). **Tối thiểu lễ tân phải làm:** gõ Họ tên, bấm Giới tính (Quốc tịch đã sẵn Việt Nam) ⇒ «Thêm vào phòng»; nên thêm Số giấy tờ (Loại tự điền — G-9) để Check-in không bị chặn.
```
┌ 👤 Thêm khách mới — phòng 203 ──────────────────────────────────────────── ✕ ┐
│ 🛏 Family · [Đã đặt] · 0 khách · Giờ vào 01/12 14:00 · ⓘ Điền sẵn từ người đặt │ A
│                                                                            │
│ 👤 Khách                                         [🔍 Khách có hồ sơ (2)]    │ ①
│ [👤 Họ tên* …………………………………………………………… ]       [  Nam  |  Nữ  | Khác  ]      │
│                                                Chọn giới tính  ← lỗi (G-3)  │
│ [Quốc tịch* Việt Nam ▾]  [Số giấy tờ ……………… ]  [Loại giấy tờ  CCCD ▾]       │
│ [Ngày sinh       📅 ]   [📞 Điện thoại ……… ]   [✉ Email …………………… ]         │
│                                                                            │
│ ⚙ Thông tin thêm                                                           │ ②
│ [Địa chỉ …………………………………………………………… ]       [Hạng khách ▾ ]               │
│ [Ghi chú ……………………………………………………………………………………………………………………… ]         │
│ (○ ) Khách đồng ý nhận thông báo qua Email, SMS ⓘ                           │
│ (lỗi máy chủ không thuộc ô — g-note, chỉ khi có)                            │ C
├────────────────────────────────────────────────────────────────────────────┤
│                                            ✕ Đóng     [✓ Thêm vào phòng]    │
└────────────────────────────────────────────────────────────────────────────┘
  popover «Khách có hồ sơ»:  ┌ Khách đã có hồ sơ ─────────────────────────┐
                             │ 👤 Nguyễn Văn A · 079123456789 · 0903111222 │ → bước «Hồ sơ trùng»
                             │ 👤 Nguyễn Văn An · 0988777666               │
                             └─────────────────────────────────────────────┘
```

**Ô trong từng khối (new)**
| # | Khối | Ô | Control (tên thật) | Tham số | Nhãn VI | Gợi ý | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 1 | ① | fullName | `ct-field` (text) | `class="g-col-2"`, `prefixIcon="person"`, ≤ 100 | Họ tên | — | có | — | R-06-09-9; #93 |
| 2 | ① | sex | `ct-field type="select"` (#112 — thay `choice`) | danh mục `sexs` của lõi, `valueField="id" nameField="name"`; lỗi bắt buộc / lỗi máy chủ dưới ô do lõi vẽ | Giới tính | — | có | — | R-06-09-9; #112 |
| 3 | ① | nationalityId | `ct-field type="select"` | mặc định Việt Nam | Quốc tịch | — | có | điều khiển G-9 | R-06-09-9; Q9 |
| 4 | ① | identificationCard | `ct-field` `kind="idNumber" [idType]` | ≤ 50 | Số giấy tờ | — | không | điều khiển Loại | R-06-09-13; D5 |
| 5 | ① | identificationType | `ct-field type="select"` | khoá + xoá khi Số trống; tự điền G-9 | Loại giấy tờ | — | khi có Số | ← Số, Quốc tịch | R-06-09-13 |
| 6 | ① | birthday | `ct-field type="date"` | `[maxDate]` hôm nay, `[minDate]` 01/01/1900 | Ngày sinh | — | không | — | #93 |
| 7 | ① | phone | `ct-field` | `prefixIcon="call"`, validator `phoneError` giữ | Điện thoại | — | không | ⓘ đồng ý | R-06-09-16 |
| 8 | ① | email | `ct-field` | `prefixIcon="mail"`, validator `emailError` giữ | Email | — | không | ⓘ đồng ý | R-06-09-16 |
| 9 | ② | address | `ct-field` | `g-col-2` (`g-col-full` khi không có Hạng khách) | Địa chỉ | — | không | — | M3 |
| 10 | ② | guestClassId | `ct-field type="select"` | `[isNumber]`, ẩn khi không nạp được | Hạng khách | — | không | — | Q8 |
| 11 | ② | note | `ct-field type="textarea"` | `g-col-full`, `rows=2`, ≤ 2000 | Ghi chú | — | không | — | Q8 |
| 12 | ② | grantConsent | `ct-field type="toggle"` | `labelTooltip` theo R-06-09-16 (giữ) | Khách đồng ý nhận thông báo qua Email, SMS | — | không | ← ĐT, Email | R-06-09-15/16; Q5 |

**Nút:** chính «Thêm vào phòng» (`check`); phụ «Đóng» (text, neutral); pick thêm «Khách mới» (outlined). Không phím tắt mới.
**Chữ giao diện (khoá i18n gợi ý, vi):** `reservation.guest.title.pick` «Thêm khách cũ — phòng ‹room›» · `reservation.guest.group.guest` «Khách» · `reservation.guest.group.more` «Thông tin thêm» · `reservation.guest.hint.searchPanel` «Gõ họ tên, SĐT, email hoặc số giấy tờ (từ 2 ký tự)» · `reservation.guest.choose` «Chọn khách» · `reservation.guest.switchNew` «Khách mới» · `reservation.guest.hits` «Khách có hồ sơ (‹n›)» · `reservation.guest.hitsTitle` «Khách đã có hồ sơ» · `reservation.ctx.plannedIn` «Giờ vào» · `reservation.ctx.inOnAdd` «lúc thêm» · `reservation.ctx.prefilled` «Điền sẵn từ người đặt» · `reservation.ctx.guests` «‹n› khách». Khoá cũ `group.main` / `group.document` / `group.contact` / `hint.pickTime` thôi dùng ở hộp này (gỡ ở `/vibe` nếu không nơi nào khác dùng). Bản en tương ứng.
**Tiếp cận:** lỗi gắn ô (G-2, G-3 `role="alert"`); nhóm nút có `aria-label`; bảng popover `role="group"` + `aria-label` (như Tạo đơn); màu chỉ bằng token / lớp lõi.

### 4.4 `time` / `remove`
Giữ nguyên bố cục đã chốt (`ui-review-ve-tinh-B.md` 4.3 — `time` `dialog-lg` cặp `.g-pair`; `remove` `dialog-md` khuôn xác nhận tự dựng: hậu quả → đối tượng → ô giờ rời). Chỉ thêm G-2 (lỗi hiện dưới ô — quan trọng vì lỗi cận giờ R-06-09-17 / khách cuối R-06-09-19 nằm trên ô Giờ rời) và G-4 (lỗi máy chủ không field ở cuối thân). Không vẽ lại.

### 4.5 Luồng «tìm không thấy ⇒ tạo khách mới» (bằng cái sẵn có)
1. Bảng điều khiển phòng ▸ «Khách cũ» ⇒ hộp pick ⇒ gõ tìm ⇒ không thấy ⇒ «Khách mới» (G-6) ⇒ hộp pick đóng với `'new'` ⇒ hộp đơn mở hộp «Thêm khách mới» cho cùng phòng.
2. Ngược lại: «Khách mới» ⇒ gõ tên / SĐT / số giấy tờ ⇒ «Khách có hồ sơ (n)» hiện ⇒ chọn ⇒ bước «Hồ sơ trùng» ⇒ «Dùng hồ sơ này» (G-10).
3. Bấm lưu mà vẫn trùng ⇒ máy chủ trả Existing / Duplicate ⇒ bước «Hồ sơ trùng» như hiện nay (R-06-09-10 / -11).
Không mang được chữ đã gõ ở bước 1 sang hộp mới (lõi chưa phát chữ tìm — L-3); khi lõi có L-3: điền chữ đã gõ vào Họ tên (chữ), Điện thoại (toàn chữ số ≤ 15) hoặc Số giấy tờ (có chữ + số).

## 5. Lệch luật lõi (`ux/kinds`, `ux-global`) — CHỜ DEV DUYỆT
Không có điểm lệch MỚI trong bản này. Các điểm khác khuôn mặc định đã có từ trước (KHÔNG phải dòng duyệt mới — chỉ dẫn lại):
| Điểm | Luật lõi (mã) | Khuôn mặc định | Hiện dùng | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| Số giấy tờ trước Loại | `form-dialog.md` E7 («loại – số») | Loại trước Số | Số trước Loại | Loại phụ thuộc Số (R-06-09-13) | AI (review B) | theo decisions #93 D5 (dev chốt 2026-12-03) |
| Hộp gán khách không có «Lưu và thêm mới» | `form-dialog.md` «Khung chuẩn» (UL22) | footer lõi đủ nút | MỘT nút chính | hộp hành động (gán khách), không phải CRUD bản ghi | AI (review B) | theo decisions #93 (dev chốt 2026-12-03); xem câu UI-06-09-15 |
| Chân hộp tự dựng (`mat-dialog-actions` + `g-button`) | `form-dialog.md` «Khung chuẩn» (`g-dialog-footer`) | `g-dialog-footer` | tự dựng | bước hồ sơ trùng cần > 2 nút; `confirm.md` cho phép hộp tự dựng | AI (review B) | theo decisions #93 |

## 6. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
- `ReservationGuestPickForm`: node `customerId` — ghi rõ `apiUrl` là đường dẫn LOGIC, FE phải nối `serverAPI` (hoặc khai `control: select-api-direct` nếu SLS có); thêm action phụ «Khách mới» (`result: new`).
- `ReservationGuestNewForm`: 2 block `kind: form` — `title: "Khách"` hàng `[fullName(span 2), sex] · [nationalityId, identificationCard, identificationType] · [birthday, phone, email]`; `title: "Thông tin thêm"` hàng `[address(span 2), guestClassId] · [note(full)] · [grantConsent]`. Gợi ý hồ sơ (`uses: SearchGuestCustomers`) là hành vi FE — SLS chưa có kiểu «gợi ý nổi» ⇒ analyst ghi GAPS.
- Không đổi `ReservationGuestTimeForm`.

## 7. CẦN CONTROL MỚI và ĐỀ XUẤT NÂNG LÊN LÕI (phiếu lõi đề xuất — điều phối hỏi dev, dev xác nhận mới tạo `_pending`)
| Mã | Tên đề xuất | Vì sao (người dùng được gì) | Hôm nay dùng | Module dùng lại |
|---|---|---|---|---|
| L-1 | `ct-choice-group` hiện lỗi BẮT BUỘC / lỗi mang câu (viền nhóm + dòng dưới nhóm, theo `g-errors-inline`) như mọi `ct-*` | Ô bắt buộc dạng nhóm nút không còn «bấm lưu không thấy gì» (B-2) | dòng `g-field__note--warn` tay (G-3) — **#112: hộp Khách KHÔNG còn cần (Giới tính đã là ô chọn)**; vẫn đúng cho form khác còn nhóm nút bắt buộc (Customer…) | mọi form có Giới tính / nhóm nút bắt buộc (Customer, Partner, Check-in…) |
| L-2 | `ct-field type="select-api"` chuyền `searchPlaceholder` (= `placeholderLabel` của ô tìm trong bảng) + chữ «gõ từ 2 ký tự» / «không có kết quả» tuỳ biến | Ô tìm nói đúng tìm theo gì | dùng thẳng `ct-select-for-api` (G-5) | mọi ô tìm khách / đối tác |
| L-3 | `ct-select-for-api`: phát chữ đang tìm `(searchChange)` + khe hành động cuối bảng chọn «＋ Tạo mới "‹chữ›"» (create-from-search) | «Tìm không thấy ⇒ tạo mới» một bước, mang chữ đã gõ | nút «Khách mới» ở chân, không mang chữ (G-6) | khách, đối tác, nhóm đối tác |
| L-4 | `ct-select-for-api` cảnh báo (chế độ dev) khi `dataSource` không bắt đầu bằng `serverAPI` — hoặc tự nối như `ct-autocomplete-api`; máy canh `fe-layout-lint` / gate bắt `apiUrl="api/` chữ cứng trong `.html` | Chặn cả lớp lỗi B-1 / B-1b (ô tìm câm lặng) | service getter URL tuyệt đối (G-1) | mọi phần mềm dùng lõi |
| L-5 | `ct-select-for-api [autoOpen]`: mở bảng chọn + con trỏ vào ô tìm khi hộp mở (hộp chỉ có một việc là tìm) | Mở hộp là gõ được ngay, bớt một cú bấm | focus ô, Enter / bấm mở | hộp chọn khách / đối tác |
| (L1 cũ) | Mục chọn hai dòng (template mục) cho `ct-select-for-api` | đã nêu ở `ui-review-ve-tinh-B.md` 6.5 | nhãn ghép «Họ tên · số giấy tờ · SĐT» | — |

> Bố cục không nghèo đi vì thiếu control: mọi G dùng control / lớp lõi có sẵn; không màu / cỡ cứng, không `!important`, không `::ng-deep`.

## 8. Điểm cần dev quyết (không chặn — ĐÃ ÁP mặc định; đưa vào vòng chốt trên màn thật)
| Mã | Đề xuất mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-09-11 | GIỮ hai lối vào «Khách cũ» / «Khách mới» (DT-18/19), nối qua nút «Khách mới» trong hộp cũ (G-6) và gợi ý «Khách có hồ sơ» trong hộp mới (G-10) | Gộp thành MỘT nút «Thêm khách» mở một hộp (tìm ở trên, form mới ở dưới): ít lựa chọn hơn cho lễ tân nhưng đổi bảng điều khiển đã chốt và hộp lớn hơn |
| UI-06-09-12 | Tự điền Loại giấy tờ khi Loại trống (VN + 12 số ⇒ CCCD; VN + 9 số ⇒ CMND; nước ngoài ⇒ Hộ chiếu), sửa được (G-9) | Luôn để lễ tân tự chọn: chắc chắn hơn về dữ liệu nhưng thêm một lần chọn bắt buộc cho gần như mọi khách |
| UI-06-09-13 | Điền sẵn người đặt CHỈ khi cả ĐƠN chưa có khách (đúng R-06-09-14) + dải báo «Điền sẵn từ người đặt» (G-11) | Giữ như mã hiện tại (theo PHÒNG): tiện cho đơn nhiều phòng cùng một người đặt ở, nhưng dễ tạo hồ sơ trùng / gán sai — phải sửa đặc tả R-06-09-14 |
| UI-06-09-14 | Hộp Khách cũ dùng thẳng `ct-select-for-api` để ô tìm ghi đúng «Gõ họ tên, SĐT, email hoặc số giấy tờ» (G-5) | Giữ `ct-field` và chờ phiếu lõi L-2: ít mã hơn nhưng ô tìm vẫn ghi «Tìm kiếm theo tên…» |
| UI-06-09-15 | KHÔNG thêm «Thêm và thêm tiếp» (giữ một nút chính, #93) | Thêm nút viền «Thêm và thêm tiếp»: phòng gia đình nhanh hơn (không mở lại hộp) nhưng thêm nút, phải sinh `RequestId` mới sau mỗi lần thành công (R-06-09-38) và làm mới dải số khách |

## 9. Tự kiểm
- Mục 0b: #1 đạt · #2 đạt sau G-2/G-3/G-4 (hiện CHƯA đạt trên màn thật) · #3 đạt · #4 đạt (pick thêm nút viền, vẫn một nút chính) · #5 đạt sau G-1 · #6 đạt (+G-9) · #7 đạt (+G-3) · #8 đạt · #9 đạt (nhóm ②) · #10 đạt · #11 đạt (+G-10 vào bước có sẵn) · #12 đạt · #13 đạt · #14 đạt (giữ hai nút) · #15 mới — đáp bằng B-1…B-10 + G-1…G-13 · #16 đạt — không control mới, không `::ng-deep`, mọi khối dẫn ví dụ / mẫu sẵn có.
- Vừa 1366×768 (ước theo ảnh 1366-click2 + bố cục mới): pick — toàn hộp không cuộn; new — dải + nhóm ① (mọi ô bắt buộc + giấy tờ) không cuộn; nhóm ② có thể cuộn ngắn khi bật `g-errors-inline` (mỗi ô giữ thêm một dòng ~18 px).
- Ví dụ doc-v3 tồn tại (`ls` 2026-12-05): `form/form-group-card` · `form/fg-title-styles` · `form/form-group-action` · `form/form-standard-validation` · `form/form-toggle-field` · `form/fg-toggle-header` · `ct-select/ct-field-select-api` · `popover/popover-basic` · `cards/cards-note` · `dialog-parts/dialog-parts-size` · `dialog-parts/dialog-parts-summary-band` — ok.
- Luật đã đối chiếu: `form-dialog.md` (Khung chuẩn, E7, E8, «Validate chuẩn form» 1–5, Cấm), `confirm.md` (hộp tự dựng, thứ tự thân), `ux-global.md` §3 (giải thích ô, lỗi nhập, `g-errors-inline`), U1, U9 (gợi ý giữ chỗ — không nhảy), U10, U15, U24, C30 (nhóm có icon + tiêu đề; nhóm ② = ô ít dùng theo `ui-design.prompt` bước 5). Ô bắt buộc của nghiệp vụ (Họ tên, Giới tính, Quốc tịch — R-06-09-9; Loại khi có Số — R-06-09-13) đều có chỗ.
- Lệnh soát chỗ giữ chỗ sót (mẫu: dấu đô-la + ngoặc nhọn · hai ngoặc nhọn liền · ngoặc vuông kép kiểu toán) trên tệp này = 0 dòng (khoá i18n có tham số ghi bằng ‹ ›).

## 10. VIỆC ÁP DỤNG (áp bằng `/vibe` — GIỮ NGUYÊN tên trường, API, quyền; KHÔNG tự áp)
**(i) Chỉ FE**
| Tệp | Thay đổi | Cách làm (control / lớp có sẵn) | Rủi ro |
|---|---|---|---|
| `FE/…/reservation/reservation.service.ts` | getter `guestSearchUrl` (+ hàm `searchGuestCustomers(key)` cho G-10) | `this.url + '/SearchGuestCustomers'` như `customer.service.ts:34` | thấp |
| `FE/…/reservation/guest/reservation-guest-form.component.html` | G-2 (`g-errors-inline`) · G-4 (note lỗi xuống cuối thân) · G-5 (`ct-select-for-api` trực tiếp, `data-field="customerId"`) · G-6 (nút «Khách mới») · G-8 (2 nhóm, thứ tự ô) · G-3 (dòng lỗi giới tính) · G-10 (nút + `ng-template` popover như Tạo đơn) | lớp / control lõi; không scss mới | vừa — đổi DOM nhiều; test node của hộp khách cần cập nhật bộ chọn |
| `FE/…/reservation/guest/reservation-guest-form.component.ts` | `MODE_FIELDS.new` theo thứ tự G-8 · `close('new')` · `placeServerFieldError` · tìm gợi ý (debounce + switchMap như Tạo đơn) · G-9 tự điền Loại (chỉ khi trống) · band (`plannedIn`, `prefilled`) · bỏ `hint.pickTime` | hàm thuần trong util (test được) | vừa — ý định `RequestId` giữ nguyên; G-10 dùng `useCandidate` sẵn có |
| `FE/…/reservation/detail/reservation-detail.component.ts` | `guestDialog`: `afterClosed` kết quả `'new'` ⇒ `guestDialog('new')`; điều kiện điền sẵn theo khách của CẢ đơn (G-11) | khuôn `CHECK_IN_OPEN_GUESTS` | **vừa — agent khác đang sửa `reservation/detail/**`: áp SAU khi lượt đó xong (gom một agent — nguyên tắc dev)** |
| `FE/…/reservation/i18n/vi.json`, `en.json` | khoá mới mục 4.3 «Chữ giao diện»; sửa `title.pick` | — | thấp |
| (B-1b, ngoài phạm vi) `reservation.ui.util.ts:127-130`, `room-plan/create/…html:53` | đường dẫn tìm đối tác tuyệt đối | như G-1 | thấp — đề nghị điều phối gộp cùng lượt |

**(ii) Kéo theo spec / BE**
| Tệp | Thay đổi | Ghi chú |
|---|---|---|
| `_contracts/modules/Reservation/screens.yaml` (ReservationGuestPickForm / NewForm) | ghi chú `apiUrl` là đường LOGIC (FE nối `serverAPI`); 2 nhóm mới; action «Khách mới» | qua `spec-update` của `/vibe` |
| `_contracts/_architecture/features/F-06-09-khach-trong-phong.md` «Giao diện» | dòng «ĐỔI 2026-12-xx theo dev» cho M2 / M3 sau khi dev chốt | không sửa trong lượt này |
| BE `Application/CustomerQueries.cs` (B-7) | chỉ khi collation CSDL phân biệt dấu: tìm tên qua `AccentInsensitiveFilter` | thuộc hợp đồng VW-09 của MOD-03 (Customer) — hỏi dev / điều phối trước |

## 11. Vòng duyệt màn thật — BẮT BUỘC
| Vòng | Ngày | Ảnh `ui-snap` (thư mục) | Dev nhận xét → dòng 0b | Loại | Kết quả |
|---|---|---|---|---|---|
| 0 (trước thiết kế) | 2026-12-05 | `.local/ui-snap/20261205-0624` · `20261205-0626` · `20261205-pt-ui-pick` · `20261205-pt-ui-new` | «review form lại + lỗi không dùng được» → #15, #16 | bố cục + sửa lỗi | bản 1 này — chờ áp `/vibe` rồi chụp lại |
| 1 (sau áp `/vibe` #110) | 2026-12-05 | `.local/ui-snap/20261205-0718` (Khách cũ — `…-click2.jpg`) · `20261205-0719` (Khách mới — `…-click2.jpg`) | (chờ dev xem) | bố cục + sửa lỗi | áp xong theo mục 12; chụp không bấm nút ghi |

## 12. Kết quả áp (`/vibe` #110, 2026-12-05 — DEV CHỐT theo mặc định; decisions #110)
| Mục | KQ | Đã làm / lệch |
|---|---|---|
| G-1 / B-1 / B-1b | ✓ | URL TUYỆT ĐỐI từ service: `guestSearchUrl`, `partnerSearchUrl`, `partnerGroupSearchUrl` (Reservation) + `partnerSearchUrl` (RoomPlan M5); bỏ hằng `RESERVATION_LOOKUP` tương đối. Test quét: không ô `ct-select-for-api` / `ct-field select-api` nào nhận `api/…` tương đối (ô lọc lưới `findSelectApi` lõi TỰ nối `serverAPI` ⇒ được phép) |
| G-2 / B-3 | ✓ | thân hộp mang `g-errors-inline` ở cả 4 chế độ |
| G-3 / B-2 | ≈ | dòng `g-field__note--warn role="alert"` «Chọn giới tính» dưới nhóm nút khi `sex` lỗi + đã chạm / đã bấm; `[ariaLabel]` «Giới tính (bắt buộc)». Lệch: viền đỏ nhóm nút chờ phiếu lõi L-1 |
| G-4 / B-5 | ✓ | lỗi máy chủ có `field` ⇒ `placeServerFieldError` + con trỏ vào ô; không field / mất phản hồi / khách sạn đổi ⇒ `g-note` CUỐI thân (`data-slot="server-note"`, NOFIELD-OK) |
| G-5 / B-4 | ✓ | `ct-select-for-api` dùng thẳng: ô đóng «Chọn khách», ô tìm «Gõ họ tên, SĐT, email hoặc số giấy tờ (từ 2 ký tự)», `[required]` + `[errorText]` |
| G-6 | ✓ | nút viền «Khách mới» đóng hộp với `GUEST_OPEN_NEW`; hộp đơn mở Khách mới cho CÙNG phòng (chỉ khi phòng đó vẫn đang chọn) |
| G-7 | ✓ | dải: «Giờ vào dd/MM HH:mm» (Booked) / «Giờ vào: lúc thêm» (Checkin); Booked ghi «n khách»; bỏ ⓘ pickTime |
| G-8 | ✓ | HAI nhóm «Khách» · «Thông tin thêm», thứ tự ô theo bản vẽ; Số giấy tờ `kind="idNumber"` + `[idType]` |
| G-9 | ✓ | Loại giấy tờ tự điền khi TRỐNG (VN 12 số ⇒ CCCD, 9 số ⇒ CMND, nước ngoài ⇒ Hộ chiếu); người dùng đã chọn ⇒ không đè (hàm thuần `autoIdType`) |
| G-10 | ✓ | «Khách có hồ sơ (n)» (chỗ giữ `is-invisible`) + `g-popover` ≤ 3 hồ sơ; chọn ⇒ BƯỚC hồ sơ trùng (outcome `Hit`, đúng hồ sơ) |
| G-11 / B-6 | ✓ | điền sẵn người đặt theo CẢ ĐƠN (`orderHasNoGuests` — GetRoomCounts `noGuest/total`, rơi về đếm phòng đã nạp) + dải «Điền sẵn từ người đặt» |
| G-12 | ✓ | tiêu đề «Thêm khách cũ / Thêm khách mới — phòng ‹mã›» |
| G-13 | ✓ | host dải ngữ cảnh mang `g-stack` ⇒ khoảng 24 của `.body-modal > *` có tác dụng |
| G-14 | ✓ | time / remove chỉ nhận G-2 + G-4 |
| B-7 | ✓ | BE `CustomerQueries.QuickSearch` thêm vế họ tên qua `AccentInsensitiveFilter` của lõi (giữ vế cũ); ô tìm đối tác ĐÃ dùng sẵn (`ReservationService.Lookup.cs:73`). [AI-PROPOSED] cùng hàm ⇒ ô tìm danh sách Khách hàng cũng không phân biệt dấu |
| UI-06-09-11…15 | ✓ | áp mặc định cả 5 (không «Thêm và thêm tiếp») |
| L-1…L-5 | — | phiếu lõi đề xuất — điều phối hỏi dev (không ghi `_pending`) |
| Nạp mượt | ✓ | Địa chỉ giữ `g-col-2` trong lúc nạp Hạng khách (không nhảy khi danh mục về) — xem `ui-design.md` «Nạp mượt #110» |

## 13. #112 — «Khách mới» không lưu + Giới tính ô chọn (dev báo 2026-12-05; decisions #112)
Tái hiện THẬT bằng CDP (Chrome không giao diện, https://localhost:4900, đơn BK-2026-00005, phòng-đơn 12; script `scratchpad/repro/repro-112.mjs`, lệnh ghi bị CHẶN ở pha thử). **Hai nguyên nhân gốc:**

| # | Lớp | Bằng chứng (trước khi sửa) | Nguyên nhân | Sửa |
|---|---|---|---|---|
| R1 | FE | Không chọn Giới tính ⇒ bấm «Thêm vào phòng»: 0 yêu cầu mạng, 0 lỗi Console; form `INVALID`, `errorKey = 'sex'`, `sex {v: null, errors: {required}}`; chỉ hiện dòng cam nhỏ «Chọn giới tính» | ô bắt buộc là nhóm nút ẩn nhãn — không nhãn, không *, không viền đỏ (B-2 chỉ vá bằng G-3) ⇒ người dùng không biết ô nào sai | Giới tính = `ct-field type="select"` bắt buộc (danh mục `sexs`, cạnh Họ tên cùng hàng); bỏ `sexError` / `g-field__note--warn` / `sexAria`. Sau sửa: viền đỏ + «Thông tin này bắt buộc» dưới ô + con trỏ tới ô |
| R2 | BE | Chọn Giới tính ⇒ POST AddNewGuest 200, đáp ứng (đã giải mã) `{status: true, outcome: "Created", reservationRoomId: 12}` KHÔNG có `customerId` / `reservationRoomCustomerId`; hộp đóng như đã lưu; GetRoomGuests/12 = `[]`; tìm «khach thu» rỗng; nhật ký diag không có EV-19 | `ReservationService.AddNewGuest` gọi CMD-04 `FindOrCreateAsync` KHÔNG đặt `Mode` ⇒ trống = `Check` (chỉ dự kiến, không ghi) ⇒ Created + CustomerId null ⇒ nhánh trả StatusOk, không gán | `Mode = ECustomerCommandMode.Apply`; «Created» mà không mã ⇒ `WithMessage(false, MsgGuestNotCreated)`; FE `newGuestLanded`: không có dòng khách ⇒ giữ hộp + «Không ghi được khách trong phòng» |

Thêm (không thoát im lặng): `save()` / `useCandidate()` qua `blocked()` — thiếu quyền ManageGuest ⇒ dải báo cuối thân «Bạn không có quyền thêm / sửa khách trong phòng» (`reservation.guest.noRight`). Dữ liệu dev KHÔNG đổi (lần bấm thật duy nhất rơi vào R2 — chế độ Check không ghi gì). Xác minh lưu thật + tìm «khach thu» CHỜ khởi động lại API. Phiếu lõi L-1 không còn cần cho hộp này.

## 14. #114 — validate CHỈ dùng lõi (dev 2026-12-05; decisions #114)
Dev (mở «Thêm khách mới» đã đỏ «bắt buộc» khi chưa gõ): «lỗi sơ đẳng … validate dạng này chỉ cần core là đã đáp ứng». Gốc: hộp TỰ đặt con trỏ vào ô đầu khi mở (`setTimeout(focusFirst)` trong `ngOnInit`) ⇒ bấm ra ngoài là ô đó «touched» ⇒ đỏ; cùng luồng lỗi TỰ VIẾT (getter `errorKey`, cờ `attempted`, `revealError`, `focusFirst`).

| Hành vi | Trước | Sau (bộ của lõi) |
|---|---|---|
| Mở hộp (mọi chế độ) | con trỏ ở ô đầu | KHÔNG ô nào có con trỏ, KHÔNG ô đỏ (`autoFocus: false` + `markAsUntouched`) |
| Bấm qua ô / mở rồi Esc ô chọn, không gõ | ô tự focus lúc mở đỏ dù chưa chạm | ô chưa chạm không đỏ; ô vừa rời được đỏ (quy ước «touched» của lõi) |
| Bấm nút chính khi trống | `errorKey` ⇒ `attempted` + `markAllAsTouched` + `focusFirst(data-field)` tự viết | `markAllAsTouched` ⇒ MỌI ô bắt buộc đỏ + `focusFirstInvalid` (`@ui/dialogs/dialog-save-flow/focus-first-invalid`) ⇒ con trỏ ô lỗi ĐẦU theo DOM |
| Ô «Khách» (ct-select-for-api, không CVA) | lỗi khi `touched \|\| attempted` | lỗi theo `touched` của control (chọn / nút chính) — host `ng-invalid` của lõi nên `focusFirstInvalid` tìm được |
| Lỗi máy chủ có `field` | `placeServerFieldError` + `focusFirst` tự viết | `placeServerFieldError` + `focusFirstInvalid` (như doc-v3 `form-standard-validation`) |
| Bước hồ sơ trùng, «Dùng hồ sơ này» chưa chọn | `errorKey = 'candidateId'` | `Validators.required` trên `candidateId` ⇒ lỗi dưới ô radio + con trỏ (cùng đường); vào bước ⇒ `markAsUntouched` |

VÌ SAO giữ nút tự dựng (không `g-dialog-footer [jumpToInvalid]`): footer lõi cứng chữ «Đóng» + màu nút chính, trong khi hộp gỡ cần «Huỷ» + nút đỏ; bước hồ sơ trùng có ba nút; kết quả Existing / Duplicate / `newGuestLanded` phải GIỮ hộp, `DialogSaveFlow` sẽ toast + đóng. Cách gọn nhất trong khung: nút tự dựng + `markAllAsTouched` + `focusFirstInvalid` (đúng nhánh «hộp không dùng footer» của doc-v3 `form-standard-validation`). Ô CỦA CHẾ ĐỘ (`GUEST_MODE_FIELDS`) chỉ còn để QUYẾT có gửi (`modeInvalid` — ô của chế độ khác, vd Giờ vào khi gỡ, không chặn); ô lỗi đầu do lõi tìm. Chặn tái phạm bằng LÕI (điều phối 2026-12-05 — bỏ cổng tạm tự dựng): `fe-layout-lint` UL31 «Validate = CHỈ lõi» + UL32 «khung chuẩn g-errors-inline» gọi MỘT bước trong `npm run check` của FE PMS (`check:layout`); hộp khách sạch UL31 + UL32 KHÔNG cần nợ (3 dòng nợ UL31 của nó đã rút khỏi `hms/scripts/ui-known-debt.txt`); 8 form Reservation khác + RoomPlan «Tạo đơn» còn NỢ UL31 ở sổ đó (đợt #115). Thăm dò thật: `ui-snap --probe-form` của lõi qua vỏ `hms-pms/scripts/ui-snap-jpg.mjs` («Khách mới» / «Khách cũ», `--probe-save "Thêm vào phòng"`).
