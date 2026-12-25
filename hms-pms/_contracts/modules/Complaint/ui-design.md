# UI/UX — Complaint (thiết kế lại M15 danh sách và M1 hộp Ghi / Sửa)

> **Trạng thái:** bản 1 của `pt-ui` 2026-12-11 — thiết kế lại hai màn ĐÃ CHẠY (vòng `/vibe`: dev chưa ưng bố cục), trong luật lõi `ux/kinds` + `ux-global`, lệch ⇒ mục 3; dev chốt trên BẢN MẪU `features/sample/complaint` (mục 7b) — **đã chốt 2026-12-11, đã áp vào màn thật cùng ngày** (bản mẫu đã xoá). Nguồn: `F-13-01` (R-13-01-…), `F-13-04` (R-13-04-…, UI-13-04-…), `screens.yaml`, màn thật đang chạy, luật `_bmad/custom/fe/ux/**`, ví dụ doc-v3. Nhìn ảnh: có — màn thật và ngăn «Bộ lọc» thật (mục 0c).

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí đạt | Số đo |
|---|---|---|---|
| M15 Danh sách khiếu nại | nghiệp vụ | dev yêu cầu; màn theo dõi dùng hằng ngày | 13 cột + hàng chip + ngăn lọc |
| M1 Ghi / Sửa khiếu nại | nghiệp vụ | dev yêu cầu; ô phụ thuộc (đơn → phòng) | 5 ô nhập |

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | «Xử lý UI/UX module Complaint: thiếu tìm kiếm nâng cao.» | chat dev 2026-12-11 | đạt trên bản mẫu; màn thật cần máy chủ cho phần điều kiện + bộ lọc đã lưu (mục 8) |
| 2 | «Trình bày box số liệu không cần thiết» — bỏ ba ô số liệu; làm màn THEO DÕI tốt nhất | chat dev 2026-12-11 | đạt trên bản mẫu |
| 3 | «Form nhập dễ nhập và UI tốt hơn form khác.» | chat dev 2026-12-11 | đạt trên bản mẫu, chờ dev xem |
| 4 | «Thêm tên hotel ở cột list.» | chat dev 2026-12-11 | đã rút — bỏ (dev nói) 2026-12-11: «không cần cột hotel name ở list nữa» |
| 5 | Kế hoạch dev duyệt «đồng ý sửa» — danh sách: hàng chip trạng thái có số đếm + «Bộ lọc» (từ khoá · người phụ trách · đền bù · khoảng ngày · VÀ / HOẶC · lưu bộ lọc); cột Mã · Phòng · Mức độ · Nội dung · Loại · Người phụ trách · Trạng thái · «Đã mở»; cuộn ngang Mã đặt phòng · Ngày ghi nhận · Đền bù · Người ghi nhận | chat dev 2026-12-11 | đạt trên bản mẫu (từ khoá: xem mục 3, dòng D2) |
| 6 | Cùng kế hoạch — hộp: một ô chọn tìm được «Phòng / đơn»; tóm tắt đơn một hàng; Loại \| Mức độ 50/50 (radio có nhãn — thay bằng ô chọn, dòng 9); Mô tả; «Phòng liên quan» cuối; Đóng · Lưu; Lưu không khoá theo lỗi ô; ô đơn khoá khi đã gắn đền bù; cảnh báo trùng vẫn là hộp hỏi lại | chat dev 2026-12-11 | đạt trên bản mẫu |
| 7 | Sở thích đã nêu ở các vòng trước: không nhóm nút liền khối; ô hay nhập trước, ít dùng xuống dưới; các hàng thẳng một lưới; danh sách một dòng một bản ghi, ghim cột, cuộn trong khung; nạp không nháy; lỗi chỉ theo lõi, nằm trên ô; giải pháp đơn giản; bám SRS và màn thật | bộ nhớ dự án | đạt trên bản mẫu |
| 8 | «làm đi» — chốt bản mẫu, kèm điểm đã đề xuất cùng lượt: cột «Nội dung» rộng hơn ở 1366, cột «Loại» sang phần cuộn ngang (thứ tự mới, THAY mục 2.1: STT · Mã · Phòng · Mức độ · Nội dung · Người phụ trách · Trạng thái · Đã mở ‖ Loại · Mã đặt phòng · Ngày ghi nhận · Đền bù · Người ghi nhận) | chat dev 2026-12-11 | chốt — áp vào màn thật |
| 9 | Hộp ghi: «Mức độ» (radio) lệch so với ô «Loại khiếu nại» (ảnh khoanh đỏ); «chọn mức khiếu nại dùng select cho đơn giản» — THAY phần «radio» của dòng 6 | chat dev 2026-12-11 | đạt trên màn thật (ảnh `20261211-complaint-sev5`) |

