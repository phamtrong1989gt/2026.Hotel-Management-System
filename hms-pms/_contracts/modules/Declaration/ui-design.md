# UI/UX — Declaration (bản thiết kế gộp màn)

> **Trạng thái:** DEV CHỐT bản mẫu 2026-12-13, ĐÃ ÁP vào màn thật cùng ngày (mục 7b, 9). Nguồn: `features/F-07-01/02/03/04/06/07` (mục Giao diện), `screens.yaml`, màn thật `FE/src/app/features/main/declaration/**`, fe-patterns §B17, luật `_bmad/custom/fe/ux/**`. Ảnh: KHÔNG (không được phép đăng nhập / không bật dev server) — thiết kế từ mã màn thật + ví dụ doc-v3 đọc mã.

## 0. Vì sao màn này đi qua thiết kế

| Màn | Loại | Tiêu chí PHỨC TẠP | Số đo |
|---|---|---|---|
| Khai báo lưu trú (gộp M1, M4, M7, M12) + ba hộp danh sách | nghiệp vụ, trả nợ / gộp theo yêu cầu dev | dev yêu cầu; nhiều thao tác trên cùng một tập hồ sơ | 1 màn chính + 3 hộp; 8 cột hiện mặc định kể cả STT; 4 lệnh theo lô |

## 0b. Yêu cầu UI của dev (tích luỹ) — BẮT BUỘC

| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Khai báo lưu trú: soát lại BE, FE theo chuẩn core, dễ sử dụng | dev 2026-12-13 | mới |
| 2 | Chỗ nào cần thì làm hộp danh sách để đỡ rối | dev 2026-12-13 | mới |
| 3 | Gộp MỘT màn chính: Danh sách khách, Xuất file, Xác nhận và lỗi, Nhắc quá hạn; bỏ hàng tab | dev 2026-12-13 («ok gộp một màn chính») | mới |
| 4 | Lô đã xuất, Dữ liệu cá nhân, Khách lưu trú giao công an đưa vào hộp danh sách | dev 2026-12-13 («còn lại đưa vào hộp danh sách») | mới |
| 5 | Mỗi bản ghi một dòng, ghim vài cột hay dùng, còn lại cuộn ngang; thanh lọc đứng yên | yêu cầu chung PMS (2026-12-10) | mới |
| 6 | Ô lọc ở cột và chip trạng thái theo chuẩn lõi; cột nút ghi «Hành động», gọn; ô lọc chọn nạp sẵn danh sách | yêu cầu chung PMS | mới |
| 8 | Hộp «Danh sách khách lưu trú giao công an»: đổi bộ lọc mà chưa bấm Xem thì Xuất Excel / In khoá và hiện «Bộ lọc đã đổi — bấm Xem để cập nhật»; bỏ thông báo «Đang tạo tệp…» (nút đã có vòng chờ) | dev 2026-12-24 (review UX S8) | đã áp |
| 9 | Hộp «Kết quả xuất» / «Kết quả xử lý»: «Hồ sơ bị loại» chỉ hiện họ tên (từ lưới), Mã đặt phòng khi có, lý do bằng câu đọc được (đủ mọi mã lý do máy chủ trả, kể cả ERR-BUSY · BATCH_FAILED · READ_FAILED · NOT_ELIGIBLE · FAILED — decisions #29) — không mã hồ sơ, không mã lý do thô; hộp xác nhận xuất: «Định dạng file», ẩn dòng «Khoảng ngày đến» khi không có khoảng | dev 2026-12-24 (S1e, S1g) | đã áp |
| 10 | Bảng trong hộp gọn (`dense`) có khoá dòng; dải cảnh báo của màn chính chỉ giữ chỗ tới khi thẻ đếm về (không đẩy lưới khi hiện; về rồi không có cảnh báo thì thu lại — decisions #29); cột «File» của lô ghi «dd/MM HH:mm»; chính tả Huỷ / Xoá | dev 2026-12-24 (S2, S4, S6, S11) | đã áp |
| 7 | Không hiện mã kỹ thuật (mã module, mã kiểm, mã tài khoản) trên màn | yêu cầu chung PMS (2026-12-13) | mới |

## 0c. Nguồn đã nhìn

- Ví dụ doc-v3 đã đọc mã (chưa nhìn ảnh): `toolbar/g-header-actions`, `toolbar/list-toolbar-child`, `chips/status-chips-multi`, `button/button-pressed`, `cards/cards-note`, `table/table-find-cells`.
- Màn thật: `declaration.component.*`, `export/*`, `process/*`, `overdue/*`, `personal-data/*`, `guest-list/*`, `i18n/vi.json`; hộp danh sách của lõi: `night-audit/log/night-audit-log.component.*`; bản mẫu có trước `features/sample/folio-adjust-preview`.

## 1. Người dùng và việc chính

- Lễ tân. Việc chính mỗi ngày: xem ai còn thiếu dữ liệu / quá hạn, bổ sung, xuất file nộp cổng công an, rồi xác nhận đã khai báo hoặc ghi lỗi. Tần suất: nhiều lần / ngày. Lỗi hay gặp: quên hồ sơ quá hạn, xác nhận khi chưa nộp, sót phòng chưa có hồ sơ.
- Hiếm: xem lô cũ, in danh sách giao công an, xem dữ liệu cá nhân đã dọn ⇒ vào hộp.

## 1b. Bối cảnh và chuẩn ngành

| Mẫu thường gặp ở phần mềm cùng loại `[AI-PROPOSED]` | Vì sao dễ dùng | Áp dụng |
|---|---|---|
| Một hàng đợi hồ sơ, lọc bằng trạng thái, thao tác theo lô | Không phải nhảy màn để làm bước tiếp theo | Có: chip + «Hành động (n)» |
| Cảnh báo việc tồn đọng ở đầu danh sách, bấm là lọc | Thấy ngay việc gấp | Có: nút «Quá hạn (n)», dòng báo phòng chưa có hồ sơ |
| Sổ / lịch sử xuất, in sổ để ở cửa sổ phụ | Màn chính gọn | Có: ba hộp danh sách |

## 1c. SRS ↔ bản mẫu ↔ màn thật

> Bảng ghi lúc duyệt mẫu (cột «Màn thật» = màn TRƯỚC khi áp). Dev chốt 2026-12-13 gồm cả L1…L10 ⇒ mọi dòng LỆCH nay là LỆCH-có-duyệt và màn thật theo cột «Bản mẫu» (đặc tả đã sửa theo).

Trạng thái: KHỚP · LỆCH-có-duyệt · LỆCH-chưa-duyệt (Lx) · SRS-im-lặng.

| Điểm | SRS | Bản mẫu | Màn thật | Trạng thái |
|---|---|---|---|---|
| Cấu trúc | 4 màn cùng hàng tab (UI-07-01-1) | 1 màn, không tab | 4 màn + tab | LỆCH-có-duyệt (dev 2026-12-13) |
| Lô đã xuất | UI-07-02-1 (phương án B: hộp) | hộp `dialog-2xl` | màn con | LỆCH-có-duyệt (dev 2026-12-13) |
| Dữ liệu cá nhân | 3 màn qua tab con (UI-07-06-1) | hộp `dialog-xl`, 3 chip | 3 màn | LỆCH-có-duyệt (dev 2026-12-13) |
| Danh sách giao công an (F-07-07) | màn, hàng lọc, 11 cột, Xem / Xuất Excel / In | hộp `dialog-2xl`, cùng ô lọc và cột | màn | LỆCH-có-duyệt (hộp); nội dung KHỚP |
| Đầu trang | — | Làm mới · Lô đã xuất · Danh sách giao công an · Dữ liệu cá nhân · ? · ⋮ (Lịch sử, Tải lại, Xoá bộ lọc, Cấu hình cột) | Làm mới · Xuất file · … | SRS-im-lặng |
| Lọc ngày mặc định | ngày hệ thống (R-07-01-39, UI-07-01-2) | không lọc ngày | ngày hệ thống | LỆCH-chưa-duyệt (L1) |
| Thứ tự | thiếu khách trước, ngày đến tăng dần (R-07-01-40); quá hạn: hạn tăng dần | mới nhất trước; bật «Quá hạn» thì hạn cũ nhất trước | như SRS | LỆCH-chưa-duyệt (L2) |
| Làm mới khi ô ngày trống | khoá nút (R-07-01-37) | chạy 31 ngày gần nhất | khoá | LỆCH-chưa-duyệt (L3) |
| Đếm quá hạn | dải 3 ô (UI-07-01-5), 4 ô + lọc Còn hạn / Chưa xác định (F-07-04), «Tính lúc» (UI-07-04-4) | một nút «Quá hạn (n)»; chi tiết theo loại khách, chưa xác định, giờ tính ở tooltip | 3 nút + màn riêng | LỆCH-chưa-duyệt (L4) |
| Phòng đang ở chưa có hồ sơ | lưới thứ hai 3 cột (F-07-04) | một dòng báo + Làm mới, chỉ khi N > 0 | lưới ở màn quá hạn | LỆCH-chưa-duyệt (L5) |
| Trạng thái mặc định khi xác nhận | «Chờ xử lý» = Đã xuất + Lỗi (UI-07-03-2) | «Tất cả» | ô trống = Chờ xử lý | LỆCH-chưa-duyệt (L6) |
| Màu | màn quá hạn: pill xám, màu ở Thời gian (UI-07-04-3) | pill màu; Thời gian chỉ đỏ khi quá hạn | theo từng màn | LỆCH-chưa-duyệt (L7) |
| Một dòng / bản ghi | dòng phụ mã đặt phòng, số giấy tờ; cột R-07-01-41; lời nhắc ngày sinh ở dòng phụ; nhãn «Cần huỷ» cạnh pill (UI-07-01-10) | mã đặt phòng, quốc tịch, loại khách ẩn; loại giấy tờ và lời nhắc ở tooltip; nhãn cạnh họ tên | hai dòng, 13 cột | LỆCH-chưa-duyệt (L8) |
| Còn thiếu và Lỗi | hai cột ở hai màn | một cột «Còn thiếu / Lỗi» | hai màn | LỆCH-chưa-duyệt (L9) |
| «Xuất tất cả theo bộ lọc (N)» | nút trang ở màn xuất (UI-07-02-2) | chỉ hiện khi chip «Sẵn sàng» | nút ở màn xuất | LỆCH-chưa-duyệt (L10) |
| Lệnh theo lô | 4 lệnh trong menu (UI-07-03-1) | Xuất file (n đủ điều kiện) · Xác nhận · Báo lỗi · Khai báo lại; «Thử lại» ở dòng Lỗi | Thử lại ở dòng | KHỚP màn thật |
| Người xuất | «Người xuất» | tên người | `#id` | KHỚP SRS — cần máy chủ (mục 8) |
| Xem hồ sơ theo lô (F-07-03 lọc theo mã lô) | ô lọc theo lô | tác vụ «Xem hồ sơ trong lô» ở hộp Lô + dòng báo «Đang xem lô» | ô lọc cột | SRS-im-lặng (cách làm) |
| Không Xuất / Nhập Excel, không Xoá | UI-07-01-8 (A-81) | giữ | giữ | KHỚP |

## 2. Thiết kế màn

### 2.1 Màn chính «Khai báo lưu trú» (`list`; lõi vẽ hàng chip nhờ `[host]`)

| Khối | Vị trí | Nội dung | Luôn thấy 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| (1) Đầu trang | trên cùng | tiêu đề + nút; khi chip Sẵn sàng thêm «Xuất tất cả theo bộ lọc (N)» làm nút chính | có | «Làm mới» khoá khi khoảng lọc > 31 ngày; vai trò chỉ xem (Index) vẫn mở «Lô đã xuất», nút «Tải file» chỉ hiện khi có quyền Export | `toolbar/g-header-actions` |
| (2) Báo phòng | dưới đầu trang | «N phòng còn thiếu hồ sơ» + Làm mới (chữ và cách đếm đổi 2026-12-29, decisions #35) | có | chỉ khi N > 0; ẩn khi đang tải / lỗi | `cards/cards-note` |
| (3) Chip + nút bật/tắt | đầu khung bảng, đứng yên | Tất cả · Chưa đủ · Sẵn sàng · Đã xuất · Lỗi · Đã khai báo (có số) │ Quá hạn (n) · Hết hiệu lực · Cần huỷ khai báo | có | số chờ khi đang tải | `toolbar/list-toolbar-child`, `chips/status-chips-multi`, `button/button-pressed` |
| (4) Bảng | giữa, cuộn trong khung | cột ở bảng dưới | có (phần đầu) | rỗng · lọc không ra · đang tải · lỗi + Thử lại | `table/table-find-cells` |
| (5) Chân bảng | đáy | «Hành động (n)» + bỏ chọn, hoặc «Tổng»; phân trang 20 / 50 / 100 | có | chỉ xem: không có cột chọn | — (lõi `g-table-footer`) |

Thứ tự đọc = thứ tự Tab: (1) → (2) → (3) → (4) → (5).

```
┌ Khai báo lưu trú ───── [Làm mới dữ liệu] [Lô đã xuất] [Danh sách giao công an] [Dữ liệu cá nhân] [?] [⋮] ┐
│ (!) 3 phòng còn thiếu hồ sơ khai báo.                                                         [Làm mới] │
│ (Tất cả)(Chưa đủ)(Sẵn sàng)(Đã xuất)(Lỗi)(Đã khai báo)      (Quá hạn n)(Hết hiệu lực)(Cần huỷ khai báo) │
│┌──┬───┬────────────┬─────┬──────────┬───────────────┬───────────────┬────────┬───────────┬──────────────┐│
││☐ │STT│Họ tên      │Phòng│Trạng thái│Còn thiếu / Lỗi│Thời gian      │Ngày đến│Số giấy tờ │ Hành động    ││
││  │   │[tên/mã đặt]│     │[chọn]    │               │               │[từ-đến]│           │ (xem)(thử lại)││
││<─────── ghim ───────>│<──────────────── cuộn ngang ─────────────────────────>│  ghim phải   ││
│└──┴───┴────────────┴─────┴──────────┴───────────────┴───────────────┴────────┴───────────┴──────────────┘│
│ [Hành động (n)] [x]  hoặc  Tổng: 135                                              « ‹ 1–50 / 135 › » 50 │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────┘
```

**Cột**

| Cột | Mặc định | Ghim | Lọc ở cột | Ghi chú |
|---|---|---|---|---|
| chọn · STT | hiện | trái | — | chọn chỉ trang đang xem |
| Họ tên | hiện | trái | từ khoá tên / mã đặt phòng | nhãn «Cần huỷ», «Hết hiệu lực»; «Chưa có khách» chữ mờ |
| Số phòng | hiện | trái | — | máy chủ chưa lọc theo phòng |
| Trạng thái | hiện | — | chọn nhiều | cùng tham số với chip |
| Còn thiếu / Lỗi | hiện | — | — | tooltip đủ chữ + lời nhắc ngày sinh |
| Thời gian | hiện | — | — | «Quá hạn h giờ m phút» (đỏ) / «Còn …» / «Chưa xác định hạn» / «—»; tooltip Hạn |
| Ngày giờ đến | hiện | — | khoảng ngày (trống) | |
| Số giấy tờ | hiện | — | — | không cắt; tooltip loại giấy tờ |
| Hạn · Loại khách (lọc) · Quốc tịch · Mã đặt phòng · Lô xuất gần nhất · Ngày đi · Loại giấy tờ · Thời điểm khai báo · Ghi chú | ẩn (Cấu hình cột) | — | Loại khách | |
| Hành động | hiện | phải | — | Xem chi tiết; Thử lại (chỉ dòng Lỗi) |

**Nút / lệnh:** bấm đúp dòng hoặc «Xem» mở hộp chi tiết của màn thật (không đổi). «Hành động (n)»: mỗi mục ghi số hồ sơ ĐỦ ĐIỀU KIỆN trong số đang chọn, 0 thì khoá; mở đúng hộp xác nhận / kết quả đang có.

**Chữ giao diện:** khoá cũ `declaration.*` + nhóm mới `declaration.merged.*` (đã thêm vào `i18n/{vi,en}.json` của màn thật).

**Tiếp cận:** nút bật/tắt có `aria-pressed` (lõi); trạng thái có chữ kèm màu; ô rút gọn có `title`.

### 2.2 Hộp «Lô đã xuất» (`dialog-2xl`, §B17)

STT · Mã lô · Thời điểm · Người xuất (tên) · Hồ sơ vào file · Hồ sơ lỗi · Kết quả · File (Còn đến / Đã xoá / Hết hạn) · Hành động: Tải file (chỉ khi còn file, có quyền), Xem hồ sơ trong lô (đóng hộp, lọc màn chính). Chân: Đóng.

### 2.3 Hộp «Danh sách khách lưu trú giao công an» (`dialog-2xl`)

```
[Từ ngày] [Đến ngày] [Quốc tịch] [Trạng thái khai báo]
[Số phòng] [Xem] [Đặt lại bộ lọc] [Xuất Excel] [In]
Ngày hệ thống … · Tổng số khách: N
| STT | Số phòng | Họ và tên | (ghim 3 cột đầu) … 8 cột còn lại cuộn ngang |
```
Chưa tải tới khi bấm Xem; Xuất Excel / In khoá tới khi có dòng. Đổi bộ lọc sau khi đã Xem ⇒ Xuất Excel / In khoá và hiện dòng «Bộ lọc đã đổi — bấm Xem để cập nhật» (kết quả trên lưới là bộ lọc cũ; dev 2026-12-24); không có thông báo «Đang tạo tệp…» (nút đã có vòng chờ). **In:** đổi thân hộp sang bản in (đầu khách sạn, tiêu đề, kỳ, bảng, tổng, hai chỗ ký) có «In trang này» và «Quay lại danh sách». `window.print()` hiện in cả trang kèm lớp phủ; in sạch cần kiểu in của lõi (mục 5b; nợ bố cục A4 đã ở `ui-debt.md`).

### 2.4 Hộp «Dữ liệu cá nhân» (`dialog-xl`)

Chip Đã dọn · Chờ dọn khi hết thời hạn lưu · Hết thời hạn lưu (có số); cột theo từng thẻ như F-07-06; ô lọc Mã khách + Thời điểm dọn chỉ ở Đã dọn; thẻ Hết thời hạn lưu có ghi chú «không tự bị dọn». Chỉ đọc.

## 3. Lệch luật lõi (`ux/kinds`, `ux-global`) — CHỜ DEV DUYỆT

| Điểm | Luật lõi | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| Ghim thêm cột Số phòng | `ux-global` §4 Bảng (chỉ ghim chọn / STT / định danh và tác vụ) | ghim đến Họ tên | ghim thêm Số phòng | Lễ tân dò theo phòng khi cuộn ngang (yêu cầu #5) | điều phối / yêu cầu chung dev | dev duyệt 2026-12-13 |

Ghi chú: trần 8 cột hiện mặc định được GIỮ (kể cả STT). Không Xuất / Nhập Excel theo UI-07-01-8 đã ghi trong F-07-01 (A-81). Tìm kiếm chỉ ở cột (L4).

## 4. Ánh xạ cho `/analyst`

M1, M4, M7, M12 gộp thành một màn `kind: list` (chọn dòng, chip trạng thái, hai công tắc + «Quá hạn»). Lô đã xuất, dữ liệu cá nhân (M13–M15), danh sách giao công an (M16) thành màn `kind: dialog` mang lưới. Nút đầu trang mở hộp; bỏ route con. `screens-check` chốt.

## 5. Cần control mới

Không.

### 5b. Đề xuất nâng lên lõi (không chặn màn)

| Tên đề xuất | Vì sao hay | Phương án hôm nay | Module dùng lại |
|---|---|---|---|
| In một vùng (kể cả vùng trong hộp): kiểu `@media print` chỉ in phần tử được đánh dấu | Bản in sạch, không kèm khung app / lớp phủ | bản in trong hộp + `window.print()` | báo cáo, phiếu thu, sổ công an |
| Chip lọc nhanh bật / tắt kèm số đếm trong hàng chip | Một kiểu nhất quán cho công tắc lọc | `g-button toggle` ở khe `toolbar-actions` | mọi danh sách có công tắc lọc |

## 6. Điểm cần dev quyết (đã áp mặc định)

| Mã | Mặc định đã áp | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-G-1 | Không lọc ngày, mới nhất trước | Giữ ngày hệ thống + thứ tự SRS: hồ sơ tồn / quá hạn của ngày cũ bị ẩn khỏi chip và lệnh theo lô |
| UI-07-G-2 | Chip mặc định «Tất cả» | Mặc định «Chờ xử lý» (Đã xuất + Lỗi): tiện xác nhận, khuất hồ sơ Chưa đủ |
| UI-07-G-3 | Làm mới khi không lọc ngày = 31 ngày gần nhất | Khoá nút tới khi chọn khoảng ngày (đúng R-07-01-37): thêm một bước mỗi lần |
| UI-07-G-4 | Phòng chưa có hồ sơ: chỉ dòng báo | Thêm «Xem phòng» mở hộp nhỏ 3 cột (mã đặt phòng, số phòng, giờ Check-in) — theo yêu cầu #2 |
| UI-07-G-5 | Gộp «Còn thiếu / Lỗi» | Hai cột riêng: vượt trần 8 cột, phải ẩn Số giấy tờ hoặc Ngày đến |

## 7. Tự kiểm

- 0b: #1 phần FE mẫu đạt, BE chưa soát ở lượt này (mục 8) · #2 đạt (3 hộp) · #3 đạt trên mẫu · #4 đạt trên mẫu · #5 đạt (một dòng, ghim 4 cột + Hành động, chip + hàng tìm đứng trong khung) · #6 đạt trên mẫu; màn thật để lõi vẽ chip · #7 đạt (tên người thay mã tài khoản; không mã module / kiểm).
- 1366×768: theo độ rộng khai, chọn → Thời gian thấy ngay; Ngày đến, Số giấy tờ cuộn ngang. CHƯA đo bằng ảnh.
- Ví dụ doc-v3 ở mục 0c tồn tại (`ls`). Placeholder mẫu còn sót: 0.

## 7b. Bản mẫu (module sample)

- Route: `/manage/<vai trò>/sample/declaration` (chỉ dev) · thư mục `FE/src/app/features/sample/declaration/` (trang mẫu · `declaration.sample-data.ts` · `parts/`).
- `parts/`: `declaration-notice`, `declaration-quick-filters`, `declaration-batches-box`, `declaration-police-box`, `declaration-personal-box`, `declaration-sample-bar` (bỏ khi chuyển).
- Các ca `?state=`: `default` · `ready` · `overdue` · `selected` · `batch` · `reverted` · `one` · `empty` · `empty-filtered` · `long-text` · `loading` · `error` · `locked` · `batches` · `batches-empty` · `police` · `police-viewed` · `police-print` · `personal` · `personal-expired`.
- Riêng mẫu: lưới không `[host]` (`HOST-NA`), lọc giả ở trình duyệt, lệnh chỉ hiện thông báo; không vẽ lại hộp chi tiết / xác nhận / kết quả (giữ của màn thật). Ô lọc từ khoá và khoảng ngày chạy được; không sắp cột.
- Ảnh `ui-snap` 2026-12-13 (dev «ok chụp đi»): mã 0, chữ bị cắt đều có tooltip — `0.Core/.local/ui-snap/20261213-1111`, `-1115`, `-1118`. Sửa sau khi soi: thu cột để «Ngày giờ đến» thấy trọn ở 1366; hộp Lô đã xuất `dialog-2xl` (cột File bị che); hộp Dữ liệu cá nhân hết gom «+2»; hai hàng lọc hộp công an có khoảng cách. `ngc --noEmit` 0 lỗi.
- **Chuyển sang màn thật: 2026-12-13** — `parts/` (notice, quick-filters, batches-box, police-box, personal-box) chuyển vào `features/main/declaration/parts/` và nối dữ liệu thật; trang mẫu, dữ liệu giả, thanh ca và dòng route mẫu đã xoá. In: bản sao khối bản in đặt dưới <body> + kiểu in của app ở `FE/src/styles.scss` (không sửa lõi).
- Dev «chốt UI»: 2026-12-13 («chốt bản mẫu, áp vào màn thật đi») — gồm cả các điểm L1…L10 và ghim cột Số phòng (C1, `dev duyệt 2026-12-13`, mục 3).

## 8. VIỆC ÁP DỤNG (sau khi dev chốt)

| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| (i) `declaration.component.{ts,html}` | cột, chip, 3 nút bật/tắt, dòng báo, «Hành động (n)», nút đầu trang mở hộp | chép khối từ mẫu; giữ `[host]`; lệnh và hộp xử lý lấy từ `process/`, `export/` | chọn dòng × quyền từng lệnh |
| (i) `export/`, `process/`, `overdue/`, `personal-data/`, `guest-list/`, `parts/declaration-tabs` | bỏ tab; lô đã xuất / dữ liệu cá nhân / giao công an thành hộp; bỏ màn đã gộp | component hiện có chuyển thành hộp; route cũ chuyển hướng | liên kết từ kiểm đóng ngày (`?arrivalDateFrom=…`, `?tab=overdue`) phải vẫn chạy ⇒ `tab=overdue` bật «Quá hạn» |
| (i) các tệp dùng lớp `g-text--warning` (lớp không có ở lõi, chữ không đổi màu) | đổi `g-text--warn` | sửa thẳng | — |
| (ii) BE `DeclarationSearchCommand` | lọc «chỉ quá hạn» + thứ tự mới nhất trước / hạn cũ nhất; `Count` theo cùng bộ lọc | thêm tham số (SearchOverdue hiện bỏ Đã khai báo và không nhận trạng thái) | test tìm kiếm |
| (ii) BE `DeclarationExportBatchDTO` | trả tên người xuất | `createdUserObject` như danh sách khác | — |
| (ii) `screens.yaml`, menu / quyền | gộp màn, đổi ba màn thành hộp | `/analyst` + `screens-check`; quyền giữ nguyên | route con đã cấp menu |

**GIỮ NGUYÊN** tên trường, API lệnh, quyền, các hộp chi tiết / xác nhận / kết quả.

## 9. Vòng duyệt

| Vòng | Ngày | Ảnh | Dev nhận xét → dòng 0b | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-13 | `ui-snap/20261213-1118` | «chốt bản mẫu, áp vào màn thật đi» | — | chốt |
| áp-1 | 2026-12-13 | `ui-snap/20261213-1300`, `-1307`, `-1311` | «ok khởi động lại rồi chụp đi» | thêm khoảng cách hai hàng lọc hộp công an (bản mẫu có, bản thật rơi); lưới chính chưa có hồ sơ nên chưa soi được dòng dữ liệu | chờ dev xem |
| áp-2 | 2026-12-13 | `ui-snap/20261213-1327`, `-1329-2`, `-1332`, `-1337`, `-1342` | «ok bấm làm mới dữ liệu rồi chụp tiếp đi» | hộp Xuất bỏ tên màn cũ «Xác nhận đã khai báo»; bật Quá hạn: cùng hạn thì đến trước xếp trước | chờ dev xem |
