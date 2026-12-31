# UI/UX — Reservation (bản thiết kế cho màn PHỨC TẠP)

> **2026-12-09 — BẢN MẪU ĐÃ XOÁ (decisions #127, dev «xoá sample reservation đi»):** thư mục `FE/src/app/features/sample/reservation/` (55 tệp) và route `/manage/<vai trò>/sample/reservation` không còn; mọi đường «Mở xem `…/sample/reservation?view=…`» bên dưới là LỊCH SỬ, không mở được nữa. Màn thật đã nhận cả ba đợt (#119 … #126). Cần xem lại mã mẫu: lấy từ git (commit `2adf6e3` trở về trước) hoặc bản sao `.local/backup/sample-reservation-truoc-xoa-20261209/`.

> **Trạng thái:** đề xuất của `pt-ui` 2026-12-03 — mục «Hộp Tạo đơn đặt phòng» [dev duyệt 2026-12-03]: dev «chốt» theo MẶC ĐỊNH mọi điểm UI-06-02-10…17 (Phương án A); đã áp dụng ở FE (decisions #74). Nguồn: `features/F-06-02-tao-don.md` (R-06-02-*, mục Giao diện UI-06-02-1…9), `_session/decisions.md` #73 (A-146), `prep-prompt.md` (A-104), `screens.yaml` khối `ReservationForm`, `ui-debt.md`, lệnh `CreateReservationCommand` + `CreateReservationRoomLine`, bản đang chạy `FE/src/app/features/main/reservation/create/reservation-create-form.component.{html,ts}`, luật `_bmad/custom/fe/ux/**`, danh mục `fe-ui-catalog.yaml`, lõi `src/Core/FE/platform/ui` + `theme/styles/_custom.scss`. **Nhìn ảnh thật: KHÔNG.** Thiết kế dựa trên mô tả, mã đang chạy và mẫu sống. Tôi chưa xem ảnh chụp màn hình nào.
>
> Tệp này gom nhiều mục thiết kế. Mỗi mục là MỘT màn hoặc hộp, có ghi ngày. Khi chạy lại thì sửa tại chỗ, không nhân bản mục.

---

## v5 — «Hôm nay: n việc» trên hộp chi tiết đơn (bản mẫu 2026-12-28 — DEV ĐÃ CHỐT và ĐÃ ÁP vào màn thật cùng ngày)

### v5.1 Yêu cầu của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Mở một đơn thì biết ngay hôm nay đơn đó phải xử lý gì, phải ghi tiền gì | 2026-12-28, vòng 0 | đạt ở bản mẫu |
| 2 | Dựng bản mẫu nút «Hôm nay: n việc» để xem | 2026-12-28 («ok dựng bản mẫu…») | đạt — xem v5.7 |
| 3 | Chốt theo mặc định, nối vào màn thật | 2026-12-28 («chốt theo mặc định, nối vào màn thật đi») | đạt — xem v5.8 |
| 4 | Thêm loại việc «còn nợ sau khi trả phòng» | 2026-12-28 («thêm loại việc … luôn đi») | đạt — xem v5.9 |
| 5 | Đưa khai báo lưu trú vào nhãn | 2026-12-29 («đưa khai báo lưu trú vào nhãn «Hôm nay» luôn đi») | đạt — xem v5.10 |
| 6 | Nêu thêm phòng còn lệch tiền | 2026-12-30 («nêu thêm phòng còn lệch tiền vào nhãn «Hôm nay» luôn đi») | đạt — xem v5.11 |

### v5.2 Người dùng và việc chính
Lễ tân mở đơn tại quầy, nhất là ca tối trước khi Đóng ngày. Việc: biết đơn còn thiếu bước nào và làm luôn, không phải đọc từng dòng phòng, từng cột tiền. Lỗi hay gặp: quên ghi tiền đêm, quên Check-out phòng đến hạn, tới lúc Đóng ngày bị chặn mới đi tìm.

### v5.3 Sơ đồ khối (thứ tự đọc = thứ tự Tab)
- **Nhãn** (`g-badge g-badge--btn`) đứng ngay sau tên đơn ở khe `title-suffix`, trước «Tạm giữ» và «Ngày HT». Màu theo việc nặng nhất: đỏ = còn việc chặn Đóng ngày · cam = chỉ còn việc nên làm · xanh «Hôm nay: đã xong» (không bấm). Không biểu tượng đầu nhãn: ở 1366 đi cùng nhãn tạm giữ thì tên đơn bị xuống hai dòng.
- **Bảng nổi** (`gPopover`, 520px): tiêu đề «Việc hôm nay · T2 28/12/2026» → nhóm «Phải xong trước khi Đóng ngày» → nhóm «Nên làm»; nhóm rỗng không vẽ. Mỗi dòng: biểu tượng · tên việc + phòng (và tiền) · một nút. Hơn 4 phòng thì ghi «và n phòng khác», tên đủ ở chú giải.
- **Bấm nút:** bảng nổi đóng, mở hộp thao tác đang có. Khối không ghi gì, không có luồng mới.
- Trạng thái: đang tải (khung xương giữ chỗ, theo cổng chống nháy) · lỗi («Hôm nay: chưa tải được», bấm để tải lại) · đơn chưa tới ngày nhận hoặc đã kết thúc (không vẽ) · không có quyền (vẫn thấy việc, chỗ nút ghi «Không có quyền»).
- Ví dụ doc-v3: `popover/popover-basic`, `badge/badge-basic`, `lists/lists-meta-list`.

| Việc (thứ tự hiện) | Điều kiện | Nhóm | Nút |
|---|---|---|---|
| Quá hạn trả từ … | In-house, ngày trả trước ngày hệ thống (NA-02) | phải xong | Check-out |
| Đến hạn trả hôm nay | In-house, ngày trả bằng ngày hệ thống (NA-02) | phải xong | Check-out |
| Quá ngày nhận …, khách chưa đến | Booked, ngày nhận trước ngày hệ thống (NA-03) | phải xong | Khách không đến |
| Chưa ghi tiền đêm … | In-house thuê ngày, chưa ghi tiền phòng đêm nay (NA-06) | phải xong | Ghi tiền phòng |
| Khách đến hôm nay, chưa xếp phòng / chưa nhập khách / chưa Check-in | Booked, ngày nhận bằng ngày hệ thống (NA-03); mỗi phòng chỉ hiện bước kế tiếp | phải xong | Xếp phòng / Khách mới / Check-in |
| Đang ở nhưng chưa nhập khách | In-house, chưa có khách nào | nên làm | Khách mới |
| Quá hạn giữ phòng lúc … | đơn tạm giữ quá hạn (NA-04, cảnh báo) | nên làm | Sửa đơn |
| Đã trả hoặc huỷ phòng, còn nợ / khách còn thừa tiền | phòng đã trả, huỷ, No-show mà sổ chưa về 0 (NA-07, NA-19) | phải xong (cuối nhóm) | Hoàn tác / Mở Folio |

### v5.4 SRS ↔ bản mẫu ↔ màn thật (chỉ chỗ KHÁC)
| Điểm | SRS / đặc tả | Màn thật | Bản mẫu | Loại |
|---|---|---|---|---|
| Danh sách việc hôm nay của một đơn | F-06-01 không có | nhãn + bảng nổi (từ v5.8) | nhãn + bảng nổi | MỚI — đã thành R-06-01-30 |
| Điều kiện «phải xong» | F-06-07 (NA-02, NA-03), F-08-06 và F-08-09 (NA-06) kiểm cho cả khách sạn lúc Đóng ngày | chỉ biết khi Đóng ngày | cùng điều kiện, xét cho một đơn | khớp; máy chủ dùng CHUNG điều kiện |
| Nhãn «Ghi tiền phòng» | Folio gọi «Tiền phòng» | nút «Ghi tiền phòng» mở hộp «Tiền phòng» của Folio | «Ghi tiền phòng» | đã chốt |
| Không vẽ lại | | hàng lọc bảng phòng, ba tab còn lại, cột phải đầy đủ | rút gọn làm nền | giữ nguyên màn thật |

### v5.5 Lệch luật lõi — CHỜ DEV DUYỆT
Không có. Khối chỉ dùng lớp và control của lõi, không SCSS riêng.

### v5.6 Điểm cần dev quyết — dev CHỐT 2026-12-28 cả năm điểm theo mặc định
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-v5-1 | Nhãn đỏ khi còn việc chặn Đóng ngày | Cam cả ngày, chỉ đỏ khi quá hạn: đỡ gắt vì đơn In-house nào chưa ghi tiền đêm cũng đỏ từ sáng, nhưng tối dễ bỏ sót |
| UI-v5-2 | n đếm theo loại việc (20 phòng chưa ghi tiền = 1 việc, một nút ghi cả lượt) | Đếm theo phòng: đoàn lớn ra số to, không cho biết phải bấm mấy lần |
| UI-v5-3 | Phòng khách đến chỉ hiện bước kế tiếp | Hiện đủ các bước: một phòng ra ba dòng |
| UI-v5-4 | Người không có quyền vẫn thấy việc, ghi «Không có quyền» | Ẩn việc đó: gọn hơn, nhưng số việc khác nhau giữa hai người |
| UI-v5-5 | Chưa đưa «chưa khai báo lưu trú» (NA-31) vào | Thêm vào nhóm «Nên làm»: cần nối với module Declaration — dev CHỌN phương án này 2026-12-29 (v5.10) |

### v5.7 Bản mẫu (module sample)
- **Mở xem:** `/sample/reservation-today-work` (không cần đăng nhập; chọn ca ở chân màn hoặc `?state=<ca>`). Bấm nút ở một việc thì đơn giả đổi theo và nhãn đếm lại.
- Ca: `busy` nhiều việc · `one` một việc · `soft` chỉ còn việc nên làm · `late` có việc quá hạn · `owe` đã trả hết phòng còn nợ · `credit` đã trả hết phòng còn dư · `group` đoàn 32 phòng · `viewer` không có quyền ghi tiền · `done` đã xong hết · `future` chưa tới ngày nhận · `loading` · `fail`.
- Khối: `FE/src/app/features/main/reservation/detail/parts/today-work.{component.ts,component.html,util.ts}`. Chữ: khối `reservation.today` trong i18n của module. Số tiền, phòng, khách là GIẢ.
- Đã kiểm 2026-12-28: `ngc --noEmit` 0 lỗi; `fe-layout-lint` 0 lỗi; `check:i18n` đạt; test `reservation-*` đạt 686, có 5 ca mới ở `reservation-today-work.test.mjs`; `ui-snap` mã 0, 0 vấn đề ở 1366 và 1920. Ảnh: `.local/ui-snap/20261228-viec-hom-nay-7a · 7b · 7c` (ngoài git), thao tác «Ghi tiền phòng» ở `6d`, ca `one` `soft` `viewer` ở `6b`.
- **Chưa kiểm:** thứ tự Tab và bàn phím trong bảng nổi; giao diện tiếng Anh; chụp trong khung app có đăng nhập.
- **chốt UI: 2026-12-28 — dev: «chốt theo mặc định, nối vào màn thật đi»**

### v5.8 Áp vào màn thật (2026-12-28, decisions #185)
| Phần | Làm |
|---|---|
| Dữ liệu | `GetTodayWork` nạp cùng lượt với cả hộp, vẽ một lần; lỗi riêng ⇒ «Hôm nay: chưa tải được», bấm chỉ tải lại phần này; ghi xong thao tác nào thì nạp lại cùng hộp |
| Một phòng | về tab Phòng, chọn đúng phòng, mở hộp Check-out · Khách không đến · Xếp phòng · Khách mới · Check-in |
| Từ hai phòng | Check-out, Check-in, Khách không đến: hộp hàng loạt với đúng các phòng của việc; xếp phòng: Gợi ý xếp phòng; nhập khách: từng phòng. Không có quyền lô ⇒ từng phòng |
| Phòng ngoài trang lưới đang xem | đọc lại từ máy chủ trước khi mở (đọc đủ trang với đơn trên 100 phòng); phòng không còn ở trạng thái làm được (người khác vừa làm xong) hoặc đọc lỗi ⇒ báo «Hãy tải lại đơn», không im lặng |
| Chữ «đã xong» | chú giải chỉ nói về phòng, khách, tiền đêm, từ v5.10 thêm khai báo lưu trú; kiểm Folio, trùng phòng xem ở màn Đóng ngày |
| Ghi tiền phòng | hộp «Tiền phòng» của Folio cho cả đơn, quyền `Folio/PostRoomCharge` |
| Khoá | đang Sửa giá hoặc một hộp đang chờ mở ⇒ các nút trong bảng nổi khoá; đổi khách sạn ⇒ không vẽ nhãn |

Mã: `detail/reservation-today-work.ts` (lớp tách của hộp), khối hiển thị giữ nguyên ở `detail/parts/`.

### v5.9 Việc «còn nợ sau khi trả phòng» (2026-12-28, decisions #186)
| Phần | Làm |
|---|---|
| Tên và tiền | «Đã trả hoặc huỷ phòng, còn nợ» · «P.305 · còn nợ 1.200.000 · hoàn tác để mở lại sổ»; hết nợ mà còn dư: «Đã trả hoặc huỷ phòng, khách còn thừa tiền» · «khách thừa 350.000» |
| Vì sao nút «Hoàn tác» | sổ của phòng đã trả / huỷ không nhận tiền nữa, máy chủ từ chối; bản đầu ghi «Thu tiền» là ngõ cụt nên bỏ. Hoàn tác xong phòng về In-house / Booked, sổ mở lại, nhãn nêu việc kế tiếp |
| Sổ quỹ chung | chỉ tính khi cả đơn đã đóng; ghi «Sổ quỹ chung» đứng trước tên phòng |
| Phòng đóng từ hôm trước | không hoàn tác được nữa: ghi «đóng từ hôm trước, không hoàn tác được», nút «Mở Folio» (mở Folio của phòng đó) |
| Bấm «Hoàn tác» | đọc lại phòng rồi mở hộp Hoàn tác (phòng đầu tiên có quyền); người khác vừa hoàn tác thì báo tải lại đơn. Chỉ sổ quỹ chung chưa về 0 mà nhiều phòng cùng đóng hôm nay: nút «Mở Folio» |
| Đơn chỉ xem | nút này vẫn bấm được (quyền `UndoCheckOut` / `UndoCancel`, mở Folio thì `Folio/Index`); các nút Folio khác của hộp vẫn ẩn như cũ |

### v5.10 Việc «khai báo lưu trú» (2026-12-29, decisions #188)
| Phần | Làm |
|---|---|
| Tiêu đề | quá hạn: «Quá hạn khai báo lưu trú từ 23:00 27/12»; còn hạn: «Khai báo lưu trú trước 23:00 28/12»; chưa rõ hạn (không rõ quốc tịch): «Chưa khai báo lưu trú». Mốc khác năm của ngày hệ thống thì ghi đủ năm (mọi loại việc) |
| Dòng dưới | «P.201, P.203 · 2 khách»; có khách chưa có hồ sơ thì thêm «bấm «Làm mới dữ liệu» trước» (đúng tên nút của màn Khai báo; màn đó chưa hiện khách này nên phải chỉ đường). Không họ tên, không số giấy tờ |
| Nhóm | «Nên làm»: Đóng ngày chỉ cảnh báo, không chặn. Phòng đang ở chưa nhập khách chỉ nêu ở «Đang ở nhưng chưa nhập khách» |
| Nút «Khai báo» | mở màn Khai báo lưu trú ở tab mới, ô tìm điền sẵn mã đơn; đơn chỉ xem vẫn bấm được (quyền `Declaration/Index`) |
| Quay về tab của đơn | nhãn tự đọc lại, giữ chữ cũ tới khi có kết quả; đọc lỗi thì giữ nguyên |

### v5.11 Việc «tiền thu chưa khớp theo phòng» (2026-12-30, decisions #192)
| Phần | Làm |
|---|---|
| Khi nào | phòng quá hạn / đến hạn trả, mọi bill của Folio nó đã về 0 mà tiền tính cho phòng còn thiếu hoặc thừa: Check-out vẫn chặn. Còn bill khác 0 thì nêu việc thu / hoàn trước |
| Chữ | «Phòng phải trả, tiền thu chưa khớp» · «P.201 thiếu 500.000, P.202 thừa 100.000 · chia lại khoản đã thu giữa các phòng»; dòng riêng ngay dưới việc trả phòng, nhóm «Phải xong» |
| Nút «Mở Folio» | mở Folio chứa phần lệch (thường là sổ quỹ chung), quyền `Folio/Index`; đơn chỉ xem vẫn bấm được |

Ảnh bản mẫu: `.local/ui-snap/20261229-khaibao-busy`, `20261229-khaibao-late` (ngoài git).

---

## v4 — Phụ phí đến sớm / về muộn thu tại chỗ (bản mẫu 2026-12-13 — DEV ĐÃ CHỐT và ĐÃ ÁP vào màn thật cùng ngày)

### v4.1 Yêu cầu của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | «Phụ phí đến sớm và về muộn xử lý UI UX sao cho dễ hiểu dễ sử dụng nhất» | 2026-12-13, vòng 0 | đạt (đã áp) |
| 2 | Vẽ bản mẫu hộp Trả phòng và Nhận phòng theo đề xuất «thấy tiền và thu ngay tại chỗ» | 2026-12-13 («ok, vẽ…») | đạt |
| 3 | Đưa vào hộp Check-in và Check-out thật | 2026-12-13 («ok chốt…») | đạt — xem v4.7 |
| 4 | Khách sạn chưa khai dịch vụ phụ phí ⇒ ẩn khối; giữ luật «đã ghi phí thì khoá giờ trả» (R-06-07-6) | 2026-12-13 («ok làm, theo hai mặc định») | đạt |
| 5 | «ok, đổi đi, phí đến sớm không khoá giờ trả» — thay một phần dòng 4: chỉ tiền giờ / phụ phí VỀ MUỘN mới khoá giờ trả | 2026-12-13 | đã làm ở máy chủ, chờ khởi động lại API (#165) |

### v4.2 Người dùng và việc chính
Lễ tân tại quầy, khách đang đứng chờ. Việc: biết khách có phải trả thêm không, bao nhiêu, thu hay không — ngay trong hộp đang mở. Lỗi hay gặp: quên thu vì phải sang Folio → menu → bảng xem trước.

### v4.3 Sơ đồ khối (thứ tự đọc = thứ tự Tab)
- **Check-out** (`dialog-lg`, giữ nguyên khung hộp thật): đầu hộp (dải ngữ cảnh) → hai cột `.g-sidebar`: trái = tiền; phải = thẻ «Rời phòng»: ô giờ → câu so giờ chuẩn → **khối phụ phí** (MỚI) → lý do rút ngày trả (chỉ khi rời sớm).
- **Câu so giờ** ngắn, một dòng ở cột hẹp: «Muộn 2 giờ 20 phút (chuẩn 12:00)»; chỉ tô cảnh báo khi có phát sinh tiền.
- **Khối phụ phí** (`parts/surcharge-block`, một `.g-note` của lõi): tên khoản + số tiền cùng hàng → cách tính một câu → nút «Ghi vào bill» (**nút viền** — trong hộp chỉ nút chân là nút đặc). Ghi xong: tông xanh «Đã ghi vào bill trang 1» + «Giờ trả đã khoá. Muốn đổi thì huỷ khoản phí ở Folio.», bảng bill hiện số dư, nút Check-out khoá tới khi thu tiền (luật hiện có). Phải ghi bằng chữ vì theme lõi vẽ ô khoá giống ô đang mở (`theme/styles/_custom.scss`, chỉ đổi con trỏ).
- **Check-in** (`dialog-md`): thẻ «Giờ nhận phòng» thêm một dòng «sẽ hỏi ngay sau khi Check-in». Sau khi Check-in xong mở **hộp nhỏ** (`dialog-sm`): câu đến sớm → khối phụ phí (không nút) → chân hộp «Để sau» · «Ghi vào bill».
- Lý do tách hai bước ở Check-in: phụ phí đến sớm chỉ ghi được cho phòng đã Check-in (F-08-06 R-08-06-7), xem trước cũng chỉ có sau đó.
- Ví dụ doc-v3 của khối phụ phí: `cards/cards-note`.

### v4.4 SRS ↔ bản mẫu ↔ màn thật (chỉ chỗ KHÁC)
| Điểm | SRS / đặc tả | Màn thật | Bản mẫu | Loại |
|---|---|---|---|---|
| Số tiền phụ phí ở hộp Check-in / Check-out | F-06-05, F-06-07: chỉ cảnh báo | chỉ câu nhắc «ghi ở Folio» | hiện số tiền + nút ghi | LỆCH — dev duyệt hướng 2026-12-13 |
| Mã `EAL_IN`, `EAL_OUT` trong câu nhắc | — | có hiện | bỏ | khớp luật «không hiện mã kỹ thuật» |
| Trong phút ân hạn | R-08-06-7/8: không tính | vẫn nhắc phụ phí | «trong N phút ân hạn, không tính phụ phí» | khớp SRS |
| Rời trước ngày trả dự kiến | phút muộn tính theo ngày trả dự kiến ⇒ không phát sinh (`FolioRules.LateMinutes`) | câu so giờ vẫn là «muộn» | thêm «rời trước ngày trả nên không tính phụ phí», không tô cảnh báo | khớp mã BE |
| Tên khoản | nhiều tên | «phụ thu nhận sớm», «Phí Check-in sớm»… | «Phụ phí đến sớm / về muộn» | LỆCH — chờ dev (menu Folio, tab khai giá chưa đổi) |
| Cảnh báo «chưa có phụ phí về muộn» ở hộp «Cần lưu ý» | R-06-07-14 | có | không vẽ (khối phụ phí thay) | ĐÃ XỬ: máy chủ trả riêng câu cảnh báo (`lateFeeWarning`), hộp bỏ dòng đó khi đang hiện khối (R-06-07-48) |
| Bước xác nhận Check-out khi chưa ghi phí | SRS im lặng | — | thêm câu «Chưa ghi phụ phí về muộn N» | MỚI — đã áp theo bản mẫu đã chốt |
| Không vẽ lại | | khung xương / lỗi của cả hộp, công tắc 0 đêm, khách VIP, hộp chặn | — | giữ nguyên |

### v4.5 Lệch luật lõi — CHỜ DEV DUYỆT
Không có.

### v4.6 Điểm đã quyết (dev chốt theo cột «Đề xuất mặc định»)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-v4-1 | Check-in: hỏi thu ở hộp nhỏ sau khi nhận phòng | Gộp vào hộp Check-in bằng một công tắc «Thu phụ phí»: cần máy chủ trả số tiền trước khi nhận (sửa BE) |
| UI-v4-2 | Nút «Để sau» (không ghi gì; ghi sau trong ngày ở Folio) | «Không thu» + lưu lý do: cần bảng / trường mới |
| UI-v4-3 | Ghi vào Folio của phòng, trang 1, không hỏi | Cho chọn trang như hộp «Tính tiền phòng» |

### v4.7 ĐÃ ÁP (2026-12-13)
| Tệp (`features/main/reservation`) | Thay đổi |
|---|---|
| `surcharge/surcharge-block.*` | khối hiển thị, chuyển từ bản mẫu; bản mẫu trỏ lại đây |
| `surcharge/surcharge.util.ts`, `surcharge/early-fee-dialog.*` | đọc xem trước / dựng lệnh ghi một dòng trang 1; hộp nhỏ hỏi thu sau Check-in |
| `check-out/*` | khối phụ phí dưới ô giờ (xem trước `EAL_OUT` theo giờ đang chọn), «Ghi vào bill», câu nhắc «chưa ghi» ở bước xác nhận |
| `check-in/*` | câu so giờ mới, dòng báo trước; sau Check-in xem trước `EAL_IN` rồi mở hộp nhỏ |
| BE | kiểm trước Check-in trả thêm `minutesBlock`; Check-out thêm `minutesBlock`, `lateFeeWarning`; giờ chuẩn lấy của phòng trước, khách sạn sau |

Khác bản mẫu: chưa khai dịch vụ phụ phí ⇒ KHÔNG hiện khối (bản mẫu từng hiện hộp báo). Hộp nhỏ đọc lại số hỏng ⇒ khối lỗi có «Thử lại», khoá nút ghi.

**Đã chạy trên màn thật (2026-12-13, đơn thử BK-2026-00009 đã huỷ; ảnh `.local/ui-ops/20261213-phu-phi-that/`, ngoài git):** cảnh báo thiếu mốc giá sau Check-in · hộp hỏi thu 200.000 · «Để sau» không ghi · khối về muộn 150.000, ghi, khoá giờ trả · huỷ ở Folio thì mở khoá · trong ân hạn · quá mốc cao nhất; không lỗi console. Sửa sau khi thử: phòng rời trước ngày trả thì ẩn luôn cảnh báo «chưa có phụ phí về muộn» (trái với câu dưới ô giờ). Còn chờ dev: thu phí đến sớm làm khoá giờ trả (backlog B97). Chưa thử: hộp nhỏ khi ghi lỗi / số tiền vừa đổi.

### v4.8 Bản mẫu (module sample)
- **Mở xem:** `/manage/<vai trò>/sample/early-late-fee` (chạy ngoài production; chọn ca bằng nút, hoặc `?state=<ca>&box=checkout|checkin|after` — `after` là hộp nhỏ sau Check-in, ca `early` / `posterror`).
- Ca `noconfig` nay không vẽ khối (theo quyết định ẩn). Ca Check-out: `late` `posted` `grace` `ontime` `overmax` `noprice` `noconfig` `norole` `loading` `error` `early`. Ca Check-in: `early` `posterror` `grace` `ontime` `noprice` `noconfig` `norole`.
- Số tiền, mốc giá, ân hạn 10 phút là GIẢ, chỉ để bấm thử; màn thật lấy số máy chủ tính.
- Đã kiểm: `ngc --noEmit` 0 lỗi, `fe-layout-lint` 0 lỗi, `check:i18n` đạt. `ui-snap` (dev cho phép 2026-12-13): mã 0, 0 vấn đề; đã xem ảnh 1366 (các ca về muộn, đã ghi, trong ân hạn, đúng giờ, vượt mốc, chưa khai giá, chưa cấu hình, không quyền, đang tính, lỗi, rời sớm; hộp Check-in đến sớm và hộp nhỏ sau Check-in) và 1920 (ca đã ghi). Ảnh ở `0.Core/.local/ui-snap/20261213-1150 · 1158 · 1202 · 1205` (ngoài git).
- **Chưa kiểm:** bấm «Ghi vào bill» / hộp xác nhận / báo lỗi ô lý do (công cụ không bấm nút ghi), thứ tự Tab.

---

## v3-Đ3 — Đợt 3: khách trong phòng và sửa đơn (bản mẫu 2026-12-09 — DEV ĐÃ CHỐT cùng ngày, ĐÃ ÁP vào màn thật, decisions #124)

> Dev xem bản mẫu và nói «chốt theo mặc định, ghép thực tế đi» (2026-12-09) ⇒ **đã áp vào màn thật** (chỉ FE; không đổi máy chủ, quyền, lệnh ghi). Bản mẫu (dữ liệu giả) từng ở `features/sample` — ĐÃ XOÁ 2026-12-09 (#127). Nội dung theo màn thật + bảng UI của F-06-04 / 09 / 13 (không rà lại từng dòng R-…); hình thức theo «ngôn ngữ hộp chung» đã chốt ở đợt 2. Cỡ hộp giữ nguyên như màn thật. Ảnh màn thật TRƯỚC khi áp: `.local/ui-snap/300-d3-that-*`; SAU khi áp: `123-*` (Đ3.5).

**Mở xem:** `/manage/QUAN_TRI-2038/sample/reservation?view=<view>&state=<ca>` (`&bar=0` ẩn thanh dev). Hoặc mở `?view=detail` rồi bấm «Sửa đơn», «Thêm phòng», menu ⋮ đầu hộp (Đổi đối tác, Nhập khách), bảng phòng bên phải (Sửa phòng, Đổi loại phòng, Khách cũ, Khách mới, ⋮ trên thẻ khách).

| Màn (cỡ) | `view` | Ca `state` |
|---|---|---|
| Sửa đơn (xl) | `edit` | default · doan · tam-giu · co-ho-so · gan-ho-so · canh-bao · bat-buoc · loi-may-chu · chi-xem · loading · error |
| Thêm phòng (lg) | `add-room` | default · moi · het-phong · thieu-gia · gia-tay · vuot-suc-chua · theo-gio · bat-buoc · loi-may-chu · loading · error |
| Sửa phòng (lg) + popup Rút ngày trả (md) | `edit-room` | default · keo-dai · rut-ngay · popup-rut · da-ghi-tien · trung-lich · dat-truoc · loi-may-chu · loading · error |
| Đổi đối tác (md) | `change-partner` | default · da-chon · cung-nhom · bat-buoc · khoa-nhom · chan · loading · error |
| Đổi loại phòng (md) | `change-room-type` | default · giu-gia · tinh-lai · thieu-gia · bat-buoc · chan · loading · error |
| Khách cũ (md) | `guest-pick` | default · dat-truoc · bat-buoc · loi-may-chu |
| Khách mới (lg) | `guest-new` | default · dien-san · co-ho-so · trung · trung-chac · bat-buoc · loi-may-chu |
| Sửa giờ (lg) · Gỡ khách (md) | `guest-time` · `guest-remove` | default · loi-gio / khach-cuoi · loi-may-chu |
| Nhập khách từ tệp (2xl) | `import-guests` | default · loi-tep · xem-truoc · xem-truoc-trung-tep · xem-truoc-het-loi · ket-qua · ket-qua-loi · loading · error |

**Danh sách khách (GuestList): không vẽ lại** — chính là các thẻ khách ở bảng phòng, đã chốt và áp (#121; xem `?view=detail&state=khach-canh-bao`). `screens.yaml` còn khai cột điện thoại mà thẻ khách không hiện.

### Đ3.1 Sơ đồ khối (thứ tự đọc = thứ tự Tab; trái trước phải)

```
SỬA ĐƠN       dải: Trạng thái | Hình thức thuê | Lưu trú | [Quá hạn giữ phòng]
              trái: thẻ Đối tác và nguồn đặt (Nhóm, Đối tác khoá | Nguồn, Mã trực tuyến)
                    thẻ Tùy chọn thêm (bữa sáng, chuyển Folio Main | Khách đoàn, Tên đặt phòng) · [đơn tạm giữ: hàng riêng Đang tạm giữ, Giữ đến, Xác nhận] · [màu đoàn]
                    thẻ Ghi chú
              phải: thẻ Người đặt (Khách có hồ sơ) Họ tên* · Điện thoại · Email · Thanh toán*
              chân: Đóng · Lưu · Lưu & đóng
THÊM PHÒNG    dải: Hình thức thuê | Nhóm đối tác | Bữa sáng của đơn
              thẻ Thời gian lưu trú (n đêm): Ngày nhận* Giờ* Ngày trả* Giờ*
              thẻ Chọn phòng: Loại phòng* | còn n/m  ·  dòng giá + Nhập giá tay
              thẻ Khách: Người lớn, Trẻ em, Em bé, Bữa sáng · Ghi chú
SỬA PHÒNG     dải: Phòng | Hình thức thuê | Vào thực | Nhóm đối tác
              thẻ Thời gian lưu trú -> thẻ Khách -> thẻ Ảnh hưởng khi lưu
              rút ngày ⇒ popup: dải Ngày trả cũ -> mới | Đêm bị bỏ · câu hậu quả · Lý do* · Huỷ · [đỏ] Rút ngày trả
ĐỔI ĐỐI TÁC   dải: Đối tác hiện tại | Lưu trú
ĐỔI LOẠI      dải: Phòng | Lưu trú
              câu hậu quả -> một thẻ: ô đích* (+ Cách tính giá) · Ảnh hưởng khi lưu · Lý do*
KHÁCH CŨ      dải: Phòng | Giờ vào  ->  thẻ Khách*  ->  Đóng · Khách mới · Thêm vào phòng
KHÁCH MỚI     dải như trên  ->  thẻ Khách (Họ tên*, Giới tính* | Quốc tịch*, Số, Loại giấy tờ | Ngày sinh, Điện thoại, Email)
              thẻ Thông tin thêm (Địa chỉ, Hạng · Ghi chú · đồng ý nhận thông báo)
SỬA GIỜ       dải: Khách | Phòng | Vào thực | Trả dự kiến  ->  thẻ Lưu trú: Ngày vào* Giờ vào* Ngày rời Giờ rời
GỠ KHÁCH      dải 2x2 như trên  ->  câu hậu quả  ->  Ngày rời* Giờ rời*  ->  Huỷ · [đỏ] Gỡ khỏi phòng
NHẬP KHÁCH    dải: Mã đặt phòng + người đặt | Phòng nhận khách
              1 Chọn tệp > 2 Xem trước > 3 Kết quả
              B2: tệp + chip đếm -> Khi trùng hồ sơ* -> bảng   ·   B3: chip kết quả -> bảng
```

### Đ3.2 Chỗ KHÁC màn thật / SRS (hoặc KHÔNG VẼ)

Cột cuối = màn thật TRƯỚC khi áp (#124). Phần phát sinh lúc áp ở hai bảng ngay dưới.

| Màn | Chỗ khác | Bản mẫu | Màn thật CŨ (trước #124) |
|---|---|---|---|
| Mọi hộp | khung chung | badge «Ngày HT»; ngữ cảnh thành dải ô ở đầu hộp (component dải của màn thật); nhóm ô thành thẻ | câu / bảng ngữ cảnh trong thân hộp |
| Khách | tiêu đề | ngắn («Thêm khách mới», «Sửa giờ khách»…); tên phòng / khách ở dải | tiêu đề kèm tên phòng, tên khách |
| Khách mới | «Điền sẵn từ người đặt»; Ghi chú | chữ ở đầu thẻ; ô 1 dòng | dòng riêng; 2 dòng |
| Sửa giờ · Gỡ khách | dải | thêm ô «Khách» kèm số giấy tờ; chưa vào thực ghi «—»; ngày dạng dd/MM/yyyy | «Trả dự kiến» đang hiện thô `2026-12-05 12:00` (lỗi sẵn) |
| Sửa giờ | bố cục | thẻ «Lưu trú» 4 cột | hai cặp ngày–giờ có mũi tên |
| Sửa đơn | bố cục | bỏ số 1/2/3; Nhóm đối tác + Đối tác (khoá) nằm trong thẻ đầu; «Tên đặt phòng» dưới «Khách đoàn», luôn hiện; Ghi chú thẻ riêng; hồ sơ khách liên kết ở đầu thẻ Người đặt; quá hạn giữ thành một ô cảnh báo ở dải | đối tác ở dải; tên đặt phòng ở khối người đặt |
| Sửa đơn | gợi ý màu đoàn kiểu cũ (`edit.colorLegacy`) | KHÔNG VẼ — giữ khi áp | có |
| Thêm / Sửa phòng | bố cục | «Thời gian» đổi thành «Thời gian lưu trú», 4 cột, số đêm ở đầu thẻ; Loại phòng + tồn + giá thành thẻ «Chọn phòng»; ô đếm khách có nhãn | khác |
| Thêm phòng | ô «Phòng» xếp ngay (UI-06-04-7) | không có | không có (#93) |
| Rút ngày trả | nội dung | tiêu đề ngắn; bảng 3 dòng thành 2 ô dải; liệt kê tối đa 3 đêm | bảng |
| Đổi đối tác / loại | nội dung | tiêu đề ngắn; bảng đối tượng lên dải; câu «Số liệu ước tính…» thành ⓘ; Lý do 2 dòng; chữ ghi chú nhỏ hơn | mã đơn / phòng ở tiêu đề; 3 dòng |
| Nhập khách | ngữ cảnh | dải (thêm tên người đặt) | một câu |
| Nhập khách | «Khi trùng hồ sơ» | TRÊN bảng, câu giải thích hiện thành chữ | dưới bảng (UI-06-13-3) |
| Nhập khách | mã kỹ thuật sau câu lý do (cả bước Xem trước và Kết quả) | ẩn, như đã chốt cho thao tác lô ở Đ2.2 | hiện; áp phải sửa bảng kết quả DÙNG CHUNG `batch/reservation-batch-result` |
| Nhập khách | nút «Chọn hồ sơ» ở dòng Chờ quyết định, «Tệp giữ tạm tới…», tiến độ «Lô k/m» (UI-06-13-5, -8, -9) | KHÔNG VẼ | chưa có |

**Khi áp (#124) làm KHÁC bản mẫu** — mỗi dòng một lý do:

| Màn | Màn thật đã áp | Bản mẫu | Vì sao |
|---|---|---|---|
| Sửa giờ · Gỡ khách | ô «Phòng» giữ dòng phụ «trạng thái · n khách / đang ở n khách» | chỉ trạng thái | số khách là thông tin màn cũ đang có |
| Rút ngày trả | dòng phụ ô «Ngày trả» có GIỜ cũ -> mới, rồi phòng | chỉ phòng | rút trong cùng ngày / đổi giờ vẫn phải thấy |
| Sửa đơn | Nhóm đối tác / Đối tác là form RIÊNG đã khoá (`partnerForm`) | ô khoá của form mẫu | không để hai trường chỉ đọc lọt vào lệnh sửa đơn |
| Đổi đối tác / nhóm / loại | thẻ dùng `pms-cards-dense` (đệm trên 12px) | `pms-cards-dense--side` (8px) + `g-pt-2` riêng hàng Nhóm đối tác | luật lõi UL21 cấm đệm trên hàng ô; 8px thì nhãn ô đầu chạm viền thẻ (thấy trên ảnh) |
| Nhập khách | câu «Bắt buộc chọn…» là `.g-field__note` của ô | chữ phụ tự viết | cổng UI-10 |

**Thông tin BỎ hoặc ĐỔI CHỖ so với màn thật cũ** (ngoài các dòng ở bảng trên):

| Màn | Màn cũ | Màn mới |
|---|---|---|
| Mọi hộp vệ tinh | pill trạng thái phòng có màu + icon; icon trước mỗi mẩu ngữ cảnh | chữ thường trong ô dải (không màu); ô Phòng ghi «P.x · Loại» / «Chưa xếp · Loại» |
| Khách (4 hộp) | tên phòng, tên khách ở tiêu đề; «Giờ vào dd/MM HH:mm» | ô «Phòng» / «Khách» ở dải; giờ dạng dd/MM/yyyy HH:mm; nút gỡ đổi icon `person_remove` |
| Sửa đơn | dải: trạng thái · lưu trú dd/MM · đối tác; nhãn «Chỉ xem»; số bước 1/2/3 | lưu trú dd/MM/yyyy; «Chỉ xem» là dòng phụ ô Trạng thái; đối tác xuống thẻ đầu; thêm ô Hình thức thuê; bỏ số bước |
| Sửa đơn | hồ sơ đang gắn: câu «Đã gắn hồ sơ khách: …» + nút chữ «Bỏ gắn hồ sơ»; gợi ý: dòng «Có hồ sơ khách trùng:» + các nút ngay trong khối | pill chỉ TÊN (câu đủ trong tooltip) + nút icon; gợi ý là nút «Khách có hồ sơ (n)» mở bảng nổi (như Tạo đơn); «Xác nhận đặt phòng» cỡ nhỏ viền |
| Thêm / Sửa phòng | chip «n đêm ->» giữa hai cặp ngày giờ | huy hiệu số đêm cạnh tên thẻ |
| Rút ngày trả | bảng Phòng / Ngày trả / Đêm bị bỏ; tới 10 đêm | hai ô dải; phòng xuống dòng phụ; tối đa 3 đêm rồi «+n» (số đêm đủ vẫn ở câu hậu quả) |
| Đổi đối tác / nhóm / loại | bảng đối tượng ba dòng (có «Loại hiện tại», «Nhóm hiện tại»); dòng «Số liệu ước tính…» trong khối ảnh hưởng | loại hiện tại nằm ở ô «Phòng»; nhóm là dòng phụ ô «Đối tác hiện tại»; mã đơn xuống dòng phụ; câu ước tính trong ⓘ |
| Nhập khách | câu ngữ cảnh (đơn, số phòng, giới hạn) trong thân | dải đầu hộp; giới hạn tệp vẫn ở gợi ý vùng thả; mở lại một lô cũ không biết số phòng ⇒ không vẽ ô «Phòng nhận khách»; bấm «Nhập» khi chưa chọn cách xử lý ⇒ lõi chỉ đúng ô |
| Bảng kết quả lô (Nhập khách, thao tác lô, tự xếp phòng — dùng chung) | mã sau câu ở cột «Chi tiết» | ẩn ở CẢ BA nơi; chỉ hiện khi dòng không có chữ nào (mở lại lô từ Lịch sử: câu không được lưu nên vẫn hiện mã); «Sao chép danh sách lỗi» VẪN kèm mã |
| Khách mới, bước hồ sơ trùng | dòng «Điền sẵn từ người đặt» vẫn còn ở bước này | chữ nằm ở đầu thẻ Khách nên bước hồ sơ trùng không hiện — chấp nhận |

### Đ3.3 Không được mất khi áp

Cách áp như v3.8: chỉ chuyển bố cục / lớp vào template thật, KHÔNG chép đè; TS của mẫu là giả. Tệp ghép: `main/reservation/{guest,edit,room,sensitive,import-guests}`.

| Màn | Giữ nguyên |
|---|---|
| Mọi hộp | `LoadGate` / khung xương; khoá nút khi đang xử lý hoặc nạp lỗi; khách sạn đã đổi; quyền; mã lỗi máy chủ; lỗi trên ô theo lõi (hộp khách đang dùng `g-errors-inline` — giữ) |
| Khách | `ct-select-for-api` tìm khách + gợi ý của ô (mẫu dùng danh sách tĩnh); tooltip đồng ý đổi theo dữ liệu (`consentMissing`); ẩn / giãn ô hạng khách; `[idType]` của số giấy tờ; chặn ngày sinh; tự chọn loại giấy tờ; tìm trùng có trễ; ghi chú không đủ quyền; cảnh báo trùng |
| Sửa đơn | `ct-select-for-storage` giữ mục đã ngừng; nạp lại theo `topNote` |
| Thêm / Sửa phòng | ngày nhỏ nhất; tooltip quyền rút ngày; gợi ý giờ chuẩn; tính giá và ảnh hưởng thật (spinner, làm mờ, thiếu giá, chỉ đổi giờ); hộp nhập giá tay (nút ở mẫu không mở) |
| Đổi đối tác / loại | ô đối tác `ct-select-for-api` khoá tới khi có nhóm; loại hiện tại hiện nhưng khoá (mẫu lọc bỏ); khung xương khi tính trước |
| Nhập khách | kéo thả; kiểm tệp; phân trang 100 dòng; nút «Xem trước», «Chạy tiếp»; ghi chú đang chạy nơi khác / ngày đã chuyển; `holdContent`; nhãn «chưa xử lý» |

Khoá i18n mới (thêm khi vẽ mẫu): `reservation.guest.titleShort.{pick,new,time,remove}`, `edit.hint.partnerLocked`, `ctx.breakfastLabel`, `shorten.titleShort`, `sensitive.titleShort.{partner,roomType}`, `sensitive.currentPartner`, `importGuests.{roomsLabel,roomsValue,roomsSub}`.
Khi áp đã bỏ 14 khoá mồ côi (vi + en): `reservation.guest.title`, `ctx.{partnerGroup,partner,breakfast,room}`, `sensitive.title.{partner,roomType}`, `sensitive.{currentGroup,currentType}`, `shorten.{title,room}`, `roomForm.timeGroup`, `importGuests.context`, `edit.step`.

Đề nghị cho lõi (đã đi vòng, không chặn): `ct-field type="radio"` chưa vẽ ⓘ chú thích và dấu * (đang dùng chữ phụ); câu lỗi dài của `g-errors-inline` không đẩy hàng dưới (đang chừa thêm khoảng).

### Đ3.4 Câu hỏi cho dev

| Mã | Câu hỏi | Mặc định ĐÃ ÁP trên mẫu | Trạng thái |
|---|---|---|---|
| Đ3-1 | Ở «Sửa đơn», cho Nhóm đối tác và Đối tác hiện ngay trong thẻ đầu (khoá, muốn đổi thì dùng «Đổi đối tác») giống hộp Tạo đơn? | có | DEV: có (2026-12-09) — đã áp |
| Đ3-2 | Cho «Tên đặt phòng» xuống dưới công tắc «Khách đoàn», thay vì ở khối Người đặt? | có | DEV: có (2026-12-09) — đã áp |
| Đ3-A | «Khi trùng hồ sơ» của Nhập khách đứng TRÊN bảng (khác UI-06-13-3)? | trên | DEV: theo mặc định — đã áp |
| Đ3-B | Ẩn mã kỹ thuật sau câu lý do ở Nhập khách (xem trước + kết quả)? Bảng kết quả dùng chung với thao tác lô nên cả hai cùng đổi | ẩn | DEV: theo mặc định — đã áp ở cả bảng dùng chung (Nhập khách, thao tác lô, tự xếp phòng) |
| Đ3-D | Làm UI-06-13-5 / -8 / -9 (màn thật chưa có)? | không | DEV: theo mặc định — KHÔNG làm ở đợt này |

### Đ3.5 Ảnh và kiểm

Ảnh trong `.local/ui-snap/`, tên `…-view-<view>-1366-focus.jpg` (khung 1366×768 thật):

| Thư mục | Ảnh |
|---|---|
| `300-d3-cuoi-1` | edit · add-room · edit-room (kéo dài) · change-pa(rtner) |
| `300-d3-cuoi-2` | guest-pick · guest-new (điền sẵn) · guest-time · guest-remove · import (xem trước) |
| `300-d3-cuoi-3` | change-ro(om-type) · popup Rút ngày trả · guest-new (bắt buộc) |
| `300-d3-cuoi-4` | import (kết quả có lỗi) |
| `302-d3-tam-giu` | edit (tạm giữ) — sau khi tách hàng tạm giữ |
| `300-d3-mau-ca` | các ca: đang tải · lỗi máy chủ · bắt buộc · có hồ sơ |
| `300-d3-1920` | Sửa đơn · Nhập khách · Khách mới ở 1920 |
| `300-d3-click-1…8` | bấm từ Chi tiết đơn: Sửa đơn, Khách cũ → Khách mới, Thêm phòng, Sửa phòng, Đổi đối tác, Đổi loại phòng (chọn P.205), Nhập khách, Sửa giờ |

**Cổng (sau sửa cuối):** `npx ngc -p tsconfig.app.json --noEmit` thoát 0 · `node scripts/check-ui-rules.mjs` 0 vi phạm · `check-i18n`, `check-controls`, `check-cells`, `check-architecture`, `check-module-parity` thoát 0 · `fe-layout-lint` trên `features/sample` 0 lỗi, 1 cảnh báo UL13 (tab Lịch sử, như v3.5). ESLint không chạy (dự án chưa cài). ui-snap: 0 lỗi console / mạng.

**Chưa kiểm:** thứ tự Tab và báo lỗi khi bấm nút chính; «Gỡ khách» chưa bấm thử từ Chi tiết đơn (đã nối; công cụ chụp từ chối bấm nút có chữ «Xóa»); không chụp hết mọi ca; «Sửa phòng» ca đặt trước (trùng lịch + quá sức chứa) phải cuộn ở 768, khối ảnh hưởng khuất một phần.

**SAU KHI ÁP (#124, 2026-12-09, màn thật 1366×768, đơn dev BK-2026-00005):** ảnh `123-{sua-don,them-phong,sua-phong,doi-doi-tac,doi-loai,khach-cu,khach-moi,sua-gio,nhap-khach}` — ô bắt buộc và nút chính đều thấy, dải không cắt chữ, «Trả dự kiến» ra «05/12/2026 12:00». Riêng ảnh `doi-doi-tac` chụp TRƯỚC khi đổi đệm thẻ (hai lần chụp lại trang không mở được; đệm mới đã thấy trên `doi-loai`). Test canh: `FE/scripts/tests/reservation-dot3.test.mjs`.
**CHƯA xem trên dữ liệu thật:** Gỡ khách (công cụ chụp không bấm mục «Xóa khỏi phòng»); popup Rút ngày trả (phải bấm Lưu); Nhập khách bước Xem trước / Kết quả (phải tải tệp); các ca đang ở / vào thực, tạm giữ, chỉ xem, hồ sơ đã gắn, khách đoàn, thuê giờ, đang nạp / nạp lỗi, bị chặn.

---

## v3-Đ2 — Đợt 2: 9 màn vận hành phòng (bản mẫu 2026-12-09, DEV ĐÃ CHỐT cùng ngày)

> Chỉ vẽ BẢN MẪU (dữ liệu giả); màn thật chưa đổi. Nội dung theo SRS `04_F03, F05–F08, F10–F12, F14, F15`; hình thức theo màn thật đang chạy (#92, #101, #102) và «ngôn ngữ hộp chung» v3.6. Cỡ hộp giữ nguyên như màn thật. Thiết kế dựa trên mã màn thật + ảnh chụp bản mẫu; KHÔNG chụp lại màn thật ở đợt này.

**Mở xem:** `/manage/QUAN_TRI-2038/sample/reservation?view=<view>&state=<ca>` (thanh dưới màn đổi màn / ca; `bar=0` để ẩn). Hoặc mở `?view=detail` rồi bấm nút ở bảng phòng, menu ⋮, «Thao tác lô» ở chân lưới, «Xem kết quả lô» ở tab Lịch sử.

| Màn (cỡ) | `view` | Ca `state` |
|---|---|---|
| Xếp phòng (md) | `assign` | default · doi · vuot-ton · het-phong · loi-may-chu · loading · error |
| Check-in (md) | `check-in` | default · canh-bao · dong-khach · thieu-giay-to · tam-giu · loading · error |
| Check-out (lg) | `check-out` | default · con-no · roi-som · khong-quyen · trong-ngay · theo-gio · chan · loading · error |
| Đổi phòng (lg) | `move` | default · cung-loai · khac-loai · het-phong · loi-may-chu · loading · error |
| Huỷ / Không đến (lg) | `cancel` | default · co-coc · da-ghi-phi · khong-den · khong-den-som · tam-giu · chua-cau-hinh-phi · loading · error |
| Hoàn tác, 3 loại (md) | `undo` | default (Check-in) · check-out · huy · khong-den · canh-bao · chan · loading · error |
| Thao tác lô (xl) | `batch` | default · check-out · doi-ngay-tra · huy · them-phong · dong-phong · xem-truoc · xem-truoc-huy · ket-qua · ket-qua-loi · dung-do-doi-ngay · loading · error |
| Nhật ký lô (tab Lịch sử) | `batch-log` | default (lọc Hàng loạt) · tat-ca |
| Xếp phòng tự động (xl) | `auto-assign` | default · du-phong · trung-phong · dong-phong · het-phong · ket-qua · loading · error |

### Đ2.1 Sơ đồ khối (thứ tự đọc = thứ tự Tab, trên xuống; trái trước phải)

```
KHUNG CHUNG   [icon  Việc + đối tượng  (Ngày HT)                      x]
              [Dải ngữ cảnh một hàng]
              [thông báo chặn / cảnh báo]  ->  [thẻ nhập / thẻ số liệu]
              [                                   Đóng · NÚT CHÍNH (động từ)]

XẾP PHÒNG     dải: Phòng + mã đơn + khách | Lưu trú
              thẻ Phòng trống (còn n phòng · tồn · làm mới): Phòng mới*
CHECK-IN      dải: Phòng | Lưu trú
              [VIP] [Cần lưu ý (n)]
              thẻ Giờ nhận phòng: Giờ nhận thực tế* + sớm / muộn
              thẻ Khách trong phòng: bảng Họ tên | Giấy tờ | Nhận thông báo
CHECK-OUT     dải: Phòng | Check-in lúc | Ngày trả dự kiến | Còn phải xử lý
              [rời sớm: bỏ n đêm]
              trái: thẻ Thanh toán của phòng (tiền phòng · đủ điều kiện? · bill) , Vướng (n)
              phải: thẻ Rời phòng: Giờ trả* · [Ra trong ngày] · [Lý do rút ngày trả]
ĐỔI PHÒNG     dải: Phòng | Lưu trú | Khách
              thẻ Phòng mới: Phòng mới* | Cách tính giá (khi khác loại) · [chưa sạch] · Lý do*
HUỶ/KHÔNG ĐẾN dải: Phòng | Lưu trú | Đã cọc | Số dư Folio
              câu hậu quả -> 3 bước (Ghi phí > Thu / hoàn ở Folio > Bill về 0)
              thẻ Tiền của phòng (huỷ được? · bill · Mở Folio) -> thẻ Phí huỷ -> Lý do
HOÀN TÁC      dải 2x2: Phòng | Trạng thái trước -> sau  /  mốc + hạn | Ngày HT
              câu hậu quả [cảnh báo] -> Lý do*          (bị chặn: lý do chặn + Mở Folio)
THAO TÁC LÔ   đầu: 1 Tham số > 2 Xem trước > 3 Kết quả | Đã chọn n / tối đa
              B1: thẻ tham số / lý do -> thẻ Phòng đã chọn (Thêm phòng: ô nhập dòng + bảng dòng)
              B2: đếm Hợp lệ · Cảnh báo · Chặn · Bỏ qua -> [xác nhận cảnh báo] -> Phí chung + Lý do -> bảng
              B3: kết quả lô (đúng khối màn thật)
NHẬT KÝ LÔ    tab Lịch sử: lọc loại | Phòng | Nhật ký đầy đủ
              bảng Thời điểm | Phòng | Việc (+ trạng thái lô, n phòng · xong · lỗi) | Người làm | Xem kết quả lô
XẾP TỰ ĐỘNG   dải: Chưa có phòng | Gợi ý được | Thiếu phòng
              thẻ Phòng gợi ý (Chọn tất cả · Gợi ý lại): tick | STT | Loại | Lưu trú | Phòng (sửa) | Ghi chú
```

### Đ2.2 SRS ↔ bản mẫu ↔ màn thật (chỉ chỗ KHÁC hoặc KHÔNG VẼ)

| Màn | Chỗ khác | Bản mẫu | Màn thật đang chạy | Vì sao / kết luận |
|---|---|---|---|---|
| Mọi hộp | thông tin ngữ cảnh | dải một hàng ở đầu hộp, thẻ bo bóng, bảng kiểu Material | bảng viền 4–5 dòng trong thân hộp | hình thức đợt 1; ô bắt buộc lên khung đầu. CHỜ DEV |
| Mọi hộp | Ngày hệ thống | badge cạnh tiêu đề (Hoàn tác: một ô trong dải, vì tiêu đề dài) | không có ở đầu hộp | v3.6. CHỜ DEV |
| Xếp phòng | tiêu đề | «Xếp phòng» — mã đơn nằm ở dải | «Xếp phòng — đơn BK-…» | hộp 480px không đủ một dòng |
| Check-in | câu hậu quả, VIP | một dòng mờ dưới bảng khách; VIP là một dải thông tin đầu hộp | ghi chú xanh | SRS BR-M06-019 đòi hiện VIP |
| Check-out | bố cục | hai cột: tiền \| rời phòng; «Còn phải xử lý» ở dải | một cột | thấy cả hai việc không cuộn |
| Check-out | liên kết «Ghi tiền phòng», giá giờ nhập tay | KHÔNG VẼ (có «Mở Folio») | không có | SRS có; màn thật chưa dựng |
| Check-out | ô «Lý do sửa giờ rời» | KHÔNG VẼ | không vẽ | đã bỏ theo #101 |
| Đổi phòng | chữ trong ô chọn phòng | thêm tên loại phòng | không có loại | biết ngay có khác loại không |
| Đổi phòng | «Khoá phòng cũ» (BR-M06-123) | KHÔNG VẼ | chưa dựng | máy chủ chưa nhận trường này (nợ sẵn) |
| Huỷ / Không đến | bố cục | một cột; Đã cọc, Số dư ở dải; 3 bước nằm ngang | bảng + khối | gọn chiều cao |
| Hoàn tác | màu nút chính | ĐỎ | xanh (#92) | CÂU HỎI Đ2-1 |
| Hoàn tác Check-in / Check-out | dòng «Lưu trú» (ngày nhận, ngày trả) | KHÔNG CÒN (dải đã có mốc Check-in / Check-out); Huỷ / Không đến vẫn có | có | theo bản mẫu đã chốt |
| Huỷ / Không đến | «Số dư Folio» ở dải | số dư RIÊNG Folio phòng, đỏ khi còn chặn; cọc ở quỹ chung xem ở bảng bên dưới | không có ô tổng | khi áp (rà độc lập) |
| Thao tác lô | thứ tự khối | ô tham số / lý do TRÊN bảng | bảng trước | đoàn đông vẫn thấy ô bắt buộc |
| Thao tác lô | cột | lưu trú chỉ ghi ngày; «Số dư» chỉ ở Check-out / Huỷ / Không đến; cảnh báo gộp vào tiêu đề ô xác nhận | đủ giờ; cột Số dư mọi lô | bớt rối |
| Thao tác lô | nút chạy ở bước Xem trước | lô Huỷ màu đỏ, lô Không đến màu nhấn (như hộp một phòng) | xanh | cùng việc cùng màu |
| Thao tác lô | mã lỗi kỹ thuật cạnh câu thông báo (vd `SO_DU_BILL`) | ẩn | hiện | lễ tân không cần mã; câu thông báo đủ nghĩa |
| Thao tác lô | thanh tiến độ đang chạy | KHÔNG VẼ | chưa có | nợ sẵn |
| Nhật ký lô | SRS F-06-11 M4: lưới riêng 8 cột + lọc trạng thái lô | nằm trong tab Lịch sử | nằm trong tab Lịch sử (#92) | CÂU HỎI Đ2-2 |
| Xếp tự động | số tổng | 3 số ở dải đầu hộp | một dòng tóm tắt trong thân hộp | cùng khung chung |

Các trường, nút, cảnh báo, quyền còn lại: KHỚP màn thật.

### Đ2.3 Không được mất khi áp

Cách áp như v3.8: CHỈ chuyển bố cục / lớp vào template thật, KHÔNG chép đè; TS của mẫu là giả. Tệp ghép: `main/reservation/{assign,check-in,check-out,move,cancel,undo,batch,auto-assign}` và `detail/reservation-history-tab`. `app-rsv-op-band` (dải ngữ cảnh) chuyển sang module thật; `rsv-op.base.ts` và `reservation-ops.sample-data.ts` không mang theo.

| Màn | Giữ nguyên |
|---|---|
| Mọi hộp | `LoadGate` (khung xương, không nháy); thông báo khách sạn đã đổi; `RequestId`; khoá nút khi đang xử lý; quyền theo `roleKey`; xử lý mã lỗi máy chủ (`ERR-STATE`, `ERR-DAY`, `ERR-DUP`, `ERR-ROOM`); lỗi trên ô theo cơ chế lõi |
| Xếp phòng | tự nạp lại danh sách khi phòng vừa bị giữ |
| Check-in | hộp xác nhận; mở thẳng khối khách khi bị chặn vì thiếu khách / giấy tờ; đồng ý nhận thông báo |
| Check-out | quyền `ShortenStay`; «Mở Folio» chồng lên rồi quay về tự làm mới; giờ bị khoá khi đã ghi tiền giờ; thuê giờ |
| Đổi phòng | «Cách tính giá» chỉ khi thuê ngày và khác loại; ẩn trong cùng hàng, không nhảy |
| Huỷ / Không đến | quyền `ChargeCancelFee`, `CancelHoldAny`; nhắc khi đóng sau khi đã ghi phí (`tryClose`); hộp xác nhận |
| Hoàn tác | kiểm điều kiện trước từ máy chủ; «Mở Folio» khi bị chặn |
| Thao tác lô | chạy tiếp lô dở, thử lại dòng lỗi (kèm xác nhận cảnh báo lại); trần số phòng; phí theo dòng; khối kết quả `ReservationBatchResultComponent` |
| Xếp tự động | khoá «Gán» khi chọn trùng phòng; «Xếp tay»; kết quả gán |
| Tab Lịch sử | lọc theo phòng thật, phân trang, quyền «Nhật ký đầy đủ» và «Xem kết quả lô», câu báo khi vai trò không xem được |

Khoá i18n mới (chỉ thêm): `reservation.checkIn.consequenceShort`, `reservation.cancelRoom.noBills`, `reservation.assign.titleShort`, `reservation.assign.titleReassignShort`.

### Đ2.4 Câu hỏi cho dev

| Mã | Câu hỏi | Mặc định ĐÃ ÁP trên mẫu | Trạng thái |
|---|---|---|---|
| Đ2-1 | Nút «Hoàn tác …» để màu đỏ hay xanh như đang chạy? | đỏ | ĐÃ CHỐT 2026-12-09: đỏ (thay phần màu của #92) |
| Đ2-2 | Nhật ký thao tác hàng loạt: để chung trong tab Lịch sử (như đang chạy), hay làm bảng riêng 8 cột như SRS (phải thêm dữ liệu ở máy chủ)? | chung trong tab Lịch sử | ĐÃ CHỐT 2026-12-09: chung trong tab Lịch sử |

### Đ2.5 Ảnh và kiểm

Ảnh trong `.local/ui-snap/` (1366 trừ khi ghi khác):

| Màn | Ảnh chính (thư mục · phần cuối tên tệp) |
|---|---|
| Xếp phòng | `200-d2-mau-trang-thai-1` · `view-assign-bar-0` |
| Check-in | `200-d2-mau-trang-thai-3` · `view-check-in-state` (cảnh báo + VIP) |
| Check-out | `200-d2-mau-mac-dinh` · `view-check-out-bar-0`; còn nợ / rời sớm ở `200-d2-mau-trang-thai-1` |
| Đổi phòng | `200-d2-mau-mac-dinh` · `view-move-state-khac` |
| Huỷ / Không đến | `200-d2-mau-mac-dinh` · `view-cancel-state-co`; đã ghi phí / không đến ở `200-d2-mau-trang-thai-1` |
| Hoàn tác | `200-d2-mau-hoan-tac` |
| Thao tác lô | `200-d2-mau-mac-dinh` · `view-batch-bar-0`; xem trước / thêm phòng ở `-trang-thai-1`, kết quả ở `-trang-thai-2` |
| Nhật ký lô | `200-d2-mau-trang-thai-1` · `view-batch-log-bar-0` |
| Xếp tự động | `200-d2-mau-mac-dinh` · `view-auto-assign-bar`; trùng phòng / kết quả ở `-trang-thai-2` |
| Bấm từ Chi tiết đơn | `200-d2-mau-bam-1` (Đổi phòng) · `-bam-2` (Lịch sử → Xem kết quả lô) · `-bam-3` (Thao tác lô → Check-in) |
| 1920 | `200-d2-mau-1920` (lô 34 phòng · gợi ý 26 phòng · Check-out còn nợ) |

**Cổng (sau sửa cuối):** `npx ngc -p tsconfig.app.json --noEmit` thoát 0 · `node scripts/check-ui-rules.mjs` 0 vi phạm · `node scripts/i18n-build.mjs` thoát 0 · `fe-layout-lint` trên `features/sample` 0 lỗi, 1 cảnh báo UL13 (tab Lịch sử, như v3.5). ui-snap các lượt: thoát 0, 0 lỗi console / mạng.

**Chưa kiểm:** thứ tự Tab và báo lỗi khi bấm nút chính (công cụ không bấm nút ghi); khung 1366×768 thật (ảnh được kéo cao 941px, «vừa khung» là tính theo chiều cao hộp); ca `loading` / `error` của mọi hộp và một số ca khác chưa chụp; trong Chi tiết đơn mới bấm thử ba đường ở trên, các nút còn lại đã nối nhưng chưa bấm; không chụp màn thật để so ảnh (so theo mã).

---

## v3 — thiết kế lại toàn bộ (2026-12-08)

> **Trạng thái:** vòng 2 (2026-12-08). **Danh sách đơn: dev CHỐT và đã ghép vào màn thật** (decisions #119). **Tạo đơn: dev CHỐT 2026-12-09** («Tạo đơn thì oke rồi») — ghép màn thật ở decisions #120. **Chi tiết đơn: dev CHỐT 2026-12-09** («chi tiết đơn oke rồi, ghép thực tế đi») — ĐÃ ÁP ở decisions #121 (ý thêm 2026-12-09 ở mục v3.10). Đợt 1 vẽ ba màn khung (Danh sách đơn · Chi tiết đơn · Tạo đơn); 20 màn còn lại chỉ kiểm kê + chia đợt (v3.6).
>
> **Sửa thêm theo nhận xét dev trên bản mẫu (2026-12-08), áp cả khi dựng màn thật:**
> 1. Tab hộp chi tiết liền khung như bìa hồ sơ: `g-tabs variant="folder" styleClass="pms-tabs-joined"` (luật ở `FE/src/styles.scss`).
> 2. Icon cùng dòng chữ dùng `.pms-icon-inline` (16px) ở dải đầu hộp, lưới phòng, chú giải, bảng phòng, ô danh sách; cột «Khách» chỉ còn icon khi chưa có khách; vòng icon đầu bảng phòng không tô theo trạng thái; «Đã đổi phòng n lần» là nút chữ, không gạch chân.
> 3. Danh sách có nút (?) hướng dẫn: màn thật đã gọi `baseHelpAction`, chỉ cần chuyển chữ từ `reservation.list.helpTitle` / `helpBody` sang `reservation.helpTitle` / `reservation.helpBody`.
> 4. Lưới danh sách đơn GIỮ kiểu bảng của lõi (dev: «trang list table theo core») — không gắn lớp nào thêm. Bảng trong hộp (lưới phòng, Thanh toán, Lịch sử, bảng phòng ở Tạo đơn) thêm `pms-table-m3` (luật ở `FE/src/styles.scss`; thêm `pms-table-m3--rows` cho bảng dòng của hộp chi tiết) — chữ và đầu cột 14px; cột nới theo bản mẫu (lưới đêm, «Ghi lúc» / «Thời điểm» 160px). Không dùng chữ kiểu máy đánh chữ cho số điện thoại, giấy tờ, mã tham chiếu. Chỉ gắn lớp vào bảng, không gắn vào khung chứa thanh công cụ.
>
> Nguyên tắc: SRS quyết NỘI DUNG, màn thật quyết HÌNH THỨC + control lõi; không đổi kiến trúc, không route nghiệp vụ mới, chỉ dùng dữ liệu API đã trả. Mục v3 không xoá mục cũ; chỗ khác nhau ghi ở v3.4 (cột Kết luận).
> Nguồn: SRS `doc/modules/MOD-06_dat-phong-luu-tru/04_F01…F15`, `_architecture/features/F-06-01` (UI-06-01-2…15), `_session/decisions.md` (#94.x, #105, #106, #107, #108, #111, #113, #114b, #118), `ui-design.md` 9.1, `ui-design-detail.md` 0b, mã màn thật `FE/src/app/features/main/reservation/**`. Ảnh màn thật đã xem (vòng 1): `.local/ui-snap/redesign-0-thuc/`, `.local/ui-snap/rev-118-qua-lai/`. doc-v3: dẫn theo mã ví dụ, KHÔNG chụp trang doc-v3.

### v3.1 Yêu cầu của dev (tích luỹ) và tự kiểm

| # | Yêu cầu | Nguồn / vòng | Trạng thái trên bản mẫu |
|---|---|---|---|
| V3-1 | «Về giao diện theo tôi sẽ thiết kế lại dựa trên cái đang có nhé hãy thực hiện» | dev 2026-12-08, vòng 1 | Đạt: vẽ trên khung đang chạy |
| V3-2 | «Thiết kế lại toàn bộ reservation dựa trên bộ khung thật đang chạy» | dev 2026-12-08, vòng 1 | Đợt 1: 3 màn khung (đã chốt và áp); đợt 2: 9 màn vận hành phòng đã chốt và áp 2026-12-09 (mục v3-Đ2); đợt 3 (khách trong phòng, sửa đơn) đã chốt và áp 2026-12-09 (mục v3-Đ3, decisions #124) |
| V3-3 | Danh sách: bộ cột gọn là MẶC ĐỊNH; cột tiền «Số dư Folio»; dòng phụ «DV x · Đã thu y» (y DƯƠNG như dải đầu hộp và cột «Đã TT»); tooltip tách tiền như màn thật; cột bị gộp ẩn, bật lại được ở «Cấu hình cột»; icon đoàn không méo; 1366 không cuộn ngang; ô lọc không cắt chữ | dev chốt 2026-12-08, vòng 2, mục 1 | THAY bởi V3-17 (2026-12-10): bỏ «dòng phụ», «cột bị gộp», «1366 không cuộn ngang» |
| V3-4 | Dải đầu Chi tiết quay về 8 ô NHƯ MÀN THẬT; «Dự kiến còn thu» ở dòng riêng dưới Số dư Folio, in đậm | vòng 2, mục 2 | Đạt (ảnh) |
| V3-5 | Chip lọc phòng: Tất cả · Chưa xếp · Chưa có khách · rồi trạng thái; đoàn 34 phòng ở 1366 không giấu hai chip đó | vòng 2, mục 3 | Đạt (ảnh `group`) |
| V3-6 | Bảng phòng: giữ thẻ khách, rộng như màn thật (không che dở cột tiền); đủ cảnh báo sức chứa, lý do thiếu giấy tờ, giờ khách ra, «xem Lịch sử», câu gợi ý; đại diện theo `representativeGuestName` | vòng 2, mục 4 | Đạt (ảnh `khach-canh-bao`, `khach-da-ra`); cách tránh che dở cột là `[AI-PROPOSED]` (Q6) |
| V3-7 | Tạo đơn: 3 công tắc lên đầu khối «Chọn phòng», ô phụ thuộc cạnh / dưới công tắc; Tab = thứ tự đọc; (?) không bị cắt; «Ngày trả», «Giờ trả» có *; «Đặt cọc» / «Còn lại» có «đ»; vẽ đủ phần tử màn thật còn thiếu; Tổng ước tính thấy ở 1366×768 với 5 loại | vòng 2, mục 5 | Đạt (ảnh); ô phụ thuộc đặt DƯỚI công tắc (Q7) |
| V3-8 | Sửa tài liệu v3: khai đúng chỗ khác màn thật; v3.8 ghi cách áp và danh sách «không được mất» | vòng 2, mục 6 | Đạt (mục này) |
| V3-9 | Dòng phòng đang chọn: «đang ko mượt và ko rõ active» — cột «Hôm nay» nền trung tính, số phòng đang chọn thành nhãn đậm + «›»; đổi dòng: đầu bảng đổi ngay, khung xương đúng số khách, không hiện khách phòng cũ, ~600 ms | dev 2026-12-08, vòng 2, mục 7 | Đạt; bấm dòng khác trong mẫu để xem; `?state=dang-doi-phong` |
| V3-10 | Ô «chọn tất cả» ba trạng thái ở tiêu đề cột tick; chân lưới «đã chọn n» + thao tác lô | dev 2026-12-08, vòng 2, mục 8 | Đạt (ảnh); `?state=chon-mot-phan`, `chon-het`; bấm chuột chưa kiểm bằng công cụ |
| V3-11 | «chú ý là làm mẫu chốt xong mới làm đấy» | dev 2026-12-08 | Giữ: chỉ sửa bản mẫu, tài liệu và thêm khoá i18n |
| V3-12 | «làm bản mẫu đợt 2 đi» | dev 2026-12-09 | Đạt: 9 màn vận hành phòng đã vẽ ở bản mẫu (mục v3-Đ2) |
| V3-13 | «chốt theo mặc định, ghép thực tế đi» — Đ2-1 nút Hoàn tác ĐỎ; Đ2-2 nhật ký lô giữ trong tab Lịch sử | dev 2026-12-09 | Đạt: ĐÃ ÁP (decisions #122). Chưa xem trên màn thật: Check-out, Đổi phòng, Hoàn tác Check-in / Check-out, bước Xem trước lô |
| V3-14 | «làm bản mẫu đợt 3 đi» | dev 2026-12-09 | Đạt: bản mẫu đã vẽ (mục v3-Đ3) và dev đã chốt (V3-15) |
| V3-15 | «chốt theo mặc định, ghép thực tế đi» — đợt 3: Đ3-1, Đ3-2 = có; Đ3-A trên bảng; Đ3-B ẩn mã; Đ3-D không làm | dev 2026-12-09 | Đạt: ĐÃ ÁP (decisions #124), kèm sửa lỗi «Trả dự kiến» in chuỗi thô. Phần chưa xem trên dữ liệu thật: Đ3.5 |
| V3-16 | Hộp Tạo đơn, hàng Đối tác: «input bé quá, tên đơn vị khó đọc» ⇒ HAI ô một hàng thay vì bốn | dev 2026-12-10 (phiên Sơ đồ phòng) | Đạt: ĐÃ ÁP ở màn thật (`be45654`, decisions #132); bản mẫu không còn |
| V3-17 | Danh sách đơn: «Làm dạng danh sách 1 row thôi ko làm dạng 2 dòng, có thể cố định 1 số cột hay dùng nhất … xem scroll ngang» | dev 2026-12-10, màn thật | Đạt: ĐÃ ÁP (#134) — ghim STT · Mã · Người đặt bên trái, Số dư Folio · nút bên phải |
| V3-18 | Khách đoàn có icon mà khách đơn không có «cảm nó ko hài hoà» | dev 2026-12-10, màn thật | Đạt: đơn nào cũng có icon (một người xám = khách lẻ, nhóm người xanh = đoàn), tên thẳng cột |
| V3-19 | Hiện «Ngày hệ thống» trên danh sách vì «Đến hôm nay» không theo đồng hồ máy | điều phối đề xuất, dev chốt 2026-12-10 «làm đi» | Đạt: nhãn «Ngày HT» ở hàng tiêu đề (đặt ở hàng chip thì chip «Chưa xếp hôm nay» rơi vào «+1» ở 1366) |
| V3-20 | «ô phòng có search» | dev 2026-12-10, màn thật | Đạt: cột «Phòng» có ô tìm «Số phòng» (cùng tham số `roomCode` với «Bộ lọc», MỘT thẻ điều kiện); cần ≥ 2 ký tự |
| V3-21 | «Cột đối tác search theo cột … size ko phải sm và định dạng ko giống combobox lắm» | dev 2026-12-10, màn thật | Đạt: ô lọc Đối tác / Nhóm đối tác cao 32 px, nền trắng như ô lọc khác (giữ mũi tên ▼ — ô chọn qua API của lõi chưa có chế độ lọc) |
| V3-22 | «cột Lưu trữ nên có thêm năm» (Lưu trú) | dev 2026-12-10, màn thật | Đạt: «01/12/2026 → 05/12/2026 · 4 đêm», cột 248 px |
| V3-23 | «Đến hôm nay nên 1 cột riêng» · «Đến hôm nay nên để dạng label như trạng thái» | dev 2026-12-10, màn thật | Đạt: cột «Hôm nay» sau «Lưu trú», nhãn pill như «Trạng thái» (Đến · Đi · Đến, đi); không ⇒ «—» |
| V3-24 | «Trạng thái đơn toàn đơn và từ phòng theo tôi nên để tiếng Anh theo chuẩn quốc tế» | dev 2026-12-11 | Đạt: Booked · In-house · Checked out · Cancelled · No-show (decisions #136) |
| V3-25 | «Ngày HT … cho lên top head thêm 1 loại time nên ko phải hiện ở list nữa» (THAY V3-19) | dev 2026-12-11 | Đạt: «Ngày HT: T3 01/12/2026» trên thanh trên cùng, mọi màn; danh sách bỏ nhãn (ảnh `.local/ui-snap/res-136/`; chấp nhận: lưới chính cuộn ngang ở 1920 như V3-17) |
| V3-26 | Icon khách lẻ / đoàn chưa hài hoà với tên ⇒ icon trong vòng tròn · «cho vào cột riêng tìm kiếm đâu là đoàn đâu là khách lẻ» (THAY V3-18) | dev 2026-12-11, màn thật | Đạt: cột «Loại khách» sau «Người đặt», ô lọc Khách đoàn / Khách lẻ (ảnh `.local/ui-snap/res-138/`, `res-138d/` lọc khách lẻ; chấp nhận: lưới chính cuộn ngang như V3-17) |

> **Vòng duyệt màn thật — danh sách đơn, 2026-12-10 (#134):** ảnh `.local/ui-snap/res-134b/` (1366, 1920) · `res-134-wide/` (2560, đủ mọi cột). V3-17 · V3-18 · V3-19 đạt. chấp nhận: lưới chính cuộn ngang ở 1920 — dev yêu cầu (V3-17). Còn lại: vạch hở 1 px ở mép trái cột nút tác vụ khi có hai cột ghim phải (lưới của lõi) — backlog.
>
> **Vòng 2 cùng ngày (#135):** ảnh `res-135/` (2560 — ô lọc đối tác) · `res-135c/` (1366, 1920 — năm + nhãn «Hôm nay») · `res-135d/` (lọc theo số phòng). V3-20 … V3-23 đạt. chấp nhận: lưới chính cuộn ngang ở 1920 (như trên).

Phát hiện của điều phối trên màn thật 1366 (không phải dòng của dev):

| Phát hiện | Bản mẫu vòng 2 |
|---|---|
| Danh sách cuộn ngang, «Lưu trú» bị cắt, tiền nằm ngoài khung | Bộ cột gọn là mặc định (V3-3): không cuộn ngang |
| «Nhóm đối tác» + «Đối tác» lặp «Khách lẻ» | Nhóm thành dòng phụ, chỉ khi khác tên |
| Tạo đơn: Tóm tắt nằm dưới khung 1366×768; bảng phòng bị cắt | Cột phải xếp sát; Điện thoại và Email một hàng; cột trái xếp sát |
| Chi tiết: dải 2×4 cao | KHÔNG đổi (V3-4 giữ 8 ô như thật) |
| Chi tiết: lưới cuộn ngang trong khi dưới còn trống | Giữ #118 (mặc định chỉ đêm hôm nay) |
| Bảng điều khiển phải hẹp | Giữ 340 px như màn thật (V3-6; bỏ đề xuất 380 px) |

Tự kiểm các dòng yêu cầu còn sống (số dòng theo `ui-design.md` 9.1 và `ui-design-detail.md` 0b; đối chiếu ở vòng 1, vòng 2 chỉ rà lại các dòng chạm tới thay đổi):

| Kết quả trên bản mẫu | Tạo đơn (9.1) | Chi tiết (0b) |
|---|---|---|
| Đạt, thấy được trên bản mẫu | 1, 2, 3, 4, 7, 9 (2xl theo dev «rộng quá, dùng 2xl thôi»), 11, 13, 14, 16, 17, 18, 22, 24, 27, 28, 31, 32, 35, 36, 37, 38, 40, 41, 43, 45, 57 | DT-1, 2, 3, 4, 9, 10, 11, 14, 15, 16, 17, 18, 19, 21, 22, 24 |
| Hành vi có ở màn thật, bản mẫu KHÔNG dựng lại (giữ nguyên khi áp) | 5, 12, 15, 19, 20, 21, 23, 25, 26 (phần tự đẩy ngày trả), 29, 30, 33, 39, 42, 44, 46, 47, 48, 49, 50, 51, 53, 55 | DT-5, 6, 7, 8, 20, 23 |
| Ngoài phạm vi đợt 1 (hộp khác) | 34 (danh sách 1920 — xem v3.4), 54, 56 | — |
| Đã bị dòng / quyết định sau thay | 6, 8 (#105 S3, nay V3-7), 10, 52 (bởi 57), 58 (dev đổi về 2xl cùng ngày) | DT-12, 13 (bởi DT-17) · DT-25 (bởi V3-1, V3-2) |

### v3.2 Sơ đồ khối ba màn

**M1 Danh sách đơn** (1366×768; 1920 cùng thứ tự, rộng hơn)

```
[icon Đặt phòng]                                                [+ Thêm mới] [⋮]
┌ (Tất cả n)(Đến hôm nay)(Đi hôm nay)(Đang ở)(Tạm giữ quá hạn)(Còn nợ)   [Bộ lọc nâng cao ▾] ┐
│ STT | Mã + «Đặt dd/MM HH:mm» | Trạng thái + Đến/Đi hôm nay | Người đặt (icon đoàn) + SĐT · tên đoàn |
│     | Đối tác + nhóm | Lưu trú + phòng · khách | Số dư Folio + «DV x · Đã thu y» | MỘT nút       │
│ dòng đơn … (vùng cuộn trong khung)                                                          │
│ Tổng: n                                                     Số dòng/trang · phân trang      │
└─────────────────────────────────────────────────────────────────────────────────────────────┘
Ẩn mặc định, bật lại ở «Cấu hình cột»: Ngày đặt · Đoàn · Nhóm đối tác · Hôm nay · Tổng tiền dịch vụ · Tổng tiền đã thu (và các cột ẩn sẵn của màn thật).
```

**M2 Chi tiết đơn** (hộp fullscreen)

```
[hotel] Đơn BK-… [★ VIP] [Tạm giữ đến] [Ngày HT] [Chỉ xem]     (Folio)(+ Thêm phòng)(⋮)[Sửa đơn] ✕
┌ Trạng thái │ Đối tác │ Người đặt │ Lưu trú                                    ┐  8 ô như màn thật
└ Tiền phòng │ Tổng tiền dịch vụ │ Đã thu │ Số dư Folio / «Dự kiến còn thu x» (đậm) ┘  (< 1600: 2×4 · ≥ 1600: 1×8)
 [Phòng & giá · n] [Thanh toán] [Thông tin đơn] [Lịch sử]
┌ (Tất cả)(Chưa xếp)(Chưa có khách)(trạng thái…) · Tìm tên khách · (Xem tất cả)(Sửa giá) ┐┌ P.101 · loại · tầng · pill  ┐
│ [☐ tất cả] Phòng · Trạng thái · Loại · Khách | đêm hôm nay (nền trung tính) | tiền…    ││ [nút chính][phụ] ⋮          │  340 px
│ [☐] [P.101] ›  ← dòng đang chọn: màu chính, số phòng thành nhãn đậm                    ││ Lưu trú      ⇄ đã đổi n lần  │
│ Tổng theo đêm (dính đáy)                                                               ││ Khách (n) · thẻ khách        │
│ Phòng: n · chú thích   │ khi có chọn: [Thao tác lô (n)] Đã chọn n / tối đa 100  ✕      ││ cảnh báo sức chứa · gợi ý    │
└────────────────────────────────────────────────────────────────────────────────────────┘└─────────────────────────────┘
```

**M5 Tạo đơn** (hộp `dialog-2xl`; Tab = thứ tự đọc theo cột)

```
[add_business] Tạo đơn đặt phòng [Ngày HT]                                               ✕
(thiếu ngày hệ thống ⇒ hộp lỗi trên cùng)
┌ Thời gian lưu trú [n đêm]    [Theo ngày|Theo giờ] ┐  ┌ Người đặt  [Khách có hồ sơ (n) | Đã gắn hồ sơ ⛓] ┐
│ Ngày nhận* · Giờ nhận* · Ngày trả* · Giờ trả*     │  │ Họ tên*                                          │
└───────────────────────────────────────────────────┘  │ Điện thoại │ Email                               │
┌ Đối tác và nguồn đặt                              ┐  │ Hình thức thanh toán*                            │
│ Nhóm đối tác* · Đối tác* · Nguồn ĐP · Mã ĐP online│  └──────────────────────────────────────────────────┘
│ (cảnh báo thiếu giá)                              │  (hai hàng ô dùng CHUNG một khuôn 4 cột)
└───────────────────────────────────────────────────┘
┌ Chọn phòng                  Còn trống N phòng ⟳   ┐  ┌ Đặt cọc: Số tiền │ Phương thức · Mã tham chiếu   ┐
│ (○ Có bữa sáng)  (○ Khách đoàn)  (○ Tạm giữ)      │  ┌ Tóm tắt: Lưu trú · Phòng · khách ·               ┐
│                  [Tên đặt phòng] [Giữ phòng đến]  │  │ TỔNG ƯỚC TÍNH · Đặt cọc … đ · Còn lại … đ       │
│ (chưa gán dịch vụ Tiền phòng)                     │  └──────────────────────────────────────────────────┘
│ Loại | Còn trống | Giá ✎ | Số phòng | Người       │
│ (vượt trần số phòng)                              │
└───────────────────────────────────────────────────┘
┌ Ghi chú (khối không tiêu đề)                      ┐
└───────────────────────────────────────────────────┘  (lỗi máy chủ ở chân) [✕ Huỷ] [Đặt phòng & mở đơn] [✓ Đặt phòng]
```

### v3.3 Bảng khối

| Khối | Vị trí | Nội dung | Thấy không cuộn 1366×768? | Ca vẽ trong mẫu | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| M1 chip lối tắt | trên lưới | 6 lối tắt + Tất cả (thêm «Chưa xếp hôm nay» 2026-12-10, #130), có số | Có | loading, loc-rong | `chips/status-chips-multi` |
| M1 lưới | thân | 7 cột dữ liệu gọn | Có (cuộn dọc) | empty, loc-rong, loading, error, locked, long, nhieu, cot-day-du | `table/table-core-host`, `table/table-find-cells` |
| M2 đầu hộp | hàng 1 | tiêu đề, badge, nút cấp đơn | Có | locked | `dialog-parts/dialog-parts-title-suffix`, `toolbar/g-header-actions` |
| M2 dải | dưới đầu hộp | 8 ô | Có | loading, debt, an-danh, loi-tien | `dialog-parts/dialog-parts-summary-band` |
| M2 lưới phòng × đêm | trái | chip, tìm khách, lưới, chân | Có | empty, group, long, hourly, xem-tat-ca, chon-mot-phan, chon-het | `table/simple-table-matrix`, `table/simple-table-sticky` |
| M2 bảng phòng | phải | phòng đang chọn, thao tác, khách | Nút chính + khách đầu: có | dang-doi-phong, khach-canh-bao, khach-da-ra, chưa có khách, locked | `ct-info/ct-info-layouts`, `states` (khung xương) |
| M2 các tab khác | thân | mức khung | — | tab-tt, tab-tin, tab-ls | `tabs/tabs-folder` |
| M5 Thời gian lưu trú | trái 1 | ngày giờ, số đêm ở đầu khối | Có | theo-gio | `form` |
| M5 Đối tác và nguồn đặt | trái 1b | nhóm đối tác, đối tác, nguồn, mã trực tuyến | Có | canh-bao | `form` |
| M5 Chọn phòng | trái 2 | công tắc + bảng loại phòng | Có (5 loại) | chua-nhom, canh-bao, doan | `table/simple-table-basic`, `ct-misc/ct-misc-stepper`, `progress/progress-block`, `form/form-toggle-field` |
| M5 Ghi chú | trái 3 | Ghi chú (không tiêu đề khối) | Có (ca mặc định) | doan | `form` |
| M5 Người đặt, Đặt cọc, Tóm tắt | phải | như sơ đồ | Tổng ước tính: có | loi, locked, loading, error, loi-may-chu, thieu-ngay-ht, doan | `form/form-standard-validation` |

### v3.4 SRS ↔ bản mẫu ↔ màn thật

Kết luận: **KHỚP** (bản mẫu = màn thật) · **CÓ DUYỆT** (lệch SRS, dev đã chốt) · **THEO V3-n** (vẽ theo yêu cầu vòng 2, KHÁC màn thật, chờ dev chốt lại trên mẫu) · **CHƯA DUYỆT** (bản mẫu khác cái đã chốt, không có yêu cầu dev) · **KHÔNG VẼ** (màn thật có, bản mẫu không dựng — giữ nguyên khi áp) · **SRS IM LẶNG**.

**M1 Danh sách đơn**

| Phần tử | SRS (M06-F01) | Bản mẫu | Màn thật | Kết luận |
|---|---|---|---|---|
| Thêm mới, menu ⋮ đầu trang (Xuất, Tải lại, Xoá lọc, Cấu hình cột) | Nút Thêm mới | như thật (mục menu không chạy); thiếu quyền ghi ẩn Thêm / Xuất | — | KHỚP (Xuất danh sách: CÓ DUYỆT UI-06-01-6) |
| Hàng chip lối tắt | Ô Trạng thái; tạm giữ quá hạn (BR-M06-229) | 6 lối tắt (thêm «Chưa xếp hôm nay», #130); Trạng thái lọc ở cột | như mẫu | CÓ DUYỆT (#94.2, UI-06-01-3/-7) |
| Ô tìm · ngăn bộ lọc riêng (từ khoá, số phòng, tên khách, ngày trả) · hộp lỗi lọc | Ô Tìm kiếm | ô lọc ở cột + nút «Bộ lọc nâng cao» (không dựng ngăn) | đủ | CÓ DUYỆT (UI-06-01-2); ngăn và hộp lỗi: KHÔNG VẼ |
| Lọc ngày nhận | khoảng ngày (BR-M06-202) | ô khoảng ngày dạng GỌN ở cột Lưu trú (156 px) | ô đầy đủ 200 px | THEO V3-3 |
| Mã đặt phòng + icon tạm giữ | BR-M06-015 | thêm dòng «Đặt dd/MM HH:mm» | chỉ mã | THEO V3-3 |
| Ngày đặt · Hôm nay · Đoàn | — | gộp vào Mã / Trạng thái / Người đặt; cột ẩn, bật lại được. Ô lọc cột Hôm nay, Đoàn không còn ở mặc định | cột riêng có ô lọc | THEO V3-3 |
| Trạng thái | BR-M06-003 | pill + lọc chọn nhiều | như mẫu | KHỚP |
| Người đặt (SĐT, tên đoàn) | người đặt | hai dòng | như mẫu | KHỚP |
| Nhóm đối tác · Đối tác | lọc Đối tác | một cột; nhóm thành dòng phụ; ô lọc cột Nhóm không còn ở mặc định | hai cột (dev 2026-12-04) | THEO V3-3 |
| Lưu trú + phòng · khách | ngày nhận / trả | như thật | như mẫu | KHỚP |
| Tiền | — | một cột «Số dư Folio» + «DV x · Đã thu y» (y dương); tooltip «gồm tiền phòng đã ghi» và «gồm cọc · công nợ đối tác» (cọc, công nợ cũng dương) | ba cột; «Tổng tiền đã thu» giữ dấu sổ (âm, #94.6) | THEO V3-3 — đổi dấu CHỈ trên màn; tệp Excel xuất giữ dấu sổ |
| Nguồn ĐP, ghi chú, kiểu thuê, người tạo / sửa | có cột | cột ẩn của màn thật không khai trong mẫu | cột ẩn | CÓ DUYỆT (UI-06-01-5) |
| Nút dòng | Cập nhật + Giao dịch thanh toán | MỘT nút theo tình huống (Check-in / Thu tiền / Xem; «Thu tiền» chỉ ở đơn còn mở — #187); bấm dòng mở đơn | như mẫu — màn thật KHÔNG có ⋮ ở dòng (#94.4) | CÓ DUYỆT (#94.2, #187) |
| Phân trang 20 / 50 / 100 | DC-14 | như SRS | như mẫu | KHỚP |

**M2 Chi tiết đơn**

| Phần tử | SRS | Bản mẫu | Màn thật | Kết luận |
|---|---|---|---|---|
| Tiêu đề, Ngày HT, Tạm giữ, Chỉ xem | BR-M06-015, -016 | như thật; badge «khách sạn đã đổi» không vẽ | có | KHỚP trừ KHÔNG VẼ |
| Khách hạng cao | banner (BR-M06-019) | badge + tooltip | badge | CÓ DUYỆT (UI-06-01-10) |
| Nút Folio, Thêm phòng, ⋮, Sửa đơn, Đóng | tra cứu giao dịch, xuất, đóng | như thật (không chạy) | như mẫu | KHỚP |
| Dải 8 ô | số dư Folio, đếm trạng thái | 8 ô như thật gồm tooltip đếm trạng thái, «Đã ẩn danh», tooltip Số dư, lỗi tiền «—» + tải lại | #111 | KHỚP; trạng thái mờ khi nạp lại tiền: KHÔNG VẼ |
| «Dự kiến còn thu» | — | dòng riêng, đậm | dòng riêng, chữ mờ thường | THEO V3-4 |
| 4 tab | không chia tab | như thật | như mẫu | CÓ DUYỆT (UI-06-01-11) |
| Chip phòng | bộ lọc Trạng thái, Chưa gán, Chưa có khách | Tất cả · Chưa xếp · Chưa có khách · trạng thái | trạng thái trước | THEO V3-5 |
| Lọc Loại phòng, Số phòng, Tên khách | Loại phòng, Từ khoá | lọc cột + ô Tìm tên khách | như mẫu | CÓ DUYỆT (#114, #114b); dấu chờ khi nạp, nút «Xoá bộ lọc», lỗi tải phòng: KHÔNG VẼ |
| Lọc Tầng, Gán phòng đang khoá | có | không vẽ | không có | CÓ DUYỆT (UI-06-01-10 / -12) |
| Lưới phòng × đêm, đêm hôm nay mặc định | bảng phòng + lược đồ giá | như thật; tooltip ô giá, icon «cần xếp lại» không vẽ | đủ | CÓ DUYỆT (#118) trừ KHÔNG VẼ |
| Cột «Hôm nay» | — | nền trung tính; ô đã ghi Folio / giá tay của hôm nay chỉ còn icon; chú giải chỉ vẽ ô màu khi còn cột khác | nền xanh thông tin + ô tô theo loại | THEO V3-9 |
| Số phòng của dòng đang chọn | — | nhãn nền màu chính + «›» | chữ đậm thường | THEO V3-9 |
| Cột tiền ở 1366 | số dư Folio | cột «Loại phòng» nhận thêm phần lẻ để không cột tiền nào bị «Tổng» che dở; «Đã TT», «Số dư Folio» xem bằng cuộn ngang | che dở một cột | CHƯA DUYỆT `[AI-PROPOSED]` (Q6) |
| Sửa giá | sửa giá từng đêm | nút khi xem tất cả; chế độ sửa không dựng | đủ | CÓ DUYỆT (#118); chế độ sửa: KHÔNG VẼ |
| Ô «chọn tất cả» | Thao tác hàng loạt | ba trạng thái ở tiêu đề cột tick; phạm vi = phòng Đã đặt / Đang ở của TRANG đang xem | không có | THEO V3-10 |
| Thao tác lô ở chân | Thao tác hàng loạt | 5 loại, kèm số hợp lệ, khoá khi 0; «Đã chọn n / tối đa 100» | như mẫu; câu vượt trần khi quá | KHỚP; câu vượt trần: KHÔNG VẼ |
| Bảng phòng: đầu, nút, 3 dòng Lưu trú, khách | thông tin phòng (BR-M06-018) | thêm chấm trạng thái nền nhạt; nội dung như thật (đại diện theo `representativeGuestName`, lý do thiếu giấy tờ, giờ ra) | không chấm | Nội dung KHỚP; chấm: giữ từ vòng 1, CHƯA DUYỆT |
| Lịch sử đổi phòng + «xem Lịch sử» | — | liên kết ngắn «Đã đổi phòng n lần» cạnh tiêu đề «Lưu trú»; câu đầy đủ ở tooltip; bấm = tab Lịch sử (mẫu không lọc sẵn phòng) | câu đầy đủ + liên kết ở dòng riêng dưới 3 dòng Lưu trú | THEO V3-9 (không đẩy phần Khách, không chừa khoảng trống) — Q8 |
| Thẻ khách | khách trong phòng | thẻ viền có chữ viết tắt | dòng danh sách | THEO V3-6 («giữ kiểu thẻ khách của mẫu») |
| Cảnh báo sức chứa, câu gợi ý của máy chủ | BR-M06-018 | DƯỚI các thẻ khách | TRÊN danh sách | CHƯA DUYỆT (Q8) |
| Đang nạp khách | — | thẻ khung xương đúng số khách của phòng mới; phòng 0 khách hiện ngay câu gợi ý | 2 thanh xương cố định, trễ 250 ms | THEO V3-9. Phòng có khách đã ra: danh sách dài hơn số xương (số khách của dòng không tính người đã ra) |
| Bảng sửa giá, thông báo khách sạn đã đổi, lỗi tải lịch sử đổi phòng | — | không vẽ | có | KHÔNG VẼ |
| Tab Thanh toán / Thông tin / Lịch sử | chỉ xem | mức khung | đầy đủ | Không đổi ở đợt 1 |

**M5 Tạo đơn**

| Phần tử | SRS (M06-F02) | Bản mẫu | Màn thật | Kết luận |
|---|---|---|---|---|
| Cỡ hộp | — | 2xl | 2xl | CÓ DUYỆT |
| Theo ngày / Theo giờ, ngày giờ, số đêm; * ở Ngày trả, Giờ trả | thời gian lưu trú | như thật | như mẫu | KHỚP |
| Nhóm đối tác → Đối tác | đối tác, nhóm giá thay thế | select TĨNH (bản mẫu không có API) | ô TÌM qua API `ct-select-for-api` | KHÁC CONTROL — giữ của màn thật khi áp |
| Nguồn đặt phòng, Mã đặt phòng trực tuyến | có | cùng hàng với Nhóm / Đối tác (bốn ô) | hàng riêng (#107.8) | CHƯA DUYỆT (vị trí; dev vòng 2 «giữ cách xếp mới») |
| Có bữa sáng, Khách đoàn, Tạm giữ + Tên đặt phòng, Giữ phòng đến | có | đầu khối «Chọn phòng»; ô phụ thuộc dưới công tắc; bật thì bảng lùi một hàng | khối «Tùy chọn thêm», ô phụ thuộc cùng hàng (#106 mục 3) | THEO V3-7 (Q7) |
| Ghi chú | có | khối riêng, không tiêu đề | khối «Tùy chọn thêm» | Nội dung KHỚP; bỏ tiêu đề khối: dev 2026-12-08 «form chưa dc đẹp», chờ chốt trên mẫu |
| Bảng chọn phòng | số lượng, giá, cảnh báo | còn trống, «vượt N», «hết phòng», giá, «từ x», giá tay, thiếu giá, vượt sức chứa, chưa gán dịch vụ, vượt trần phòng | thêm tooltip trống từng đêm, lỗi máy chủ của giá tay, «không còn trong danh sách», lỗi / đang tải tồn, hộp «Giá tay» | KHỚP phần đã vẽ; còn lại KHÔNG VẼ |
| Cảnh báo ở khối Lưu trú | — | chỉ «thiếu giá» | thêm «khoá thuê giờ», «nhóm chưa có đối tác» | KHÔNG VẼ phần thêm |
| Người đặt: họ tên, ĐT, email, thanh toán | có | ĐT và Email một hàng, không icon trong hai ô; cảnh báo SĐT trên ô | bốn ô một cột có icon | Nội dung KHỚP; một hàng: CHƯA DUYỆT (dev vòng 2 «giữ cách xếp mới») |
| Gợi ý khách có hồ sơ; hồ sơ đang gắn + bỏ gắn | chọn khách cũ | nút (không dựng bảng nổi); hồ sơ gắn cắt «…» một hàng | bảng nổi; hồ sơ gắn có thể xuống hàng | Nội dung KHỚP; bảng nổi: KHÔNG VẼ |
| «Thêm mới người đặt» | có | KHÔNG có | KHÔNG có | CHƯA DUYỆT (thiếu ở cả hai) |
| Tự chuyển FOLIO Main, màu đoàn | có | không vẽ | không có | AutoMoveToMain CÓ DUYỆT (#105); màu đoàn ngoài phạm vi |
| Đặt cọc | cọc theo % | số tiền, phương thức, mã tham chiếu khi dịch vụ đòi | như mẫu | CÓ DUYỆT (dev 2026-12-03) |
| Tóm tắt | hai tổng | một tổng; «Phòng · khách» một dòng; cọc / còn lại có «đ» | một tổng; Phòng và Khách hai dòng | Một tổng CÓ DUYỆT; gộp dòng CHƯA DUYỆT |
| Lỗi không thuộc ô (máy chủ, mất phản hồi, khách sạn đổi) | — | hộp ở chân, bên trái nút | như mẫu | KHỚP |
| Cảnh báo mềm «giữ phòng sau ngày nhận» | — | không vẽ | ghi chú nổi dưới ô | KHÔNG VẼ |
| Nút | ĐẶT PHÒNG & ĐÓNG / & CẬP NHẬT | Đặt phòng / Đặt phòng & mở đơn / Huỷ | như mẫu | CÓ DUYỆT (dòng 41) |
| Hình thức khối (icon trong vòng tròn, thẻ bo bóng nhẹ, Tóm tắt nền nhạt) | — | mới | icon trần, thẻ viền | SRS IM LẶNG; CHƯA DUYỆT |

### v3.5 Lệch luật lõi / khuôn mặc định

Vòng 2 không đề xuất lệch luật lõi mới.

| Điểm | Ghi chú |
|---|---|
| Bộ cột ĐỦ (màn thật đang chạy, `?state=cot-day-du`) vượt 8 cột mặc định | lệch `ux/kinds/list.md` (phản mẫu «quá 8 cột mặc định») đã chốt #94.2; bộ gọn của V3-3 đưa mặc định về 7 cột dữ liệu nên hết lệch ở mặc định |
| `::ng-deep` ở hộp chi tiết (3 dòng) | chép nguyên từ màn thật; không thêm mới |
| `::ng-deep .scroll-table` ở danh sách | CHỈ của bản mẫu (không có `[host]`); KHÔNG mang sang |
| Tab «Lịch sử» (lint UL13) | đã chốt DT-2, giống màn thật |
| Số phòng đang chọn, thẻ khung xương | SCSS riêng của màn bằng token `--g-*` / `--app-brand` và lớp lõi `.g-skeleton`; không màu cứng |
| Khoảng cách trong thẻ hộp Tạo đơn nhỏ hơn mặc định `.g-fg` của lõi (`.pms-cards-dense` / `--side` ở `styles.scss`: đệm dọc và khoảng cách `--g-space-3`, cột phải `--g-space-2`) | dev đã duyệt qua bản mẫu (2026-12-09 «Tạo đơn thì oke rồi», #120) — để thẻ vừa khung, thấy Tổng ước tính ở 1366×768 |

### v3.6 Kiểm kê 23 màn và ngôn ngữ hộp chung

| Đợt | Màn (`screens.yaml`, bỏ tiền tố `Reservation`) | Cỡ hiện tại |
|---|---|---|
| 1 (đã vẽ) | List · Dialog · Form | trang · fullscreen · 2xl |
| 2 — vận hành phòng | AssignRoomForm · CheckInDialog · CheckOutDialog · ChangeRoomForm · CancelDialog (Huỷ / NoShow) · UndoDialog · BatchDialog · BatchLogTab · AutoAssignDialog | md · md · lg · lg · lg · md · xl · bảng · xl |
| 3 — khách và sửa đơn | GuestList · GuestPickForm · GuestNewForm · GuestTimeForm · ImportGuestsDialog · EditForm · AddRoomForm · EditRoomForm · ChangePriceGroupForm (đã gộp vào Đổi đối tác #100A) · ChangePartnerForm · ChangeRoomTypeForm | bảng · md · lg · lg · 2xl · xl · lg · lg · md · md · md |

Ngôn ngữ chung cho hộp đợt 2–3 `[AI-PROPOSED]`:

1. **Đầu hộp:** icon + việc + đối tượng («Check-in P.101») + badge Ngày HT; badge tạm giữ / quá hạn khi có.
2. **Dải ngữ cảnh** một dòng ở khe `summary-band`: Mã đơn · Người đặt · Phòng / loại · Lưu trú · Số dư Folio — chỉ trường DTO hộp đó đã có.
3. **Khối:** thẻ bo bóng nhẹ, tiêu đề có icon trong vòng tròn nền nhạt; thứ tự khối = thứ tự Tab; ô bắt buộc trong khung đầu 1366×768; số tiền cần chú ý mới tô màu.
4. **Chân hộp:** Huỷ · (phụ viền) · nút chính cuối, nhãn là động từ cụ thể; Huỷ đơn / Hoàn tác dùng màu danger.
5. **Trạng thái:** xương giữ bố cục (#110), lỗi + Thử lại, rỗng, thiếu quyền (khoá + tooltip), lỗi trên ô (DT-20), cảnh báo mềm `g-note--warn`, lỗi không thuộc ô `g-note--error`.

### v3.7 Điểm cần dev quyết

| Mã | Câu hỏi | Mặc định ĐÃ ÁP | Trạng thái |
|---|---|---|---|
| Q1 | Danh sách: bộ cột đã chốt hay gộp cột? | gộp | đã trả lời — V3-3 |
| Q2 | Dải đầu hộp hai nhóm hay 8 ô? | 8 ô | đã trả lời — V3-4 |
| Q3 | Tạo đơn: 4 ô nguồn khách một hàng, ĐT + Email một hàng, gộp «Phòng · khách»? | áp | ĐÃ CHỐT 2026-12-09 «Tạo đơn thì oke rồi» — áp ở #120 |
| Q4 | Bảng phòng: thẻ khách, bề rộng? | thẻ khách, 340 px | đã trả lời — V3-6. #121: thẻ khách đã áp, GIỮ bề rộng bảng phòng của màn thật |
| Q5 | Đợt tiếp theo vẽ nhóm nào trước? | đợt 2 (vận hành phòng) | đã trả lời 2026-12-09 «làm bản mẫu đợt 2 đi» — mẫu ở mục v3-Đ2 |
| Q6 | 1366: cho «Loại phòng» nhận phần lẻ để không cột tiền bị che dở? | áp (màn thật cùng bề rộng nên cũng che dở; chỉ đổi chiều rộng cột) | ĐÃ CHỐT 2026-12-09 theo mẫu — áp ở #121 |
| Q7 | Ô «Tên đặt phòng» / «Giữ phòng đến» đặt DƯỚI công tắc (bảng lùi một hàng khi bật) hay cùng hàng như #106 mục 3? | dưới công tắc — cùng hàng với 3 công tắc thì ô ngày giờ và tên đoàn bị cắt chữ ở cột trái 2xl | ĐÃ CHỐT 2026-12-09 (decisions #120): dưới công tắc; thay vế «bật không thêm hàng» của #83 (phần còn lại của #83 giữ: ô «Giữ phòng đến» chỉ hiện khi bật) |
| Q8 | Phần về trễ không được đẩy thẻ khách: cảnh báo sức chứa + câu gợi ý đứng DƯỚI thẻ, lịch sử đổi phòng thành liên kết ngắn cạnh tiêu đề «Lưu trú» — hay giữ vị trí như màn thật (thẻ khách nhảy khi tải xong)? | không đẩy thẻ | ĐÃ CHỐT 2026-12-09 theo mẫu — áp ở #121 |

### v3.8 VIỆC ÁP DỤNG (sau khi dev chốt trên mẫu; áp bằng `/vibe` hoặc `pt-dev`, `pt-ui` không áp)

**Cách áp: CHỈ chuyển bố cục / lớp / scss vào template THẬT, KHÔNG chép đè template mẫu.** Template mẫu thiếu nhiều phần tử, binding, quyền và sự kiện của màn thật; TS của mẫu là giả.

| Tệp (`FE/src/app/features/main/reservation/`) | Chuyển gì từ mẫu | Rủi ro / việc kèm |
|---|---|---|
| `reservation.component.{ts,html}` | bộ cột gọn (cột gộp khai `hidden`), dòng phụ trong `#cellTpl`, nhãn `reservation.grid.colFolio`, ô lọc `findDateRange({ compact: true })`, `.rsl__money`, `.rsl__ico`; hàm đổi dấu cho «Đã thu» | test cột; cấu hình cột người dùng đã lưu vẫn giữ bộ cũ; giữ `findSelectApi` của Đối tác |
| `detail/reservation-detail.component.{ts,html}` — dải, lưới, bảng phòng, tab: **ĐÃ ÁP 2026-12-09 (decisions #121)** | xem ba dòng dưới + v3.10; tab Thanh toán / Lịch sử chỉ đổi hình thức, tab Thông tin đơn chia thẻ | test `reservation-detail-121.test.mjs`. Bản mẫu CHƯA xoá (dev còn xem) |
| `detail/reservation-detail.component.{ts,html}` — dải | CHỈ thêm lớp đậm cho dòng «Dự kiến còn thu» | test #111 |
| như trên — lưới | thứ tự chip (`ROOM_CHIP_KEYS`: id chip đang theo chỉ số — rà test); `headerClass` / `cellTone` cột hôm nay; lớp số phòng đang chọn + «›»; ẩn ô màu chú giải; `ng-template gSimpleHead="sel"` + chọn / bỏ cả trang (tôn trọng trần CF-10); phần lẻ cho «Loại phòng» trong `fitGrid` (nếu Q6) | test thứ tự chip, test chọn lô, `typeColumnWidth` |
| như trên — bảng phòng | thẻ khách, thẻ khung xương theo `room.guestCount`; vị trí cảnh báo và liên kết đổi phòng (nếu Q8) | giữ `LoadGate`, huỷ kết quả phòng cũ, `capacityText` / `noGuestText` thật |
| `create/reservation-create-form.component.{html,ts}` — **ĐÃ ÁP 2026-12-09 (decisions #120)**; module không SCSS riêng ⇒ hình thức là lớp `pms-*` ở `FE/src/styles.scss` (`.rsc__*` của mẫu → `pms-card-raised` · `pms-card-dot` · `pms-card-tint` · `pms-cards-dense(--side)` · `pms-cluster-nowrap` · `pms-grid-quad`) | tách khối «Đối tác và nguồn đặt» (khoá `reservation.create.step.source`), số đêm lên đầu khối lưu trú, hai hàng 4 ô chung khuôn cột (`.pms-grid-quad`), Ghi chú bỏ tiêu đề khối; 3 công tắc + ô phụ thuộc lên khối «Chọn phòng»; ĐT + Email; cột xếp sát; Tóm tắt gộp dòng; icon trong vòng tròn | `CREATE_FIELD_ORDER` và đích lỗi đã theo khối mới (`source`, `rooms`, `note`); test `reservation-create-120.test.mjs`. Bản mẫu Tạo đơn CHƯA xoá (đang chung thư mục với bản mẫu Chi tiết chờ chốt) |
| `i18n/{vi,en}.json` | đã thêm: `reservation.list.bookedAt`, `reservation.list.moneySub`, `reservation.create.sum.roomsGuests` (vòng 1); `reservation.list.moneySubService`, `reservation.list.moneySubPaid`, `reservation.batch.pickAll`, `reservation.panel.movedShort` (vòng 2) | `reservation.list.moneySub` hết dùng sau vòng 2 (chỉ thêm khoá, không xoá) |
| `features/sample/reservation/**`, dòng route | xoá sau khi áp | **ĐÃ XOÁ 2026-12-09 (decisions #127)** |

**Không được mất** (mọi phần tử / binding / quyền / sự kiện của template thật; đây là các nhóm mẫu KHÔNG vẽ hoặc vẽ giả):

| Màn | Giữ nguyên |
|---|---|
| Danh sách | `[host]` + `(rowClick)` của lõi; ngăn tiêu chí riêng `#otherSearch` + gợi ý 2 ký tự; hộp `filterError`; `#cellTpl` phần lọc nhanh; ô chọn API của Nhóm đối tác / Đối tác; quyền nút đầu trang và nút dòng; cột ẩn sẵn |
| Chi tiết — đầu hộp, dải | badge khách sạn đã đổi; nút theo quyền (`a.show`); khung xương `loadGate`; mờ + `aria-busy` khi nạp lại tiền; `retryMoney()` |
| Chi tiết — lưới | chế độ Sửa giá (dải hướng dẫn, ô nhập, thanh lưu, `onCellClick`, chọn đêm); `roomsFailed` + tải lại; `gridView.mark` / `dim`; nút «Xoá bộ lọc»; icon cần xếp lại; tooltip + chữ đọc màn hình của ô giá; câu vượt trần lô; phân trang máy chủ |
| Chi tiết — bảng phòng | bảng «Sửa giá»; thông báo khách sạn đã đổi; quyền (`plan.disabled`, `guestWriteAllowed`); `opBusy`; «Thử lại» lịch sử đổi phòng; `openRoomHistory()` lọc sẵn phòng; tick «Không có giấy tờ» (`toggleNoId`); menu khách |
| Chi tiết — tab khác | Thanh toán / Thông tin đơn / Lịch sử giữ nguyên CHỨC NĂNG (#121 chỉ đổi hình thức; Thông tin đơn chia thẻ, dòng vẫn từ `infoLines`) |
| Tạo đơn | `ct-select-for-api` Nhóm đối tác / Đối tác; bảng nổi khách có hồ sơ (`gPopover`, `useCustomer`); hộp «Giá tay» + `canManualPrice` + `manualError`; tooltip trống từng đêm; `stockFailed` / `stockLoading`; `stayWarnings`; `holdWarnText`; `topNote`; `loadGate`; `(keydown.enter)`; `inert` khi đang lưu; quyền Tạo đơn; `totalHidden`; ghi chú «chưa gồm thuế phí» |

### v3.9 Bản mẫu và ảnh

- **Đường dẫn:** `/manage/QUAN_TRI-2038/sample/reservation?view=list|detail|create&state=<ca>` (`bar=0` ẩn thanh chọn ca của dev; chỉ chạy ngoài production). Mã: `FE/src/app/features/sample/reservation/` + một dòng ở `sample.routes.ts`.
- **Ca `view=list`:** default (bộ cột gọn) · cot-day-du (so với màn thật) · nhieu · one · long · empty · loc-rong · loading · error · locked.
- **Ca `view=detail`:** default · dang-doi-phong · khach-canh-bao · khach-da-ra · chon-mot-phan · chon-het · xem-tat-ca · group (34 phòng) · an-danh · loi-tien · long (35 đêm) · hourly · debt · locked · empty · loading · error · tab-tt · tab-tin · tab-ls.
- **Ca `view=create`:** default · moi · chua-nhom · theo-gio · canh-bao · loi · doan · loi-may-chu · thieu-ngay-ht · loading · error · locked.
- **Ảnh vòng 2:** `.local/ui-snap/redesign-v3b-1/` · `redesign-v3b-2/` · `redesign-v3b-3/` (bản cuối). Ảnh `*-focus.jpg` là khung nhìn thật 1366×768; ảnh không có đuôi này được công cụ kéo cao để chụp cả phần cuộn. `*-click1.jpg` = sau khi bấm số phòng P.205.

**Kết quả đã xem trên ảnh (1366×768):**

| Màn | Kết quả |
|---|---|
| Danh sách, mặc định và `long` | không cuộn ngang; ô lọc đủ chữ; chữ dài cắt «…» có tooltip; tiền rất lớn xuống hai dòng |
| Chi tiết đơn | dải 2×4 như màn thật, «Dự kiến còn thu» đậm; chip «Chưa xếp», «Chưa có khách» thấy ngay cả ca đoàn; không cột tiền nào bị «Tổng» che dở; bấm P.205 thì đầu bảng và khách đổi theo |
| Tạo đơn | Tổng ước tính thấy không cuộn ở default, `doan`, `canh-bao`, `thieu-ngay-ht`, `loi-may-chu`. Ở `doan` (có Mã tham chiếu cọc) dòng Đặt cọc / Còn lại phải cuộn; ở `canh-bao` bảng phòng và Ghi chú phải cuộn một phần; ca mặc định thấy đủ cả Ghi chú |

**Cổng (chạy sau sửa cuối):** `npx ngc -p tsconfig.app.json --noEmit` thoát 0 · `node scripts/check-ui-rules.mjs` thoát 0, 0 vi phạm (package.json không có script `check:ui-rules`) · `fe-layout-lint` trên `features/sample/reservation` 0 lỗi, 1 cảnh báo UL13 (v3.5) · `node scripts/i18n-build.mjs` thoát 0.

**ui-snap:** lượt 1 và 2 thoát 0; lượt 3 thoát 1, chỉ do ca SO SÁNH `cot-day-du` (bề rộng cột của màn thật: một ô lọc «Tất cả» cắt không tooltip, lưới cuộn ngang). Các ca khác: 0 lỗi console, 0 lỗi mạng, không cuộn ngang trang, chữ cắt đều có tooltip. Khi đổi dòng chọn có cảnh báo dev NG0956 của Angular (vòng lặp nút thao tác theo giá trị), không ảnh hưởng hiển thị.

**Chưa kiểm:**
- Bấm ô «chọn tất cả» bằng chuột (công cụ không bấm được ô input ẩn); hai trạng thái đã chụp bằng `?state=`.
- Thứ tự Tab, độ mượt thực tế (ảnh tĩnh), bề rộng 1920 của vòng 2.
- Chưa chụp ở vòng 2: list `nhieu`, `one`, `empty`, `loc-rong`, `loading`, `error`, `locked` · detail `xem-tat-ca`, `long`, `hourly`, `debt`, `locked`, `empty`, `loading`, `error`, `tab-*` · create `moi`, `chua-nhom`, `theo-gio`, `loi`, `loading`, `error`, `locked`.

---

## Hộp Tạo đơn đặt phòng — bản thiết kế 2026-12-03

Chế độ: **trả nợ** cho màn đã có mã (`ui-debt.md` UI-06-02-2/6/7/8/9). GIỮ NGUYÊN tên trường, API (`GetFormContext`, `SearchPartnerGroups`, `SearchPartners`, `SearchCustomers`, `GetAvailability`, `GetPriceQuote`, `CreateReservation`), quyền (`Reservation/Create`), lệnh K01 và luồng `RequestId` (R-06-02-16, lessons #22). Bản thiết kế chỉ đổi TRÌNH BÀY: thứ tự, nhóm, vị trí, chữ gợi ý và trạng thái.

### 0. Vì sao màn này đi qua thiết kế
| Màn | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|
| M5 `ReservationForm` (F-06-02 M1 + M2) | > 12 ô · ≥ 3 nhóm · ô phụ thuộc (Trả ↔ Số giờ theo Kiểu thuê; Giữ đến theo Tạm giữ; Giá tay theo Số phòng; Nguồn khách theo Đối tác) · lưới con (bảng loại phòng có ô nhập) · dev yêu cầu (6 nhận xét) | 18 ô cố định + 2 ô × N loại phòng (+ 2 ô mỗi dòng mở Giá tay) · 4 nhóm (Thông tin đặt phòng · Chọn phòng · Người đặt · Thông tin thêm) · 0 tab |

### 1. Người dùng và việc chính
- **Actor:** Lễ tân (quyền `Reservation/Create`), ngồi ở quầy, dùng máy bàn hoặc laptop (màn 1366×768 khá phổ biến ở quầy), chủ yếu dùng bàn phím, thường vừa nghe điện thoại vừa nhập.
- **Hai tình huống chính** (nhận xét dev 1):
  1. **Khách gọi điện hoặc đến quầy.** Không có mã ngoài. Thứ tự hỏi tự nhiên: *ngày nào, mấy đêm* → *còn phòng gì, giá bao nhiêu* → *lấy mấy phòng* → *tên, số điện thoại*.
  2. **Chép đơn OTA, email hoặc đại lý.** Phiếu có sẵn *kênh* + *mã đặt phòng của kênh* + ngày + loại phòng + số lượng + tên khách. Lễ tân chép từ trên xuống, và mã kênh là thứ đối chiếu đầu tiên (một mã chỉ gắn được với một đơn, R-06-02-28).
- **Tần suất:** nhiều lần mỗi ca. Mỗi đơn cần nhập nhanh dưới 1 phút.
- **Lỗi hay gặp:** quên hoặc chọn sai Nguồn khách nên sai bảng giá (dev nhận xét 3; R-06-02-5, R-06-02-9). Gõ trùng mã OTA (R-06-02-28). Quên cả điện thoại lẫn email (R-06-02-18). Chọn vượt phòng trống (R-06-02-8). Thiếu giá (R-06-02-10). Nhận trước ngày hệ thống (R-06-02-6). Bấm nhầm «Đặt phòng & cập nhật» khi muốn đóng hộp (R-06-02-29).

### 1b. Bối cảnh và chuẩn ngành
- **Loại phần mềm:** PMS khách sạn, phân hệ Đặt phòng. Màn này là «tạo đặt phòng nhanh theo loại phòng» (chưa xếp phòng cụ thể, K01). Màn có tần suất cao nhất của lễ tân.
- **Các mẫu thiết kế thường gặp ở phần mềm cùng loại** `[AI-PROPOSED]` (hiểu biết chung, không viện dẫn sản phẩm cụ thể):

| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được ở khung này? | Cách áp dụng / vì sao không |
|---|---|---|---|
| Dải «lưu trú» trên cùng: kiểu thuê · đến · đi · số đêm | Mọi thứ phía dưới (tồn, giá) phụ thuộc khung ngày | Có | Hàng 2 của nhóm ①. Số đêm là ghi chú nổi dưới ô Trả |
| Mã kênh / mã đặt phòng ngoài và nguồn kênh nhập ĐẦU form khi chép đơn OTA | Chép theo thứ tự trên phiếu; mã là khoá đối chiếu, nhập sớm thì sửa sớm | Có (nhận xét dev 6) | Hàng 1 của nhóm ①, ngay sau Kiểu thuê |
| «Rate code / market / source» đứng cạnh khung ngày vì quyết định giá | Đổi là thấy giá đổi ngay, khó quên | Có (nhận xét dev 3) | Nguồn khách* đứng cuối hàng 2, ngay trên bảng; tiêu đề cột giá ghi tên nguồn khách |
| Lưới khả dụng theo loại phòng: liệt kê hết loại, chỉ nhập SỐ LƯỢNG | Không phải «thêm dòng»; thấy ngay loại nào còn | Có (nhận xét dev 2) | `g-simple-table` + `ct-numberbox .input-sm` (đang chạy) |
| Tóm tắt tổng luôn thấy (phòng · khách · đêm · tiền) | Đọc lại cho khách mà không phải cuộn | Có | Chân hộp `mat-dialog-actions`, luôn thấy |
| Tìm khách cũ theo tên HOẶC số điện thoại ngay trong ô nhập, không thấy thì dùng luôn chữ đã gõ | Không bắt chọn trước rồi nhập lại | Một phần (GAP lõi G3) | Gợi ý ≤ 3 hồ sơ dưới ô (đang chạy) |
| Tiết lộ dần: tuỳ chọn hiếm (tạm giữ, bữa sáng, đoàn, ghi chú) thu gọn | Form ngắn, ô quan trọng lên trên | Có | `g-section-accordion` (đang chạy) |
| Hai cột: trái nhập thông tin, phải bảng phòng (hoặc ngược lại) | Ở màn rộng không phải cuộn | Có, giới hạn | Phương án A: chỉ phần DƯỚI chia hai cột (`.g-sidebar`) |
| Gõ hoàn toàn bằng bàn phím, Enter để lưu | Lễ tân vừa nghe vừa gõ | Có | Thứ tự Tab = thứ tự thấy; Enter = «Đặt phòng & đóng» khi hợp lệ (đang chạy) |

### 2. Thiết kế

#### 2.1 Cách hiểu nhận xét dev 6 «Nguồn và mã cho lên trên»
- **Cách hiểu mặc định** `[AI-PROPOSED]`: «Nguồn» là **Nguồn đặt phòng** (`BookingStatusId`, nhãn kênh của MOD-01, R-06-02-22), «mã» là **Mã đặt phòng trực tuyến** (`OnlineCode`, R-06-02-28). Hai ô này đang nằm trong «Thông tin thêm» thu gọn nên bị khuất khi chép đơn OTA. Đưa lên **hàng 1**, ngay sau Kiểu thuê, nên vẫn giữ nhận xét dev 2 («nhập đầu tiên là ngày hay giờ»).
- **Các «mã» khác đã xét:**

| Mã | Đưa lên được? | Lý do |
|---|---|---|
| `OnlineCode`, mã của kênh | **Có, chọn** | Người dùng nhập, đi cặp với kênh, có kiểm trùng (R-06-02-28) |
| `BookingReference` (BK-năm-số) | Không | Máy chủ cấp khi lưu, người dùng KHÔNG nhập (R-06-02-14). Chỉ hiện ở toast thành công |
| Mã đối tác (`Partner.Code`) | Đã có | Ô Đối tác tìm theo mã HOẶC tên (VW-09). Chỉ cần thêm gợi ý «gõ mã / tên» |
| Mã hồ sơ khách | Không | Không phải ô nhập; người đặt tìm theo tên hoặc SĐT |

- **Cách hiểu thay thế** (dev chọn ở UI-06-02-10): «Nguồn» = Nguồn khách (bảng giá) và «mã» = mã đối tác. Khi đó hàng 1 đổi thành `Nguồn khách* · Đối tác* · Nguồn đặt phòng · Mã`, còn Kiểu thuê + Nhận + Trả xuống hàng 2.
- **Hai chữ «Nguồn» đứng gần nhau dễ nhầm.** Giữ nhãn đúng SRS và thêm gợi ý ngay trong ô để tách nghĩa: Nguồn đặt phòng = «Kênh khách đặt (điện thoại, OTA…)»; Nguồn khách (bảng giá) = «Quyết định bảng giá». Việc đổi nhãn hiển thị nêu ở UI-06-02-13.

#### 2.2 Thứ bậc thông tin
1. **Thông tin đặt phòng** (luôn hiện): kênh + mã, kiểu thuê, khung ngày, đối tác, nguồn khách (khoá giá) và thanh toán. Nhóm này chứa mọi ô bắt buộc trừ người đặt.
2. **Chọn phòng** (luôn hiện, cột trái của phần dưới): mọi loại phòng; chỉ nhập Số phòng (và sửa Người nếu cần).
3. **Người đặt** (luôn hiện, cột phải của phần dưới, CẠNH bảng): Họ tên*, Điện thoại, Email. Không còn bị bảng đẩy xuống dưới (nhận xét dev 5).
4. **Thông tin thêm** (thu gọn): chỉ các ô KHÔNG bắt buộc.
5. **Chân hộp** (luôn thấy): tổng + 3 nút.

#### 2.3 Phương án A — KHUYẾN NGHỊ: `dialog-xl` (960 px) · nhóm ① lưới 4 cột · phần dưới hai cột (bảng | người đặt) · CÓ footer

Hình phác đúng bề ngang: 1 ký tự ≈ 10 px, khung 96 ký tự ≈ 960 px. Chiều dọc là sơ đồ; số px thật ở mục 2.5. Dữ liệu trong hình chỉ để minh hoạ.
```
┌────────────────────────────────────────────────────────────────────────────────────────────────┐
│ ⊕ Tạo đơn đặt phòng                                                                         ✕  │
├────────────────────────────────────────────────────────────────────────────────────────────────┤
│  ▣ Thông tin đặt phòng                                                      * Trường bắt buộc  │
│  ┏━━━━━━━━━━┳━━━━━━━━━┓ ╭Nguồn đặt phòng─────╮ ╭Mã đặt phòng t.tuyến╮ ╭Thanh toán *────────╮   │
│  ┃▦Theo ngày┃◷Theo giờ┃ │Chọn…              ▾│ │# mã của kênh / OTA │ │Chọn…              ▾│   │
│  ┗━━━━━━━━━━┻━━━━━━━━━┛ ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯   │
│                                                                                                │
│  ╭Ngày giờ nhận *─────╮ ╭Ngày giờ trả *──────╮ ╭Đối tác *───────────╮ ╭Nguồn khách *───────╮   │
│  │03/12/2026 14:00   ▦│ │04/12/2026 12:00   ▦│ │Chọn… (gõ mã/tên)  ▾│ │Chọn…              ▾│   │
│  ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯   │
│  Từ ngày HT 03/12/2026  1 đêm                                         Theo nhóm của đối tác    │
│                                                                                                │
│  ▣ Chọn phòng                                                 ⟳  ▣ Người đặt                   │
│  ┌─────────────┬─────┬────────┬──────────────┬─────────┬──────┐  ╭Họ tên người đặt *────────╮  │
│  │Loại phòng   │Chứa │  Trống │ Giá/đêm—K.lẻ │Số phòng │Người │  │Gõ tên hoặc SĐT…          │  │
│  ├─────────────┼─────┼────────┼──────────────┼─────────┼──────┤  ╰──────────────────────────╯  │
│  │▌Loại A      │   2 │      5 │    900.000 ✎ │ [   1 ] │[  2 ]│                                │
│  │Loại B       │   2 │      3 │ từ 1.100.000 │ [   0 ] │[  0 ]│  ╭Điện thoại────────────────╮  │
│  │▌Loại C      │   3 │1 ⚠Vượt1│  1.300.000 ✎ │ [   2 ] │[  6 ]│  │☏                         │  │
│  │Loại D       │   2 │      4 │  ⚠ Thiếu giá │ [   0 ] │[  0 ]│  ╰──────────────────────────╯  │
│  │░Loại E      │   4 │    ⚠ 0 │      800.000 │ [   0 ] │[  0 ]│                                │
│  └─────────────┴─────┴────────┴──────────────┴─────────┴──────┘  ╭Email─────────────────────╮  │
│  Giá tay — Loại A                                                │@                         │  │
│  ╭Giá nhập tay (gồm thuế phí)─╮ ╭Lý do *─────────────────────╮   ╰──────────────────────────╯  │
│  │                        0 đ │ │                            │   Hồ sơ trùng: [Khách X·09…]    │
│  ╰────────────────────────────╯ ╰────────────────────────────╯                                 │
│                                                                                                │
│  ▸ ⚙ Thông tin thêm                                                                 Chưa nhập  │
├────────────────────────────────────────────────────────────────────────────────────────────────┤
│  3 phòng · 8 người · 1 đêm ·              (Huỷ)  (Đặt phòng & cập nhật)  [■ Đặt phòng & đóng]  │
│  Tổng ước tính (giá NET đã gồm thuế phí): 3.500.000 đ                                          │
└────────────────────────────────────────────────────────────────────────────────────────────────┘
```
Chú giải: `▌` = dòng đã chọn (tô nền `primary` ở MỌI ô của dòng). `░` = loại hết phòng trống (mờ, xếp cuối, Số phòng khoá). ~~`⚠Vượt1` = chip «Vượt 1»~~ — BỎ (dev chốt 2026-12-04, decisions #95: không đặt vượt). `✎` = nút «Giá tay» của dòng. `K.lẻ` là tên nguồn khách đang chọn (ở đây viết tắt cho vừa hình). `(…)` = nút viền / chữ, `[■ …]` = nút chính tô đặc.

**Biến thể Theo giờ** (chỉ những chỗ đổi):
```
│  ╭Ngày giờ nhận *─────╮ ╭Số giờ *────────────╮ ╭Đối tác *───────────╮ ╭Nguồn khách *───────╮   │
│  │03/12/2026 14:00   ▦│ │3                 ▴▾│ │Chọn… (gõ mã/tên)  ▾│ │Chọn…              ▾│   │
│  ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯   │
│  Từ ngày HT 03/12/2026  Trả lúc 17:00 03/12                           Theo nhóm của đối tác    │
│  │Loại phòng   │Chứa │  Trống │   Giá — K.lẻ │Số phòng │Người │   ← không có ✎, không khối Giá tay
│  │▌Loại A      │   2 │      5 │ Bảng giá giờ │ [   1 ] │[  2 ]│
│  3 phòng · 8 người · 3 giờ ·              (Huỷ)  (Đặt phòng & cập nhật)  [■ Đặt phòng & đóng]  │
│  Tổng ước tính: theo bảng giá giờ (tính khi lưu)                                               │
```

**«Thông tin thêm» khi mở** (chỉ ô không bắt buộc, lưới 4 cột):
```
│  ▾ ⚙ Thông tin thêm                                                     Tạm giữ · Có bữa sáng  │
│  ╭────────────────────╮ ╭Giữ phòng đến───────╮ ╭────────────────────╮ ╭────────────────────╮   │
│  │◯━ Tạm giữ phòng    │ │04/12/2026 10:00   ▦│ │◯━ Có bữa sáng      │ │◯━ Khách đoàn       │   │
│  ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯   │
│                         Chỉ để nhắc, không nhả                                                 │
│  ╭────────────────────╮ ╭Tên đặt phòng───────╮                                                 │
│  │◯━ Tự chuyển FOLIO  │ │                    │                                                 │
│  ╰────────────────────╯ ╰────────────────────╯                                                 │
│  ╭Ghi chú──────────────────────────────────────────────────────────────────────────────────╮   │
│  │                                                                                 0 / 2000│   │
│  ╰─────────────────────────────────────────────────────────────────────────────────────────╯   │
```
Công tắc là `ct-field type="toggle"` (không khung; khung trong hình chỉ để giữ lưới). «Giữ phòng đến» CHỈ hiện khi bật Tạm giữ (R-06-02-24), đứng ngay sau công tắc (E7). Công tắc «Tự động chuyển qua FOLIO Main» dùng nhãn đầy đủ; trong hình viết tắt cho vừa.

**Control lõi của từng phần tử (Phương án A):**

| Phần tử | Control / lớp lõi | Ghi chú |
|---|---|---|
| Đầu hộp | `g-dialog-header` `icon="add_business"` | Giữ như đang chạy |
| Thân | `mat-dialog-content` > `form.body-modal` | Giữ |
| Nhóm ① / ② / ③ | `section.g-fg` > `div.g-fg__head` > `h3` (`mat-icon` + chữ) | UL24: icon + tiêu đề. Nhóm ② có thêm nút ⟳ bên phải (`.g-cluster--between`) |
| Hai hàng nhóm ① | `div.g-form-row--4` | Lõi có sẵn `repeat(4, minmax(0,1fr))`, gap 24 / 12. Tự về 1 cột khi ≤ 960 px |
| Kiểu thuê | `ct-field type="choice"` `[hideLabel]="true"` `[ariaLabel]` `[icons]` | E8 / U15. Bản đang chạy dùng `[icons]` calendar_month / schedule. **ĐÃ THAY 2026-12-24** (D10, review UX) bằng công tắc «Thuê theo giờ» — xem mục v3.13 |
| Nguồn đặt phòng, Thanh toán, Nguồn khách | `ct-field type="select"` (`context.bookingStatuses` / `context.payments` / `groupOptions`) | Danh sách nhỏ, nạp một lần |
| Mã đặt phòng trực tuyến | `ct-field` (chữ) `prefixIcon="confirmation_number"` | ≤ 100 ký tự (R-06-02-28) |
| Nhận / Trả | `ct-field type="datetime"` | Cặp từ–đến CÙNG hàng (E7 / U14 / UL11) |
| Số giờ | `ct-field type="number"` | Nguyên 1–999 (decisions #73) |
| Đối tác | `ct-select-for-api` `[filteredOptions]` `placeholder="base.choose"` `[errorText]` | GAP G2: dùng thẳng control, giữ như đang chạy |
| Phần dưới hai cột | `div.g-sidebar` (lõi: `minmax(0,1fr) clamp(280px,30%,420px)`, gap 16; mẫu sống `doc-v3/examples/grids/grids-real-station-overview`) | Ở hộp 960 px: cột bảng ≈ 624 px, cột người đặt = 280 px. Tự về 1 cột khi ≤ 960 px |
| Bảng loại phòng | `g-simple-table dense` + `gSimpleCell` (available, price, count, guests) + `column.cellTone` | Bỏ `[footer]` (xem 2.9 điểm 5) |
| Ô Số phòng / Người | `ct-numberbox class="input-sm"` | ↑/↓ tăng giảm, `max` = trần CF-10 / CF-16 |
| Nút Giá tay | `g-button type="text" size="sm" iconOnly icon="edit"` + `ariaLabel` + `matTooltip` | Chỉ hiện khi thuê ngày và Số phòng > 0 |
| Khối Giá tay | `div.g-form-row--3` dưới bảng: `ct-field type="money" [maxDecimals]="0"` + `ct-field` lý do | GAP G4: không có dòng mở rộng |
| Còn trống / Vượt / Thiếu giá | `span.g-status.g-status--warn.g-status--sm` + `mat-icon` + `matTooltip` | Có sẵn |
| Người đặt (3 ô xếp dọc) | `div.g-form-row--1` + `ct-field prefixIcon` | |
| Gợi ý hồ sơ | `div.g-cluster` + `g-button type="text" size="sm"` (≤ 3) / `span.g-status.g-status--info` khi đã gắn | GAP G3 |
| Thông tin thêm | `g-section-accordion variant="outlined" defaultOpen="none"` + `ng-template gSection="more"` | Giữ |
| Ghi chú / cảnh báo | `div.g-note` (`--warn` / `--error`) | Giữ |
| Tải lần đầu / lỗi nạp | `g-skeleton` / `g-error-state compact` + Thử lại | E10 |
| Chân hộp | `mat-dialog-actions align="end"`: `span.g-flex-1.g-text--muted[aria-live=polite]` + 3 `g-button` | Đổi kiểu nút (xem 2.10) |

#### 2.4 Phương án B: `dialog-fullscreen` (EDIT FULL MODAL, E1–E10; UI-06-02-1 gốc của F-06-02)
Hình phác ở màn 1366 px (1 ký tự ≈ 14 px):
```
┌────────────────────────────────────────────────────────────────────────────────────────────────┐
│ ⊕ Tạo đơn đặt phòng                             (Đặt phòng & cập nhật) [■ Đặt phòng & đóng] ✕  │
│ Ngày hệ thống 03/12/2026 · 3 phòng · 8 người · 1 đêm · Tổng ước tính 3.500.000 đ    * bắt buộc │
├────────────────────────────────────────────────────────────────────────────────────────────────┤
│  ▣ Thông tin đặt phòng                                                      * Trường bắt buộc  │
│  ┏━━━━━━━━━━┳━━━━━━━━━┓ ╭Nguồn đặt phòng─────╮ ╭Mã đặt phòng t.tuyến╮ ╭Thanh toán *────────╮   │
│  ┃▦Theo ngày┃◷Theo giờ┃ │Chọn…              ▾│ │# mã của kênh / OTA │ │Chọn…              ▾│   │
│  ┗━━━━━━━━━━┻━━━━━━━━━┛ ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯   │
│                                                                                                │
│  ╭Ngày giờ nhận *─────╮ ╭Ngày giờ trả *──────╮ ╭Đối tác *───────────╮ ╭Nguồn khách *───────╮   │
│  │03/12/2026 14:00   ▦│ │04/12/2026 12:00   ▦│ │Chọn… (gõ mã/tên)  ▾│ │Chọn…              ▾│   │
│  ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯ ╰────────────────────╯   │
│  Từ ngày HT 03/12/2026  1 đêm                                         Theo nhóm của đối tác    │
│                                                                                                │
│  ▣ Chọn phòng  (≈ 900 px — thêm được cột «Thành tiền»)           ▣ Người đặt (≈ 400 px)        │
│  │Loại phòng│Chứa│Trống│Giá/đêm—K.lẻ│Số phòng│Người│Thành tiền│  Họ tên * · Điện thoại         │
│  │ … như phương án A, rộng hơn …                             │   Email · gợi ý hồ sơ           │
│                                                                                                │
│  ▸ ⚙ Thông tin thêm                                                       (KHÔNG footer — E3)  │
└────────────────────────────────────────────────────────────────────────────────────────────────┘
```
Control: `g-dialog-header` có nút ở slot `[actions]` (E3); dải tóm tắt `g-card g-card--band` + `ct-info layout="inline"` (E4); thân trong `g-card`; phần còn lại giống phương án A.

**So sánh:**

| | A — `dialog-xl` + footer (KHUYẾN NGHỊ) | B — `dialog-fullscreen`, nút ở đầu hộp |
|---|---|---|
| Ưu | Giữ cấu trúc hộp đang chạy (chế độ trả nợ), ít sửa mã và test. Dev đã xem bản xl và chỉ chê thứ tự / ô khuất, không chê cỡ hộp. Đúng tiền lệ dev duyệt «xl + `g-form-sections` + footer» (Hotel #7, 2026-11-22, ghi ở E1). Ở 1920 không bị trống trải. Vẫn thấy danh sách đơn phía sau. | Đúng mặc định E1 cho form phức tạp và đúng UI-06-02-1 đã duyệt 2026-11-21. Nút và tổng luôn ở đỉnh. Bảng rộng hơn, thêm được cột «Thành tiền». Ở 1366 cao hơn A khoảng 60 px dùng được. |
| Nhược | Lệch mặc định E1 / UI-06-02-1, cần dev xác nhận (UI-06-02-11). Bảng chỉ ≈ 624 px. | Đổi cấu trúc hộp (lệnh mở, bỏ footer, dải E4). Nút ở đầu hộp phải dùng `[actions]` gọi `save()` riêng vì luồng `RequestId` / ERR-DUP không khớp `createDialogSaveFlow`, nên lệch E3 «không tự viết luồng lưu». Ở 1920 các ô rộng ~450 px, khó đọc. Phải sửa nhiều test. |

**Khuyến nghị: A.** Nếu dev chọn B, nội dung, thứ tự Tab, mặc định và trạng thái giữ nguyên; chỉ khung hộp đổi.

#### 2.5 Ước lượng có vừa màn không (Phương án A)
Giả định: trình duyệt không toàn màn, có thanh tác vụ Windows. Vùng nhìn thấy ≈ 640 px (1366×768) và ≈ 950 px (1920×1080). Lõi giới hạn thân hộp `max-height: calc(100vh - 160px)` (`_custom.scss` dòng 6651). Ô nhập cao 36 px (nhãn nằm trên viền), hàng cách hàng 24, tiêu đề nhóm + khoảng ≈ 44, dòng bảng `dense` có ô `.input-sm` ≈ 40, đầu bảng ≈ 36, lề thân 20.

| Khối | px |
|---|---|
| Lề trên + tiêu đề ① | 20 + 44 |
| Hàng 1 + khoảng + hàng 2 + khoảng (ghi chú nổi nằm trong khoảng) | 36 + 24 + 36 + 24 |
| **Cộng tới hết nhóm ①** | **≈ 184** |
| Tiêu đề ② + đầu bảng | 44 + 36 |
| Mỗi loại phòng | 40 |
| Cột ③: tiêu đề + 3 ô (Họ tên · ĐT · Email) | 44 + 3 × 60 = 224 |
| Accordion đóng + khoảng | 24 + 48 |

- **1366×768:** thân tối đa ≈ 480 px. Tới hết nhóm ① là 184, phần dưới còn ≈ 276 px, đủ cho tiêu đề + đầu bảng + **≈ 5 loại phòng**. Cột ③ cần 224 < 276 nên **Họ tên*, Điện thoại, Email thấy hết**. ⇒ **Mọi ô bắt buộc thấy ngay, không cuộn**: Kiểu thuê, Thanh toán, Nhận, Trả, Đối tác, Nguồn khách, Họ tên, Điện thoại/Email, và Số phòng của 5 loại đầu (loại còn phòng xếp trước). Từ loại thứ 6 trở đi và phần «Thông tin thêm» phải cuộn thân hộp. Đầu hộp và chân hộp (tổng + nút) luôn thấy. Mỗi dải `g-note` hiện thêm (ngày hệ thống, khoá giờ, lỗi) lấy khoảng 48 px.
- **1920×1080:** thân tối đa ≈ 790 px, **không cuộn tới ≈ 12 loại phòng** kể cả accordion đóng.
- Bản đang chạy để ở 1366: 3 hàng ×3 + tiêu đề ≈ 264 px trước bảng, Người đặt nằm TRÊN bảng, nên chỉ thấy khoảng 3 loại phòng. Nếu thêm hàng Nguồn + Mã theo cách cũ thì chỉ còn khoảng 1 loại. Phương án A thấy được nhiều hơn 2 loại mà vẫn đưa thêm Nguồn và Mã lên trên.

#### 2.6 Nhóm, thứ tự ô (= thứ tự Tab), bắt buộc, mặc định
| # Tab | Nhóm | Ô | Control | `controlOptions` | Nhãn VI | Gợi ý / ví dụ | Bắt buộc | Mặc định | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | ① | `rentalType` | `ct-field type="choice"` hideLabel | `rentalType` | (aria) Hình thức thuê | Theo ngày / Theo giờ | Có | Theo ngày | «Theo giờ» khoá khi `!HasRoomHourBinding` (GAP G1) | R-06-02-3, R-06-02-11, nhận xét 2 |
| 2 | ① | `bookingStatusId` | `ct-field type="select"` | `bookingStatusId` | Nguồn đặt phòng | «Kênh khách đặt (điện thoại, OTA…)» | Không | Trống | Không ảnh hưởng giá | R-06-02-22, OQ-M06-004, nhận xét 6 |
| 3 | ① | `onlineCode` | `ct-field` + `prefixIcon` | `onlineCode` | Mã đặt phòng trực tuyến | «Mã của kênh / OTA — để trống nếu khách gọi trực tiếp» | Không | Trống | Cắt khoảng trắng; máy chủ kiểm trùng | R-06-02-28, nhận xét 6 |
| 4 | ① | `paymentId` | `ct-field type="select"` | `paymentId` | Hình thức thanh toán | Chọn… | Có | Trống (UI-06-02-14) | Chỉ tham khảo | R-06-02-3, R-06-02-22 |
| 5 | ① | `checkInTime` | `ct-field type="datetime"` | `checkInTime` | Ngày giờ nhận | ghi chú nổi «Từ ngày hệ thống dd/MM/yyyy» `[AI-PROPOSED]` | Có | Ngày hệ thống + giờ nhận chuẩn | ≥ ngày hệ thống | R-06-02-6, CF-07 |
| 6 | ① | `checkOutTime` (ngày) / `stayHours` (giờ) | `datetime` / `number` | như cũ | Ngày giờ trả / Số giờ | ghi chú nổi «n đêm» / «Trả lúc HH:mm dd/MM» | Có | Hôm sau + giờ trả chuẩn / 1 | Theo Kiểu thuê | R-06-02-6, decisions #73 |
| 7 | ① **[Thay 2026-12-03 — xem 9.1 dòng 28: Nhóm đối tác TRƯỚC, Đối tác lọc theo nhóm]** | `partnerId` | `ct-select-for-api` | (riêng) | Đối tác | «Chọn… (gõ mã hoặc tên)» | Có | Trống (UI-06-02-9: chờ BE trả `IsDefault`) | Chọn ⇒ đặt Nguồn khách | R-06-02-3, R-06-02-5 |
| 8 | ① **[Thay 2026-12-03 — xem 9.1 dòng 28: Nhóm đối tác TRƯỚC, Đối tác lọc theo nhóm]** | `partnerGroupId` | `ct-field type="select"` | `partnerGroupId` | Nguồn khách (bảng giá) | «Quyết định bảng giá»; ghi chú nổi «Theo nhóm của đối tác» / «Khác nhóm của đối tác (‹tên›)» | Có | Trống, hoặc nhóm của đối tác khi chọn đối tác | Khoá tra giá của cả bảng | R-06-02-5, R-06-02-9, nhận xét 3 |
| 9…(8+2N) | ② | `count`, `guests` mỗi dòng | `ct-numberbox .input-sm` | `row.options.*` | (cột) Số phòng / Người | ↑/↓ | Tổng Số phòng ≥ 1 | 0 / số phòng × sức chứa | Trần CF-10 / CF-16 | R-06-02-3/4/8/17/26 |
| (giữa) | ② | `✎` → `manualPrice`, `manualPriceReason` | `g-button` → `ct-field money` + `ct-field` | `row.options.*` | Giá nhập tay (đã gồm thuế phí) · Lý do | — | Lý do bắt buộc khi có giá tay | Trống | Chỉ thuê ngày, Số phòng > 0 | R-06-02-12, R-06-02-13 |
| sau bảng | ③ | `ordererFullName` | `ct-field` `prefixIcon="person"` | như cũ | Họ tên người đặt | «Gõ tên hoặc SĐT để tìm khách cũ» | Có (≤ 100) | Trống | Tìm hồ sơ (≤ 3 gợi ý) | R-06-02-18, R-06-02-21 |
| tiếp | ③ | `ordererPhone` | `ct-field` `prefixIcon="call"` | như cũ | Điện thoại | — | Một trong ĐT / Email | Trống | Cảnh báo mềm 9–15 số, câu R-06-02-20 | R-06-02-18/19/20 |
| tiếp | ③ | `ordererEmail` | `ct-field` `prefixIcon="mail"` | như cũ | Email | — | Một trong ĐT / Email | Trống | — | R-06-02-19 |
| tiếp | ④ | `isHold` → `holdUntil`, `isBreakfast`, `isVisitors`, `autoMoveToMain`, `bookingName`, `note` | toggle / datetime / text / textarea | như cũ | như i18n hiện có | «Chỉ để nhắc quá hạn, không tự nhả phòng» dưới Giữ đến | Không | tắt / trống | Giữ đến chỉ khi Tạm giữ | R-06-02-23/24, F-06-02 Giao diện |

- Hai ô Điện thoại / Email KHÔNG dùng `ct-textbox kind="phone"` / `kind="email"` của lõi. Hai `kind` này chuẩn hoá chữ khi rời ô (bỏ dấu chấm, gạch ngang, ngoặc; email đổi thành chữ thường), trái R-06-02-19 «lưu NGUYÊN VĂN». Giữ ô chữ thường như đang chạy.
- **Đếm:** nhóm ① có 8 ô, nhiều hơn hướng dẫn ≤ 7 một ô. Tôi giữ 8 vì hai hàng × 4 ô chia theo nghĩa (kênh + thanh toán / thời gian + giá). Tách thêm một tiêu đề sẽ tốn 44 px ở 1366 (xem mục 3).

#### 2.7 Hành vi khi đổi
| Đổi | Hệ quả trên màn | Nguồn |
|---|---|---|
| Kiểu thuê Ngày → Giờ | Ô Trả đổi thành Số giờ (giữ Nhận). Cột giá ghi «Theo bảng giá giờ», tiêu đề «Giá — ‹nguồn khách›». Ẩn ✎ và khối Giá tay; giá tay đã nhập vẫn giữ trong form nhưng coi là TẮT (không gửi). Quay lại Ngày thì hiện lại `[AI-PROPOSED]`. Tải lại tồn + giá; giữ Số phòng / Người theo `RoomTypeId`. Chân hộp: «n giờ» và «Tổng ước tính: theo bảng giá giờ (tính khi lưu)». | R-06-02-11 (giá tay không áp cho thuê giờ), decisions #73 |
| Chọn «Theo giờ» khi khoá | Trả về «Theo ngày». Hiện `g-note--warn` «Chưa thuê theo giờ được…» MỘT lần ngay dưới nhóm ① (khi chưa bấm thì chỉ có nhãn nút «Theo giờ (chưa cấu hình)»), để không chiếm 48 px thường trực `[AI-PROPOSED]` | UI-06-02-6 (nợ), GAP G1 |
| Nhận / Trả / Số giờ | Ghi chú «n đêm» / «Trả lúc…» cập nhật ngay. Sau 250 ms tải lại tồn + giá (gộp yêu cầu, huỷ lượt cũ), giữ số lượng. Đổi Nhận làm Trả ≤ Nhận ⇒ `[AI-PROPOSED]` (UI-06-02-15) tự đặt Trả = ngày Nhận + số đêm trước đó (≥ 1) lúc giờ trả chuẩn; mặc định hiện tại là KHÔNG tự đổi, chỉ báo lỗi «Ngày trả phải sau ngày nhận» dưới ô Trả. | R-06-02-6, R-06-02-7 |
| Nguồn đặt phòng | Không đổi giá, không tải lại bảng (nhãn tham khảo). | R-06-02-22 |
| Mã đặt phòng trực tuyến | Cắt khoảng trắng khi rời ô. Kiểm trùng ở máy chủ khi lưu; lỗi trùng hiện DƯỚI ô Mã (không chỉ ở dải đầu) và đặt con trỏ vào ô, chữ giữ đúng câu máy chủ R-06-02-28. | R-06-02-28 |
| Đối tác | Đặt Nguồn khách = nhóm của đối tác (thêm vào danh sách nếu chưa có). Ghi chú dưới Nguồn khách: «Theo nhóm của đối tác». Nếu Nguồn khách đổi thì tải lại giá ngay. Đổi Đối tác sau khi người dùng đã tự chọn nhóm khác ⇒ vẫn đặt theo nhóm của đối tác mới (R-06-02-5) và chỉ đổi ghi chú dưới ô. Không toast, không hộp xác nhận (bổ sung 2 «ít bước»). **[Thay 2026-12-03 — xem 9.1 dòng 28: Nhóm đối tác TRƯỚC, Đối tác lọc theo nhóm]** | R-06-02-5, decisions #73 |
| Nguồn khách | Tải lại giá ngay (giữ số lượng). Tiêu đề cột «Giá/đêm — ‹tên›». Khác nhóm của đối tác ⇒ ghi chú nổi `--warn` «Khác nhóm của đối tác (‹tên nhóm đối tác›)» `[AI-PROPOSED]`, để lễ tân thấy mình đang áp giá khác. **[Thay 2026-12-03 — xem 9.1 dòng 28: Nhóm đối tác TRƯỚC, Đối tác lọc theo nhóm]** | R-06-02-5, nhận xét 3 |
| Số phòng một dòng | Người = số phòng × sức chứa (trừ khi đã sửa tay). Trần ↑ của mọi dòng tính lại. Dòng > 0 tô nền ở MỌI ô (`cellTone` mọi cột). Hiện ✎ (thuê ngày). Chân hộp cập nhật (`aria-live`). Vượt tồn ⇒ chip «Vượt n» (tooltip + aria «Vượt n phòng trống»). Vượt CF-16 ⇒ dải lỗi dưới bảng. | R-06-02-4/8/17, decisions #73 |
| Người một dòng | Đánh dấu đã sửa tay. Người / phòng > sức chứa ⇒ cảnh báo mềm (tooltip ô Người, `g-text--warn`) `[AI-PROPOSED]` theo mặc định OQ-M06-002. | R-06-02-26 |
| Họ tên / Điện thoại | Sau 350 ms tìm hồ sơ, hiện ≤ 3 nút gợi ý dưới cột ③. Chọn ⇒ điền + nhãn «Đã gắn hồ sơ khách: ‹tên›» + «Bỏ gắn hồ sơ». | R-06-02-21, UI-06-02-8 |
| Tạm giữ | Bật ⇒ hiện «Giữ phòng đến» ngay sau. Tắt ⇒ ẩn và để trống. | R-06-02-24 |

#### 2.8 Trạng thái
| Trạng thái | Cách hiện | Control |
|---|---|---|
| Đang tải lần đầu (ngữ cảnh + danh mục) | Khung xương thay thân | `g-skeleton [rows]="8"` (giữ) |
| Lỗi nạp ngữ cảnh | Thay thân bằng `g-error-state compact` «Không tải được thông tin tạo đơn» + **Thử lại** (gọi lại `loadContext`); khoá nút Đặt phòng. Bản đang chạy chỉ có dải chữ, không có lối thử lại. | E10 |
| Chưa có ngày hệ thống | `g-note--error` đầu thân «Khách sạn chưa có ngày hệ thống»; khoá nút | R-06-02-16 |
| Bảng rỗng (chưa có loại phòng đang Sử dụng) | `g-empty-state compact` icon `meeting_room` «Khách sạn chưa có loại phòng đang Sử dụng.»; khoá nút | F-06-02 Giao diện |
| Đang tải lại tồn / giá | Giữ bảng cũ, `aria-busy` trên bảng, nút ⟳ dùng `[loading]` của `g-button` (đang chạy chỉ khoá nút). Lần đầu chưa có dòng ⇒ `g-skeleton [rows]="4"` | `g-button [loading]` |
| Tải tồn lỗi | `g-note--warn` trên bảng «Không tải được phòng trống… bấm Làm mới phòng trống» (giữ) | |
| Hết phòng (Trống ≤ 0) | Dòng mờ, xếp cuối, «0 / n · hết phòng» (tồn âm ⇒ «0 / n · vượt k»), ⚠ + tooltip «Hết phòng trống — không đặt thêm được»; Số phòng KHOÁ (dev chốt 2026-12-04, decisions #95 — bỏ «vẫn chọn được trong CF-16») | R-06-02-8 (đổi) |
| Thiếu giá | Chip «Thiếu giá» + tooltip câu `MissingMessage`. Chân hộp «Tổng ước tính: chưa đủ giá». Lưu ⇒ máy chủ chặn R-06-02-10; dải lỗi đầu thân liệt kê đêm thiếu, kèm câu «Bấm ✎ ở dòng để nhập giá tay» khi thuê ngày | R-06-02-10 |
| Chưa chọn Nguồn khách | Cột giá «—», MỘT dòng mờ trên bảng «Chọn nguồn khách để xem giá» (giữ) | bổ sung 1 |
| Chưa gán Tiền phòng theo ngày | `g-note--warn` ở ĐẦU nhóm ② (cạnh giá, không ở nhóm ①) | R-06-02-25 |
| Lỗi theo ô (bấm Lưu) | Câu dưới đúng ô; cuộn tới và đặt con trỏ vào ô lỗi đầu tiên theo thứ tự Tab; lỗi trong ④ thì tự mở ④ | E10, decisions #73 |
| Đang lưu | `form[inert]`, `aria-busy`; nút vừa bấm `[loading]`, các nút còn lại khoá | |
| Khách sạn đổi khi hộp mở | `g-note--error` đầu thân, khoá Đặt phòng, giữ giá trị | chốt 1 A-146 |
| Mất phản hồi / ERR-DUP / ERR-BUSY | Dải đầu thân (`warn`), giữ giá trị và `RequestId` | R-06-02-16, lessons #22 |
| Thành công | Đóng hộp + toast «Đã tạo đơn ‹BookingReference›» (cảnh báo máy chủ ⇒ `gSnack.warn`) | F-06-02 Giao diện |

#### 2.9 Luồng bàn phím
1. Mở hộp ⇒ con trỏ ở **Kiểu thuê** (ô đầu tiên, E10 + nhận xét 2) `[AI-PROPOSED]`, UI-06-02-12. ←/→ đổi Ngày/Giờ. Mặc định đang chạy là con trỏ ở ô Nhận.
2. Tab đi đúng thứ tự trên màn: Kiểu thuê → Nguồn đặt phòng (gõ chữ đầu để nhảy mục) → Mã → Thanh toán → Nhận → Trả / Số giờ → Đối tác (↓ mở danh sách ban đầu, gõ ≥ 2 ký tự để tìm) → Nguồn khách → bảng: [✎ nếu có] → Số phòng → Người của từng dòng từ trên xuống → Họ tên → Điện thoại → Email → nút gợi ý hồ sơ (nếu có) → tiêu đề «Thông tin thêm» (Enter/Space mở) → các ô trong ④ → nút chân hộp.
3. Trong bảng: ô số gõ thẳng, ↑/↓ tăng giảm, không xuống dưới 0, ↑ dừng ở trần.
4. **Enter** ở ô nhập một dòng ⇒ «Đặt phòng & đóng» khi form hợp lệ (giữ `onEnter`). Ô ghi chú, nút và ô chọn giữ nghĩa riêng của Enter. Form chưa hợp lệ thì Enter không làm gì; bấm nút mới hiện lỗi `[AI-PROPOSED]`, giữ như đang chạy.
5. **Esc** ⇒ đóng có hỏi «Bỏ thay đổi chưa lưu?» (bỏ qua khi đang mở ô chọn / lịch).

#### 2.10 Nút (chân hộp)
Thứ tự từ trái sang phải: **Huỷ** (`type="text" color="neutral"`) · **Đặt phòng & cập nhật** (`type="outlined"`, nút phụ) · **Đặt phòng & đóng** (tô đặc, nút CHÍNH, CUỐI cụm, `[loading]` khi lưu). Theo UI-06-02-7 [dev duyệt 2026-11-21] và R-06-02-29. Bản đang chạy để HAI nút tô đặc và nút chính không đứng cuối cụm, phải sửa.

#### 2.11 Chữ giao diện (vi; en dịch tương ứng)
| Khoá i18n | Chữ VI | Mới? |
|---|---|---|
| `reservation.create.step.stay` | Thông tin đặt phòng | có sẵn |
| `reservation.create.step.rooms` | Chọn phòng | có sẵn |
| `reservation.create.step.orderer` | Người đặt | MỚI |
| `reservation.create.step.more` | Thông tin thêm | có sẵn |
| `reservation.create.hint.bookingStatus` | Kênh khách đặt (điện thoại, OTA…) | MỚI (gợi ý trong ô) |
| `reservation.create.hint.onlineCode` | Mã của kênh / OTA — để trống nếu khách gọi trực tiếp | MỚI |
| `reservation.create.hint.partner` | Chọn… (gõ mã hoặc tên) | MỚI |
| `reservation.create.hint.partnerGroup` | Quyết định bảng giá | MỚI |
| `reservation.create.groupFromPartner` | Theo nhóm của đối tác | MỚI (ghi chú nổi) |
| `reservation.create.groupOverride` | Khác nhóm của đối tác ({{name}}) | MỚI (ghi chú nổi, tông cảnh báo) |
| `reservation.create.fromSystemDate` | Từ ngày hệ thống {{d}} | MỚI (ghi chú nổi dưới Nhận) |
| `reservation.create.hint.orderer` | Gõ tên hoặc SĐT để tìm khách cũ | MỚI |
| `reservation.create.hint.phone` | Chỉ dùng để liên hệ. SMS xác nhận chỉ gửi khi khách sạn bật quy tắc SMS và số có ít nhất 9 chữ số (labelTooltip ô Điện thoại — thay `phoneOnly`, dev 2026-12-03) |
| ~~`reservation.create.overbookShort`~~ | — | BỎ (dev 2026-12-04, không đặt vượt) |
| `reservation.create.manualHint` | Bấm ✎ ở dòng để nhập giá tay | MỚI (nối sau lỗi thiếu giá, thuê ngày) |
| `reservation.create.holdHint` | Chỉ để nhắc quá hạn, không tự nhả phòng | MỚI (F-06-02 Giao diện) |
| `reservation.create.loadRetry` | Thử lại | dùng mặc định của `g-error-state` nếu đủ |
| Lỗi | giữ nguyên `reservation.create.err.*` (đúng câu R-06-02-*) | — |

#### 2.12 Tiếp cận
- Thứ tự DOM = thứ tự thấy = thứ tự Tab. Ở `.g-sidebar`, cột bảng đứng TRƯỚC cột người đặt trong DOM.
- Kiểu thuê có `[ariaLabel]`. Bảng có `caption` (giữ). Nút icon-only (✎, ⟳) có `ariaLabel` + `matTooltip`.
- ⚠ hết phòng có `aria-label` / tooltip là câu đầy đủ (chip «Vượt n» đã BỎ — dev 2026-12-04). Màu chỉ dùng token theme (`g-status--warn`, `cellTone`), không màu cứng.
- Tổng ở chân hộp có `aria-live="polite"` (giữ). Lỗi đặt dưới ô và ô được đánh dấu `ng-invalid` (lõi tự làm).

### 3. Khác với khuôn mặc định (`ux/kinds`) và với F-06-02 Giao diện
| Điểm | Khuôn / bản duyệt | Đề xuất | Lý do | Luật liên quan |
|---|---|---|---|---|
| Cỡ hộp | Form phức tạp ⇒ `dialog-fullscreen` (E1 mở rộng 2026-11-21); UI-06-02-1 [dev duyệt 2026-11-21] fullscreen, nút ở đầu | `dialog-xl` + footer (A) | Bản đang chạy là xl (decisions #73); dev chưa chê cỡ hộp; E1 có tiền lệ dev duyệt xl + footer (Hotel #7) | E1, E3, UL10, UL14, UI-06-02-1 → UI-06-02-11 |
| Số ô một nhóm | ≤ 7 ô / nhóm (hướng dẫn `ui-design.prompt`) | Nhóm ① có 8 ô, 2 hàng × 4 | Thêm tiêu đề nhóm mất 44 px ở 1366 | C30 / UL24 vẫn đạt |
| Kiểu thuê không nhãn | F-06-02 Giao diện: «hideLabel không áp vì cần nhãn» | Giữ `hideLabel` + `ariaLabel` (như đang chạy) | Chữ nút «Theo ngày / Theo giờ» tự nói nghĩa; E8 / U15 / UL12 đòi `hideLabel` | E8, U15 |
| Vị trí Nguồn đặt phòng + Mã | F-06-02: phần «Thông tin đặt phòng»; decisions #73: trong ④ thu gọn | Hàng 1 nhóm ① | Nhận xét dev 6 | — |
| Thanh toán | decisions #73: hàng 2 cạnh Nguồn khách / Đối tác | Hàng 1 cột 4 | Cạnh kênh (thanh toán OTA ghi cùng chỗ trên phiếu); để Đối tác + Nguồn khách liền nhau ở hàng 2 | R-06-02-22 |
| Người đặt | decisions #73: hàng 3 TRƯỚC bảng | Cột phải CẠNH bảng (`.g-sidebar`) | Ở 1366 thấy được nhiều hơn 2 loại phòng mà người đặt vẫn không khuất | nhận xét 4, 5 |
| Hàng tổng của bảng | decisions #73: `[footer]` của `g-simple-table` | Bỏ; tổng chỉ ở chân hộp | Trùng với chân hộp; lấy lại 40 px ở 1366 | — |
| Giá nhập tay | UI-06-02-3 [dev duyệt]: hộp con M2 (một giá hoặc theo đêm) | Giữ khối dưới bảng (đang chạy), chỉ MỘT giá | Đã đổi ở decisions #73; giá theo từng đêm `ManualPrices` vẫn là nợ | GAP G4, ui-debt |
| Nguồn khách trước khi chọn đối tác, sửa tự do | R-06-02-5: chỉ hiện sau khi chọn đối tác; chỉ đọc nếu thiếu mã `M06-F02-OVERRIDE_PRICE_GROUP` | Giữ như bổ sung 1 (dev); mã quyền CHƯA có ở BE / FE (grep không thấy) | Dev chốt bổ sung 1; luật quyền là nghiệp vụ, tôi không đổi | R-06-02-5, [NEEDS CONFIRMATION: có làm mã OVERRIDE_PRICE_GROUP không] |
| Giá tay không kiểm mã quyền | R-06-02-12: `M06-F02-SET_MANUAL_PRICE` | Không đổi (không thấy mã quyền ở mã) | Ngoài phạm vi trình bày | R-06-02-12, [NEEDS CONFIRMATION] |
| Dải tóm tắt / cọc % / tổng tách thuế | F-06-02 Giao diện: dải «Ngày hệ thống…», «Tổng chưa thuế phí», «Cọc theo %» | Không có dải; ngày hệ thống thành ghi chú dưới Nhận; không cọc (A-104); tổng tách là nợ UI-06-02-5 | A-104, chốt 5 A-146 | E4 (chỉ áp fullscreen) |
| Giá tay không kiểm mã quyền | R-06-02-12: `M06-F02-SET_MANUAL_PRICE` | ĐÃ LÀM 2026-12-04 (dev chốt câu 1 — `SetManualPrice`, sso-122; dòng trên giữ làm vết) | decisions #96 | R-06-02-12 |
| Màu hiển thị lịch (UI-06-02-6) | F-06-02: ô chọn bảng màu cố định | CHƯA có ở hộp Tạo đơn theo loại phòng (chỉ Sơ đồ phòng gửi `ColorVisitors`) | Bản 2 canvas không có ô này — [NEEDS CONFIRMATION: dev duyệt bỏ ở hộp Tạo đơn?] (review #23) | UI-06-02-6 |
| Ngày riêng theo dòng (UI-06-02-4) | F-06-02: nút «Ngày riêng» ở dòng | Mọi dòng dùng khung lưu trú chung (`CheckInTime` / `CheckOutTime` của dòng gửi null) | ĐÓNG — dev chốt 2026-12-04 (decisions #106 mục 10): lúc tạo mọi phòng chung MỘT khối ngày-giờ; khác ngày theo phòng sửa ở Chi tiết đơn (review #23) | UI-06-02-4 |
| Giá tay THEO ĐÊM (UI-06-02-3) | F-06-02: hộp con M2 một giá HOẶC lưới theo đêm | CHƯA có lưới theo đêm ở hộp Tạo đơn (chỉ MỘT giá); máy chủ đã nhận `ManualPrices` và kiểm quyền | Nợ GAP G4 — [NEEDS CONFIRMATION: dev duyệt bỏ / làm sau?] (review #23) | UI-06-02-3 |
| «Thêm mới người đặt» (UI-06-02-8) | F-06-02: nút mở form khách F-03-03 | CHƯA có — người đặt mới = chữ đã gõ (không tạo hồ sơ) | [NEEDS CONFIRMATION: dev duyệt bỏ?] (review #23) | UI-06-02-8 |
| Cảnh báo đơn trùng (đối tác / điện thoại, khoảng ngày) | F-06-02 UI-06-02-5 (cảnh báo mềm) | CHƯA LÀM (máy chủ chưa trả, FE chưa hiện) — ghi backlog | review #22 | UI-06-02-5 |

### 4. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
```yaml
  - name: ReservationForm
    type: master-detail-dialog
    dialog: { size: xl, variant: primary }      # phương án B ⇒ size: fullscreen
    nodes:
      - kind: form
        title: "Thông tin đặt phòng"
        nodes:
          - [ { field: rentalType, control: choice, key: ERentalType }, { field: bookingStatusId, control: select, key: bookingStatuses }, { field: onlineCode, control: text }, { field: paymentId, control: select, key: payments } ]
          - [ { field: checkInTime, control: datetime }, { field: checkOutTime, control: datetime }, { field: partnerId, control: select-api, apiUrl: api/main/Reservation/SearchPartners }, { field: partnerGroupId, control: select, key: partnerGroups } ]
      # bố cục hai cột .g-sidebar: chưa có từ vựng SLS cho «khối đặt cạnh khối» ⇒ analyst ghi GAPS, mã FE bọc tay bằng lớp lõi
      - kind: readonly-table
        title: "Chọn phòng"
        columns: [ roomTypeName, guestNumber, available, price, count, guests ]
        rowExpand: [ { field: manualPrice, control: money }, { field: manualPriceReason, control: text } ]
      - kind: form
        title: "Người đặt"
        nodes: [ { field: ordererFullName, control: text }, { field: ordererPhone, control: text }, { field: ordererEmail, control: text } ]
      - kind: form
        title: "Thông tin thêm"     # g-section-accordion
        nodes:
          - [ { field: isHold, control: toggle }, { field: holdUntil, control: datetime, showWhen: isHold }, { field: isBreakfast, control: toggle }, { field: isVisitors, control: toggle } ]
          - [ { field: autoMoveToMain, control: toggle }, { field: bookingName, control: text } ]
          - { field: note, control: textarea, rows: 2 }
```

### 5. CẦN CONTROL MỚI (GAP lõi — đã làm vòng bằng control có sẵn)
| Mã | Tên đề xuất | Dùng cho | Vì sao control có sẵn chưa đủ | Phương án vòng hôm nay | Tái dùng |
|---|---|---|---|---|---|
| G1 | `ct-choice-group [disabledValues]` (+ lý do tooltip từng nút) | «Theo giờ» khi `!HasRoomHourBinding` | `ct-choice-group` chỉ có `dataSource/valueField/nameField/optionFormat/icons/size/ariaLabel/hideLabel/stretch`, không khoá TỪNG nút (đã đọc `ct-choice-group.component.ts:36-50`) | Nhãn «Theo giờ (chưa cấu hình)» + trả về «Theo ngày» + ghi chú (UI-06-02-6) | Mọi enum 2–5 giá trị có lựa chọn phụ thuộc cấu hình |
| G2 | `ct-field type="select-api"` chuyển `placeholder` + danh sách ban đầu | Ô Đối tác | Theo catalog, `select-api` chỉ có `apiUrl/valueField/nameField/selectedLabel/multiline/selectedItems/dependsOn/dependsParam` | Dùng thẳng `ct-select-for-api [filteredOptions] placeholder` (UI-06-02-7) | Mọi ô chọn tìm qua API trong form |
| G3 | Ô nhập tự do + gợi ý từ API (combobox CVA, «dùng chữ đã gõ») | Họ tên / SĐT người đặt | `ct-autocomplete-api` không CVA, giữ `searchControl` riêng, chỉ phát `itemSelected` nên chữ tự gõ không vào form (đã đọc `ct-autocomplete-api.component.{ts,html}`) | Ô chữ thường + ≤ 3 nút gợi ý (UI-06-02-8) | Customer, Complaint, Guest |
| G4 | Dòng mở rộng của `g-simple-table` (template chi tiết dưới dòng) | Giá tay ngay dưới dòng loại phòng | `g-simple-table` không có input mở rộng dòng (đã đọc các `input()` dòng 59-110) | Khối Giá tay dưới bảng theo loại phòng (UI-06-02-2) | Bảng nhập trong form ở mọi module |

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI (không chặn màn này; điều phối ghi `_pending`, lõi quyết)
| Tên đề xuất | Vì sao hay (người dùng được gì) | Mẫu ở phần mềm cùng loại | Phương án vòng hôm nay | Module dùng lại được |
|---|---|---|---|---|
| `g-simple-table [rowTone]` (tô cả dòng) | Dòng đã chọn nổi rõ, khỏi khai `cellTone` lặp ở mọi cột | Lưới khả dụng tô dòng đã chọn | Khai cùng hàm `cellTone` cho MỌI cột | Reservation, Folio, Kho |
| G1 · G2 · G3 · G4 ở mục 5 | (như trên) | (như trên) | (như trên) | (như trên) |
| `SimpleTableColumn` cho phép tiêu đề `ellipsis` + `title` | «Giá/đêm — ‹tên nguồn khách dài›» không đẩy cao đầu bảng | — | Để xuống 2 dòng; tooltip giá đã có | Mọi bảng có tiêu đề động |

### 6. Điểm cần dev quyết
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) | Trạng thái |
|---|---|---|---|
| UI-06-02-10 | «Nguồn và mã» = Nguồn đặt phòng (`BookingStatusId`) + Mã đặt phòng trực tuyến (`OnlineCode`), đưa lên hàng 1 ngay sau Kiểu thuê | (a) Hai ô này đứng TRƯỚC Kiểu thuê: Kiểu thuê không còn là ô đầu, trái nhận xét 2. (b) «Nguồn» = Nguồn khách, «mã» = mã đối tác: hàng 1 = Nguồn khách · Đối tác · Nguồn ĐP · Mã; ngày xuống hàng 2 | đã chốt 2026-12-03 (dev chốt theo mặc định) |
| UI-06-02-11 | Phương án A: `dialog-xl` + footer + phần dưới hai cột (`.g-sidebar`) | Phương án B: `dialog-fullscreen`, nút ở đầu hộp, dải E4; đúng UI-06-02-1 nhưng đổi cấu trúc hộp, luồng lưu `RequestId` phải đi qua `[actions]`, ở 1920 bị trống | đã chốt 2026-12-03 (dev chốt theo mặc định) |
| UI-06-02-12 | Mở hộp ⇒ con trỏ ở Kiểu thuê (ô đầu tiên) | Giữ ở Nhận (như đang chạy; nhanh hơn một Tab với đơn gọi điện) / ở Nguồn đặt phòng (nhanh nhất với đơn OTA) | đã chốt 2026-12-03 (dev chốt theo mặc định) |
| UI-06-02-13 | Giữ nhãn SRS «Nguồn đặt phòng» / «Nguồn khách (bảng giá)», thêm gợi ý trong ô để tách nghĩa | Đổi nhãn hiển thị Nguồn đặt phòng thành «Kênh đặt phòng» (chỉ i18n): hết nhầm nhưng lệch chữ SRS và hộp Sửa đơn | đã chốt 2026-12-03 (dev chốt theo mặc định) |
| UI-06-02-14 | Nguồn đặt phòng và Thanh toán mặc định TRỐNG (giữ luật; Thanh toán bắt buộc chọn) | Nhớ lựa chọn gần nhất của người dùng trong phiên (bộ nhớ trang): ít bấm hơn nhưng dễ mang nhầm kênh / thanh toán của đơn trước | đã chốt 2026-12-03 (dev chốt theo mặc định) |
| UI-06-02-15 | Đổi Nhận làm Trả ≤ Nhận ⇒ KHÔNG tự đổi, báo lỗi dưới ô Trả | Tự dời Trả = Nhận + số đêm trước đó (≥ 1) lúc giờ trả chuẩn: ít gõ hơn nhưng ngày Trả thay đổi khi người dùng không để ý | đã chốt 2026-12-03 (dev chốt theo mặc định) |
| UI-06-02-16 | Bỏ hàng tổng `[footer]` của bảng, tổng chỉ ở chân hộp | Giữ hàng tổng: số nằm thẳng cột nhưng tốn 40 px ở 1366 (mất một loại phòng nhìn thấy) | đã chốt 2026-12-03 (dev chốt theo mặc định) |
| UI-06-02-17 | Chân hộp giữ chữ «Tổng ước tính (giá NET đã gồm thuế phí): x đ» (chốt 5 A-146), cho xuống 2 dòng ở 960 px | Rút thành «Tổng ước tính: x đ ⓘ», phần «(giá NET đã gồm thuế phí)» vào tooltip: một dòng, nhưng chữ chốt bị ẩn | đã chốt 2026-12-03 (dev chốt theo mặc định) |

### 7. Tự kiểm
- Luật đã đối chiếu: E1 (lệch, nêu ở mục 3 / UI-06-02-11) · E3 (A có footer, đúng «Footer theo cỡ hộp»; một nút chính cuối cụm) · E4 (chỉ áp fullscreen, B có) · E6 / U24 (nhịp 24 / 12 của `.g-form-row--4`, `.g-fg`; không dùng `g-mt-*` / `g-gap-*` giữa các hàng, UL21) · E7 / U14 / UL11 (Nhận–Trả cùng hàng; Tạm giữ đứng trước Giữ đến) · E8 / U15 / UL12 (Kiểu thuê `hideLabel` + `ariaLabel`) · E9 / U18 (không tự tính chiều cao cuộn; bảng không có vùng cuộn riêng) · E10 (skeleton / error-state / con trỏ ô đầu / Esc) · C30 / UL24 (4 nhóm theo nghĩa, mỗi nhóm có icon + tiêu đề) · UI-04 (không CSS riêng, không màu cứng, không `!important`; chỉ dùng lớp lõi `.g-form-row--4`, `.g-sidebar`, `.g-fg`, `.g-note`, `.g-status`).
- Số đo: 18 ô cố định + 2N trong bảng. Mọi ô bắt buộc của lệnh (R-06-02-3: `PartnerId`, `PaymentId`, `RentalType`, `OrdererFullName`, ĐT hoặc Email, tổng `Count` ≥ 1) + `PartnerGroupId` (bắt buộc ở form, bổ sung 1) đều nằm ở phần LUÔN HIỆN. ④ chỉ chứa ô không bắt buộc. Mọi trường của `CreateReservationCommand` mà form gửi đều có chỗ (`ColorVisitors` không có ô, như bản đang chạy).
- `grep -nE '\$\{|\{\{|⟦'` trên tệp này: chỉ khớp các khoá i18n có tham số `{{n}}` / `{{name}}` / `{{d}}` ở bảng 2.11 (cú pháp tham số thật của ngx-translate, không phải chỗ giữ chỗ của khuôn). Không còn chỗ giữ chỗ `{…}` nào của khuôn.

### 8. VIỆC ÁP DỤNG (thay đổi so với bản đang chạy — áp bằng `/vibe` SAU khi dev duyệt)
**(i) Chỉ FE (HTML / TS):**

| Tệp | Thay đổi | Cách làm (control / lớp có sẵn) | Rủi ro |
|---|---|---|---|
| `create/reservation-create-form.component.html` | Nhóm ①: thay 3 hàng `.g-form-row--3` bằng 2 hàng `.g-form-row--4`. Hàng 1: `rentalType` · `bookingStatusId` · `onlineCode` · `paymentId`. Hàng 2: `checkInTime` · `checkOutTime`/`stayHours` · `partnerId` · `partnerGroupId`. Thêm `data-field` cho `bookingStatusId`, `onlineCode` | `ct-field`, `ct-select-for-api` giữ nguyên tham số | Thứ tự Tab đổi, cần cập nhật test |
| idem | Bỏ `bookingStatusId`, `onlineCode` khỏi `ng-template gSection="more"`. Hàng ④ thành: Tạm giữ · Giữ đến (khi bật) · Có bữa sáng · Khách đoàn / Tự chuyển FOLIO · Tên đặt phòng / Ghi chú. Thêm `note` «Chỉ để nhắc quá hạn…» dưới Giữ đến | `.g-form-row--4`, `ct-field type="toggle"` | — |
| idem | Bọc «Chọn phòng» + «Người đặt» trong `div.g-sidebar`: con 1 = `section.g-fg[data-section=rooms]`, con 2 = `section.g-fg[data-section=orderer]` (tiêu đề «Người đặt», icon `person`; 3 ô trong `.g-form-row--1`; gợi ý hồ sơ / nhãn đã gắn chuyển vào đây) | Lớp lõi `.g-sidebar` | `.g-sidebar` về 1 cột khi viewport ≤ 960 px (cũng là ngưỡng `.g-form-row--4`), chấp nhận |
| idem | Tiêu đề nhóm dùng `div.g-fg__head` > `h3` (mẫu `api-form-groups`); nhóm ② để nút ⟳ trong `.g-cluster--between`, thêm `[loading]="stockLoading"` | `g-button [loading]` | Kiểm UL24 sau khi sửa |
| idem | `g-simple-table`: bỏ `[footer]` + `footerLabelColumn` (UI-06-02-16); chip vượt dùng `overbookShort` + tooltip câu đủ | — | Test hàng tổng (nếu có) phải bỏ |
| idem | `hourLocked`: chỉ hiện `g-note` sau khi người dùng chọn «Theo giờ» bị khoá. `noBinding`: chuyển xuống đầu nhóm ② | cờ trong TS | — |
| idem | Ghi chú nổi: dưới Nhận «Từ ngày hệ thống…»; dưới Nguồn khách «Theo nhóm của đối tác» / `--warn` «Khác nhóm của đối tác (…)»; dưới ĐT câu R-06-02-20 khi có ĐT đúng định dạng và Email trống | `[note]` + `noteMode` của `ct-field` | Câu R-06-02-20 dài ⇒ dùng `.g-field__note` trong luồng (E6), không ghi chú nổi |
| idem | Lỗi nạp: thay `topNote` lỗi ngữ cảnh bằng `g-error-state compact` + `(retry)` = `loadContext()`. Bảng rỗng: `g-empty-state compact` | `@ui/states` | Kiểm tên output retry của `g-error-state` |
| idem | Chân hộp: Huỷ (text) · «Đặt phòng & cập nhật» `type="outlined"` · «Đặt phòng & đóng» tô đặc CUỐI cụm; `[loading]` theo nút đã bấm | `g-button` | — |
| `create/reservation-create-form.component.ts` | `refreshTable()`: thêm `cellTone` (tô `primary` khi `count > 0`, `muted` khi hết phòng) cho MỌI cột; bỏ `roomFooter`. `refreshMore()`: bỏ thanh toán / nguồn khỏi `summary`, bỏ `incomplete: !v.paymentId` (Thanh toán không còn trong ④). Thêm getter ghi chú nguồn khách (so `partnerGroupId` với nhóm của đối tác đã chọn — cần giữ `partnerGroupId` của mục đối tác lúc chọn). Thêm cờ «đã thử chọn Theo giờ». Lỗi trùng `OnlineCode` từ máy chủ ⇒ `errorAt` = `stay`, đặt con trỏ ô `onlineCode` | — | NOT VERIFIED: máy chủ có trả `field` = `onlineCode` cho lỗi trùng hay không; không có thì vẫn để ở dải đầu |
| `reservation.create.util.ts` | `CREATE_FIELD_ORDER` = `rentalType, bookingStatusId, onlineCode, paymentId, checkInTime, checkOutTime, stayHours, partnerId, partnerGroupId, count, ordererFullName, ordererPhone, ordererEmail`. `CREATE_FIRST_FIELD` = `rentalType` (nếu UI-06-02-12 theo mặc định). `errorSection('payment')` ⇒ `stay` | — | Test node của util (`errorSection`, `errorFocus`, thứ tự) phải sửa theo |
| idem / TS | Thuê giờ: không gửi giá tay của dòng đang mở (coi như tắt) để không vướng lỗi `manualHour` ở khối đang ẩn | `rowsToDraftLines` nhận `rentalType` | NOT VERIFIED: hiện bản đang chạy có gửi giá tay khi thuê giờ không |

**(ii) Kéo theo spec / i18n:**

| Tệp | Thay đổi |
|---|---|
| `FE/.../reservation/i18n/vi.json` + `en.json` | Thêm các khoá MỚI ở bảng 2.11 (đủ vi + en) |
| `_contracts/modules/Reservation/screens.yaml` (khối `ReservationForm`) | Đổi `nodes` theo mục 4; sửa chú thích thứ tự Tab; thêm khối `form` «Người đặt»; ④ bỏ `bookingStatusId`, `onlineCode` (qua `spec-update`) |
| `_contracts/modules/Reservation/ui-debt.md` | Dòng UI-06-02-2: ghi bố cục mới (hai cột `.g-sidebar`); thêm nợ G4 «giá tay dưới dòng» và `[rowTone]` nếu dev duyệt đề xuất lõi |
| `_contracts/modules/Reservation/_session/decisions.md` | Thêm một dòng cuối bảng khi dev chốt UI-06-02-10…17 |
| `api.yaml` | KHÔNG đổi |

GIỮ NGUYÊN tên trường, route, API, quyền, lệnh K01, `RequestId`, cách chia `Adults` theo phòng (decisions #73 điểm 3).

### 9. Bản 2 — bố cục khối theo canvas dev duyệt 2026-12-03

> **ĐÃ BỊ THAY 2026-12-09** bởi bố cục dev chốt trên bản mẫu (mục v3.2, decisions #120). Giữ mục này làm lịch sử; nhãn nút, thứ tự khối và «Tùy chọn thêm» ở đây KHÔNG còn đúng.

Nguồn: canvas Claude Design dev duyệt (`Main.dc.html`, chỉ lấy bố cục — không chép style / màu / select gốc / nút −/+). **Ghi đè Phương án A** (mục 2.3, 2.6, 4, 8) ở các điểm dưới; các điểm khác của Phương án A giữ (UI-06-02-12…17, chữ giao diện 2.11, hành vi 2.7, trạng thái 2.8). decisions #75.

**Bố cục** (hộp `dialog-2xl`, lưới hai cột `.g-sidebar` — cột phải `clamp(280px, 30%, 420px)` ≈ 340 px; mỗi khối `section.g-card.g-fg` có viền; đầu khối `.g-cluster--between` = icon + tiêu đề (SỬA 2026-12-04: BỎ số `.g-badge` — dev chốt câu 2 của review) + phần phải):

| Cột | Khối | Nội dung (thứ tự = thứ tự Tab) | Control / lớp lõi |
|---|---|---|---|
| Trái | **1 Thời gian lưu trú** | Đầu khối phải: Theo ngày / Theo giờ. Hàng: Nhận* · chip «n đêm →» · Trả* (Theo giờ: Số giờ). Hàng: Đối tác* · Nguồn khách (bảng giá)*. Dải `g-note--warn` MỘT lần khi có loại thiếu giá (nêu lý do: nguồn khách khác nhóm của đối tác). Hàng: Nguồn đặt phòng (ghi chú «kênh khách đặt») · Mã đặt phòng trực tuyến (OTA) | `ct-field type="choice" [stretch]="false"`; `.g-row` + `.g-col` + `.g-badge` (lõi chưa có lưới `1fr auto 1fr`); `ct-select-for-api [filteredOptions]`; `ct-field type="select"`; `.g-form-row--2` |
| Trái | **2 Chọn phòng** | Đầu khối phải: «Còn trống N phòng · dd/MM – dd/MM» + ⟳ (`.pms-title-action`). Bảng: Loại phòng (tên đậm + «Sức chứa n người» — bỏ cột Sức chứa) · Còn trống «n phòng» · Giá / đêm (thiếu giá ⇒ chữ nhỏ «Chưa có giá»; ✎ mở hộp giá tay) · Số phòng · Số người. Chưa chọn Nguồn khách ⇒ ẩn bảng, `g-empty-state` yêu cầu chọn | `g-simple-table dense fixed` + `gSimpleCell`; ô số `ct-numberbox .input-sm` (bộ chọn «− n +» chỉ là đề xuất lõi — phiếu mục 9) |
| Phải | **3 Người đặt** | Họ tên hoặc SĐT* · Điện thoại · Email · Tên đặt phòng (ghi chú «mặc định theo người đặt» — trống ⇒ gửi họ tên người đặt [AI-PROPOSED]) · Hình thức thanh toán* | `ct-field` `.g-form-row--1` |
| Phải | **Tóm tắt đơn** (không số) | Lưu trú «dd/MM → dd/MM · n đêm» · Phòng · Khách (nhãn trái / giá trị phải) · vạch ngăn · Tổng ước tính (chữ to) + «giá NET đã gồm thuế phí» · gợi ý: chưa chọn phòng ⇒ «Chọn ít nhất 1 phòng để tiếp tục»; phòng thiếu giá ⇒ cảnh báo | `.g-cluster--between`, `.g-fg-title--rule`, `.g-h4`, `g-note` (không cần component riêng) |
| Trái (dưới) | **4 Tùy chọn thêm** | LUÔN HIỆN: công tắc 2 cột (Có bữa sáng · Khách đoàn · Tự động chuyển qua FOLIO Main · Tạm giữ phòng); bật Tạm giữ ⇒ Giữ phòng đến + «Chỉ để nhắc quá hạn…»; Ghi chú | `ct-field type="toggle"` `.g-form-row--2`; con thứ ba của lưới ⇒ nằm dưới cột trái |
| — | Chân hộp | Chỉ Huỷ · «Đặt phòng & cập nhật» (viền) · «Đặt phòng & đóng» (chính, cuối cụm) — bỏ dòng tổng (đã lên Tóm tắt đơn) | `g-button` |

**Thứ tự Tab** (`CREATE_FIELD_ORDER` — SỬA 2026-12-04 theo dev chốt câu 2 của review: MỘT thứ tự, theo CỘT như màn đang chạy; decisions #75 ghi cùng thứ tự): CỘT TRÁI Thời gian lưu trú (Kiểu thuê → Ngày nhận → Giờ nhận → Ngày trả → Giờ trả / Số giờ → Nhóm đối tác → Đối tác → Nguồn đặt phòng → Mã OTA) → Chọn phòng (Số phòng, Người từng dòng) → Tùy chọn thêm (công tắc → Giữ phòng đến → Ghi chú) → CỘT PHẢI Người đặt (Họ tên → Điện thoại → Email → Tên đặt phòng → Thanh toán) → Đặt cọc (Số tiền → Phương thức → Mã tham chiếu). Con trỏ đầu ở Kiểu thuê. KHÔNG số thứ tự khối (dev chốt 2026-12-04 — tên khối chỉ để gọi).

**GAP (lõi chưa có — dùng lớp gần nhất, ghi phiếu đề nghị lõi):** bộ chọn số «− n +» (phiếu mục 9); lưới «ô | chip | ô» cho cặp ngày (`.g-row` + `.g-col`); `g-simple-table [rowTone]`; `g-dialog-header` chưa có dòng phụ (bỏ dòng «Điền thông tin lưu trú…» của canvas).

#### 9.1 Yêu cầu UI của dev (tích luỹ) — tự kiểm bản dựng 2026-12-03 (lượt 2: thêm 17–20)

| # | Yêu cầu | Trạng thái | Bằng chứng (tệp:dòng — FE `src/app/features/main/reservation/`) |
|---|---|---|---|
| 1 | Tư duy người dùng cuối (lễ tân nghe khách gọi / chép đơn OTA) | Đạt | Thứ tự khối = thứ tự nghe khách: thời gian → phòng → người đặt; Nguồn ĐP + Mã OTA ngay khối 1 — `reservation.create.util.ts:294` |
| 2 | Nhập đầu tiên: thuê theo ngày hay giờ | Đạt | `CREATE_FIRST_FIELD = 'rentalType'` — `reservation.create.util.ts:311`; đầu khối 1 — `create/reservation-create-form.component.html:31` |
| 3 | Liệt kê HẾT loại phòng, chỉ nhập số lượng | Đạt | Bảng mọi loại đang Sử dụng (`planStockRows`), ô nhập chỉ Số phòng / Số người — `html:101`, `html:133` |
| 4 | Nguồn khách (bảng giá) quan trọng — quyết định giá | Đạt | Ô bắt buộc khối 1 `html:53`; tra giá theo PartnerGroupId (`stockQuery`); tiêu đề cột giá ghi tên nhóm; dải thiếu giá nêu lý do `html:57` |
| 5 | Dễ nhập nhất, ô quan trọng ưu tiên | Đạt | Tab theo ưu tiên (`util:294`), Enter ⇒ Đặt phòng & đóng (`html:9`), con trỏ đầu Kiểu thuê, gợi ý hồ sơ theo tên / SĐT |
| 6 | Không lệch lõi; ô bắt buộc KHÔNG bị ẩn, thấy không cuộn | Đạt (bố cục) — chưa đo màn thật | Chỉ lớp / control lõi (fe-layout-lint PASS, check:controls / ui-rules không lỗi ở module); ô bắt buộc ở khối 1 (đầu cột trái) và khối 3 (đầu cột phải), không ô bắt buộc trong khối 4 |
| 7 | Nguồn đặt phòng + Mã OTA ở khối 1 | Đạt | `html:65`, `html:66` |
| 8 | Tên đặt phòng ở khối Người đặt (không thu gọn) | Đạt | `html:171` |
| 9 | Hộp dialog-2xl | Đạt | `reservation.component.ts:199` |
| 10 | Tiêu đề cột không bị cắt, bảng không cuộn ngang | Đạt (khai báo) — chưa đo màn thật | `g-simple-table … fixed` `html:101`; `CREATE_COLUMN_WIDTHS` `util:303` (416 px cố định, Loại phòng lấy phần còn lại); bỏ cột Sức chứa |
| 11 | Chưa chọn Nguồn khách ⇒ ẩn bảng, hiện hộp yêu cầu chọn | Đạt | `html:93` (`g-empty-state` + nút đặt con trỏ `focusGroup` — `ts:463`) |
| 12 | Nút ở đầu khối không làm lệch chiều cao hai cột | Đạt (khai báo) — chưa đo màn thật | ⟳ dùng `.pms-title-action` (margin âm) `html:82`; phiếu lõi mục 8 |
| 13 | Bố cục chia khối theo canvas (1/2/4 trái, 3 + Tóm tắt phải, đầu khối đánh số + phần phải, Tóm tắt thay dòng tổng ở chân) | Đạt | `html:24` (`.g-sidebar`), `html:28/74/162/216` (`.g-card.g-fg` + `.g-badge`), thẻ Tóm tắt `html:193`, chân hộp chỉ nút `html:240` |
| 14 | Số phòng / Số người: control số của lõi (lõi đã có ct-stepper «− n +» 2026-12-03 — dev đồng ý dùng) | Đạt | `ct-stepper size="sm"` cột count / guests (trần Số phòng = `options.count.max` CF-10 / CF-16) — html bảng chọn phòng; phiếu lõi mục 9 ghi «lõi đã có» |
| 15 | Mọi ô chọn mở ra có danh sách ngay | Đạt | Đối tác `[filteredOptions]` nạp key rỗng `html:50`; Nguồn khách / Thanh toán / Nguồn ĐP là ô chọn thường nạp sẵn (`html:53/65/172`). Ô tìm khách (hộp Sửa / khách) theo luật A-109 không liệt kê khi chưa gõ — đúng chủ ý |
| 16 | Nhãn công tắc đủ chữ, không khoá i18n thô; không lỗi đỏ khi vừa mở; khối tùy chọn không tự mở sai | Đạt (mã) — lỗi đỏ chưa tái hiện được để xác nhận | Khoá `-label` vi / en (`i18n/vi.json:165-166`, test công tắc); `resetInteraction()` `ts:223/233`; khối 4 luôn hiện, không còn accordion |
| 17 | Thời gian lưu trú = Ngày nhận + Giờ nhận — n đêm — Ngày trả + Giờ trả, một hàng (Theo giờ: Ngày nhận + Giờ nhận — «Trả lúc …» — Số giờ) | Đạt | lưới lõi `.g-pair` (lõi đã có form-group-pair 2026-12-03) mỗi bên `.g-form-row--2` ngày + giờ; không ct-date-range; `composeStay` / `stayErrorField` (lỗi dưới đúng ô Ngày trả / Giờ trả / Số giờ) có test; lệnh vẫn checkInTime / checkOutTime. «Từ ngày hệ thống» = labelTooltip Ngày nhận — CHƯA HIỆN (lõi chưa chuyển labelTooltip cho type date, phiếu mục 10) |
| 18 | Tiêu đề cột giá không bị cắt (chỉ «Giá/đêm» / «Giá»); tên nguồn khách ở dòng tóm đầu khối 2 | Đạt | `ts` cột price `label: priceLabel`; `html` đầu khối 2 «· Bảng giá ‹tên›» |
| 19 | «Họ tên người đặt» không viền đỏ khi vừa mở hộp | CHƯA XÁC NHẬN — chưa tái hiện được gốc | Đã loại trừ bằng mã: lõi không `markAsTouched` ở ct-textbox / ct-field / ct-datetime / ct-choice-group; form không có nút submit (g-button `type="button"`), `inert` chỉ bật khi đang lưu; `markAllAsTouched` chỉ ở `revealError` (bấm Lưu còn lỗi); `resetInteraction()` bỏ cờ chạm sau khi nạp. Cần xem trên trình duyệt (theo dõi focus / blur của ô) |
| 20 | Ghi chú ngắn không dòng dưới ô (thay bằng dòng 25) | Đạt | xem dòng 25; trạng thái «Khác nhóm của đối tác (…)» đã BỎ (không còn xảy ra — dòng 28) |
| 21 | Control đổi trạng thái (chọn / bỏ chọn, có / không giá, lỗi, disabled, số chữ số) KHÔNG đổi kích thước hay làm nhảy bố cục — chỗ dành sẵn, bề rộng cố định theo cột | Đạt (khai báo) — chưa đo màn | ct-stepper trần CHUNG cột (`countMax` / `guestsMax`), trần riêng dòng kẹp bằng mã (`clampRowCount`); ✎ luôn có (khoá khi 0 phòng); icon vượt sức chứa / hết phòng / dấu giá tay chiếm chỗ (visibility); chip giữa `.pms-pair-chip` bề rộng tối thiểu; dải thiếu giá / khoá giờ ở CUỐI khối 1; bảng `fixed`; ô Số phòng / Số người cùng khuôn `.g-cluster--center` + tiêu đề cột `align: center` (đúng trục stepper), cột Số người 9.5rem đủ chỗ stepper + icon trên MỘT hàng (không xuống dòng ⇒ mọi ô trong dòng thẳng trục dọc, dòng cao đều). Còn: câu cảnh báo điện thoại (normal / warn theo lời giao) hiện trong luồng ⇒ đẩy ô dưới khi gõ |
| 22 | Còn trống có thanh % (progress lõi) | Đạt | `.g-progress-block` (chữ thường «n / tổng phòng» ở `__value`, không đậm) + `mat-progress-bar .bar-rounded` độ dày mặc định có RÃNH hiện (lớp `.progress-primary` / `.progress-warn` khi ≤ 20% tô track) — không giống gạch chân link; `availablePercent` / `availableTone` có test; check:controls xanh |
| 23 | Giá tay nhập trong hộp popup mở từ ✎ của dòng | Đạt | `create/reservation-manual-price-dialog.component.*` (dialog-md: giá bảng giá đang áp · Giá nhập tay* · Lý do*; Huỷ · Bỏ giá tay · Áp dụng; lỗi kiểm ngay trong hộp — `manualPriceError`); `openManual` + `applyManualResult`; không còn khối dưới bảng |
| 24 | Nhịp hàng ô theo khuôn form chuẩn lõi (một lớp khoảng cách) | Đạt | Hộp giá tay: MỘT `form.body-modal` + `section.g-fg` (đối chiếu floor-edit); form Tạo đơn: mọi ct-* nằm trong `section.g-card.g-fg` (lõi đặt margin ct-* = 0 trong `.g-fg`) — test nối dây «không ct-* đứng trần ngoài .g-fg» |
| 25 | Ghi chú = labelTooltip; ô thiếu / sai = lỗi đỏ trên ô; box g-note--warn chỉ cho cảnh báo dài cần mô tả; không icon tạm trong ô | Đạt (khai báo) — chưa đo màn | labelTooltip: Nguồn khách, Nguồn đặt phòng, Mã OTA, Tên đặt phòng, ô giá hộp giá tay. Lỗi đỏ trên ô: Ngày nhận trước ngày hệ thống (validator + câu máy chủ R-06-02-6), Ngày trả ≤ Ngày nhận, các ô bắt buộc (Validators + lỗi của control lõi). Box `g-note--warn`: cuối khối 1 (thiếu giá kèm lý do · khoá thuê giờ), cuối khối 3 (MỘT box, mỗi câu một dòng: số chữ số điện thoại ngoài 9–15 — R-06-02-19 cảnh báo MỀM không chặn lưu · câu R-06-02-20 «dưới hai ô»); ô Điện thoại không còn ghi chú, sai ký tự / quá dài vẫn lỗi đỏ chặn. «Chỉ để nhắc…» = box thông tin khi bật Tạm giữ. Không icon tạm trong ô |
| 26 | Ngày nhận ≥ ngày hệ thống (minDate); đổi ngày nhận ≥ ngày trả ⇒ ngày trả tự = nhận + 1 (tối thiểu 1 đêm) | Đạt | theo NGÀY HỆ THỐNG của khách sạn (`context.systemDate`): `[minDate]` ô Ngày nhận = ngày hệ thống, ô Ngày trả = Ngày nhận + 1; validator báo đỏ khi gõ tay (khớp BE `MsgCheckInPast` «Ngày nhận không được nhỏ hơn ngày hệ thống», R-06-02-6); `pushCheckOut` khi đổi Ngày nhận / về thuê ngày (giữ Giờ trả); Lưu chặn `checkInPast`. Theo giờ: Ngày nhận cùng luật |
| 27 | Khối tùy chọn: công tắc theo khuôn ct-toggle-field thẳng hàng ô nhập; ô phụ thuộc công tắc: ẨN khi không áp dụng nếu nằm cùng hàng với công tắc (không đổi chiều cao); không thêm hàng mới khi bật | Đạt (khai báo) — chưa đo màn | khuôn lõi doc-v3 form-toggle-field; HAI hàng cùng lưới `.g-form-row--4` (cột thẳng nhau): hàng 1 Có bữa sáng · Khách đoàn · Tự động chuyển qua FOLIO Main (ô `.g-col-2` của lõi — nhãn đầy đủ một dòng, không rút gọn); hàng 2 Tạm giữ phòng · Giữ phòng đến + ô `.g-col-2` câu «Chỉ để nhắc quá hạn…» (chữ muted + icon info) — CẢ HAI trong `@if` theo isHold, CÙNG HÀNG công tắc nên ẩn / hiện không đổi chiều cao hàng, không đẩy Ghi chú; tắt Tạm giữ ⇒ `onHoldChanged` xoá giá trị + lỗi ô (chỉ gửi khi đang Tạm giữ) — dev 2026-12-03, #83; hàng 3 Ghi chú cả hàng; một lớp gap `.g-fg` |
| 28 | Nhóm đối tác chọn trước; Đối tác lọc theo nhóm, khoá khi chưa có nhóm; mặc định Khách lẻ | Đạt (khai báo + test) — chưa đo màn | dev chốt 2026-12-03 (thay R-06-02-5, decisions #84): hàng khối 1 `[Nhóm đối tác*]` (nhãn «Nhóm đối tác», labelTooltip «Quyết định bảng giá của đơn») rồi `[Đối tác*]`; Tab theo đó (`CREATE_FIELD_ORDER`). Ô Đối tác = `ct-select-for-api` của lõi: `[queryParams]="partnerQuery"` = { partnerGroupId, activeOnly: true } (lõi so nội dung — đổi nhóm ⇒ bỏ danh sách / lượt tìm cũ, tìm lại trong nhóm) + `[filteredOptions]="partnerInitial$"` = Observable MỚI mỗi lần đổi nhóm (≤ 20 đối tác đang Sử dụng của nhóm — mở ô thấy ngay; `partnerSourceOf`) · `[searchBlocked]` + `[disabled]` khi chưa có nhóm. Tham số `partnerGroupId` của SearchPartners là BE MỚI — API phải khởi động lại mới lọc theo nhóm. Nhóm không có đối tác đang Sử dụng (danh sách nhóm về rỗng THẬT, không phải lỗi tra cứu) ⇒ câu «Nhóm này chưa có đối tác đang sử dụng — thêm ở màn Đối tác» ở box cảnh báo khối 1 và làm lỗi ô Đối tác khi Lưu (`partnerGroupEmpty`). Đổi nhóm ⇒ `onGroupChanged` xoá đối tác không thuộc nhóm (`partnerAfterGroupChange`, không đánh dấu đã chạm). Mở hộp: `GetFormContext.defaultPartner` ⇒ điền nhóm + đối tác (`defaultPartnerFill`) ⇒ bảng giá hiện ngay. Bỏ «chọn đối tác ⇒ tự đặt nhóm» và ghi chú float «Khác nhóm của đối tác». Máy chủ chặn lệch nhóm `PARTNER_NOT_IN_GROUP` ⇒ lỗi dưới ô Đối tác (`serverErrorText`). Bảng chọn phòng vẫn ẩn tới khi có nhóm |
| 29 | Số điện thoại ĐÚNG không được hiện cảnh báo: câu R-06-02-20 «chỉ dùng để liên hệ» chuyển thành labelTooltip của ô Điện thoại; box khối 3 chỉ còn cảnh báo số chữ số ngoài 9–15 | Đạt (test wiring) — chưa đo màn | dev 2026-12-03 (ảnh: «số đt của tôi là đang dùng sao lại warning») |
| 30 | Hàng ĐẶT CỌC ở form Tạo đơn (dev chốt 2026-12-03 — R-06-02-36…39): Số tiền cọc · Phương thức cọc · Mã tham chiếu | Đạt (test wiring + hàm thuần) — chưa đo màn | Vị trí [AI-PROPOSED]: khối 4 «Tùy chọn thêm», hàng THỨ BA cùng lưới `.g-form-row--4` với hai hàng công tắc (cột thẳng nhau), TRƯỚC Ghi chú — luồng mắt: tùy chọn của đơn → tiền cọc → ghi chú; Tóm tắt (cột phải) hiện «Đặt cọc» + «Còn lại». Số tiền = `ct-field type="money"` `maxDecimals 0`, ghi chú «Ghi vào sổ quỹ chung của đơn, trang 1…» = labelTooltip (dòng 25); Phương thức = ô chọn thường nạp sẵn `context.depositServices` (có danh sách ngay — dòng 15), chọn sẵn `depositChoice` (HSB DEPOSIT → một mục → trống); Mã tham chiếu CÙNG hàng trong `@if (depositRefShown)` ⇒ ẩn / hiện không đổi chiều cao (dòng 27); đổi phương thức sang dịch vụ không đòi mã ⇒ xoá mã cũ. Tiền trống ⇒ hai ô kia không bắt buộc. Lỗi đỏ trên ĐÚNG ô (`depositIssue` → validator của từng ô; lỗi máy chủ field DepositAmount / DepositServiceId / DepositPaymentRef ⇒ `placeServerFieldError`), KHÔNG vào box khối 4 (box chỉ còn `holdPast`); không icon tạm. Tab: Tạm giữ → Số tiền cọc → Phương thức → Mã → khối 3. Test: `scripts/tests/reservation-deposit.test.mjs` |
| 31 | Khối 4 «Tùy chọn thêm» HAI hàng (vòng 8, dev «làm» — thay 2 × 2 vòng 7): hàng 1 «Có bữa sáng · Khách đoàn · Tạm giữ phòng · Giữ phòng đến» (ô thứ tư CÙNG HÀNG công tắc, chỉ hiện khi bật — dòng 27; câu «Chỉ để nhắc quá hạn…» = labelTooltip của ô — dòng 25); hàng 2 «Tự động chuyển qua FOLIO Main (.g-col-2) · Ghi chú MỘT dòng, ô dài (.g-col-2)»; cùng lưới 4 cột (cột thẳng nhau); Tab theo hàng (… Giữ phòng đến → Ghi chú → khối 3) | Đạt (test + đột biến + ui-snap 1920) | dev 2026-12-03 vòng 7–8 — `create/reservation-create-form.component.html` khối `data-section="more"`; `CREATE_FIELD_ORDER` thêm `note` sau `holdUntil` |
| 32 | ĐẶT CỌC thấy không cuộn ở 1920: lên CỘT PHẢI thành khối 5 «Đặt cọc» giữa khối 3 và Tóm tắt (thay vị trí [AI-PROPOSED] ở dòng 30); hai ô MỘT hàng với nhãn NGẮN trong thẻ («Số tiền» · «Phương thức» — `[label]` của ct-field lõi; nhãn đầy đủ bị cắt ở ô ~144 px — vòng 8), Mã tham chiếu hàng dưới khi dịch vụ đòi mã; đặt TRÊN Tóm tắt vì Tóm tắt cao thêm «Đặt cọc / Còn lại» khi gõ tiền ⇒ không đẩy ô đang gõ (dòng 21); Tab: 1 → 2 → 4 → 3 → 5 | Đạt (test wiring + ui-snap 1920) — với khung hộp cũ (ảnh 23:10) cả hộp vừa 1080 không cuộn; lõi ĐỔI neo hộp 8vh (thân ≤ 100vh − 8vh − 160 px ≈ 834 px — `_custom.scss` UNRELEASED 2026-12-03) ⇒ hộp lại cần cuộn ~70 px, ngoài phạm vi bố cục khối 4 | dev 2026-12-03 vòng 7–8 — `data-section="deposit"`; `CREATE_FIELD_ORDER`, `errorSection` ⇒ 'deposit' |
| 33 | Tiền trong hộp Tạo đơn (bảng chọn phòng, Tóm tắt, popup giá tay, tooltip giá từng đêm) dùng bộ định dạng tiền của LÕI `formatMoneyVi` («1.000.000») — cùng cách hiện với hộp chi tiết; không pipe `number` / `formatNumber` theo LOCALE_ID (en-US ⇒ «1,000,000») | Đạt (test + đột biến) | dev 2026-12-03 vòng 7 — `money()` của `create/reservation-create-form.component.ts`; còn `\| number` / `formatNumber` ở `room/`, `sensitive/` (nhóm B đang sửa — chưa đụng) |
| 34 | Trang danh sách vừa 1920 không cuộn ngang: mã đơn không bao giờ cắt (`codeLength` của lõi; «Tạm giữ» = icon có tooltip giờ giữ / quá hạn), ô lọc khoảng ngày 220 px (mẫu lõi), các cột chữ thu theo nội dung — tổng ≈ 1594 / 1628 px | Đạt (ui-snap 1920: chữ cắt 0, cuộn ngang không) | dev 2026-12-03 vòng 7 — `reservation.component.ts` columnConfigs |
| 35 | Bảng «Chọn phòng» (khối 2) MỘT dòng mỗi loại phòng: «Standard đơn · 1 người» (sức chứa chữ mờ cùng dòng, title = «… · Sức chứa n người»), cột Loại phòng ellipsis của lõi (tên dài cắt «…», không xuống dòng); dòng dense của lõi (53 → 43 px; trần ≈ 34 px nội dung ô stepper / ✎ / thanh tồn + đệm dense 2 × 4 px) | Đạt (test + đột biến + ui-snap 1920) | điều phối 2026-12-03 vòng 8b (theo hướng dev «một dòng để tiết kiệm») — `create/` ô `gSimpleCell="name"`, khoá `create.capacityShort` |
| 36 | Tóm tắt (hộp Tạo đơn): gợi ý NGẮN «Chọn ít nhất 1 phòng để tiếp tục» = MỘT dòng chữ mờ có icon (`g-cluster` + `g-icon-baseline`), KHÔNG box g-note (luật dòng 25: box chỉ cho cảnh báo DÀI — «thiếu giá» vẫn box warn); GIỮ dòng «Lưu trú» (lễ tân đọc báo giá cho khách từ Tóm tắt) | Đạt (test + đột biến + ui-snap 1920 23:40) — mọi thẻ hai cột hiện ĐỦ ở 1920×1080 (đáy thẻ trái y 963, phải y 960; thân hộp tới y 968); còn cuộn ≈ 15 px chỉ là ĐỆM ĐÁY chuẩn của form dưới cột trái — không bớt được trong khối 1 / 4 mà không giảm dưới chuẩn (gap .g-fg 24, giữa khối 20 < chuẩn hộp 24, dòng bảng 43 px là trần dense) | điều phối 2026-12-03 vòng 8c (chọn (a)) |
| 37 | **LUẬT (dev chốt 2026-12-04): «LUÔN LUÔN ƯU TIÊN hiển thị validate CHUẨN FORM»** — MỌI hộp của module: luật gắn được vào ô = VALIDATOR của control (hàm thuần, CÙNG luật máy chủ) ⇒ lỗi trên CHÍNH ô (viền đỏ + câu của ct-* lõi), hiện khi ô đã chạm HOẶC sau khi bấm Lưu, KHÔNG khi vừa mở hộp; KHÔNG hộp `g-note--error` / dòng lỗi cuối khối cho lỗi thuộc ô. Bấm Lưu còn lỗi ⇒ đánh dấu MỌI ô đã chạm (thấy hết lỗi một lần), con trỏ vào ô lỗi ĐẦU theo thứ tự Tab; nút Lưu KHÔNG khoá vì lỗi. Lỗi máy chủ có `field` ⇒ `setErrors({ server })` đúng ô. Hộp chỉ còn cho lỗi KHÔNG gắn ô và cần mô tả (chưa có ngày hệ thống, vượt trần CF-10, lỗi máy chủ không field, chặn nghiệp vụ của kiểm trước) | Đạt (test + đột biến) ở hộp Tạo đơn + hộp giá tay + khung ghi chung (`reservation.write-base.ts`); hộp vệ tinh đã theo P5 từ trước | dev 2026-12-04 (ảnh 28, 29) — `reservation.create.util.ts` mục «Lỗi TRÊN Ô»; GAP lõi: lỗi hiện bằng icon (!) trong ô + chữ chỉ khi rê / focus (`_custom.scss` «SR-only subscript»), icon đè mũi tên ô chọn — chưa có tuỳ chọn «chữ dưới ô, không icon» |
| 38 | «Điện thoại HOẶC email» (R-06-02-18): lỗi đặt trên CẢ HAI ô; gõ một ô ⇒ ô kia hết lỗi. Email sai định dạng đỏ ngay cả khi ĐT trống. Cảnh báo số chữ số ĐT (R-06-02-19, mềm) = `[warning]` của ô (không hộp) | Đạt (test + đột biến) | dev 2026-12-04 ảnh 29 |
| 39 | Ô Họ tên không gợi ý «Tên hoặc SĐT» (khiến gõ SĐT vào tên) — labelTooltip «Gõ họ tên để chọn khách cũ (hoặc nhập số ở ô Điện thoại)»; tìm khách theo SĐT ở ô Điện thoại (customerKey). Áp cả hộp Sửa đơn | Đạt | dev 2026-12-04 ảnh 29 |
| 40 | **Phòng không đủ ⇒ KHÔNG tạo được đơn** (dev chốt 2026-12-04): trần Số phòng mỗi dòng = còn trống THẬT ∧ CF-10 (bỏ đường đặt vượt CF-16 ở FE); ct-stepper `[max]` theo dòng (bề rộng cố định `[digits]` theo trần chung cột); Số phòng > còn trống (tồn đổi khi đổi ngày / làm mới) ⇒ lỗi đỏ TRÊN ô «Chỉ còn n phòng» / «Hết phòng trống» ngay; loại hết phòng ⇒ stepper khoá. «Còn trống» không số âm: «0 / 4 · vượt 3» (tông cảnh báo, tooltip «Đã đặt vượt 3 phòng») / «0 / 4 · hết phòng» (tông lỗi). Ô Người KHOÁ khi Số phòng = 0; tăng Số phòng ⇒ Người mặc định = số phòng × sức chứa (chưa sửa tay) | Đạt (test + đột biến + ui-snap 1920 2026-12-04 02:16) — chờ mã lỗi theo dòng của BE (hết phòng lúc lưu) để gắn `server` vào ô Số phòng đúng dòng | dev 2026-12-04 |
| 41 | Nút chân hộp Tạo đơn nói đúng hành vi: «Đặt phòng & mở đơn» (lưu rồi mở hộp chi tiết đơn vừa tạo — `onCreated(id, true)`) · nút chính «Đặt phòng» (lưu rồi đóng) | Đạt | dev 2026-12-04 ảnh 29 |
| 42 | Máy chủ `HET_PHONG` (decisions #95 — hết phòng trống THẬT lúc lưu) gắn vào ĐÚNG ô, không hộp: Tạo đơn ⇒ ô Số phòng của MỌI dòng thiếu (`stockShortages` theo `roomTypeId`, câu của mục) + làm mới tồn; Thêm phòng ⇒ ô Loại phòng (`RoomTypeId`); Sửa phòng-đơn gia hạn / đổi ngày ⇒ ô Ngày trả (thuê giờ khi thêm: Số giờ) / Ngày nhận (`CheckOutTime` / `CheckInTime`); Đổi loại phòng ⇒ ô Loại phòng mới (`RoomTypeId`; xem trước `stockError` cũng trên ô đó, bỏ dòng «Vượt n phòng»); Hoàn tác Huỷ không field ⇒ dải lỗi đầu hộp; kiểm trước hoàn tác `blockCode=HET_PHONG` ⇒ trạng thái chặn của hộp | Đạt (test + đột biến M80–M86) | điều phối 2026-12-04 (hợp đồng lỗi BE) — `stockShortageTargets` · `roomServerField` · `sensitiveServerField` · `ReservationWriteBase.serverFieldName` |
| 43 | **Review độc lập 2026-12-04 (review-tao-don-2026-12-04.md) — dev chốt 5 câu (decisions #96):** BỎ số khối 1·2·3·4·5; MỘT thứ tự Tab theo cột (đoạn «Thứ tự Tab» trên) | Đạt (test wiring) — chụp lại sau khi điều phối khởi động API | `html` đầu mọi khối = icon + tiêu đề; `reservation-wiring.test.mjs` «không còn huy hiệu số khối» |
| 44 | Giá tay CÓ quyền riêng `SetManualPrice` (sso-122): ✎ ẨN khi thiếu quyền (Tạo đơn + Thêm phòng); máy chủ chặn `MANUAL_PRICE_FORBIDDEN` | Đạt (BE test số dòng ghi = 0 + test wiring) | `html` ô Giá `@if (rentalType === RENTAL.Day && canManualPrice)`; `room/…html` nút giá tay; BE `ReservationCreateReviewTests` |
| 45 | Ngày hệ thống = badge «Ngày HT: T3 01/12/2026» ở khe tiêu đề hộp (cạnh «Tạo đơn đặt phòng»), DÙNG CHUNG cách hiện với hộp chi tiết đơn (`systemDayText` — hộp chi tiết thêm năm) | Đạt (hàm thuần + test) — chụp lại | `html` `g-dialog-header … title-suffix data-badge="systemDate"`; `reservation.detail.util.ts systemDayText` |
| 46 | Ô Nhóm đối tác CHỈ tên, là ô TÌM của lõi (`ct-select-for-api` — nhóm thứ 21+ tìm được); đầu khối Chọn phòng CHỈ «Còn trống N phòng» + ⟳ (bỏ «Bảng giá …» + khoảng ngày lặp) | Đạt (test) | `html` `ct-select-for-api data-field="partnerGroupId"`; `partnerGroupChoices(…, 'name')` |
| 47 | Số người ≤ 100 MỖI PHÒNG (`ceil(người / số phòng)`, khớp phần chia gửi máy chủ); trần ↑ ô Người = số phòng × 100 | Đạt (test hành vi mọi cặp người × phòng) | `rowGuestsIssue` / `guestsRowMax` — `reservation-create-review.test.mjs` |
| 48 | Khoá ô Số phòng / Số người / Giữ phòng đến qua `options.disabled` (đối tượng options MỚI — `withDisabled`), KHÔNG `control.disable()` (lõi bật lại ở ngOnChanges) | Đạt (test hành vi + đột biến) — chụp lại để xác nhận màn | `syncRowLocks` / `onHoldChanged` |
| 49 | Lỗi máy chủ có trường ⇒ ĐÚNG ô: CheckInTime ⇒ Ngày nhận · CheckOutTime ⇒ Ngày trả (giờ: Số giờ) · `Lines[i].Count` (THIEU_GIA / HET_PHONG) ⇒ Số phòng của dòng · `Lines[i].Adults` ⇒ Người · `Lines[i].ManualPrice*` ⇒ ô Giá + ✎ của dòng; dòng ĐANG CHỌN thiếu giá = lỗi dòng «Chưa có giá» NGAY (không chờ Lưu) | Đạt (test hành vi + BE test trường) | `createServerTarget`, `rowPriceIssue`; BE `ReservationCreateReviewTests` |
| 50 | Không nhảy bố cục khi lỗi: câu lỗi dòng NGẮN cùng hàng stepper («Chỉ còn n» / «Chưa có giá» / «Không đủ phòng») + tooltip câu đủ; gợi ý khách cũ = bảng NỔI (g-popover lõi) mở từ nút ở đầu khối Người đặt (chỗ LUÔN có); dải lỗi máy chủ ở CHÂN hộp | Đạt (khai báo + test) — chụp lại | cột Số phòng 11rem; `rowErrorView` |
| 51 | Câu nghiệp vụ riêng cho ô bắt buộc Họ tên / Thanh toán; > 366 ngày = lỗi ô Ngày trả; Giữ phòng đến sau ngày nhận = cảnh báo MỀM (ghi chú nổi của lõi); con trỏ khi Lưu tới ĐÚNG dòng lỗi; tổng ước tính ẩn khi khách sạn chưa gán Tiền phòng theo ngày, chú thích «chưa gồm thuế phí» khi có đêm không NET; thiếu quyền Tạo đơn ⇒ nút Đặt phòng khoá + chú thích | Đạt (test) | review #15 / #16 / #17 / #19 / #21 / #30 |
| 52 | **Dev chốt 2026-12-04 (decisions #98): THUÊ NGÀY không nhập giờ** — ô Giờ nhận / Giờ trả giữ chỗ cũ nhưng KHOÁ (options.disabled), giá trị = giờ chuẩn của khách sạn (CF-07), labelTooltip «Giờ chuẩn của khách sạn — đổi ở Cấu hình khách sạn; nhận sớm / trả muộn tính phụ thu khi Check-in / Check-out»; thuê GIỜ: Giờ nhận nhập được + Số giờ. Áp cả hộp Thêm phòng / Sửa phòng-đơn (đổi ngày ⇒ giờ chuẩn) | Đạt (test hành vi + nối dây + BE) — chụp lại sau khi khởi động API | `stayTimeLocks` / `standardTimes` / `editDayTime`; `syncTimeLocks` (Tạo đơn) · `syncStayLocks` / `syncEditTimes` (phòng-đơn) |
| 53 | Dev chốt 2026-12-04 (decisions #99): sửa giá tay cần quyền (Tạo đơn: SetManualPrice · chi tiết: EditRoomPrice); ô đêm khoá nói CÁCH xử lý — đã ghi tiền phòng ⇒ «huỷ giao dịch tiền phòng ở Folio trước khi sửa giá», ngày đã qua ⇒ «không sửa được» (tooltip ô + danh sách đêm bị loại ở hộp lưu giá); lô Thêm phòng thuê ngày dùng giờ chuẩn | Đạt (test) | i18n `reservation.price.lock.POSTED / PAST`; BE `LockMessage`; `stayStampOf` |
| 54 | Giờ nhận / trả THỰC TẾ (dev chốt 2026-12-04, decisions #101): hộp Check-in / Check-out có ô GIỜ (ngày = ngày thao tác) mặc định giờ hiện tại, sửa được, so giờ chuẩn ngay cạnh ô (sớm / muộn ⇒ phụ thu EAL ghi ở Folio), bấm nút chính ⇒ hộp xác nhận tóm tắt rồi mới ghi (từ 2026-12-31 hộp Check-in và Check-out chỉ hỏi lại khi có điều cần lưu ý — decisions #197, #198); lỗi đỏ trên ô | Đạt (mã + test node) — chưa đo màn | `check-in/…html` nhóm «Giờ nhận phòng», `check-out/…html` nhóm «Rời phòng», `confirmSummary` / `askConfirm` trước lệnh ghi; `scripts/tests/reservation-actual-time.test.mjs` |
| 55 | **ĐỔI 2026-12-04 theo dev (decisions #102 mục 1):** cột «Còn trống» của bảng loại phòng (hộp Tạo đơn) có tooltip SỐ TRỐNG TỪNG ĐÊM «Trống từng đêm: 01/02: 3 · ▼02/02: 1» nối sau câu hiện có ở cả ba nhánh (còn / hết / vượt); đêm thắt cổ chai (ít trống nhất) đánh dấu ▼ — lõi chưa có tooltip in ĐẬM (GAP, đề xuất lõi: tooltip nhận TemplateRef); một đêm ⇒ giữ tooltip cũ; quá 14 đêm ⇒ chỉ các đêm thắt cổ chai + «… và n đêm khác». Dữ liệu: GetAvailability `nights` | Đạt (mã + test node) — chưa đo màn | `create/…html` ô `available` (`nightlyTipOf(row)`), `reservation.create.util.ts → nightlyStockTip`; `scripts/tests/reservation-business-day.test.mjs` |
| 56 | **SỬA LỖI #101 — ĐỔI 2026-12-04 theo dev (decisions #102 mục 4, 7):** hộp Check-in / Check-out: ngày của giờ thực tế = NGÀY HỆ THỐNG, hiện ở tiêu đề khối («Giờ nhận phòng · Ngày hệ thống 01/12/2026», «Rời phòng · Ngày hệ thống …») + ô GIỜ mặc định giờ hiện tại; «không sau hiện tại» theo ngày hệ thống (đồng hồ đã qua ngày hệ thống ⇒ nhập tới 23:59 — Check-in muộn qua nửa đêm sửa về 23:50 được); ghi chú so giờ chuẩn GIỮ. Lô Check-in / Check-out: ngày hệ thống trong chú thích ô (nhóm A: chú thích = labelTooltip). Mã EditActualCheckOut không còn ẩn / khoá gì (#102 mục 6) | Đạt (mã + test node) — chưa đo màn | `check-in/…html`, `check-out/…html` (`data-slot="business-day"`), `batch/…html`, `reservation.dialog.util.ts → businessStamp / businessNow`; `scripts/tests/reservation-business-day.test.mjs` |
| 57 | **ĐỔI 2026-12-04 theo dev (decisions #103 — thay dòng 52 / #98):** thuê NGÀY — ô Giờ nhận / Giờ trả MỞ (Tạo đơn, Thêm / Sửa phòng-đơn, lô Thêm phòng), điền sẵn giờ chuẩn CF-07 khi mở và khi chuyển Theo giờ → Theo ngày; đổi ngày KHÔNG ghi đè giờ đã chọn; labelTooltip «Mặc định giờ chuẩn khách sạn; chỉnh nếu khách báo nhận sớm / trả muộn». Tồn tải lại theo ngày + giờ (#104) | Đạt (mã + test node) — chưa đo màn | `reservation.create.util.ts → stayTimeLocks / editDayTime / stayStampOf / stockQuery`, `room/…ts → syncEditTimes`; `scripts/tests/reservation-time-window.test.mjs`, `reservation-create-review.test.mjs` |
| 58 | **Dev đồng ý 2026-12-04:** hộp Tạo đơn `dialog-3xl` (1440 px, trước `dialog-2xl` 1200 px) — bảng chọn phòng (cột cố định Còn trống 6 · Giá 9 · Số phòng 11.5 · Số người 9.5 rem; Loại phòng nhận phần dư) và cột phải rộng hơn, không cuộn ngang ở 1920 | Mã xong — CHỜ ẢNH 1920 `--open-add` (điều phối chụp sau khi khởi động lại) | `reservation.component.ts` openCreate; `screens.yaml` ReservationCreate `size: 3xl`; Sơ đồ phòng (`room-plan.links.ts`, module khác) vẫn `dialog-xl` — chờ điều phối |

## Nạp mượt #110 — hộp có gọi API (DEV CHỐT 2026-12-05 «form nháy nháy rất xấu», ví dụ hộp Đổi loại phòng; decisions #110 phần B)
Khuôn dùng lại (không control mới, không `::ng-deep`): `openWhenReady` / `takeReady` (mở hộp khi dữ liệu về ≤ 400 ms, quá thì mở với khung xương) · `LoadGate` (`features/shared/stable-load.util.ts` — dấu chờ chỉ hiện khi chờ > 250 ms, đã hiện thì giữ ≥ 300 ms) · hàm thuần `reloadView(pending, shown, hasContent)` (`reservation.ui.util.ts`): CHƯA có nội dung ⇒ `g-skeleton` đúng chỗ (vô hình tới 250 ms); ĐÃ có ⇒ GIỮ nội dung cũ, `is-loading` (mờ) + `mat-spinner.spinner-xs` ở tiêu đề khối khi chờ > 250 ms · nút ghi `disabled` khi đang tính (giữ chữ, giữ bề rộng) · ghi chú cảnh báo / chặn cũ GIỮ tới khi có kết quả mới.
| Hộp | Chỗ nháy (trước) | Cách sửa | KQ |
|---|---|---|---|
| Tạo đơn · Chi tiết đơn | mở hộp | `openWhenReady` + `LoadGate` (có từ #96 / #108) | ✓ sẵn |
| Xếp phòng · Check-in · Huỷ / NoShow · Check-out · Sửa đơn · Đổi phòng · Hoàn tác | mở hộp | `openWhenReady` + `takeReady` + khung xương đúng chỗ (có từ trước) | ✓ sẵn |
| Lưu giá theo đêm (price-save) | mở hộp | `loadGate` (có từ trước) | ✓ sẵn |
| Sửa phòng | khối «Thay đổi khi lưu» vẽ lại mỗi lần tính giá | `quoteGate` + `reloadView` — giữ dòng cũ (mờ), dấu chờ ở tiêu đề khối; cả hai nút ghi khoá khi đang tính | ✓ #110 |
| Nhạy cảm (Đổi loại phòng · đối tác · nhóm giá) | khối Ảnh hưởng thay CẢ danh sách bằng MỘT dòng «đang tải» ⇒ hộp co giãn | `previewGate` + `reloadView`; chưa có xem trước ⇒ khung xương đúng chỗ; nút ghi khoá khi đang tính | ✓ #110 (ví dụ của dev) |
| Hàng loạt · Tự xếp · Nhập khách | bảng kết quả thay bằng khung xương MỖI lần nạp lại | `resultGate` (lớp nền lô); khung xương CHỈ khi chưa có kết quả (trễ 250 ms); nạp lại ⇒ giữ bảng cũ, mờ | ✓ #110 |
| Khách cũ · Khách mới (+ Sửa giờ · Gỡ khách) | ô Địa chỉ nhảy bề rộng khi danh mục Hạng khách về | Địa chỉ giữ `g-col-2` trong lúc nạp; hộp mở ngay (không chờ dữ liệu bắt buộc nào) | ✓ #110 |
| Sơ đồ phòng — Tạo đơn M5 | dòng «Đang kiểm tra…» chèn / gỡ giữa form; khối lỗi bị xoá khi bắt đầu kiểm | `checkGate`: dấu chờ ở tiêu đề khối Phòng (> 250 ms); GIỮ khối lỗi cũ tới khi có kết quả; nút ghi khoá | ✓ #110 (RoomPlan decisions #13) |
| Module khác (Folio · Buồng phòng · Khách hàng …) | — | ngoài phạm vi — backlog | — |

Test: `FE/scripts/tests/reservation-smooth-load-110.test.mjs` (hành vi `reloadView` + nối dây các khối đã sửa; 9 / 9 đột biến trên bản sao ĐỎ) · `stable-load.util.test.mjs` (LoadGate). Mẫu «giữ nội dung khi nạp lại» lặp ở 4 hộp ⇒ đề xuất phiếu lõi (điều phối hỏi dev).

### v3.10 Chi tiết đơn — các ý dev thêm 2026-12-09 (dev CHỐT cùng ngày; ĐÃ ÁP vào màn thật — decisions #121)

| Ý của dev | Bản mẫu làm | Khi ghép màn thật |
|---|---|---|
| «Tab thông tin đơn nên chia các box tốt hơn» | 3 cột thẻ: Thời gian lưu trú + Ghi chú · Đối tác và nguồn đặt + Đơn đặt phòng · Người đặt + Theo dõi (`parts/rsv-info-tab`). Dòng và điều kiện vẫn lấy từ `infoLines`; thấy đủ không cuộn ở 1366×768 | thay MỘT `ct-info` bảng 2 cột của #109 bằng các thẻ; lớp thẻ / icon tròn dùng chung với Tạo đơn |
| «Danh sách phòng nên có cột thời gian check in out» | MỘT cột «Nhận / Trả» hai dòng (116px, ngày «dd/MM/yy HH:mm») sau cột Khách, ngoài khối dính: giờ thực tế in đậm, giờ dự kiến chữ mờ, tooltip nói cả hai, chú giải ở chân lưới. Hai cột riêng không đủ chỗ ở 1366 (cột giá «Hôm nay» bị «Tổng» che dở) | dữ liệu đã có từ `SearchRooms` (CheckInTime / CheckOutTime / ActualCheckInTime / ActualCheckOutTime) — KHÔNG đổi máy chủ; tính bề rộng cột này vào `gridStickyEnd`, `typeColumnWidth`, `todayScrollLeft` |
| «Bên phải phải có chi tiết thời gian có cả năm» (khách ở vắt qua năm mới) | Bảng phòng bên phải: «Lưu trú · n đêm», hai dòng **Nhận** / **Trả** đủ «dd/MM/yyyy HH:mm» (giờ thực in đậm + «dự kiến …»); giờ khách vào / ra và câu đổi phòng cũng có năm; cột lưới «Nhận / Trả» ghi năm hai số. Dải đầu giữ nguyên (đã tự ghi năm ở cả hai đầu khi khác năm) | thay dòng «Ngày … → …» của `buildStay`; câu đổi phòng và giờ khách định dạng `dd/MM/yyyy HH:mm` |
| «Thẻ khách bên phải bị đẩy xuống, gọn mục Lưu trú lại» (sau khi ghép) | — (sửa thẳng màn thật, #121b) | giờ dự kiến một dòng «dd/MM/yyyy HH:mm · dự kiến»; chỉ giờ thực mới có dòng phụ; `ct-info dense` |
| «Chốt theo đề xuất» (2026-12-09, sau khi ghép) | — (sửa thẳng màn thật, #121c) | xem tất cả đêm: ô giá bảng để trắng (xám = hôm nay hoặc ngoài lưu trú); đang Sửa giá thì ẩn cột «Nhận / Trả» |

Khi áp (#121) thấy trên ảnh màn thật (cùng như bản mẫu): ở 1366 xem «tất cả đêm», lúc chưa cuộn chỉ MỘT cột đêm thấy trọn (cuộn qua cột «Nhận / Trả» thì được hai) — khác vế «≥ 2 đêm» của #114; ngưỡng ghim 4 cột cuối đổi từ 1154 thành 1270 px khung lưới.

### v3.11 — danh sách đơn: 4 chỉnh nhỏ (dev chốt 2026-12-10, decisions #130)

Chỉ màn M1 «Danh sách đơn đặt phòng» (khổ 1366 đang vừa sát: KHÔNG thêm cột, KHÔNG đổi sang thẻ, cột «Lưu trú» giữ 168 px). Chỉ lớp lõi `g-*`; module Reservation cấm SCSS riêng. Xong cả bốn mục (mục 3 làm sau cùng ngày, khi dev đồng ý thêm chỉ mục — decisions #131).

| # | Chỉnh | Làm gì | Ghi chú |
|---|---|---|---|
| 1 | Số phòng cụ thể ở dòng phụ cột «Lưu trú» | MỘT dòng: `P101, P102 +1 · 12 khách` — hiện tối đa 2 mã đầu; «+N» = `roomCount − unassignedRoomCount − số mã hiện`; có phòng chưa xếp ⇒ **«N chưa xếp»** tông cảnh báo `g-text--warn` đứng ĐẦU dòng (thứ tự ưu tiên khi hẹp: chưa xếp → mã phòng → số khách — dòng cắt «…» ở cuối nên chưa xếp bị cắt sau cùng); phần cắt đọc đủ ở `title` (mọi mã máy chủ trả, cắt thì «…»). Đơn Huỷ / Không đến (không còn phòng-đơn hiệu lực) và bản API cũ giữ «N phòng · M khách» | BE thêm `roomCodes` (cắt 10, tự nhiên) + `unassignedRoomCount` ở `ReservationDTO`, đọc theo lô — api.yaml SearchPaged |
| 2 | Chip lối tắt mới «Chưa xếp hôm nay» | Chip thứ 6, đứng CUỐI hàng (vi «Chưa xếp hôm nay», en «Unassigned today»). **Định nghĩa: đơn có phòng-đơn Booked, CHƯA gán phòng (RoomId null), nhận trong NGÀY HỆ THỐNG của khách sạn** (cùng cách tính ngày với «Đến hôm nay»). Chọn nhiều chip vẫn = HOẶC | `EReservationShortcut.Unassigned = 6`; MỘT vị từ cho lọc và đếm |
| 3 | Sắp xếp được theo cột «Lưu trú» | Bấm tiêu đề cột sắp theo ngày nhận sớm nhất của đơn (đúng ngày đang hiện trên dòng), tăng / giảm, trùng thì theo Id. Không bấm thì thứ tự như cũ | `sortBy=Arrival`; chỉ mục `IX_ReservationRoom_ReservationId_HotelId_CheckInTime` (script 2026-12-10, decisions #131) |
| 4 | Số dư Folio ÂM | «**Dư** 950.000» thay cho «−950.000» (giữ xanh `g-text--success` + tooltip «Khách đang dư»); số dương (còn thu) và 0 giữ nguyên | CHỈ cột trong danh sách (`listTotalView`); `totalView` / `balanceView` dùng chung (dải đầu hộp chi tiết…) KHÔNG đổi; Xuất Excel không đổi. ĐỔI dev 2026-12-31 (#193): «Thừa 950.000» màu cam, áp cho MỌI chỗ hiện số dư |

### v3.12 Chi tiết đơn — gọn lại + Check-in / Check-out toàn đơn (DEV CHỐT 2026-12-11; ghép từ bản mẫu `features/sample/reservation-detail`, decisions #139..#141)

#### Yêu cầu UI của dev (tích luỹ) — tự kiểm trên màn thật

| # | Ý của dev | Làm |
|---|---|---|
| 1 | «vào trang chi tiết cảm giác nó có gì đó item thô» | dải đầu 3 khối (Khách · Lưu trú · Tiền) thay 8 ô số; ô số phòng thành nhãn có icon; giờ nhận / trả có icon; chú giải dạng nhãn |
| 2 | «bỏ cái gạch này đi» | chân bảng phòng không kẻ vạch trên (`pms-footer-plain`) |
| 3 | «khoanh bên phải trình bày khác đi cho gọn lại» | bảng phải: trục thời gian Nhận → Trả, dòng thông tin ngắn, thẻ khách có avatar + nhãn giấy tờ |
| 4 | «Có nút check in toàn đơn, check out toàn đơn rồi show ra vì sao ko … dạng modal» | hai nút ở đầu hộp; MỘT hộp, một bảng |
| 5 | «chú ý có thể có đơn nhiều phòng đó chú ý khóa scroll size ko là tràn» | chỉ bảng cuộn; đầu hộp, chip, ô chung và nút đứng yên |
| 6 | «phải nêu rõ lý do vì sao ko check in hoặc check out được, phòng nào hợp lệ thì tự checkbox, khi xử lý chỉ xử lý phòng nào check được» | phòng làm được tick sẵn; phòng chưa được khoá ô chọn + tên lý do + câu máy chủ + nút gỡ; chỉ gửi phòng đang tick |
| 7 | «bên trái list và bên phải thông tin nhớ co giãn bằng nhau mới đẹp» | trái và phải là HAI thẻ cùng mép trên và mép dưới; bảng + chân trang nằm trong thẻ trái |

### v3.13 Rà soát UX độc lập — cụm Đặt phòng (DEV CHỐT 2026-12-24: nhóm S = vi phạm luật đã chốt, nhóm D = đề xuất duyệt mặc định; CHỈ FE, không đổi nghiệp vụ / lệnh / quyền)

| Mã | Chốt | Chỗ áp |
|---|---|---|
| S1 | Không hiện Id / mã kỹ thuật: phòng chưa xếp = «Chưa xếp · {tên loại} · {số thứ tự trong đơn}» (khoá `reservation.label.roomRef`; thiếu tên loại ⇒ «—»); «Hồ sơ khách {số}» (số thứ tự), bỏ «Loại phòng #», «Người dùng #», «(giao dịch …)» ở bước phí huỷ, bỏ `fromRoomId` ở dòng chuyển phòng; Id (nếu cần) chỉ ở `title` | `reservation.detail.util.ts` (roomOrdinal · unassignedRoomText · userText), chi tiết đơn, hộp Sửa giá, tab Lịch sử / Giao dịch, hộp Khách |
| S3 | Một bộ từ vựng: cột / dải «Tiền DV» · «Tiền thanh toán»; lời văn dùng đúng chữ pill (Booked · In-house · Checked out · Cancelled · No-show); «Khách không đến»; «Hoàn tác Huỷ / No-show»; đơn vị «đ» | i18n vi / en của module |
| S4 | Bảng có ô nhập / công tắc / ô tick có `[trackBy]` theo khoá ổn định (8 bảng: Thêm nhiều phòng ×3 + kết quả, Huỷ phòng, Check-in, Check-out, Sửa giá); dòng của «Thêm nhiều phòng» có uid riêng; bảng dòng phòng (Tạo đơn) và xem trước (Thêm nhiều phòng) có viền nhẹ `pms-table-bordered` | các hộp tương ứng |
| S7 | Ô lọc cột «Nhóm đối tác» nạp sẵn danh sách (chỉ tên) thay ô tìm rỗng; «Đối tác» giữ ô tìm API (lõi chưa có `loadInitial` cho `findSelectApi` — backlog `framework`) | `reservation.component.ts` |
| S9 | Menu «⋮» chỉ một mục ⇒ nút thẳng (tiêu đề chi tiết đơn; panel phòng — hết chỗ ⇒ nút chỉ icon + tooltip); panel phòng không lặp «Mở Folio phòng» khi tiêu đề đã có nút Folio | chi tiết đơn |
| S10 | Đóng hộp ĐÃ SỬA hỏi «Bỏ thông tin đã nhập?» (hộp `confirmDiscard` của lõi, chữ qua `reservation.dlg.discard*`): Tạo đơn, Sửa đơn, Thêm phòng, Khách mới — `[canClose]` ở tiêu đề + nút «Huỷ / Đóng» ở chân cùng đi qua `closeAsk()`; chưa sửa ⇒ đóng thẳng | `reservation.discard.ts`, `reservation.write-base.ts`, hộp Tạo đơn |
| S11 | Dải ngữ cảnh hết style nội tuyến: lớp `pms-band-cols-N` (hàng `perRow`) · `pms-band-flex` + `pms-band-w-NN` (ô có tỉ lệ) ở `FE/src/styles.scss`; `VALIDATE-OK` cho dòng lỗi vẽ tay ở thanh Sửa giá; bỏ khoá i18n trùng; chính tả «Huỷ / Xoá» | `reservation-context-band.component.ts`, `styles.scss`, i18n |
| D3 | Enter lưu ở hộp Tạo đơn CHỈ khi con trỏ ở ô chữ một dòng: Họ tên · Điện thoại · Email · Tên đặt phòng · Mã OTA · ghi chú · Mã tham chiếu đặt cọc; KHÔNG ở ô số / bước tăng giảm / ngày / giờ / tìm / chọn (danh sách `ENTER_SAVE_FIELDS`) | `reservation.create.util.ts` (`enterSaves`) |
| D10 | «Theo ngày / Theo giờ» (nhóm nút, canvas 2026-12-09) ⇒ công tắc «Thuê theo giờ» ở đầu thẻ Thời gian lưu trú, mặc định TẮT; giá trị form `rentalType` (0 / 1) bên dưới KHÔNG đổi (công tắc là ô giao diện `rentalHour` đồng bộ hai chiều); chưa gán dịch vụ giờ ⇒ bật bị trả về thuê ngày + công tắc tự tắt, tooltip nhãn «Thuê theo giờ (chưa cấu hình)». **Thay quyết định canvas 2026-12-09.** Cụm Sơ đồ phòng dùng cùng nhãn «Thuê theo giờ» | hộp Tạo đơn (dùng lại ở Sơ đồ phòng) |
| D15 | **Giữ** chi tiết đơn fullscreen + 4 tab (dev 2026-12-24); đóng câu hỏi «dialog-2xl hay fullscreen» | decisions |

Không làm (ghi `backlog.md`): nút «Check-in» ở danh sách chỉ mở chi tiết; nhớ tab lọc theo phiên; vẽ dải đầu từ dòng danh sách; bỏ `g-errors-inline` ở hộp Khách (giữ); nhãn `translate.instant` dựng lại khi đổi ngôn ngữ (app cố định tiếng Việt).

## Rà soát màn nghiệp vụ cơ bản (dev 2026-12-31 «ok sửa đợt 1 và đợt 2 luôn đi», A-258, decisions #193 – #195)

| Chỗ | Làm |
|---|---|
| Số dư ở mọi chỗ | nhãn «Còn nợ»; khách trả dư thì dải đầu hộp đơn đổi nhãn «Khách thừa», ô bảng viết «Thừa x»; không còn «Số dư Folio», «Còn thiếu», «Còn phải xử lý», «Dư» và dấu âm |
| Nút thoát hộp | «Đóng» ở mọi hộp nghiệp vụ; «Huỷ» chỉ còn ở hộp hỏi lại (đứng cạnh «Đặt phòng», «Đổi phòng» dễ hiểu là huỷ đơn / huỷ phòng) |
| Hộp tạo đơn, cột «Còn trống» | «3 / 4» · «Hết phòng» · «Vượt 3», tổng số ở chú thích (câu dài đè sang cột Giá); loại không có phòng dùng được thì không hiện nên không bị báo thiếu giá |
| Hộp tạo đơn ở 1366 × 633 | hết thanh cuộn thừa ở mép ngoài (chú thích ẩn của bảng lõi kéo dài hộp; tạm giữ bằng `g-simple-table { position: relative }` ở styles.scss, chờ lõi sửa) |
| Xếp phòng | chỉ «còn n phòng»; đặt vượt mới thêm «Vượt n phòng trống»; nhãn ô «Phòng» |
| Sửa đơn, thông tin đơn | «Tự động chuyển sang Sổ quỹ chung» |