## 0c. Nguồn đã nhìn
- Mã ví dụ doc-v3 đã đối chiếu (đường dẫn tồn tại): `golden/golden-list`, `golden/golden-form-dialog`, `toolbar/list-toolbar-child`, `chips/status-chips-multi`, `table/table-find-cells`, `table/table-cell-builders`, `states/states-lifecycle`, `ct-radio/ct-radio-basic`, `ct-select/ct-field-select-api`, `ct-select/ct-select-storage-find`, `form/form-standard-validation`, `dialog-parts/dialog-parts-summary-band`, `dialog-parts/dialog-parts-title-suffix`, `ct-info/ct-info-layouts`. Chưa chụp ảnh trang doc-v3.
- Ảnh đã nhìn (`E:\CongViec\0.Core\.local\ui-snap\`): `20261211-0031` (danh sách thật), `20261211-0032` (hộp thêm thật), `20261211-0034` (ngăn «Bộ lọc nâng cao» thật của Đặt phòng); ảnh bản mẫu ở mục 7b.

## 1. Người dùng và việc chính
- Actor: lễ tân, trưởng ca, quản lý khách sạn đang mở.
- Việc chính: (a) xem việc chưa xử lý xong, thấy ngay cái nào chưa ai nhận, để lâu, mức Cao; (b) ghi khiếu nại trong lúc khách đang nói (khách đọc số phòng).
- Lỗi hay gặp: chọn nhầm đơn, ghi trùng, phải đọc từng dòng ở hộp chi tiết mới biết nội dung.

## 1b. Bối cảnh và chuẩn ngành
PMS khách sạn, màn dùng ở quầy 1366×768 trở lên, thao tác ngắn, nhiều lần trong ca.

| Mẫu thường gặp ở phần mềm cùng loại `[AI-PROPOSED]` | Vì sao dễ dùng | Áp được? | Cách áp |
|---|---|---|---|
| Hàng đợi mặc định chỉ hiện việc chưa xong | mở màn là thấy việc phải làm | có (đã có) | chip chọn sẵn hai trạng thái (UI-13-04-3) |
| Cột «đã mở bao lâu» | thấy việc để lâu không phải tính từ ngày | có | cột «Đã mở» tính từ `createdDate` |
| Nổi bật việc chưa ai nhận | không bị bỏ sót | có | chữ tông cảnh báo + biểu tượng ở cột Người phụ trách |
| Bộ lọc lưu được thay cho ô số liệu | gọi lại một góc nhìn bằng một bấm | có (lõi) | «Bộ lọc đã lưu» |
| Tìm đơn theo số phòng, mở sẵn khách đang ở | khách gọi từ phòng | có | một ô «Phòng / đơn» |

## 2. Thiết kế từng màn

### 2.1 M15 — Danh sách khiếu nại (list)
| Khối | Vị trí | Nội dung chính | Luôn thấy 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| ① Đầu trang | hàng 1 | tiêu đề; «Ghi khiếu nại» (chính); ⋮ | có | ẩn nút khi thiếu quyền | `golden/golden-list` |
| ② Hàng công cụ | hàng 2 | chip Tất cả · Mới ghi nhận · Đang xử lý · Đã xử lý xong (có số); thẻ điều kiện đang lọc; «Bộ lọc nâng cao ▾» | có, đứng yên | đang tải: số là «–» | `chips/status-chips-multi`, `toolbar/list-toolbar-child` |
| ③ Lưới | phần còn lại | một dòng một khiếu nại; ghim trái STT · Mã · Phòng; ghim phải tác vụ; cuộn trong khung | có | rỗng · lọc không ra · khung xương · lỗi + «Thử lại» | `table/table-find-cells`, `table/table-cell-builders`, `states/states-lifecycle` |
| ④ Chân | đáy | tổng, cỡ trang, chuyển trang | có | — | `golden/golden-list` |
| ⑤ Ngăn «Bộ lọc» | trượt phải (lõi) | bộ lọc đã lưu; «Tiêu chí khác» = Từ khoá; điều kiện VÀ / HOẶC (mức độ, loại, người phụ trách, ngày ghi nhận; đền bù chỉ lọc ở ô cột; không lọc nâng cao theo Nội dung, Cách xử lý, Ngày xử lý xong — R-13-04-22) | mở khi cần | máy chủ chưa hỗ trợ ⇒ chỉ còn «Tiêu chí khác» | `golden/golden-list` |

Thứ tự đọc = Tab: ① → ② → hàng lọc ở cột → dòng → chân. Không còn ba ô số liệu.

```
[Khiếu nại]                                                     [Ghi khiếu nại] ⋮
[Tất cả n][Mới ghi nhận n][Đang xử lý n][Đã xong n]  [thẻ lọc ×]   [Bộ lọc nâng cao ▾]
STT|Mã |Phòng|Mức độ|Nội dung…|Loại |Người phụ trách|Trạng thái|Đã mở ‖ cuộn →  |tác vụ
Tổng: n                                                      20 ▾  1-20/n  |< < > >|
```

| Cột | Hiển thị | Ô lọc ở cột | Nguồn |
|---|---|---|---|
| STT | số thứ tự | — | list.md H3 |
| Mã (ghim) | `id`, không cắt | — | R-13-04-14 |
| Phòng (ghim) | `roomCode` (lúc ghi), «—» khi chung đơn | — | R-13-04-12, -14 |
| Mức độ | pill Thấp / Trung bình / Cao | chọn | R-13-04-4 |
| Nội dung | `description` cắt «…», rê chuột đọc đủ | từ khoá (`keyword`) | yêu cầu 5; R-13-04-10 |
| Loại | pill xám | chọn | R-13-04-5 |
| Người phụ trách | tên; «Chưa phân công» tông cảnh báo | chọn (Chưa phân công · Tôi · từng người) | R-13-04-6, -20 |
| Trạng thái | pill | không (lọc bằng chip) | UI-13-04-3 |
| Đã mở | < 60 phút: phút; < 24 giờ: giờ; còn lại: ngày; đã xong «—» | — | yêu cầu 5 |
| Mã đặt phòng · Ngày ghi nhận · Số tiền đền bù · Người ghi nhận | cuộn ngang | khoảng ngày · chọn đền bù | R-13-04-7, -8, -14 |
| Phòng hiện tại | ẩn mặc định (bật ở cấu hình cột) | — | R-13-04-14 |

Ở 1366 cụm cột tới «Đã mở» vừa khung; ở 1920 hiện đủ mọi cột. Tác vụ dòng: «Xem chi tiết», ⋮ «Lịch sử»; bấm đúp mở chi tiết (như màn thật). Không xuất, không xoá, không hàng loạt (R-13-04-1, UI-13-04-6).
Tiếp cận: chữ tiêu đề cột đầy đủ, «Phòng» và «Đã mở» có chú thích rê chuột; «Chưa phân công» có biểu tượng kèm chữ (không chỉ màu).

### 2.2 M1 — Ghi / Sửa khiếu nại (form-dialog, `dialog-lg` như màn thật)
| Khối | Vị trí | Nội dung chính | Luôn thấy? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| ① Đầu hộp | trên | tiêu đề; Sửa: pill trạng thái cạnh tiêu đề + «Lịch sử» | có | — | `dialog-parts/dialog-parts-title-suffix` |
| ② Phòng / đơn | hàng 1, trọn | ô chọn tìm được | có | khoá khi đã gắn đền bù | `ct-select/ct-field-select-api` |
| ③ Tóm tắt đơn | hàng 2 | 4 ô: Người đặt · Tên đặt phòng · Trạng thái đơn · Phòng | có | chưa chọn: «—» (không đổi chiều cao) | `dialog-parts/dialog-parts-summary-band` |
| ④ Loại \| Mức độ | hàng 3, 50/50 | ô chọn \| ô chọn | có | chưa có loại đang dùng: câu lỗi cả hộp, ẩn nút Lưu | `golden/golden-form-dialog` |
| ⑤ Mô tả | hàng 4, trọn | 3 dòng, nhắc không nhập số giấy tờ, đếm n/2000 | có | — | `golden/golden-form-dialog` |
| ⑥ Phòng liên quan | hàng 5, nửa trái | mặc định «Khiếu nại chung của đơn» | có | — | `golden/golden-form-dialog` |
| ⑦ Chân | đáy | chân lõi `g-dialog-footer`: Đóng · Lưu | có | đang tải: Lưu khoá, phủ đang nạp của lõi, khung xương cao bằng từng hàng ②–⑥ (hộp không nhảy); nạp lỗi / chưa có loại: chỉ còn Đóng | `golden/golden-form-dialog` |

Thứ tự Tab = ② → ④ → ⑤ → ⑥ → Đóng → Lưu. Không tự đặt con trỏ khi mở (UL31).

| # | Ô | Control | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|
| 1 | Phòng / đơn | `ct-field type="select-api"` (bản mẫu: `select`), `loadInitial` | có | khoá theo R-13-01-18 | R-13-01-5, -6; yêu cầu 6 |
| 2 | Loại khiếu nại | `ct-field type="select"` | có | chỉ loại đang dùng (Sửa giữ loại cũ) | R-13-01-8 |
| 3 | Mức độ | `ct-field type="select"` Thấp / Trung bình / Cao, không chọn sẵn; chưa chọn: «Bạn chưa chọn mức độ» `[AI-PROPOSED]` (màn thật đang dùng «Mức độ không hợp lệ»; câu đó của R-13-01-9 chỉ cho giá trị ngoài 0–2 gửi thẳng máy chủ) | có | — | yêu cầu 9; màn thật |
| 4 | Mô tả | `ct-field type="textarea"` rows 3 | có, ≤ 2000 | — | `ComplaintRules`, màn thật |
| 5 | Phòng liên quan | `ct-field type="select"` | không | theo đơn đã chọn | màn thật |

Gợi ý ô ① (ⓘ): «Gõ số phòng, mã đặt phòng, tên khách hoặc tên đặt phòng. Chưa gõ thì liệt kê đơn đang ở; tối đa 20 đơn, gõ thêm để thu hẹp». Nhãn gợi ý: «phòng · mã đơn · khách · trạng thái».
Chữ mới (chỉ THÊM vào `features/main/complaint/i18n/{vi,en}.json`): `complaint.colCode|colRoom|colRoomTip|colContent|colAge|colAgeTip`, `complaint.age.*`, `complaint.keyword|keywordHint|keywordShort|history`, `complaint.form.roomOrReservation|roomOrReservationTip|stayInfo|stayRooms`, `complaint.err.severityRequired`.

### 2.3 Đối chiếu SRS ↔ bản mẫu ↔ màn thật
| Điểm | SRS / đặc tả | Bản mẫu | Màn thật hôm nay |
|---|---|---|---|
| Ba thẻ đếm | R-13-04-16 | bỏ (yêu cầu 2) | có |
| Mô tả ở lưới | R-13-04-17: không là cột | cột «Nội dung» (yêu cầu 5) | không |
| Trường của dòng | R-13-04-14 | thêm «Đã mở», «Nội dung»; trạng thái đơn không hiện | không hiện trạng thái đơn |
| Cột hiện mặc định | UI-13-04-4: tám | chín + bốn cuộn ngang | tám |
| Ô từ khoá | UI-13-04-1: cột Mã đặt phòng | cột «Nội dung» + ngăn «Bộ lọc» | cột Mã đặt phòng |
| Lọc trạng thái | UI-13-04-3: chip | chip | chip + ô chọn ở cột |
| «Xóa bộ lọc (n)» | UI-13-04-5 | thẻ đang lọc + «Bỏ lọc» của lõi | nút riêng của màn |
| Tìm đơn | R-13-01-5: gõ ≥ 2 ký tự | mở sẵn đơn đang ở, một ô | hai ô «Tìm đơn» + «Đơn», ≥ 2 ký tự |
| Dòng «còn hơn 20 đơn» | R-13-01-6 | nói trong ⓘ | dòng chữ dưới ô |
| Mức độ | ba mức | ô chọn (yêu cầu 9) | ô chọn |
| Tóm tắt đơn | thông tin đơn đã chọn | một hàng 4 ô | bảng `ct-info` 2 cột |

## 3. Lệch luật lõi — CHỜ DEV DUYỆT
FE dựng theo luật lõi cho mọi dòng `chờ dev`; bản mẫu vẽ theo đề xuất để dev nhìn.

| Điểm | Luật lõi (mã) | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| D1 Số cột mặc định | list.md «Cấm»: cột > 8 hiện mặc định | tối đa 8, còn lại ẩn | 9 cột đầu + 4 cuộn ngang đều hiện | theo dõi không phải bật cột | dev | **dev duyệt 2026-12-11** («làm đi») |
| D2 Từ khoá ở hai chỗ | list.md L4 + «Tiêu chí khác» chỉ cho tiêu chí không ứng cột | chỉ ô ở cột «Nội dung» | thêm ô «Từ khoá» trong ngăn, cùng tham số, một thẻ | danh sách dev duyệt có từ khoá trong «Bộ lọc» | dev | **không lệch** — màn thật theo luật lõi, chỉ ô ở cột (dev chốt 2026-12-11) |
| D3 Hộp `dialog-lg` lưới 2 cột | form-dialog F3: `lg` 3 cột | 3 cột (Mức độ `g-col-2`) | giữ 2 cột 50/50 như màn thật | hàng 50/50 theo kế hoạch | dev | **dev duyệt 2026-12-11** («làm đi») |
| D4 Chân hộp | form-dialog F1: `g-dialog-footer` | chân lõi | đúng F1: `g-dialog-footer` (`jumpToInvalid`, `closeAction`, `hideSaveNew`, không Xoá); ghi theo `RequestId` vẫn ở `save()` của hộp | bỏ biểu tượng hợp lệ của chân cũ; nạp lỗi / chưa có loại: nút Lưu ẩn thay vì mờ | — | **không lệch** (sửa 2026-12-11 sau soát độc lập) |

## 4. Ánh xạ cho `/analyst`
- `ComplaintList`: bỏ khối thẻ đếm; thứ tự cột mục 2.1; thêm cột `description` (ô lọc `keyword`) và cột tính `openAge`; `status` bỏ ô lọc cột; `assignedUserId`, `compensationAmount`, `createdUser` hiện mặc định.
- `ComplaintForm`: bỏ `reservationKeyword`; `reservationId` thành `select-api` nhãn «Phòng / đơn»; `severity` giữ `select` (yêu cầu 9).
- Đặc tả cần cập nhật nếu dev chốt: R-13-04-14, -16, -17; R-13-01-5, -6; UI-13-04-1, -4, -7.

## 5. CẦN CONTROL MỚI
Không. Dùng control và lớp lõi sẵn có.

### 5b. Đề xuất nâng lên lõi (không chặn)
| Tên đề xuất | Vì sao hay | Mẫu cùng loại | Phương án hôm nay | Dùng lại |
|---|---|---|---|---|
| `ct-select-for-api`: dòng nhắc «còn nữa, gõ thêm» ở cuối danh sách | người dùng biết danh sách bị cắt | ô tìm khách / đơn `[AI-PROPOSED]` | câu trong ⓘ | Đặt phòng, Folio |
| `ct-radio-group`: dấu * ở nhãn nhóm khi bắt buộc | các ô bắt buộc khác có dấu *, nhóm radio thì không | Material form `[AI-PROPOSED]` | chỉ có câu lỗi dưới nhóm khi Lưu | mọi form có radio bắt buộc |

## 6. Điểm cần dev quyết (đã áp mặc định)
| Mã | Đề xuất mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-CPL-1 | Mở «Phòng / đơn» chưa gõ đã liệt kê đơn đang ở | giữ «gõ ≥ 2 ký tự» (R-13-01-5): ít tải hơn, thêm một bước |
| UI-CPL-2 | Mức độ, loại, người phụ trách, ngày ghi nhận là điều kiện nâng cao của lõi (máy chủ phải hỗ trợ); đền bù chỉ lọc ở ô cột; nội dung / cách xử lý / ngày xử lý xong không mở lọc nâng cao | đặt ba ô cố định trong «Tiêu chí khác»: chỉ sửa FE (tham số đã có), nhưng thêm một dòng lệch list.md |
| UI-CPL-3 | Bỏ ô lọc ở cột Trạng thái (chip đã lọc) | giữ ô chọn nhiều: cần ~216px, «Đã mở» bị đẩy ra ngoài khung 1366 |
| UI-CPL-4 | Ô từ khoá chuyển từ cột Mã đặt phòng sang cột «Nội dung» | giữ ở Mã đặt phòng: ô tìm nằm ngoài khung nhìn đầu |
| UI-CPL-5 | Cột «Nội dung» hiện mô tả ở lưới (đổi R-13-04-17 «mô tả là nội bộ, không là cột»); hồ sơ đã che hiện «ĐÃ ẨN DANH» | không hiện: phải mở chi tiết mới biết nội dung |
| UI-CPL-6 | «Đã mở» dưới 1 giờ đếm phút | chỉ giờ / ngày: khiếu nại mới hiện «0 giờ» |

## 7. Tự kiểm
- Mục 0b: #1 đạt trên mẫu (thật cần BE) · #2 đạt · #3 chờ dev xem · #4 đã rút (mẫu không có cột khách sạn) · #5 đạt, riêng từ khoá ở D2 · #6 đạt · #7 đạt.
- 1366×768: hộp gồm 5 hàng, không cần cuộn (đối chiếu ảnh mục 7b); lưới cuộn trong khung.
- Ví dụ doc-v3 ở mục 0c tồn tại: đã kiểm.
- Luật đã đối chiếu: list.md H3, L4, L6, L8, L9, L10; form-dialog F1, F3, validate chỉ lõi; UL15, UL31, UL34, UL35. Máy: `fe-layout-lint` 0 lỗi trên `features/sample`.
- Giới hạn của lõi thấy trên mẫu: thẻ đang lọc của từ khoá mang nhãn cột («Nội dung: …»).

## 7b. Bản mẫu
- Route: `/manage/<vai trò>/sample/complaint` (chỉ dev) · thư mục `FE/src/app/features/sample/complaint/` (`complaint.sample.component.*`, `complaint.sample-data.ts`, `parts/`).
- Khối `parts/` sẽ chuyển sang màn thật: `complaint-list-cell`, `complaint-age.util`, `complaint-keyword-search`, `complaint-form-body`; `complaint-form-dialog` chỉ để dựng ca (màn thật giữ `edit/`).
- Hàng công cụ và ngăn «Bộ lọc» trên mẫu là control THẬT của lõi nối vào dữ liệu giả; lưu / xoá bộ lọc không ghi gì.
- Các ca `?state=`: default · one · empty · empty-filtered · all · long-text · loading · error · locked · filtered · filter · form-new · form-picked · form-errors · form-edit · form-edit-locked · form-duplicate · form-no-category · form-loading.
- Ảnh `ui-snap` (`E:\CongViec\0.Core\.local\ui-snap\`), bản mới nhất của từng ca, 1366 và 1920:

| Thư mục | Ca `?state=` |
|---|---|
| `20261211-0056` | one · empty · empty-filtered · all · error · locked · filtered · filter (chụp trước lần chỉnh bề rộng cột Mức độ / Nội dung và huy hiệu Loại) |
| `20261211-0110` | form-new · form-picked · form-edit |
| `20261211-0121` | form-errors · form-duplicate · form-no-category · form-edit-locked |
| `20261211-0126` | default · long-text |
| `20261211-0129` | form-loading (ảnh còn là bản trước khi thêm khoảng hở giữa các thanh khung xương; chụp lại lúc 01:33 không được vì máy chủ API cổng 5701 đã tắt) |

- `ui-snap` thoát mã 1 ở mọi lượt: chữ bị cắt «…» ở cột Nội dung (chủ ý, có `title`) và lưới cuộn ngang ở 1366 (4 cột sau); 0 lỗi Console, 0 lỗi mạng. 1920 không cuộn ngang.
- Dev «chốt UI» trên bản mẫu: **2026-12-11** («làm đi», kèm 0b dòng 8) · chuyển `parts/` sang `features/main/complaint/parts/` (`complaint-list-cell`, `complaint-form-body`; hàm tuổi gộp vào `complaint.util.ts`) + xoá thư mục mẫu và route `sample/complaint`: **2026-12-11**.

## 8. VIỆC ÁP DỤNG (sau khi dev chốt trên bản mẫu; áp bằng `/vibe`)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| (i) chỉ FE — `complaint.component.{html,ts}` | bỏ thẻ đếm + `loadSummary`; thứ tự / hiện cột; cột «Đã mở»; ô từ khoá sang «Nội dung»; bỏ ô lọc cột trạng thái; bỏ hàng chip và nút «Xóa bộ lọc (n)» tự đặt; thêm `otherSearchTemplate` + `otherSearchKeys = ['keyword']` | chuyển `parts/`; `[host]="this"` giữ nguyên | cấu hình cột đã lưu của người dùng có thể che cột mới |
| (i) `edit/complaint-edit.component.{html,ts}` | bố cục mục 2.2; ô chọn mức độ + câu `severityRequired`; dải tóm tắt; khung xương theo hàng | `complaint-form-body` | giữ nguyên `RequestIntent`, `canSave`, cảnh báo trùng |
| (ii) máy chủ — `ComplaintItemDTO` | thêm `description` (đã che ⇒ «ĐÃ ẨN DANH») | DTO + đọc danh sách | lộ mô tả ở lưới (UI-CPL-5) |
| (ii) máy chủ — tìm đơn | nhận `key`, trả danh sách (hoặc FE bọc), `key` rỗng ⇒ đơn đang ở, kèm số phòng | đổi `SearchReservations` hoặc thêm đường dẫn mới | đổi hợp đồng API, `api.yaml` |
| (ii) máy chủ — lọc nâng cao | lệnh tìm nhận `filter` / `filterMeta` (`SearchBuilder`) | như các màn đã có lọc nâng cao | không làm ⇒ mất điều kiện VÀ / HOẶC và bộ lọc đã lưu |
| (ii) `screens.yaml` / i18n | theo mục 4; khoá `complaint.tiles.*` thôi dùng (không xoá) | `/analyst` | — |
GIỮ NGUYÊN tên trường cũ, route, quyền, cấu trúc hộp.

## 9. Vòng duyệt
| Vòng | Ngày | Ảnh | Dev nhận xét → dòng 0b | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-11 | mục 7b | chưa có | — | chờ dev xem |
| thật-1 | 2026-12-11 | thư mục ui-snap `20261211-0918` … `20261211-0930` (ở lõi, `.local/ui-snap/`) | chưa có | tự soát §0b | Đạt: 1, 2, 5, 6, 8 (cột «Nội dung» 208px, rộng nhất mà 1920 không cuộn ngang). Sửa trong vòng: hộp chi tiết / Sửa luôn báo không có dữ liệu (so mã khách sạn với mã đơn vị). Chưa kiểm được: gõ tìm trong ô «Phòng / đơn» (CSDL dev không có đơn đang ở), tài khoản thiếu quyền «Xem chi tiết». Chờ dev xem |
| thật-2 | 2026-12-11 | `20261211-complaint-sev5` | «Mức độ» lệch ô bên cạnh; «dùng select cho đơn giản» → 9 | sửa theo dev | Đạt: «Mức độ» là ô chọn, thẳng và cao bằng «Loại khiếu nại»; bấm «Lưu» khi trống thì bốn ô bắt buộc báo lỗi. Chờ dev xem |
