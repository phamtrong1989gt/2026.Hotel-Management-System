# Review + đề xuất thiết kế lại — hộp «vệ tinh» NHÓM B của Reservation (đơn · phòng-đơn · giá · khách)

> **Trạng thái:** đề xuất của `pt-ui`, ngày 2026-12-03. Dev chưa duyệt. Không có mã nào bị sửa; một agent khác sẽ sửa theo bản này sau khi dev chốt.
> **Phạm vi:** 5 component, 12 chế độ: `edit/` (Sửa đơn + Xác nhận đặt phòng) · `room/` (Thêm phòng · Sửa phòng-đơn) · `sensitive/` (Đổi nhóm · Đổi đối tác · Đổi loại phòng) · `guest/` (Chọn khách có sẵn · Thêm khách mới · Sửa giờ · Gỡ khách) · `import-guests/` (Nhập khách từ tệp, 3 bước).
> **Nguồn:** mã FE `FE/src/app/features/main/reservation/{edit,room,sensitive,guest,import-guests}/*.html|ts` và `detail/reservation-detail.component.ts:1153-1233,1400`, i18n `reservation/i18n/vi.json`. Nghiệp vụ: `features/F-06-04-sua-don.md` (R-06-04-3…27, UI-06-04-1…9, M1–M6), `F-06-09-khach-trong-phong.md` (R-06-09-5…19, M2–M7), `F-06-13-nhap-danh-sach-khach-tu-file.md` (R-06-13-4…14, UI-06-13-1…11), `F-06-02` (đối chiếu với form Tạo đơn), `screens.yaml:206-301`, `ui-debt.md:32-43`, `_session/decisions.md` #84 #86. Quy tắc UI: `ui-design.md` mục 9.1 (dòng 1–30), `_plan/lessons.md` #31. Lõi: `_bmad/custom/fe/ux/kinds/form-dialog.md` (E3–E8, «Hành vi»), `kinds/confirm.md`, `ux-global.md` («Giải thích một ô», U24), `theme/styles/_custom.scss` (`.g-pair`, `.g-meta-list`, `.g-card--band`, cỡ hộp :4421-4458).
> **Hình ảnh:** chưa xem ảnh màn PMS thật vì hộp phải đăng nhập mới mở được. Bản này dựng từ mã đang chạy, đặc tả và ví dụ sống. Đã chụp và xem các trang doc-v3 `/doc-v3/form-groups`, `/doc-v3/screens`, `/doc-v3/overlays` ở 1366 px, ảnh để tại `0.Core/.local/ui-snap/pms-satellite-B/` (không đưa vào git). Ví dụ đã đọc mã: `dialog-parts/dialog-parts-edit`, `dialog-parts/dialog-parts-size`, `form/form-group-pair`, `form/form-toggle-field`, `lists/lists-meta-list`, `ct-info/ct-info-layouts`, `screens/screens-entry-form`, lõi `ui/dialogs/import-dialog`.

---

## 0. Tóm tắt

| Mức | Số mục | Nặng nhất |
|---|---|---|
| **cao** | 14 | (1) Sửa đơn kiểm lại định dạng ĐT / Email kể cả khi ô không đổi, nên đơn từ kênh bán có số sai mẫu sẽ không lưu được dù chỉ sửa ghi chú. Điều này trái R-06-04-6. (2) Ba hộp nhạy cảm hỏi HAI lần cùng một câu, nhưng KHÔNG cho thấy đêm nào sẽ được tính lại và đêm nào giữ nguyên (R-06-04-16). Câu hậu quả còn lỗi thời («phòng giá thủ công», trong khi #86 đã đổi sang tính theo từng đêm). (3) Sửa phòng-đơn không cho thấy hậu quả khi đổi ngày (đêm thêm hoặc bỏ, giá của đêm mới, đêm đã ghi tiền phòng). Ngày cũng chưa bám ngày hệ thống. (4) Hộp «trùng hồ sơ khách» chỉ hiện «Hồ sơ khách số 123», không đủ thông tin để chọn. (5) Cả 5 hộp báo lỗi bằng một dòng chữ mờ ở cuối form; hộp Khách còn hiện lỗi ngay khi vừa mở. |
| **vừa** | 21 | Sửa đơn và Thêm phòng chưa khớp với Tạo đơn (thứ tự, nhãn, cặp ngày + giờ, ô số, cách gắn hồ sơ). Cùng một thứ đang có ba tên: «Nhóm đối tác», «nhóm nguồn khách», «nhóm giá». Thêm phòng không có giá và không có cảnh báo vượt tồn. Ô chọn khách chỉ hiện họ tên. |
| **thấp** | 10 | Cỡ hộp lệch `screens.yaml`, công tắc đặt cạnh ô ghi chú, nhãn nút, bảng HTML tự dựng ở hộp nhập tệp. |

**Hướng sửa chung:** đầu hộp là ngữ cảnh chỉ đọc, sau đó tới ô nhập, cuối cùng là khối hậu quả. Lỗi hiện đỏ trên đúng ô. Chân hộp xếp: Đóng/Huỷ, nút phụ có viền, rồi MỘT nút chính ở cuối. Ngày giờ là cặp `.g-pair` bám ngày hệ thống, giống Tạo đơn. Ba khối dùng chung: dải ngữ cảnh, khối «Ảnh hưởng khi lưu», khối «Lý do». Chi tiết ở mục 6.

---

## 1. Hộp «Sửa đơn» — `edit/` (F-06-04 khối I, II + M6 Xác nhận đặt phòng)

### 1.1 Hiện trạng
`dialog-lg` 720 px (`detail.ts:1161`). Tiêu đề là «Sửa đơn {ref}», icon `edit_note`. Hộp có hai nhóm `section.g-fg`:
- **Người đặt:** Họ tên · Điện thoại · Email (`g-form-row--3`), sau đó là ô `select-api` «Người đặt là khách có hồ sơ» chiếm cả hàng (`html:22-32`).
- **Thông tin đặt phòng:** Thanh toán · Nguồn đặt phòng · Mã đặt phòng trực tuyến / Khách đoàn (công tắc) · Tên đoàn · Màu hiển thị lịch (ô chữ) / Có bữa sáng · Tự động chuyển FOLIO Main · Giữ phòng đến / Ghi chú (`html:33-53`).

Khi đơn đang tạm giữ, hộp hiện một dải `g-note--warn` «Đơn đang tạm giữ» có nút Xác nhận đặt phòng (`html:16-21`). Lỗi hiện thành một dòng chữ mờ ở cuối form (`html:54-56`). Chân hộp có Đóng (chữ), **Lưu** (tô đặc) và **Lưu & đóng** (tô đặc) (`html:60-66`).

### 1.2 Lỗi
| # | Loại | Lỗi | Bằng chứng | Mức |
|---|---|---|---|---|
| E1 | a | Ô Điện thoại và Email bị kiểm định dạng **kể cả khi không đổi**. R-06-04-6 chỉ kiểm ô có giá trị KHÁC giá trị đang lưu, để đơn từ kênh bán có điện thoại sai mẫu vẫn lưu được khi chỉ sửa ghi chú. Mã hiện tại thì chặn. Mã cũng chưa báo ở ô cho trường hợp «làm trống cả hai» (máy chủ mới báo). | `ts:187-188` (`phoneError(v.ordererPhone)` không so với `dto.ordererPhone`) | **cao** |
| E2 | a | Thiếu ngữ cảnh của đơn. Đặc tả khối I/II có **Đối tác** và **Nhóm** (chỉ đọc), **Hình thức thuê** (chỉ đọc) và pill «Đang tạm giữ». Hộp hiện không có trạng thái đơn, kiểu thuê, khung lưu trú, đối tác hay nhóm. Người sửa không biết mình đang sửa đơn nào, của ai. | `html:22-53`; F-06-04 «Khối I và II» | **cao** |
| E3 | a | Không nhất quán với Tạo đơn (`ui-design.md` 9.1 dòng 8, 28). (1) Tạo đơn để **Hình thức thanh toán** trong khối Người đặt; ở đây nó nằm trong «Thông tin đặt phòng». (2) Cùng trường `BookingName`: Tạo đơn gọi «Tên đặt phòng», ở đây gọi «Tên đoàn». (3) Tạo đơn gắn hồ sơ bằng cách gõ tên hoặc SĐT, hiện ≤ 3 gợi ý, rồi hiện pill «Đã gắn hồ sơ khách» kèm «Bỏ gắn hồ sơ». Ở đây là một ô `select-api` riêng cả hàng, chưa kiểm khi mở có hiện tên hồ sơ đang gắn hay không. (4) Thứ tự Nguồn đặt phòng và Mã OTA khác Tạo đơn (ở Tạo đơn hai ô này đi cặp, nằm trong khối 1). | `html:30,36,42`; i18n `edit.form.bookingName` | vừa |
| E4 | a | Thiếu cảnh báo mềm «chỉ có điện thoại, chưa có email» (R-06-04-6, BR-M06-222). | `ts:180-196` | vừa |
| E5 | a·c | Ô **Giữ phòng đến** luôn hiện (chỉ khoá đi) khi đơn không tạm giữ. Quy tắc của dev: ô phụ thuộc thì ẩn khi không áp dụng (9.1 dòng 27). | `html:48`, `ts:168` | vừa |
| E6 | b | Trạng thái «Đơn đang tạm giữ» là câu NGẮN nhưng đang chiếm cả một dải `g-note--warn`. Theo luật, `g-note` chỉ dành cho cảnh báo dài (9.1 dòng 25). `form-dialog.md` E4 quy định trạng thái ngắn là pill ở dải đầu. | `html:16-21` | vừa |
| E7 | b | Lỗi gom thành MỘT dòng chữ mờ có icon info ở cuối form. Hai nút Lưu bị khoá mà người dùng không biết ô nào sai. Luật đúng là lỗi đỏ trên đúng ô (9.1 dòng 25; `form-dialog.md` «Hành vi»). | `html:54-56`, `html:63-64` | **cao** |
| E8 | b | Hai nút lưu cùng tô đặc (mặc định của `g-button` là `filled`), không có nút chính. Chuẩn: nút phụ có viền, nút chính tô đặc đứng cuối (Tạo đơn 2.10). | `html:63-64` | vừa |
| E9 | c | Công tắc đặt chung hàng với ô nhập nhưng không bọc `.ct-toggle-field`, nên lệch trục so với ô (9.1 dòng 27). «Màu hiển thị lịch» là ô chữ tự do 20 ký tự, người dùng phải tự gõ mã màu. | `html:41,43,46-47` | vừa |
| E10 | c | Tiêu đề nhóm không dùng `g-fg__head`. Ở `lg`, lưới 3 cột làm Họ tên chỉ rộng khoảng 210 px. | `html:23-24,34` | thấp |

### 1.3 Thiết kế đề xuất — `dialog-xl` (960 px), bố cục MÔ PHỎNG Tạo đơn
Lý do chọn `xl`: hộp có 14 ô và 3 nhóm theo nghĩa. Tạo đơn dùng `.g-sidebar` (cột phải là Người đặt), nên Sửa đơn dùng đúng khung đó để mắt người dùng tìm ô ở cùng chỗ. Ước tính chiều cao: dải 40 + cột trái khoảng 450 (cột phải khoảng 414) + đầu hộp và chân hộp khoảng 130, tổng khoảng 620 px. Ở 1366×768 thấy hết, không phải cuộn. `[AI-PROPOSED]`

```
┌ ✎ Sửa đơn BK-2026-000318 ─────────────────────────────────────────────────────────────── ✕ ┐
│ [Đã đặt] · Theo ngày · 03/12 → 06/12 (3 đêm) · Nhóm đối tác: Đại lý · Đối tác: Vietravel  │ ← dải ngữ cảnh P1
│ ┌ 1 Nguồn đặt phòng ─────────────────────────────┐ ┌ 2 Người đặt ─────────────────────┐   │
│ │ [Nguồn đặt phòng ⓘ ▾]  [Mã đặt phòng trực tuyến ⓘ]│ │ [Họ tên người đặt*  (Tên hoặc SĐT)]│   │
│ └────────────────────────────────────────────────┘ │ ⟶ gợi ý ≤3 hồ sơ / ◉ Đã gắn hồ sơ: …│   │
│ ┌ 3 Tùy chọn thêm ───────────────────────────────┐ │ [Điện thoại ⓘ]                     │   │
│ │ ○ Có bữa sáng  ○ Tự động chuyển qua FOLIO Main  │ │ [Email]  (viền vàng: chỉ có ĐT)    │   │
│ │ ○ Khách đoàn   [Màu lịch ● ● ● ○] (khi bật)     │ │ [Tên đặt phòng ⓘ]                  │   │
│ │ ◉Đang tạm giữ [Giữ phòng đến] (Xác nhận đặt phòng)│ │ [Hình thức thanh toán* ▾]          │   │
│ │ [Ghi chú …………………………………………………… 0/2000]          │ └────────────────────────────────────┘   │
│ └────────────────────────────────────────────────┘                                          │
│                                              Đóng · Lưu (viền) · Lưu & đóng (tô đặc) │
└──────────────────────────────────────────────────────────────────────────────────────────┘
```
- **Dải ngữ cảnh (P1):** `g-card g-card--band` + `ct-info layout="inline" labelWidth="0px" [dense]` trong `.g-cluster.g-gap-6`. Gồm pill trạng thái đơn (`g-status`), hình thức thuê, lưu trú (đến → đi, số đêm), Nhóm đối tác, Đối tác. Pill «Chỉ xem» khi `readOnly`. Pill «Quá hạn giữ phòng» (tông warn) khi `isHoldOverdue`. Nguồn: F-06-04 khối I/II, E4 của `form-dialog.md`. Dải không có nút Đổi đối tác / Đổi nhóm, để không mở hộp chồng hộp; hai nút đó đã có ở thẻ «Thông tin đơn» và menu ⋮ của hộp chi tiết (`detail.html:380-381`).
- **Khối 1 «Nguồn đặt phòng»** (`section.g-card.g-fg`, `.g-badge` 1, như Tạo đơn): `g-form-row--2` gồm `bookingStatusId` (`ct-select-for-storage`, giữ mục «(Ngừng)» như hiện nay, `labelTooltip` «Kênh khách đặt») · `onlineCode` (`prefixIcon="confirmation_number"`, `labelTooltip` giống Tạo đơn). Khi đổi hoặc xoá mã đang có thì vẫn hỏi theo R-06-04-25, giữ nguyên như hiện nay (`ts:208-211`).
- **Khối 2 «Người đặt»** (cột phải, `.g-form-row--1`): thứ tự Tab y như Tạo đơn: Họ tên* → Điện thoại → Email → Tên đặt phòng → Hình thức thanh toán*. Bỏ ô `select-api` «Người đặt là khách có hồ sơ». Thay bằng cách của Tạo đơn: gõ ở ô Họ tên hoặc Điện thoại thì sau 350 ms hiện ≤ 3 hồ sơ gợi ý; chọn một hồ sơ thì hiện pill `g-status--info` «Đã gắn hồ sơ khách: ‹tên›» kèm «Bỏ gắn hồ sơ» (R-06-04-4, cùng quy tắc F-06-02). Cảnh báo «chỉ có điện thoại» dùng `ct-field [warning]` trên ô **Email** (viền vàng, không chặn lưu; `ux-global.md` «Cảnh báo gắn đúng một ô»).
- **Khối 3 «Tùy chọn thêm»** (cột trái, dưới khối 1), dùng chung lưới `.g-form-row--4` cho các hàng, mỗi công tắc bọc `div.ct-toggle-field`:
  - Hàng 1: Có bữa sáng · Tự động chuyển qua FOLIO Main (`g-col-2`).
  - Hàng 2: Khách đoàn · **Màu hiển thị lịch** chỉ hiện trong `@if (isVisitors)`. Ô màu nằm CÙNG hàng với công tắc nên ẩn hay hiện cũng không đổi chiều cao hàng. Control là `g-color-swatches` của lõi (`ui/pickers`), chọn trong bảng màu đóng và có lựa chọn «không đặt» `[AI-PROPOSED]`. Xem câu hỏi Q6.
  - Hàng 3: chỉ có khi đơn **đang tạm giữ**. `IsHold` chỉ đọc ở thao tác này (R-06-04-5), nên hàng có hay không được quyết định một lần khi nạp và không nhảy bố cục. Gồm pill «Đang tạm giữ» · Giữ phòng đến (`datetime`) · nút chữ «Xác nhận đặt phòng» (`g-col-2`; UI-06-04-6).
  - Hàng 4: Ghi chú (`g-col-full`, `rows=2`, có đếm ký tự /2000).
- **Kiểm nhập:**
  - Họ tên: bắt buộc, ≤ 100.
  - Điện thoại / Email: chỉ kiểm khi giá trị khác bản đã đọc (R-06-04-6).
  - Trước khi lưu có ít nhất một trong hai mà sau khi sửa trống cả hai: lỗi đỏ trên ô Điện thoại «Hãy nhập điện thoại hoặc email của người đặt».
  - Thanh toán: bắt buộc.
  - Mã OTA, Tên đặt phòng: ≤ 100. Ghi chú: ≤ 2000.
  - Giữ phòng đến: không sớm hơn bây giờ, chỉ kiểm khi đổi (R-06-04-5).
  - Mọi lỗi hiện đỏ dưới ô (validator mang câu). Lỗi máy chủ có `field` thì hiện trên ô, còn lại hiện ở `g-note` đầu thân như hiện nay.
- **Nút:** Đóng (`text neutral`) · **Lưu** (`outlined`, lưu rồi giữ hộp) · **Lưu & đóng** (tô đặc, cuối cụm). Nút không khoá theo lỗi: bấm khi còn lỗi thì `markAllAsTouched` và nhảy tới ô lỗi đầu (cách `revealError` của Tạo đơn; C5 của lõi).
- **Con trỏ đầu** đặt ở Họ tên (việc hay làm nhất), theo E10.

---

## 2. Hộp «Thêm phòng» / «Sửa phòng-đơn» — `room/` (F-06-04 M1, M2)

### 2.1 Hiện trạng
`dialog-lg` (`detail.ts:1166`). Trong khi đó `screens.yaml:235,252` ghi `md`. Tiêu đề là «Thêm đơn phòng vào {ref}» hoặc «Cập nhật phòng-đơn #{id}». Chế độ sửa có một dòng chữ mờ «Phòng-đơn #4512 · Deluxe · Phòng 203» (`html:22-24`). Hộp có hai nhóm:
- **Thời gian** (`html:25-45`): ở chế độ thêm có thêm Loại phòng (cả hàng) và chữ tồn. Tiếp theo là hai ô `datetime` Ngày nhận · Ngày trả, dòng «Số đêm: n». Khi rút ngắn thì hiện ô lý do (`textarea`), hoặc một box đỏ nếu không có quyền.
- **Khách** (`html:46-57`): ba ô số, sau đó công tắc bữa sáng đặt cạnh ô ghi chú.

Lỗi hiện thành dòng chữ mờ ở cuối (`html:58-60`). Chân hộp có Đóng · «Lưu & Thêm mới tiếp» (chữ, chỉ khi thêm) · Lưu.

### 2.2 Lỗi
| # | Loại | Lỗi | Bằng chứng | Mức |
|---|---|---|---|---|
| R1 | a | **Không cho thấy hậu quả khi đổi ngày.** Đêm mới thêm sẽ ghi giá theo bảng giá hoặc giá tay của phòng-đơn (R-06-04-13). Đêm bị cắt sẽ hết hiệu lực. Đêm đã có tiền phòng thì bị CHẶN (R-06-04-14). Người dùng chỉ thấy «Số đêm: n» rồi biết lỗi khi máy chủ từ chối. Thiếu «ngữ cảnh để quyết định: đêm bị ảnh hưởng, giá». | `html:33-37` | **cao** |
| R2 | a | **Ngày chưa bám ngày hệ thống.** Chưa có `minDate`. Đổi Ngày nhận ≥ Ngày trả thì Ngày trả không tự thành nhận + 1. Phòng-đơn Checkin thuê ngày phải có Ngày trả ≥ ngày HT + 1 (R-06-04-11), nhưng mã chỉ kiểm `b <= a`. Booked thì Ngày nhận mới (khi đổi) phải ≥ ngày HT. | `ts:251-260` | **cao** |
| R3 | a | **Rút ngày trả trái UI-06-04-5 và có hai bước chồng nhau.** Người không có quyền `ShortenStay` vẫn chọn được ngày sớm hơn, rồi mới thấy box đỏ. Đặc tả là ô chặn ngay từ đầu. Người có quyền thì ô lý do chen vào giữa nhóm Thời gian (nhảy bố cục), rồi Lưu lại mở thêm một hộp xác nhận nữa. F-06-04 M3 nói rút ngắn dùng MỘT hộp xác nhận có lý do. | `html:38-44`, `ts:296-299` | **cao** |
| R4 | a | **Thêm phòng thiếu giá và tồn.** Đặc tả M1 có pill «Theo bảng giá [tổng]» hoặc nút «Nhập giá tay», và cảnh báo «Vượt [N] phòng trống». Mã chỉ có dòng tồn mờ. Thiếu giá thì máy chủ chặn (GAP-02) mà người dùng không có lối nhập giá tay, dù lệnh có sẵn `useManualPrice` / `manualPrice` / `manualPriceReason` (hiện luôn gửi `false`). Ghi chú: sửa giá theo đêm SAU khi tạo đã chuyển sang lưới «Sửa giá» (#86–#91), nên chế độ sửa KHÔNG còn ô giá. Điều này **đúng, không thừa**. | `html:27-32`; `reservation.edit.util.ts:180` | vừa |
| R5 | a | **Không khớp với Tạo đơn.** Tạo đơn dùng cặp [Ngày][Giờ] trong `.g-pair` với chip «n đêm →» ở giữa (9.1 dòng 17). Ở đây là `datetime` một ô và dòng số đêm mờ. Tạo đơn chọn thời gian trước rồi mới tới phòng; ở đây Loại phòng đứng trước ngày. Thuê theo giờ ở Tạo đơn có «Số giờ» và «Trả lúc…»; ở đây là ô ngày giờ trả. Ô số khách là ô số thường, còn Tạo đơn dùng `ct-stepper`. Thiếu cảnh báo vượt sức chứa (R-06-04-26). | `html:28-37,48-52` | vừa |
| R6 | a | Thiếu ô **Phòng** tuỳ chọn khi thêm (UI-06-04-7 đã duyệt mặc định có). Nợ `ui-debt.md:42`. Muốn làm cần API phòng trống theo (loại, khoảng ngày) cho dòng CHƯA tạo; hiện chỉ có `emptyRooms(reservationRoomId)`. Xem GAP-2. | `edit.util.ts:178` `roomId: null` | vừa |
| R7 | b | Ngữ cảnh là dòng chữ mờ dùng mã nội bộ («Phòng-đơn #4512»). Tiêu đề «Cập nhật phòng-đơn #id» cũng vậy. Người dùng nhận ra phòng theo số phòng hoặc loại, không theo Id. Thiếu trạng thái, kiểu thuê, giờ vào thực (dải M2 của đặc tả: Phòng-đơn · Trạng thái · Hình thức thuê). | `html:22-24`; i18n `roomForm.title.edit`, `roomForm.strip` | vừa |
| R8 | b | Lỗi là dòng chữ mờ ở cuối form, nút Lưu bị khoá. | `html:58-60,67-69` | **cao** |
| R9 | c | Công tắc bữa sáng đặt chung hàng `row--2` với ô ghi chú nhiều dòng nên lệch trục. Ô ghi chú không đếm ký tự /1000 (UI-06-04-8). | `html:53-56` | thấp |
| R10 | b | Cỡ hộp lệch: `screens.yaml` ghi `md`, mã và đặc tả dùng `lg`. Giữ `lg`; việc sửa `screens.yaml` thuộc `/analyst`. | `screens.yaml:235,252` | thấp |
| R11 | c | Nhãn nút khác chuẩn lõi. Lõi dùng «Lưu và thêm mới» và «Lưu & đóng»; ở đây là «Lưu & Thêm mới tiếp» và «Lưu», và nút phụ đang là nút chữ. | `html:66-69` | thấp |

### 2.3 Thiết kế đề xuất — `dialog-lg` (720 px), nhóm «chỉ khoảng trắng» `section.g-fg` (doc-v3 form-groups: form ngắn 2–4 nhóm trong hộp thì dùng kiểu này trước)

**Thêm phòng:**
```
┌ 🛏 Thêm phòng vào đơn BK-2026-000318 ──────────────────────────────────── ✕ ┐
│ Theo ngày · Nhóm đối tác: Đại lý (bảng giá) · Bữa sáng của đơn: Có          │ ← P1
│ 📅 Thời gian lưu trú                                                        │
│ [Ngày nhận*][Giờ nhận]   ( 3 đêm → )   [Ngày trả*][Giờ trả]                 │ ← .g-pair
│ [Loại phòng* ▾ ……………………… (g-col-2)]   Còn trống 4 / 10 ▓▓▓░░              │
│ Giá: Theo bảng giá «Đại lý» · 3 đêm · 2.400.000      (✎ Nhập giá tay)        │
│ 👥 Khách                                                                    │
│ [Người lớn − 2 +] [Trẻ em − 0 +] [Em bé − 0 +]   ○ Có bữa sáng              │
│ [Ghi chú ……………………………………………………………………………… 0/1000]                         │
│                         Đóng · Lưu và thêm mới (viền) · Lưu & đóng (tô đặc) │
└────────────────────────────────────────────────────────────────────────────┘
```
- **Thứ tự Tab:** Ngày nhận → Giờ nhận → Ngày trả → Giờ trả (thuê giờ: Số giờ) → Loại phòng → [✎] → Người lớn → Trẻ em → Em bé → Có bữa sáng → Ghi chú. Thời gian đứng trước Loại phòng vì tồn và giá phụ thuộc khung ngày, giống Tạo đơn. Đặc tả M1 để Loại phòng trước nên đây là lệch, ghi ở mục 7. `[AI-PROPOSED]`
- **Ngày:** dùng lại hàm của Tạo đơn (`composeStay`, `pushCheckOut`, `stayErrorField`). Mặc định là ngày hệ thống với giờ nhận/trả chuẩn (như `ts:211-213`). `[minDate]` của Ngày nhận là ngày HT, của Ngày trả là Ngày nhận + 1. Đổi Ngày nhận làm Ngày trả ≤ Ngày nhận thì Ngày trả tự thành Ngày nhận + 1 và giữ giờ trả (9.1 dòng 26). Lỗi đỏ đặt ở đúng ô Ngày trả hoặc Giờ trả. Thuê giờ (theo `reservation.rentalType`, R-06-04-15): [Ngày nhận][Giờ nhận] — chip «Trả lúc HH:mm dd/MM» — [Số giờ*], y như Tạo đơn.
- **Loại phòng:** `ct-select-for-storage` có `ng-template ctOption` hiện tên loại, bên phải là «còn n / tổng» bằng chữ phụ. Mặc định chọn loại còn phòng đầu tiên (đặc tả M1). Cạnh ô là `.g-progress-block` «Còn trống n / tổng» (cùng kiểu với Tạo đơn, 9.1 dòng 22). Khi vượt tồn thì dùng `ct-field [warning]` «Vượt N phòng trống» trên ô Loại phòng (R-06-04-15, R-06-04-12; cảnh báo mềm, chặn khi CF-16 bị vượt).
- **Dòng Giá** (mới; chỉ đọc; tính bằng `GetPriceQuote(roomTypeId, partnerGroupId của đơn, rentalType, from, to)`, cùng tham số `stockQuery` của Tạo đơn):
  - Đủ giá: «Theo bảng giá ‹nhóm› · n đêm · tổng».
  - Thiếu giá: chữ tông warn «Thiếu giá n đêm (05/12, 06/12)», kèm câu máy chủ `missingMessage`.
  - Thuê ngày: có nút chữ «✎ Nhập giá tay» mở LẠI hộp `create/reservation-manual-price-dialog` (dialog-md: giá bảng giá · Giá nhập tay* · Lý do*). Hộp này dev đã duyệt ở Tạo đơn (9.1 dòng 23). Dùng lại là để không có hai cách nhập giá tay. Gửi `useManualPrice / manualPrice / manualPriceReason`. Xem Q7.
- **Khách:** ba `ct-stepper` (`size` md, `[min]=0`, `[max]=100` theo R-06-04-26) trong `.g-form-row--4`, ô thứ tư là công tắc Có bữa sáng (`ct-toggle-field`; mặc định theo đơn). Khi Người lớn + Trẻ em > sức chứa thì dùng `ct-field [warning]` trên ô Người lớn (cảnh báo mềm R-06-04-26). Ghi chú cả hàng, ≤ 1000, có đếm ký tự (UI-06-04-8).
- **Nút:** Đóng · **Lưu và thêm mới** (`outlined`; lưu xong giữ hộp, đặt lại số khách và ghi chú, giữ ngày và loại) · **Lưu & đóng** (tô đặc, cuối cụm).

**Sửa phòng-đơn:**
```
┌ 🛏 Sửa phòng 203 — đơn BK-2026-000318 ─────────────────────────────────── ✕ ┐
│ Deluxe · [Đang ở] · Theo ngày · Vào thực 03/12 14:05 · Nhóm đối tác: Đại lý │ ← P1
│ 📅 Thời gian lưu trú                                                        │
│ [Ngày nhận 🔒][Giờ nhận 🔒] ( 3 đêm → ) [Ngày trả* ⓘ][Giờ trả]              │
│ 👥 Khách                                                                    │
│ [Người lớn − 2 +] [Trẻ em − 0 +] [Em bé − 0 +]   ○ Có bữa sáng              │
│ [Ghi chú ……………………………………………………………………………… 0/1000]                         │
│ ⚡ Thay đổi khi lưu                                                          │ ← P3
│  ⊕ Thêm 1 đêm 06/12 — giá theo bảng giá «Đại lý», ước tính 800.000          │
│  ⊖ Bỏ 1 đêm 05/12 — đêm hết hiệu lực, không còn tính tiền                   │
│  🔒 Đêm 04/12 đã có giao dịch tiền phòng — không rút qua đêm này được       │
│  (khi chưa đổi ngày: «Chưa đổi ngày lưu trú»)                               │
│                                                   Đóng · Lưu (tô đặc)       │
└────────────────────────────────────────────────────────────────────────────┘
```
- **Tiêu đề:** «Sửa phòng ‹mã phòng›». Khi chưa xếp phòng thì là «Sửa phòng chưa xếp (‹loại›)», kèm «— đơn ‹BK›». Không dùng `#Id`.
- **Dải P1:** loại phòng · pill trạng thái phòng-đơn · hình thức thuê · giờ vào thực (Checkin) · nhóm đối tác. Đặc tả M2 có dải chỉ đọc «Phòng-đơn · Trạng thái · Hình thức thuê».
- **Khoá theo trạng thái** (R-06-04-3): khi Checkin thì Ngày nhận và Giờ nhận là `disabled` thật. Khi Booked thì Ngày nhận mới phải ≥ ngày HT, nhưng **chỉ khi đổi**: đơn có ngày nhận đã qua mà không đổi thì không báo lỗi. Ràng buộc này đặt bằng validator, không dùng `minDate` của ô, để giá trị cũ không bị tô đỏ.
- **Ngày trả:** Checkin thuê ngày thì phải ≥ ngày HT + 1 và > Ngày nhận (R-06-04-11, lỗi đúng câu máy chủ). Người KHÔNG có `ShortenStay` thì `[minDate]` = ngày trả hiện tại, kèm `labelTooltip` «Rút ngày trả cần quyền Rút ngắn lưu trú» (UI-06-04-5: chặn ngay từ ô). **Bỏ** ô «Lý do rút ngày trả» trong form.
- **Lưu khi đang rút ngắn:** mở MỘT popup «Rút ngày trả phòng 203?» (khối dùng chung P2 + P3, `dialog-md`) với nội dung:
  - hậu quả theo câu cố định R-06-04-23: «Phòng [mã] của đơn [BK]: ngày trả đổi từ [cũ] về [mới], bỏ [n] đêm.»;
  - danh sách đêm bị bỏ;
  - ô **Lý do*** (≤ 500);
  - hai nút Huỷ · **Rút ngày trả** (warn).
  Một lớp, thay cho ô chen giữa form cộng với hộp xác nhận (`ts:296-299`).
- **Khối «Thay đổi khi lưu» (P3)** luôn có mặt ở CUỐI thân (để không đẩy ô nhập), tính khi ngày đổi:
  - Đêm thêm và đêm bỏ tính ở FE từ khoảng cũ / mới.
  - Giá ước tính của đêm thêm: phòng-đơn `isDefaultPrice = true` thì dùng `GetPriceQuote` (loại phòng, nhóm của đơn); giá tay thì lấy `room.price` và ghi «giá tay của phòng».
  - Đêm bị cắt mà đã ghi tiền phòng: đọc `isPosted` của `GetPriceGrid` (theo đơn, lọc đúng phòng-đơn). Hiện thành dòng `--error` và báo trước (máy chủ vẫn chặn `R-06-04-14`).
  - Phòng-đơn Booked đã xếp phòng mà đổi khoảng ngày: thêm dòng «Phòng 203 sẽ được kiểm trùng lịch cho khoảng mới». Trùng lịch thì giữ lối ra hiện có (`roomConflict` → Xếp phòng; `html:11-16`).
  - Không đọc được dữ liệu ước tính thì bỏ dòng giá, giữ dòng đêm. `[AI-PROPOSED]`
- **Nút:** Đóng · **Lưu** (tô đặc).

---

## 3. Ba hộp nhạy cảm — `sensitive/` (F-06-04 M3, M4; R-06-04-16, -18, -20)

### 3.1 Hiện trạng
`dialog-md` (`detail.ts:1172`). Thân hộp xếp: dải `g-note--warn` có câu hậu quả kết thúc bằng «Bạn có thực sự muốn lưu?» (`html:16`) → chữ mờ «Hiện tại: X» (`html:17`) → ô đích (đối tác `ct-select-for-api`; nhóm / loại phòng `select`) → (loại phòng) «Cách tính giá» `select` + câu gợi ý bỏ xếp luôn hiện (`html:27-32`) → Lý do `textarea` → lỗi chữ mờ. Bấm nút chính thì mở `ConfirmationDialog` lặp lại ĐÚNG câu hậu quả (`ts:228-231`).

### 3.2 Lỗi
| # | Loại | Lỗi | Bằng chứng | Mức |
|---|---|---|---|---|
| S1 | a | **Hỏi hai lần.** Thân hộp đã hỏi «Bạn có thực sự muốn lưu?», rồi lại mở hộp xác nhận với cùng câu đó. `confirm.md` cấm hai lớp xác nhận chồng nhau. F-06-04 M3 coi chính hộp có lý do là hộp xác nhận. | `html:16`, `ts:228-231` | **cao** |
| S2 | a | **Thiếu ngữ cảnh để quyết định.** R-06-04-16 yêu cầu hộp liệt kê đêm đã có giao dịch tiền phòng (không tính lại). Hộp hiện không cho thấy đêm nào được tính lại, đêm nào giữ (đã ghi tiền, giá tay, trước ngày HT), giá cũ và giá mới, số phòng-đơn bị ảnh hưởng. Nợ UI-06-04-2 vẫn mở (`ui-debt.md:43`). | `html:16-36` | **cao** |
| S3 | a | **Câu hậu quả lỗi thời.** Câu nói «không bao gồm phòng nhập giá thủ công», nhưng từ #86 việc bỏ qua tính theo TỪNG ĐÊM `IsManual`. Câu của đổi đối tác cũng không nhắc đêm giá tay. | i18n `sensitive.consequence.priceGroup / partner` | **cao** |
| S4 | a | **Đổi nhóm làm đơn lệch nhóm của đối tác, và không cảnh báo.** Từ #84, Tạo đơn cấm đối tác ngoài nhóm (`PARTNER_NOT_IN_GROUP`), nhưng #84 cũng giữ nguyên đường «Đổi nhóm» sau khi tạo. Hộp không cho biết đối tác hiện tại sẽ không còn thuộc nhóm mới. Cùng một khái niệm đang có **ba tên**: «Nhóm đối tác» (Tạo đơn), «nhóm nguồn khách» (hộp, nút `act.priceGroup`), «Đổi nhóm giá…» (menu ⋮ `header.priceGroup`). | `html:24`; i18n `create.form.partnerGroupId`, `sensitive.*`, `header.priceGroup` | **cao** |
| S5 | a | **Đổi đối tác:** (1) không thấy nhóm của đơn sẽ ĐỔI theo đối tác mới (R-06-04-18 điền `PartnerGroupId` theo đối tác); (2) thứ tự khác Tạo đơn (Tạo đơn chọn nhóm trước, đối tác lọc theo nhóm; ở đây chọn đối tác trong toàn bộ danh sách); (3) điều kiện chặn (đơn đã có phòng Check-out; đơn đã từng ghi công nợ) chỉ lộ ra SAU khi người dùng gõ lý do rồi bấm. | `html:20-23` | vừa |
| S6 | a | **Đổi loại phòng:** câu «Phòng đã xếp không đúng loại mới sẽ được bỏ xếp» luôn hiện, kể cả khi chưa xếp phòng. Thực tế một phòng chỉ thuộc một loại, nên phòng-đơn đã xếp thì **luôn** bị bỏ xếp, và câu phải nói chắc kèm mã phòng. «Cách tính giá» là ô chọn thả xuống (đặc tả M4 là `choice` hai lựa chọn). Hộp không cho thấy giá giữ hay giá mới ước tính. | `html:27-32`, `ts:94` | vừa |
| S7 | b | Đối tượng là dòng chữ mờ «Hiện tại: …» thay vì `ct-info layout="table" [bordered]` (thứ tự của `confirm.md`: hậu quả → đối tượng → ô → nút). Tiêu đề của hộp có ô nhập lại kết thúc bằng dấu «?». Lỗi là chữ mờ ở cuối. | `html:17,37-39`; i18n `sensitive.title.*` | vừa |
| S8 | c | Tồn bị nhét vào tên mục («Superior · Còn 3 / 10 phòng»), nên khó đọc và khó gõ để nhảy mục. | `ts:198` | thấp |

### 3.3 Thiết kế đề xuất — `dialog-md` (480 px). MỘT hộp đồng thời là hộp xác nhận, theo khuôn `confirm.md` «hộp xác nhận TỰ DỰNG»

**Khuôn chung cho cả ba hộp** (dùng khối chung P2 và P3):
```
┌ ⇄ Đổi nhóm đối tác — đơn BK-2026-000318 ─────────────── ✕ ┐
│ ⚠ Giá các đêm từ ngày hệ thống 03/12 được tính lại theo   │ ← hậu quả (g-note--warn: câu DÀI, đúng chỗ)
│   bảng giá nhóm mới. Đêm đã ghi tiền phòng, đêm giá tay   │
│   và đêm đã qua giữ nguyên. Giao dịch đã ghi không tự đổi.│
│ ┌──────────────┬──────────────────────────┐               │ ← đối tượng (ct-info table bordered)
│ │ Đối tác      │ Vietravel                │               │
│ │ Nhóm hiện tại│ Đại lý                   │               │
│ │ Lưu trú      │ 03/12 → 06/12 · 2 phòng  │               │
│ └──────────────┴──────────────────────────┘               │
│ [Nhóm đối tác mới* ▾]                                     │ ← ô đích (có danh sách ngay)
│ ⚡ Ảnh hưởng                                               │ ← P3 (tính sau khi chọn)
│  ↻ Tính lại 5 đêm của 2 phòng · ước 4.000.000 → 3.600.000 │
│  🔒 Giữ 1 đêm đã ghi tiền phòng: 03/12 (P.203)            │
│  🔒 Giữ 1 đêm giá tay: 05/12 (P.204)                      │
│  ⚠ Đối tác Vietravel không thuộc nhóm mới                │
│ [Lý do* ……………………………………………… 0/500]                       │ ← P2
│                                Huỷ · Đổi nhóm (tô đặc)    │
└───────────────────────────────────────────────────────────┘
```
- **Bỏ lớp xác nhận thứ hai** (S1). Thân hộp đã đủ ba phần hậu quả, đối tượng và lý do. Câu hậu quả bỏ đuôi «Bạn có thực sự muốn lưu?». Nút chính mang đúng động từ. Xem Q3.
- **Câu hậu quả mới** (thay i18n, sát R-06-04-16 / -18 sau #86):
  - nhóm: «Giá các đêm từ ngày hệ thống được tính lại theo bảng giá nhóm mới. Đêm đã ghi tiền phòng, đêm nhập giá tay và đêm đã qua giữ nguyên. Giao dịch đã ghi theo giá cũ không tự động cập nhật.»
  - đối tác: «Nhóm đối tác của đơn đổi theo đối tác mới và giá các đêm từ ngày hệ thống được tính lại (đêm đã ghi tiền phòng, đêm giá tay giữ nguyên). Giao dịch đã ghi không tự động cập nhật.»
  - loại phòng: chỉ hiện câu của lựa chọn đang chọn (xem dưới).
- **Khối Ảnh hưởng (P3):** FE tự tính từ `GetPriceGrid` (đơn): mỗi ô có `isPosted` / `isManual` / `lockReason`, kèm `systemDate`. Số đêm tính lại là các đêm ≥ ngày HT, chưa ghi, không giá tay, của phòng-đơn Booked hoặc Checkin thuê ngày. Đêm giữ được liệt kê theo lý do, tối đa 5 mục rồi «+n». Số **ước tính** giá mới tính bằng `GetPriceQuote` cho từng loại phòng với nhóm mới. Câu ghi rõ «ước tính; máy chủ tính lại khi lưu». Thiếu giá thì có dòng `--error` «Thiếu giá n đêm (…) — máy chủ sẽ chặn». Đơn nhiều trang hoặc nhiều phòng mà FE không đọc hết thì chỉ hiện dòng đếm. Cách gọn hơn là thêm một API xem trước của máy chủ (GAP-3). `[AI-PROPOSED]`
- **Chặn trước** (S5-3): đơn đã có phòng-đơn Checkout thì ngay khi mở hộp hiện `g-note--error` «Đơn đã có phòng Check-out, không đổi được …» (câu R-06-04-16 / -18), khoá ô và nút. Số phòng Checkout lấy từ `counts.checkout` của hộp chi tiết, truyền qua `data`. Riêng «đã từng ghi công nợ» thì FE chưa có cờ, nên tới khi có GAP-4 vẫn để máy chủ báo.
- **Đổi nhóm đối tác** (`priceGroup`): ô đích là `ct-field type="select"`, nạp sẵn nhóm đang Sử dụng (A-146 chốt 7), bỏ nhóm hiện tại (khoá mục). Nếu đối tác hiện tại không thuộc nhóm mới thì có dòng `--warn` trong P3 (S4, Q2).
- **Đổi đối tác** (`partner`), MÔ PHỎNG Tạo đơn (#84): hàng `g-form-row--2` gồm [Nhóm đối tác (lọc; mặc định nhóm hiện tại)] → [Đối tác mới* — `ct-select-for-api [queryParams]={partnerGroupId, activeOnly}` + `[filteredOptions]` nạp sẵn, khoá khi chưa có nhóm]. Ô nhóm chỉ để LỌC, không gửi đi (R-06-04-18 lấy nhóm theo đối tác). Ở md, hai ô cùng hàng rộng khoảng 210 px mỗi ô, nên nếu tên dài thì cho mỗi ô một hàng `row--1`; đây là thứ tự chọn, không phải cặp từ–đến. P3 có thêm dòng «Nhóm đối tác: Đại lý → Khách lẻ» khi nhóm khác.
- **Đổi loại phòng** (`roomType`), tiêu đề «Đổi loại phòng — phòng 203 · đơn BK…» (chưa xếp thì «phòng chưa xếp (Deluxe)»):
  - Đối tượng: Phòng · Loại hiện tại · Lưu trú · Giá hiện (tổng các đêm hiệu lực).
  - Loại phòng mới*: `ct-select-for-storage` + `ctOption` (tên ‖ «còn n / tổng» chữ phụ), tồn theo khung ngày của phòng-đơn.
  - **Cách tính giá***: `ct-field type="radio"` xếp dọc, CÓ nhãn (E8: cần nhãn mới hiểu nghĩa). Hai lựa chọn: «Giữ giá đã bán» (mặc định, như hiện nay) và «Tính lại theo loại mới từ ngày hệ thống».
  - P3: Giữ thì «Giá giữ nguyên: n đêm · tổng X». Tính lại thì «↻ n đêm: X → Y (ước)», «🔒 đêm giá tay / đã ghi giữ nguyên», «Thiếu giá … — máy chủ chặn» (R-06-04-20). Phòng đã xếp thì có dòng `--warn` chắc chắn «Phòng 203 thuộc loại Deluxe nên sẽ bị bỏ xếp — cần xếp lại sau khi đổi».
  - Nút: Huỷ · **Đổi loại phòng**.
- **Lý do (P2):** `ct-field type="textarea" rows=3`, ≤ 500, có đếm ký tự, bắt buộc. Lỗi đỏ khi đã chạm hoặc khi bấm nút. `labelTooltip` «Ghi vào nhật ký của đơn; không sửa được sau khi lưu» (R-06-04-10).
- **Nút:** **Huỷ** (hộp loại xác nhận dùng «Huỷ», theo `confirm.md`) · nút chính mang động từ («Đổi nhóm» / «Đổi đối tác» / «Đổi loại phòng»), `color` primary. Thao tác này không phá huỷ dữ liệu nên không dùng `danger`.
- **Tiêu đề:** dạng động từ + đối tượng, không có «?» (đây là hộp nhập): «Đổi nhóm đối tác — đơn BK-…», «Đổi đối tác — đơn BK-…».

---

## 4. Hộp «Khách trong phòng» — `guest/` (F-06-09 M2, M3, M4, M5, M7)

### 4.1 Hiện trạng
Một component, bốn chế độ. `new` dùng `dialog-lg`, các chế độ khác dùng `dialog-md` (`detail.ts:1232`). Tiêu đề không nêu phòng hay khách.
- `pick`: một ô `select-api` «Khách» (`html:23-27`).
- `new`: lưới 3×3 (Họ tên · Giới tính `select` · Quốc tịch / Loại giấy tờ · Số giấy tờ · Ngày sinh / ĐT · Email · Địa chỉ) và hai công tắc đồng ý (`html:28-50`).
- `time` / `remove`: hai ô `datetime` (`html:51-57`).
- Khi máy chủ trả Existing hoặc Duplicate: khối ứng viên CHÈN lên đầu form, mỗi dòng là «Hồ sơ khách số {id}» kèm nút «Dùng hồ sơ này» (`html:10-21`).

Lỗi là chữ mờ ở cuối (`html:59-61`). Chân hộp: «Huỷ» · nút theo chế độ.

### 4.2 Lỗi
| # | Loại | Lỗi | Bằng chứng | Mức |
|---|---|---|---|---|
| G1 | a | **Không đủ thông tin để chọn hồ sơ trùng.** Mỗi ứng viên chỉ có «Hồ sơ khách số 123». Đặc tả M4 có `ct-info` cho Existing, bảng Họ tên · Số giấy tờ · Quốc tịch · ĐT · Email cho Duplicate (≤ 20), và câu hậu quả «Đã có khách trùng số giấy tờ và quốc tịch». Máy chủ chỉ trả `candidateIds` (GAP-1). | `html:15`; `reservation.command.model.ts:21` | **cao** |
| G2 | a | **Gỡ khách sai nghiệp vụ.** Ô Giờ vào vẫn sửa được nhưng KHÔNG được gửi (`buildRemove` chỉ gửi giờ rời), mà vẫn bị kiểm cận nên có thể chặn sai. Tiêu đề không có tên khách và phòng (đặc tả M7 «Gỡ [họ tên] khỏi phòng [mã phòng]?»). Câu hậu quả đặt ở cuối, chữ mờ. Giờ rời mặc định luôn là «bây giờ», trong khi R-06-09-18 nói với Booked chưa tới ngày nhận thì mặc định là giờ vào của dòng. | `html:51-56`, `ts:138-139,224` | **cao** |
| G3 | a | **Thêm khách mới lệch đặc tả M3 / R-06-09-13.** Loại giấy tờ KHÔNG khoá (và không bị xoá) khi Số giấy tờ trống. Thiếu Hạng khách và Ghi chú (≤ 2000). Không chia ba nhóm (Thông tin chính · Giấy tờ · Liên hệ). Giới tính dùng `select` trong khi đặc tả là nhóm nút ẩn nhãn (E8). Ngày sinh chưa có cận (không sau hôm nay, không trước 1900). Đặc tả có MỘT ô «Khách đồng ý nhận thông báo qua Email, SMS» (R-06-09-15), mã có HAI công tắc và không khoá kênh khi thiếu email hoặc SĐT (R-06-09-16). | `html:30-48`, `ts:140,189` | vừa |
| G4 | a | **Ô chọn khách có sẵn chỉ hiện họ tên** (`nameField="fullName"`), nên không phân biệt được người trùng tên. R-06-09-5 yêu cầu mục chọn có số giấy tờ ĐẦY ĐỦ, điện thoại và quốc tịch. `ct-select-for-api` của lõi chưa có template mục (GAP lõi L1). Sau khi chọn cũng không thấy lại hồ sơ để đối chiếu. | `html:25` | vừa |
| G5 | a | **Thiếu ngữ cảnh:** không biết đang thêm vào phòng nào, trạng thái gì, đã có mấy khách. Sửa giờ không nêu tên khách và cận (giờ trả dự kiến, giờ vào thực); đặc tả M5 «chữ phụ nêu cận». | `ts:173`; i18n `guest.title.*` | vừa |
| G6 | b | **Lỗi hiện ngay khi vừa mở.** Mở chế độ chọn khách là thấy ngay «Chọn một khách». Lỗi là chữ mờ ở cuối. Trái dòng 16 và 25 của 9.1. | `html:59-61`, `ts:184` | **cao** |
| G7 | c | Khối ứng viên chèn lên ĐẦU form khi có kết quả, đẩy cả form xuống (nhảy bố cục). | `html:10-21` | vừa |
| G8 | b | Nút đóng ghi «Huỷ» (`reservation.cancel`), trong khi mọi hộp form khác ghi «Đóng». Đặc tả M2 và M3 cũng là «Đóng». | `html:65` | thấp |
| G9 | c | Sửa giờ dùng hai ô `datetime` thay vì cặp ngày + giờ như Tạo đơn. Câu cận chỉ hiện khi đã sai. | `html:52-55` | thấp |

### 4.3 Thiết kế đề xuất
**Dải chung (P1) cho cả bốn chế độ:** Phòng ‹mã› (hoặc «chưa xếp») · Loại · pill trạng thái phòng-đơn · «n khách đang ở». Ở `time` / `remove` thêm Khách ‹họ tên›. Tiêu đề gồm động từ, đối tượng và phòng:
- «Thêm khách có sẵn — phòng 203»
- «Thêm khách mới — phòng 203»
- «Sửa giờ của Nguyễn Văn A — phòng 203»
- «Gỡ Nguyễn Văn A khỏi phòng 203?» (hộp xác nhận nên có «?», đúng đặc tả M7)

**`pick` — `dialog-md`:**
```
┌ 👤 Thêm khách có sẵn — phòng 203 ─────────────────── ✕ ┐
│ Deluxe · [Đã đặt] · 1 khách đang ở                     │
│ [Khách* 🔍 Gõ họ tên, SĐT, email hoặc số giấy tờ     ] │
│   Nguyễn Văn A                                        │ ← mục 2 dòng (GAP lõi L1)
│   079123456789 · 0903 111 222 · Việt Nam               │
│ ┌ Họ tên  Nguyễn Văn A │ Giấy tờ CCCD 0791…  ┐         │ ← sau khi chọn: ct-info đối chiếu
│ └ ĐT 0903…  Quốc tịch Việt Nam                ┘         │
│                               Đóng · Thêm vào phòng    │
└────────────────────────────────────────────────────────┘
```
- Ô tìm theo luật A-109, không liệt kê khi chưa gõ (9.1 dòng 15). Hôm nay dùng cách vòng (GAP lõi L1): FE dựng nhãn mục «Họ tên · số giấy tờ · SĐT» từ `fullName` và `phone` mà `SearchCustomers` đang trả; số giấy tờ và quốc tịch chưa có trong `CreateCustomerOption` nên cần GAP-1b. Sau khi chọn thì hiện `ct-info layout="stacked" [columns]=2` để đối chiếu. `labelTooltip` của ô: «Giờ vào ghi theo giờ nhận dự kiến (phòng chưa Check-in) hoặc giờ hiện tại (đang ở)» (R-06-09-8).

**`new` — `dialog-lg`, ba nhóm `section.g-fg` (đặc tả M3):**
```
┌ 👤 Thêm khách mới — phòng 203 ───────────────────────────────────────── ✕ ┐
│ Deluxe · [Đã đặt] · 0 khách   ◉ Điền sẵn từ người đặt (khi có)              │
│ Thông tin chính                                                            │
│ [Họ tên* ……………………………… (g-col-2)]  [ Nam | Nữ | Khác ]*                   │
│ [Quốc tịch* ▾ Việt Nam] [Ngày sinh]  [Hạng khách ▾]                        │
│ Giấy tờ                                                                    │
│ [Số giấy tờ]  [Loại giấy tờ ▾ (khoá khi Số trống)]                         │
│ Liên hệ                                                                    │
│ [Điện thoại]  [Email]  [Địa chỉ]                                           │
│ [Ghi chú ……………………………………………………………… 0/2000]                               │
│ ○ Khách đồng ý nhận thông báo qua Email, SMS                               │
│                                               Đóng · Thêm vào phòng        │
└────────────────────────────────────────────────────────────────────────────┘
```
- Giới tính dùng `ct-field type="choice" hideLabel [ariaLabel]` (E8). Quốc tịch mặc định Việt Nam (theo phác thảo của đặc tả M3; xem Q-mở 9). Ngày sinh có `[maxDate]` hôm nay và `[minDate]` 01/01/1900.
- **Số giấy tờ đứng trước Loại giấy tờ.** Loại phụ thuộc vào Số: Số trống thì ô Loại khoá và bị xoá (R-06-09-13), nên ô điều khiển phải đứng trước theo nguyên tắc E7 «ô quyết định đứng trước». Đây là lệch so với dòng «loại – số» của E7; ghi ở mục 7.
- Có Số mà chưa có Loại thì lỗi đỏ trên ô Loại «Hãy chọn loại giấy tờ».
- Ô đồng ý: mặc định theo đặc tả là MỘT công tắc, tắt sẵn. Khi chưa có email hoặc SĐT thì `labelTooltip` nêu câu R-06-09-16. Xem Q5.
- **Trùng hồ sơ (M4)** không chèn lên đầu form nữa. Thân hộp CHUYỂN sang bước «Hồ sơ trùng», cùng hộp và cùng cỡ, nên không nhảy:
  - Câu hậu quả `g-note--warn`: Existing «Đã có khách trùng số giấy tờ và quốc tịch»; Duplicate «Đã có hồ sơ khách giống thông tin nhập». Kèm cảnh báo «Họ tên nhập khác họ tên của hồ sơ» khi có cờ.
  - Existing: `ct-info` của một hồ sơ.
  - Duplicate: `g-simple-table` chọn một dòng (Họ tên · Số giấy tờ · Quốc tịch · ĐT · Email).
  - Chân hộp: «Quay lại sửa» (viền) · [chỉ Duplicate] «Vẫn tạo hồ sơ mới» (viền, có hỏi xác nhận) · **Dùng hồ sơ này** (tô đặc). Existing không có nút «Vẫn tạo» (R-06-09-10).
  - Cần GAP-1 (máy chủ trả tóm tắt ứng viên).

**`time` — `dialog-lg`:**
```
┌ 🕘 Sửa giờ của Nguyễn Văn A — phòng 203 ─────────────────────────── ✕ ┐
│ [Đang ở] · Vào thực 03/12 14:05 · Trả dự kiến 06/12 12:00               │
│ [Ngày vào*][Giờ vào*]     →     [Ngày rời ⓘ][Giờ rời]                   │ ← .g-pair
│                                              Đóng · Lưu giờ            │
└────────────────────────────────────────────────────────────────────────┘
```
- Chọn `lg` vì cặp từ–đến phải nằm trên MỘT hàng (UL11, E7). Ở `md` 480 px, bốn ô ngày và giờ không đủ chỗ. `[AI-PROPOSED]`
- `labelTooltip` của Ngày vào nêu cận «Không sau giờ hiện tại; không trước ngày nhận». Của Ngày rời: «Để trống = khách đang ở; không sau giờ hiện tại».
- Lỗi của `guestTimeError` đặt đỏ trên ô tương ứng: in* lên Giờ vào, out* lên Giờ rời, `lastGuest` lên Giờ rời. Dùng đúng câu R-06-09-17.

**`remove` — `dialog-md`, khuôn xác nhận tự dựng (`confirm.md`):**
```
┌ Gỡ Nguyễn Văn A khỏi phòng 203? ─────────────────────── ✕ ┐
│ ⓘ Dòng khách giữ nguyên và ghi giờ rời; hồ sơ khách      │ ← g-note--info (hậu quả, ĐẦU)
│   không bị xoá.                                         │
│ ┌ Khách   Nguyễn Văn A ┬ Giờ vào  03/12 14:05 ┐          │ ← ct-info table bordered
│ [Ngày rời*][Giờ rời*]                                   │
│                              Huỷ · Gỡ khỏi phòng (warn) │
└─────────────────────────────────────────────────────────┘
```
- Bỏ ô Giờ vào (G2). Mặc định giờ rời là bây giờ; với phòng Booked chưa tới ngày nhận thì lấy giờ vào của dòng (R-06-09-18). Trường hợp khách cuối cùng của phòng Checkin đã được chặn ở menu (`detail.html:352`); hộp vẫn giữ `g-note--error` kèm nút khoá cho phòng hờ.

**Nút:** các hộp form ghi «Đóng», hộp gỡ ghi «Huỷ». Nút chính mang động từ: «Thêm vào phòng» / «Lưu giờ» / «Gỡ khỏi phòng».

---

## 5. Hộp «Nhập khách từ tệp» — `import-guests/` (F-06-13 M1, M2)

### 5.1 Hiện trạng
`dialog-xl` (`detail.ts:1400`); đặc tả UI-06-13-10 là `2xl`. Bước 1 có chữ gợi ý mờ, nút «Tải tệp mẫu» và «Chọn tệp»; việc thả tệp gắn vào một `section` không có viền (`html:15-23`). Bước 2 có dòng tổng bằng chữ cộng bốn nút chữ lọc mức (không có trạng thái đang chọn, `html:28-34`), một `table.g-table` dựng tay với 7 cột (`html:35-55`), phân trang tay (`html:56-62`) và chính sách trùng là `ct-choice-group` qua `ngModel` (`html:63-67`). Hộp xác nhận có tiêu đề «Áp dụng nhập khách» (`ts:250-254`).

### 5.2 Lỗi
| # | Loại | Lỗi | Bằng chứng | Mức |
|---|---|---|---|---|
| I1 | a | Hộp xác nhận không theo đặc tả M2. Tiêu đề phải là «Nhập [N] khách vào đơn [BK]?», hậu quả phải có «[L] dòng Lỗi sẽ không được nhập; dòng Cảnh báo xử lý theo chính sách đã chọn.», nút phải là «Nhập N khách». Hiện tiêu đề là câu chung, không nêu số dòng Lỗi bị bỏ, nút ghi «Áp dụng». | `ts:250-254`; i18n `importGuests.confirm*` | vừa |
| I2 | a | Bước 1 thiếu thông tin đã duyệt: «Đơn có N phòng-đơn Booked hoặc Checkin», chín cột theo đúng thứ tự (R-06-13-4), luật «mỗi dòng ghi đúng một trong Mã phòng hoặc Thứ tự phòng-đơn» (R-06-13-5), hạn giữ tệp (UI-06-13-8). | `html:16` | vừa |
| I3 | b | Cỡ `xl` khác `2xl` đã duyệt. Bảng HTML tự dựng và phân trang tay, trong khi lõi có `g-simple-table`. Bốn nút lọc mức không cho biết đang lọc mức nào; lõi có `g-status-chips` có số đếm. | `html:28-62`; `detail.ts:1400` | vừa |
| I4 | c | Vùng thả tệp không nhìn thấy, nên người dùng không biết là kéo thả được. | `html:15` | vừa |
| I5 | c | Mức hiện bằng chữ trơn, không có pill theo tông. Cột Mã đứng tách khỏi Lý do. Ô chính sách không có nhãn bắt buộc. Câu khoá «Chọn chính sách…» hiện mờ ngay khi vào bước xem trước, không phải lỗi đỏ khi bấm. | `html:49-50,65-70` | thấp |
| I6 | a | Mục menu ghi «Nhập khách từ Excel…» trong khi hộp nhận cả `.csv`. | i18n `header.importGuests` | thấp |
| I7 | c | Thiếu dải bước «1 Chọn tệp › 2 Xem trước › 3 Kết quả» (đặc tả M1). | `html:10-72` | thấp |

### 5.3 Thiết kế đề xuất — `dialog-2xl` (UI-06-13-10, mặc định đã duyệt)
```
┌ 👥 Nhập danh sách khách — đơn BK-2026-000600 ─────────────────────────────────────────── ✕ ┐
│ ① Chọn tệp  ›  ② Xem trước  ›  ③ Kết quả        (g-badge: bước hiện tại primary)          │
│ ── Bước 1 ──                                                                             │
│ Đơn có 6 phòng-đơn nhận khách (Đã đặt / Đang ở) · tối đa 500 dòng, 2 MB · .xlsx, .csv UTF-8│
│ ┌ ⤓ Thả tệp vào đây ─────────────────────────────┐  (Tải tệp mẫu)                          │ ← g-empty-state compact = vùng thả
│ │            [Chọn tệp]                          │                                         │
│ └────────────────────────────────────────────────┘                                         │
│ Cột theo thứ tự: Mã phòng · Thứ tự phòng-đơn · Họ tên* · Giới tính* · Quốc tịch* · Số giấy │
│ tờ · Loại giấy tờ · Ngày sinh · Giờ vào — mỗi dòng ghi ĐÚNG MỘT trong Mã phòng / Thứ tự ⓘ │
│ ── Bước 2 ──                                                                             │
│ 📄 khach-doan.xlsx (Chọn tệp khác)    [Tất cả 30][Hợp lệ 24][Cảnh báo 4][Lỗi 2]           │ ← g-status-chips
│ Dòng │ Phòng-đơn │ Họ tên        │ Số giấy tờ    │ Kết quả      │ Lý do                    │ ← g-simple-table dense
│  5   │ 402       │ Trần Thị Bình │ 079123456702  │ (Cảnh báo)   │ Trùng hồ sơ có sẵn · TRUNG…│
│ ‹ 1 / 1 ›                                                                                 │
│ Khi trùng hồ sơ*  ( ) Dùng hồ sơ có sẵn  ( ) Giữ chờ quyết định  ( ) Tạo hồ sơ mới khi trùng│ ← ct-field radio, có nhãn
│                                      Đóng · Quay lại (viền) · Nhập 28 khách (tô đặc)    │
└──────────────────────────────────────────────────────────────────────────────────────────┘
```
- **Dải bước:** một `.g-cluster` gồm ba `g-badge` đánh số kèm chữ, bước hiện tại `g-badge--primary`. Không dùng `mat-stepper` (đặc tả M1). Đề xuất đưa lên lõi: L4.
- **Bước 1:**
  - Một dòng ngữ cảnh. N lấy từ `counts.booked + counts.checkin` của hộp chi tiết, truyền qua `data`.
  - Vùng thả = `g-empty-state compact` (icon `upload_file`, `actionLabel` «Chọn tệp») trong khung có viền (`g-card`); `(drop)` và `(dragover)` đặt trên khung. Đề xuất lõi L3.
  - Chín cột viết thành MỘT dòng chữ, `labelTooltip` nêu luật R-06-13-5. Câu «Tệp chứa số giấy tờ nên chỉ giữ tạm tối đa CF-15 giờ» đặt trong `labelTooltip` (UI-06-13-8).
  - Chọn tệp thì tải lên ngay như hiện nay (bớt một bước), không cần nút «Xem trước».
- **Bước 2:**
  - Lọc mức dùng `g-status-chips` với `StatusChipsState` tự nối (chọn một; số đếm lấy từ `validCount` / `warningCount` / `errorCount`).
  - Bảng dùng `g-simple-table dense fixed`. Cột Kết quả là pill `g-status` theo tông (success / warn / error). Cột Lý do ghép câu và mã (mã ở dạng chữ phụ, mono). Số giấy tờ hiện nguyên văn (D90). Giới tính và Quốc tịch hiện chưa có trong `ImportRowDTO` (GAP-5); đặc tả có hai cột này.
  - Chính sách trùng là `ct-field type="radio"`, nhãn «Khi trùng hồ sơ*», bắt buộc, không chọn sẵn (R-06-13-14). Bấm «Nhập» mà chưa chọn thì lỗi đỏ dưới nhóm. Câu «Trùng cả số giấy tờ và quốc tịch luôn dùng hồ sơ có sẵn» đặt ở `labelTooltip`.
  - Cảnh báo cùng tệp (`sameFileWarning`) giữ `g-note--warn` vì là câu dài và đúng chỗ.
- **Nút:** Đóng · «Quay lại» (viền; về bước 1, giữ tệp) · **Nhập N khách** (tô đặc; N = hợp lệ + cảnh báo).
- **Xác nhận** (`ConfirmationDialog`, `info`): tiêu đề «Nhập N khách vào đơn ‹BK›?», nội dung «Chính sách trùng: ‹tên›. L dòng Lỗi sẽ không được nhập; dòng Cảnh báo xử lý theo chính sách đã chọn.», nút «Nhập N khách» / «Huỷ».
- **Nhãn menu:** «Nhập khách từ tệp…».

---

## 6. Phần CHUNG

### 6.1 Mẫu lặp lại → khối dùng chung (đặt ở `reservation/` của module, chỉ dùng lớp và token lõi; dev quyết)
| Mã | Khối | Dùng ở | Dựng bằng |
|---|---|---|---|
| **P1** | **Dải ngữ cảnh đơn / phòng-đơn**, chỉ đọc, ngay dưới đầu hộp. Đơn gồm pill trạng thái · kiểu thuê · lưu trú (n đêm) · Nhóm đối tác · Đối tác. Phòng-đơn gồm phòng (hoặc «chưa xếp») · loại · pill trạng thái · kiểu thuê · giờ vào thực · số khách. | Sửa đơn, Thêm / Sửa phòng, Khách (4 chế độ) | `g-card g-card--band` + `ct-info layout="inline" labelWidth="0px" [dense]` trong `.g-cluster.g-gap-6`, pill `g-status` (E4 của `form-dialog.md`). Đề xuất component nhỏ `app-reservation-context-band [reservation] [room]`. |
| **P1b** | **Khung đối tượng** của hộp xác nhận | 3 hộp nhạy cảm, Gỡ khách, popup Rút ngày trả | `ct-info layout="table" [bordered]="true" labelWidth="120px"` (`confirm.md` «Thứ tự thân»). |
| **P2** | **Khối «Lý do»** của thao tác nhạy cảm: `textarea rows=3`, ≤ 500, có đếm ký tự, bắt buộc, `labelTooltip` «Ghi vào nhật ký…», lỗi đỏ «Lý do không được để trống» / «Lý do tối đa 500 ký tự» (R-06-04-10). Luôn là ô CUỐI, ngay trên chân hộp. | 3 hộp nhạy cảm, popup Rút ngày trả (và hộp «Lưu giá theo đêm» của chi tiết nếu dev muốn thống nhất) | `ct-field type="textarea"`. Hộp `confirmWithNote` của lõi KHÔNG dùng được vì nhãn ô cứng là «Ghi chú», nút cứng là «Hủy», và không có chỗ cho khối ảnh hưởng (`confirm.md`). Đề xuất lõi L2. |
| **P3** | **Khối «Ảnh hưởng khi lưu»**: các dòng hậu quả tính sẵn, mỗi dòng một icon theo nghĩa (`add_circle` đêm thêm · `remove_circle` đêm bỏ · `sync` tính lại · `lock` giữ nguyên / đã ghi tiền · `meeting_room` bỏ xếp), tông theo mức. Luôn có mặt (câu trung tính khi chưa có thay đổi) để không nhảy bố cục. | Sửa phòng, 3 hộp nhạy cảm, Rút ngày trả | `.g-meta-list.g-meta-list--wrap` + `.g-meta-list__row--info|--warn|--error` (lõi có sẵn, `_custom.scss:2947-2964`). |
| **P4** | **Cặp thời gian** [Ngày][Giờ] — chip — [Ngày][Giờ] bám ngày hệ thống | Thêm / Sửa phòng, Sửa giờ khách, Gỡ khách (một bên) | `.g-pair` + `.g-form-row--2` mỗi bên; hàm của Tạo đơn (`composeStay`, `pushCheckOut`, `stayErrorField`). |
| **P5** | **Cách báo lỗi:** bỏ dòng `<p class="g-text--muted">…err.*</p>` ở cuối CẢ 5 hộp (`edit:54`, `room:58`, `sensitive:37`, `guest:59`, `import:68`). Lỗi của ô thì dùng validator mang câu, hiện đỏ dưới ô. Lỗi chéo (ngày trả ≤ nhận, thiếu loại giấy tờ) đặt lên ô sau. Lỗi máy chủ có `field` thì hiện trên ô, còn lại ở `g-note` đầu thân như hiện nay. Nút chính không khoá vì lỗi; bấm thì hiện lỗi và nhảy tới ô đầu. Mở hộp không có lỗi đỏ nào. | cả 5 | 9.1 dòng 16, 25; C5 của lõi |
| **P6** | **Chân hộp:** «Đóng» (hộp form) hoặc «Huỷ» (hộp xác nhận) dạng `text neutral` · nút phụ `outlined` · đúng MỘT nút chính tô đặc ở cuối, mang động từ. | cả 5 | 2.10 của Tạo đơn; E3 |

### 6.2 Thống nhất tên gọi (vi)
| Đang có | Đề xuất | Nguồn |
|---|---|---|
| «Nhóm đối tác» (Tạo đơn) · «Nhóm nguồn khách» (hộp nhạy cảm, nút Thông tin đơn) · «Đổi nhóm giá…» (menu ⋮) | **«Nhóm đối tác»** ở mọi nơi; nút / mục menu «Đổi nhóm đối tác…»; `labelTooltip` «Quyết định bảng giá của đơn» | decisions #84, 9.1 dòng 28. Xem Q1. |
| «Tên đoàn» (Sửa đơn) · «Tên đặt phòng» (Tạo đơn) | **«Tên đặt phòng»** | 9.1 dòng 8 |
| «Thêm đơn phòng» · «Cập nhật phòng-đơn #id» | **«Thêm phòng vào đơn ‹BK›»** · **«Sửa phòng ‹mã›»** (nút trên lưới đã là «Sửa phòng», `ui-design-detail.md:174`) | |
| «Huỷ» / «Đóng» lẫn lộn | Hộp form dùng «Đóng»; hộp xác nhận dùng «Huỷ» | `confirm.md` |
| «Nhập khách từ Excel…» | **«Nhập khách từ tệp…»** | R-06-13-4 |
| «Lưu & Thêm mới tiếp» | **«Lưu và thêm mới»** | `form-dialog.md` «Khung chuẩn» |

### 6.3 Bảng ưu tiên (thứ tự sửa đề nghị)
| Đợt | Mục | Lý do |
|---|---|---|
| 1, sai nghiệp vụ, sửa ngay | E1 · G2 · S1 · S3 · R2 · R3 | Chặn sai, hỏi hai lần, câu sai sau #86, rút ngắn trái UI-06-04-5 |
| 2, quyết định cần ngữ cảnh | S2 · R1 · S4 · S5 · S6 · G1 (cần GAP-1) · E2 | Người dùng phải THẤY ảnh hưởng trước khi bấm |
| 3, cách báo lỗi và nút (P5, P6) | E7 · R8 · G6 · E8 · S7 · R11 · G8 | Một lượt sửa chung cho 5 hộp |
| 4, nhất quán với Tạo đơn | E3 · E4 · E5 · E6 · E9 · R4 · R5 · R7 · G3 · G4 · G5 · G7 · tên gọi 6.2 | Bố cục và thứ tự ô theo Tạo đơn |
| 5, hộp nhập tệp và việc nhỏ | I1–I7 · R6 · R9 · R10 · E10 · S8 · G9 | |

### 6.4 GAP (đã làm vòng trong khung; điều phối kiểm và ghi)
| Mã | Yêu cầu | Đã xem | Cách vòng hôm nay | Ghi chú |
|---|---|---|---|---|
| GAP-1 | Hộp trùng hồ sơ cần tóm tắt ứng viên (họ tên, số giấy tờ, quốc tịch, ĐT, email). GAP-1b: mục tìm khách cần số giấy tờ và quốc tịch. | `ReservationGuestSaveResultDTO.candidateIds` (`command.model.ts:21`); `CreateCustomerOption` (`create.util.ts:268`) | Hiện số hồ sơ và họ tên đã nhập, kèm nút «Mở hồ sơ khách» (F-03-03) để xem | Phía BE: trả `candidates[]` (VW-09) |
| GAP-2 | Ô Phòng tuỳ chọn khi Thêm phòng (UI-06-04-7) | `service.emptyRooms(reservationRoomId)` chỉ nhận phòng-đơn có sẵn | Giữ «xếp sau» ở Xếp phòng (như nợ `ui-debt.md:42`) | Cần API phòng trống theo (loại, khoảng ngày) |
| GAP-3 | Giá mới ước tính khi đổi nhóm / đối tác / loại phòng | `service.ts:108` `priceQuote`, `:319` `priceGrid`; không có xem trước cho ChangePriceGroup / Partner / RoomType | FE tự tính từ `GetPriceGrid` + `GetPriceQuote`, ghi «ước tính» | Gọn hơn: `PreviewChangePriceGroup` (cùng thân lệnh, không ghi) như `PreviewRoomPrices` |
| GAP-4 | Chặn đổi đối tác khi đơn «đã từng ghi công nợ» (R-06-04-18) phải hiện từ lúc mở hộp | `ReservationDetailDTO` (`model.ts:31-36`) không có cờ | Để máy chủ báo, câu hiện ở `g-note` đầu thân | Thêm `everHadReceivable` vào chi tiết đơn |
| GAP-5 | Bảng xem trước nhập tệp cần Giới tính, Quốc tịch, Loại giấy tờ | `ImportRowDTO` (`batch.model.ts:68-71`) | Giữ các cột đang có | BE trả thêm ba trường |

### 6.5 Đề xuất cho lõi (điều phối ghi `_pending`; hôm nay dùng cách vòng nêu ở mỗi dòng)
| Mã | Đề xuất | Cách làm hôm nay |
|---|---|---|
| L1 | `ct-select-for-api` (và `ct-field type="select-api"`) nhận `ng-template ctOption` như `ct-select-for-storage`, để mục chọn có hai dòng (tên + SĐT / giấy tờ) | Ghép chuỗi nhãn ở FE (chữ phẳng một dòng) |
| L2 | Hộp xác nhận có lý do tham số hoá được: nhãn ô («Lý do»), nút phụ, khe nội dung tuỳ chọn cho khối ảnh hưởng (`confirmWithNote` + `facts`). Đã có phiếu «hop-xac-nhan-ly-do-khong-dung-duoc-dialog-loi» (`confirm.md`) | Hộp tự dựng P1b + P3 + P2 |
| L3 | Vùng thả tệp `g-file-drop` (`accept`, `maxBytes`, `(fileSelected)`, không tự tải lên) | `g-empty-state compact` trong `g-card` + `(drop)` |
| L4 | Dải bước «1 › 2 › 3» không dùng `mat-stepper` (`g-step-strip`) | `.g-cluster` + `g-badge` |
| L5 | `ct-radio-group` có dòng mô tả cho từng lựa chọn (`descriptionField`) | Ghép câu ngắn vào nhãn, câu dài đưa vào `labelTooltip` |
| L6 | `g-dialog-header` có dòng phụ (đã ghi ở GAP của Tạo đơn mục 9) | Dải P1 |

---

## 7. Khác với mặc định / đặc tả (dev quyết)
| Mã | Nguồn | Khác gì | Mặc định áp | Ai quyết |
|---|---|---|---|---|
| D1 | F-06-04 UI-06-04-1 (Sửa đơn sửa tại chỗ trong hộp đơn, `LƯU` ở đầu hộp) | Giữ hộp riêng nhưng nâng lên `dialog-xl` theo khuôn Tạo đơn | Như hiện nay (nợ `ui-debt.md:32`) | dev |
| D2 | F-06-04 M1 «Loại phòng* · Ngày nhận* · Ngày trả*» | Thời gian lên trước Loại phòng, giống Tạo đơn (9.1 dòng 1–2) | Thời gian trước `[AI-PROPOSED]` | dev |
| D3 | F-06-04 M2 «Lý do rút ngày trả* ngay dưới + hộp xác nhận» | Lý do nhập trong MỘT popup lúc Lưu | Popup (Q4) | dev |
| D4 | F-06-04 M3 / R-06-04-16 «hộp xác nhận» + mã đang mở lớp thứ hai | Hộp có lý do chính là hộp xác nhận, bỏ lớp thứ hai | Bỏ (Q3) | dev |
| D5 | `form-dialog.md` E7 «loại giấy tờ – số» | Số trước Loại, vì Loại khoá theo Số (R-06-09-13) | Số trước | dev |
| D6 | `screens.yaml` M5 khách `time` cỡ `md` | `lg` để giữ cặp từ–đến trên một hàng | `lg` | dev; `/analyst` sửa `screens.yaml` |
| D7 | `screens.yaml:235,252` Thêm / Sửa phòng `md` | Mã và đặc tả là `lg`, giữ `lg` | `lg` | `/analyst` |

## 8. Câu hỏi mở cho dev (mỗi câu có mặc định; không chặn)
1. **Q1 — Tên gọi:** dùng «Nhóm đối tác» ở mọi hộp và menu (thay «nhóm nguồn khách» và «nhóm giá»)? *Mặc định: có, theo #84.*
2. **Q2 — Đổi nhóm riêng làm đơn lệch nhóm của đối tác** (Tạo đơn cấm từ #84): *Mặc định: vẫn cho đổi, hộp hiện cảnh báo «Đối tác X không thuộc nhóm mới».* Phương án khác: (a) chặn, buộc đổi đối tác; (b) gộp hai hộp thành «Đổi đối tác & nhóm» (nhóm trước, đối tác lọc theo nhóm) nhưng vẫn cần hai quyền.
3. **Q3 — Bỏ hộp xác nhận thứ hai** ở ba thao tác nhạy cảm (thân hộp đã có hậu quả, ảnh hưởng và lý do)? *Mặc định: bỏ.*
4. **Q4 — Rút ngày trả:** lý do nhập trong popup xác nhận lúc Lưu, thay cho ô chen giữa form? *Mặc định: có.*
5. **Q5 — Đồng ý nhận thông báo khi thêm khách mới:** một công tắc theo SRS (R-06-09-15) hay hai công tắc Email / SMS như mã đang chạy? *Mặc định: một công tắc theo SRS.*
6. **Q6 — Màu hiển thị lịch:** chỉ hiện khi bật Khách đoàn, chọn từ bảng màu `g-color-swatches` (giá trị `#RRGGBB`)? Dữ liệu cũ có thể không phải mã màu. *Mặc định: có; giá trị cũ không phải mã màu thì giữ nguyên và hiện thành chữ.*
7. **Q7 — Thêm phòng thiếu giá:** cho «✎ Nhập giá tay» (dùng lại hộp giá tay của Tạo đơn, lệnh đã có `useManualPrice`) hay chỉ báo thiếu giá rồi sửa ở lưới «Sửa giá» sau khi thêm? Hiện máy chủ CHẶN khi thiếu giá nên không thêm được. *Mặc định: cho nhập giá tay, cùng quyền với Thêm phòng.*
8. **Q8 — Thêm khách mới:** bổ sung Hạng khách và Ghi chú (đặc tả M3; lệnh đang gửi `null`)? *Mặc định: có.*
9. **Q9 — Quốc tịch mặc định «Việt Nam»** khi thêm khách mới? *Mặc định: có (theo phác thảo M3).*

## 9. Tự kiểm
- Chỉ ghi MỘT tệp này. Không đụng `detail/`, i18n, mã hay `screens.yaml`.
- Mỗi lỗi có `tệp:dòng` (FE tính từ `FE/src/app/features/main/reservation/`) hoặc mã quy tắc.
- Đối chiếu từng dòng với 30 dòng yêu cầu ở 9.1:
  - Áp dụng: 8 (Tên đặt phòng ở khối Người đặt), 14 (`ct-stepper`), 15 (ô chọn có danh sách ngay), 16 (không lỗi đỏ khi mở), 17 (cặp ngày + giờ `.g-pair`), 21 (không nhảy bố cục), 22 (progress tồn), 23 (giá tay là popup), 24 (một lớp khoảng cách `section.g-fg`), 25 (labelTooltip, lỗi đỏ trên ô, box chỉ cho câu dài, không icon tạm), 26 (ngày hệ thống, đẩy ngày trả), 27 (ô phụ thuộc ẩn, cùng hàng), 28 (nhóm trước đối tác).
  - Không áp dụng cho nhóm B: các dòng riêng của bảng Tạo đơn (3, 4, 10–13, 18–20, 29, 30).
