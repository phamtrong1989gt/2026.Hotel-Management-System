# UI/UX — Channel (kênh bán Hotel Link)

> **Trạng thái:** bản 7, 2026-12-29 — bản đầu còn ba màn Cấu hình, Đơn, Đồng bộ; «Đóng bán» hoãn (A-251); cả ba màn soi ở 1920×945 và 1366×633; **dev «chốt UI» ngày 2026-12-30** («chốt UI 3 bản mẫu đi, làm tiếp module Hotel Link», A-255).
> Nguồn: `_architecture/_session/decisions.md` A-201, A-202, A-204 … A-207, A-209, A-210, A-251 · `doc/modules/MOD-16_ket-noi-kenh-ban/` (đặc tả đầy đủ; bản đầu làm gọn) · luật `ux/kinds/settings-page`, `list`, `ux-global`.
> Nhìn ảnh: thiết kế từ mô tả và mã màn thật; bản mẫu đã soi ảnh.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí phức tạp | Số đo |
|---|---|---|---|
| Cấu hình Hotel Link | nghiệp vụ | ≥ 3 nhóm, có bảng con | công tắc + 4 nhóm · 12 ô + bảng ghép |
| Đơn từ Hotel Link | nghiệp vụ | danh sách + hộp chi tiết nhiều khối | 12 cột · 4 khối |
| Đồng bộ phòng trống | nghiệp vụ | lưới ma trận loại phòng × ngày | ≤ 31 cột ngày |
| Đóng bán (hoãn, A-251) | danh mục | danh sách + hộp 4 ô | theo M16-F03 |

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Vòng | Trạng thái |
|---|---|---|---|
| 1 | Cấu hình: ghép nối API và cấu hình job tự động | A-202 | đạt (bản mẫu) |
| 2 | Màn theo dõi đơn lấy từ Hotel Link | A-202 | đạt |
| 3 | Đồng bộ phòng trống thủ công lên Hotel Link | A-202 | đạt |
| 4 | Mỗi khối chiếm % của hàng, không mỗi khối một hàng | mẫu-2 | đạt: lưới 2×2 35/65, vừa một khung 1920×945 |
| 5 | Mỗi ô đồng bộ là ô số nhập được, mặc định = phòng trống còn lại | mẫu-2 | đạt (đang trừ số giữ lại, xem UI-CH-6) |
| 6 | Số bên Hotel Link chỉ ghi số, dễ so sánh | mẫu-2 → 4 | đạt: số Hotel Link ở dòng trên, ô nhập ngay dưới |
| 7 | Chi tiết đơn mở modal xl2 | mẫu-2 | đạt: `dialog-2xl` |
| 8 | Màn Đồng bộ có giao diện riêng | mẫu-2 | đạt: lịch kênh |
| 9 | Công tắc bật chức năng Hotel Link | mẫu-3 | đạt |
| 10 | Có cột tổng số phòng của loại; tên không phải «Tổng phòng» | mẫu-3 | đang dùng «Quỹ phòng», chờ dev |
| 11 | Bảng nhập theo ngày viền mảnh, ô vừa đủ, dòng không cao | mẫu-3 | đạt: dòng 51px |
| 12 | Chỉ đẩy ô lệch; đẩy cả khoảng thì Hotel Link lỗi | mẫu-3 → 4 | đạt: một nút, chỉ ô đã đổi và khác Hotel Link |
| 13 | Ô khác Hotel Link thì tô vàng, bỏ dòng số thừa | mẫu-4 | đạt; từ mẫu-8 tô theo chiều lệch (#24) |
| 14 | Thẻ số cho biết job tự động chạy cách đây bao lâu | mẫu-4 | đạt |
| 15 | Mặc định 31 ngày; bỏ «Sửa hàng loạt» | mẫu-4 | đạt |
| 16 | Lịch sử mở hộp, phân trang, bảng lõi có ô lọc cột | mẫu-4 | đạt |
| 17 | Rê chuột 3 giây thấy các phòng đang giữ chỗ | mẫu-5 | đạt |
| 18 | Hotel Link tự đẩy đơn về bằng webhook | mẫu-5 | đạt (bản mẫu), xem §3b |
| 19 | Rà API Hotel Link, thêm phần cần tích hợp / cần xem | mẫu-5 | đạt: nhật ký · báo đã nhận · Đóng bán; giá và số đêm tối thiểu chưa vẽ |
| 20 | Hàng ô nhập cách nhau theo chuẩn lõi (24) | mẫu-6 | đạt: thẻ-nhóm `g-fg` |
| 21 | Sửa các điểm soi UI/UX 1, 2, 3, 5, 6, 7 của màn Cấu hình | mẫu-6 | đạt (A-209); điểm 8, 9 không làm |
| 22 | Danh sách đơn vừa bề ngang 1920, đơn vướng lên đầu | mẫu-8 | đạt: 12 cột vừa khung, hết cuộn ngang |
| 23 | Đơn vướng có «Áp dù hết phòng» và «Bỏ qua» | mẫu-8 | đạt |
| 24 | Ô lệch phân biệt kênh mở dư (dễ bán trùng) với kênh mở thiếu | mẫu-8 | đạt: hai màu, đếm riêng |
| 25 | Màn Đồng bộ ở 1366×633 thấy đủ bốn loại phòng | mẫu-8 | đạt |
| 26 | Bỏ «Đóng bán» khỏi bản đầu; chưa nối được kênh thì không bật được công tắc | mẫu-8 | đạt (A-251) |

## 0c. Nguồn đã nhìn
- Mã màn thật: `notification-setting` (khuôn cài đặt), `ticket-price-for-day` (lưới loại phòng × ngày), `room-plan` (thanh chuyển ngày), `night-audit/log` (danh sách trong hộp).
- Tài liệu công khai của Hotel Link: `help.hotellinksolutions.com/connecting-your-property-to-a-pms-via-hotel-link-api` (đẩy phòng trống, giá, hạn chế; nhận đơn mới / sửa / huỷ; cửa sổ tới 720 ngày; khi lỗi hỗ trợ đòi nhật ký gửi nhận). Không công bố lệnh, dạng dữ liệu hay webhook.

## 1. Người dùng và việc chính
- **Cấu hình:** quản lý / kỹ thuật, hiếm khi sửa. Lỗi hay gặp: sai khoá, quên ghép loại phòng.
- **Đơn:** lễ tân / quản lý đặt phòng, nhiều lần mỗi ngày. Việc chính: tìm đơn vướng và xử lý.
- **Đồng bộ:** quản lý, khi nghi số trên kênh lệch hoặc cần đẩy ngay. Việc chính: đọc kênh → đẩy ô lệch.
- **Đóng bán (hoãn):** quản lý, thỉnh thoảng. Việc chính: ngừng bán vài ngày trên kênh, mở lại.

## 2. Thiết kế từng màn
### 2.1 Cấu hình Hotel Link (`settings-page`)
Trên cùng: MỘT dải `g-status-band` kèm công tắc **«Sử dụng Hotel Link»**, là mảng màu duy nhất của màn. Dải đọc cấu hình **đã lưu** (không đọc ô đang sửa dở): đang tắt · chưa kết nối · bị từ chối khoá · đang chạy thử · chưa tự đẩy · đang chạy thật. Tắt phải xác nhận.
Bật: lưới 2×2 tỉ lệ 35 / 65: **Kết nối | Ghép loại phòng** · **Mặc định cho đơn | Đồng bộ tự động**, mỗi khối là thẻ-nhóm `g-fg pms-card-raised` (gọn bằng `pms-cards-dense`), một nút Lưu ghim đáy. Rộng ≤ 1200px về một cột.

Chặn nhầm: lưu **đổi chế độ Chạy thử ⇄ Chạy thật** (cả hai chiều) hỏi xác nhận · sửa mã hoặc khoá thì huy hiệu về **Chưa kiểm tra** · còn sửa dở thì Tải lại, rời trang, đóng tab đều hỏi.

| Khối | Nội dung | Trạng thái của khối |
|---|---|---|
| Kết nối | mã khách sạn, khoá, chế độ; Kiểm tra kết nối; Lưu | chưa thiết lập · sai khoá · chỉ xem |
| Ghép loại phòng | loại phòng PMS · quỹ phòng · loại trên Hotel Link · giữ lại | chưa lấy loại phòng · trùng mã |
| Mặc định cho đơn | nguồn đặt, đối tác, thanh toán | — |
| Đồng bộ tự động | nhóm **Đẩy phòng trống**: lần chạy gần nhất · Tự đẩy theo lịch (chu kỳ 5 phút, 365 ngày). Nhóm **Nhận đơn**: đơn gần nhất và lần kéo bù · địa chỉ webhook + Chép địa chỉ (người chỉ xem không thấy) · Kéo bù đơn sót (30 phút, lùi 3 ngày) | chưa chạy · lần chạy lỗi · chưa nhận đơn nào |

### 2.2 Đơn từ Hotel Link (danh sách)
- Đầu trang: Kéo ngay · Tải lại · Xoá lọc. Thanh trên bảng: chip trạng thái, **lần nhận gần nhất**.
- Thứ tự: đơn «Cần xử lý» và «Lỗi» trước, rồi tới đơn nhận gần nhất.
- Cột (ghim STT, mã, khách, hành động; tổng ≤ 1620px): mã đơn kênh · khách · **trạng thái kèm lý do ngắn** (câu đủ ở tooltip và hộp chi tiết) · loại · **Nhận – Trả** (một cột, năm chỉ ghi ở ngày trả) · phòng · nguồn · tổng tiền · mã đặt phòng (bấm để mở đơn) · nhận lúc. Lọc theo loại đơn ở Bộ lọc nâng cao.
- Hành động dòng: ngoài là Thử lại, Xem chi tiết; menu ⋮ của đơn vướng có **Áp dù hết phòng** (chỉ đơn hết phòng, BR-M16-105) · Đã xử lý tay (BR-M16-106) · **Bỏ qua** (BR-M16-107). Ba thao tác này đòi lý do; hộp chi tiết có cùng bộ nút.
- Chưa vẽ: «Đã xử lý tay» phải chọn đặt phòng tương ứng (BR-M16-106); làm ở màn thật vì cần danh sách đặt phòng.
- Hộp chi tiết (`dialog-2xl`): Đơn (thêm **Cách nhận**: Hotel Link gửi sang / PMS kéo bù; **Báo đã nhận cho Hotel Link**: giờ báo hoặc «Chờ báo lại») → Khách → Phòng và giá từng đêm → Lịch sử xử lý.

### 2.3 Đồng bộ phòng trống (lịch kênh)
Đầu trang: **Nhật ký Hotel Link**.

| Khối | Nội dung | Trạng thái |
|---|---|---|
| Dải số | ô kênh mở dư (dòng dưới: số ô mở thiếu) · ô đẩy số 0 · job tự động chạy cách đây bao lâu + nhận đơn gần nhất · đẩy tay gần nhất · kết nối | chưa đọc: «–»; job trễ / lỗi đổi màu |
| Thanh ngày | Hôm nay · ‹ › · từ ngày · 7 / 14 / **31** ngày · loại phòng · Đọc từ Hotel Link · «n loại phòng chưa ghép» (mở Cấu hình) | — |
| Bảng | cột đứng yên Loại phòng · Quỹ phòng; mỗi ngày một cột: **số Hotel Link đang giữ** trên **ô nhập** (mặc định còn trống − giữ lại) | kênh mở dư: ô cam, dễ bán trùng · kênh mở thiếu: ô xanh, cả hai in đậm số Hotel Link · số sai (trống, lẻ, ngoài quỹ phòng): đỏ + câu lỗi khi rê / đặt con trỏ · bị từ chối: đỏ · chỉ xem: hiện số · ↑↓ chuyển hàng, lăn chuột không đổi số · còn số chưa đẩy thì rời trang hỏi |
| Khung «vì sao còn N phòng» | rê 3 giây vào ô: Quỹ phòng − Khoá − Booked − In-house = Còn trống − Giữ lại = Mặc định đẩy, rồi bảng phòng đang giữ chỗ | đang gõ thì không mở; Esc đóng |
| Thanh đáy | khi có ô chưa đẩy: **Đẩy n ô thay đổi** · Bỏ sửa | — |
| Chú giải | một dòng dưới bảng: ba màu ô; **số sửa tay và số sửa trên trang Hotel Link chỉ giữ tới lượt đẩy sau** (BR-M16-150, A-210); phần còn lại trong dấu «?» | — |

**Nhật ký Hotel Link** (`dialog-2xl`, 20 / 50 / 100 dòng): thời gian · việc (Đẩy phòng trống, Nhận đơn, Báo đã nhận, Lấy loại phòng) · người chạy hoặc Tự động · phạm vi / mã đơn · số lượng · kết quả · ghi chú; lọc ở tiêu đề cột. Nút dòng **Dữ liệu gửi nhận** (`dialog-lg`, chép cả hai).

Không có «Đẩy cả khoảng» và «Sửa hàng loạt». Đẩy nào cũng hỏi lại, ghi số ô và khoảng ngày.

### 2.4 Đóng bán (M16-F03) — HOÃN, ngoài bản đầu (A-251)
Mở lại khi Hotel Link xác nhận nhận lệnh đóng bán (D82). Tệp mẫu còn ở `features/sample/channel-stop-sell/`, không có đường dẫn. Tới lúc đó dùng số giữ lại hoặc Khoá phòng.
- Đầu trang: **Thêm quy tắc đóng bán** · Tải lại · Xoá lọc. Nhắc: đóng bán chỉ tác dụng trên kênh, muốn chặn hẳn dùng Khoá phòng (BR-M16-049).
- Một dòng «Đang đóng trong 365 ngày tới» theo từng loại phòng (BR-M16-055).
- Cột: loại phòng · từ · đến · lý do · trạng thái · người tạo · tạo lúc · người mở bán lại; mặc định lọc Sắp hiệu lực + Đang đóng.
- Dòng: Sửa (không đổi loại phòng) · Mở bán lại (đòi lý do). Không có xoá.
- Hộp `dialog-md`: loại phòng (một hoặc tất cả loại đã ghép) · từ / đến (từ ngày hệ thống, tối đa +719) · lý do ≤ 200. Trùng hoàn toàn quy tắc đang hiệu lực: nhắc, vẫn lưu (BR-M16-051).
- **Kênh chưa nhận lệnh đóng bán** (ca `unsupported`, đúng hiện trạng Hotel Link theo D82): khoá Thêm / Sửa / Mở bán lại, nêu lý do và hai cách thay thế (giữ lại, khoá phòng).

## 3. Lệch luật lõi — chờ dev duyệt
- Ô nhập trong lịch thấp 26px (lõi nhỏ nhất là `sm` 32px): lề âm ở SCSS của khối bảng, không dùng `!important`.

## 3b. Ghi chú cho BE `[AI-PROPOSED]`
- Webhook: địa chỉ mang mã bí mật riêng từng khách sạn; coi tin là tín hiệu rồi **đọc lại đơn qua API**; chống trùng theo (khách sạn, mã đơn, phiên bản); trả 200 nhanh, xử lý sau; PMS phải gọi tới được từ Internet qua HTTPS. Dạng tin và cách đăng ký: chờ tài liệu Hotel Link.
- Đẩy phòng trống: job tự động và lượt đẩy tay chỉ gửi ô đã đổi, chia lượt; so với số Hotel Link đọc tại lúc đẩy.
- Job đẩy tự động so số PMS với số Hotel Link đang giữ và ghi đè chỗ khác (kể cả số vừa sửa tay, A-210); không lưu số tay.
- Nhật ký lưu dữ liệu gửi / nhận đã lược khoá xác thực và thông tin khách, có hạn lưu.
- Địa chỉ webhook chứa mã bí mật: chỉ trả cho người được sửa cấu hình; che trong nhật ký truy cập.
- Lọc IP chỉ là lớp thêm, mặc định tắt, và chỉ dùng được khi Hotel Link công bố dải IP cố định.

## 4. Ánh xạ cho `/analyst`
Cấu hình = `settings-page` · Đơn = `list` + `detail-dialog` · Đồng bộ = màn riêng (lưới ma trận) + hộp `list` · Đóng bán = `list` + `form-dialog`.

## 5. Cần control mới
Không. Lịch dùng `g-simple-table`; khung rê chuột dùng `g-popover-panel` + CDK overlay.

## 6. Điểm cần dev quyết (đã áp mặc định)
| Mã | Đang áp | Phương án khác (hệ quả) |
|---|---|---|
| UI-CH-1 | Đơn tự tạo / sửa / huỷ đặt phòng; chỉ đơn vướng vào «Cần xử lý» | Duyệt từng đơn: đơn chờ duyệt chưa giữ phòng, dễ bán trùng |
| UI-CH-2 | Có chế độ «Chạy thử» (chỉ đọc) | Bỏ: lần nối đầu đẩy thẳng số lên kênh thật |
| UI-CH-3 | «Giữ lại» theo từng loại phòng | Bỏ: đẩy đúng số phòng trống |
| UI-CH-4 | Xem và đẩy tay tối đa 31 ngày | Dài hơn: đọc Hotel Link lâu (mỗi lượt gọi 10 ngày, nghỉ 3 giây) |
| UI-CH-5 | Chưa vẽ giá và số đêm tối thiểu (chưa có lệnh) | Vẽ thêm khi Hotel Link cấp tài liệu |
| UI-CH-6 | ĐÃ CHỐT (A-210): số sửa tay chỉ tạm thời, lượt đẩy sau ghi đè; mặc định ô = phòng trống − giữ lại | Giữ số tay tới khi bỏ: phải lưu ô khoá, đánh dấu và có nút trả về số PMS |
| UI-CH-7 | ĐÃ CHỐT (A-251): ẩn màn Đóng bán tới khi Hotel Link xác nhận | Có trong menu, khoá ghi khi kênh chưa nhận lệnh |

## 7. Tự kiểm (trình duyệt ẩn, không đăng nhập)
- Cấu hình (2026-12-17): ở 1920×945 bốn thẻ và bốn nút Lưu nằm trọn trong khung (thanh dev của bản mẫu làm trang cuộn thêm 6px); ở 1366×633 hàng thẻ dưới phải cuộn. Hàng ô cách 24. Đã thử: xác nhận đổi chế độ cả hai chiều (đồng ý và Không), huy hiệu Chưa kiểm tra, hỏi khi Tải lại / rời trang / đóng tab, người chỉ xem không có địa chỉ webhook, tắt / bật. Không lỗi console.
- Đồng bộ: 31 ngày, cuộn ngang với cột đầu đứng yên; chỉ đẩy ô khác Hotel Link; khung rê 3 giây mở / đóng đúng; nhật ký phân trang, lọc theo việc / người / kết quả, mở dữ liệu gửi nhận, không tràn ngang.
- Đơn: cách nhận và báo đã nhận hiện ở chi tiết.
- Đóng bán: lọc mặc định 3 dòng; thêm (thiếu ô bị chặn); mở bán lại đòi lý do; ca chưa hỗ trợ khoá ghi; chỉ xem không có nút ghi; rỗng. Không lỗi console.
- `ngc --noEmit` 0 lỗi · `check-i18n` đạt · `fe-layout-lint`: các màn kênh không lỗi (còn 1 lỗi, 2 cảnh báo có từ trước ở mẫu khác).
- Chưa build bản production; chưa có BE, SQL, spec.

- Đồng bộ (2026-12-17, sau khi sửa): lăn chuột và ↑↓ không đổi số; 2.5 / 99 / trống tô đỏ kèm câu lỗi, bấm Đẩy thì nhảy vào ô sai đầu tiên; hộp đẩy ghi số ô sửa tay; rời trang / đóng tab hỏi khi còn số chưa đẩy, kể cả ở tuần khác. Còn lại chưa làm: nháy khi đổi tuần, không nhảy tới ô lệch, hộp đẩy không liệt kê từng ô, ba điểm nhỏ.

- Mẫu-8 (2026-12-29), bấm thử bằng Chrome: Đơn: áp dù hết phòng, bỏ qua, xử lý tay đều khoá nút khi chưa có lý do, đơn đổi trạng thái và rời nhóm vướng; «Áp dù hết phòng» chỉ hiện ở đơn hết phòng. Đồng bộ: ô dư cam, ô thiếu xanh, ô bị từ chối đỏ; số sai ở hàng đầu và hàng cuối đều hiện câu lỗi trọn trong bảng; 1366×633 thấy đủ bốn loại phòng. Không lỗi trang.

## 7b. Bản mẫu (module sample)
Hai đường (chỉ dev): `/sample/<màn>` không cần đăng nhập và `/manage/<vai trò>/sample/<màn>` trong khung app.

| Màn | Route (dev) | Các ca `?state=` |
|---|---|---|
| Cấu hình | `/sample/channel-config` | default · new · auth-error · off · loading · error · viewer |
| Đơn | `/sample/channel-order` | default · need-action · detail · empty · loading · error · viewer |
| Đồng bộ | `/sample/channel-sync` | default · read · synced · auto-late · auto-error · push-error · test · off · nomap · loading · error · viewer |

- Nhãn ở `FE/src/app/features/main/channel-{config,order,sync,stop-sell}/i18n/`.
- Khối của màn Đồng bộ (bảng lịch, khung «vì sao còn N phòng») đã dời sang `features/main/channel-sync/parts/`; màn thật dùng lại đúng khối này.
- Dev «chốt UI»: **2026-12-30**, cả ba màn.

## 8. Việc áp dụng
Sinh mã theo ba module #49 ChannelConfig, #50 ChannelOrder, #51 ChannelSync (A-255). Khác bản mẫu ở các điểm ghi trong mục Giao diện của F-16-01, F-16-05, F-16-07.

## 9. Vòng duyệt
| Vòng | Ngày | Dev nhận xét | Kết quả |
|---|---|---|---|
| mẫu-1 | 2026-12-16 | khối chia % theo hàng; ô đồng bộ nhập được; bỏ chữ «HL»; chi tiết đơn xl2 | đã sửa |
| mẫu-2 | 2026-12-16 | Đồng bộ làm riêng; Cấu hình cần công tắc | đã sửa |
| mẫu-3 | 2026-12-16 | cột tổng phòng; bảng viền mảnh, ô thấp; chỉ đẩy ô lệch; đổi tên «Tổng phòng» | đã sửa |
| mẫu-4 | 2026-12-16 | tô vàng ô khác; thẻ job tự động; một nút đẩy; 31 ngày; bỏ sửa hàng loạt; lịch sử phân trang | đã sửa |
| mẫu-5 | 2026-12-16 | rê 3 giây xem phòng giữ chỗ; webhook; rà API, thêm màn | đã sửa |
| mẫu-6 | 2026-12-17 | soi UI/UX màn Cấu hình: hàng ô quá xa; làm điểm 1, 2, 3, 5, 6, 7 | đã sửa |
| mẫu-7 | 2026-12-17 | soi màn Đồng bộ: sửa bốn lỗi nặng; số sửa tay chỉ tạm thời | đã sửa, chờ dev (còn điểm vừa / nhỏ 5–11) |
| mẫu-8 | 2026-12-29 | «ok sửa bản mẫu và chặn bật công tắc luôn đi»: danh sách đơn quá rộng, thiếu hai thao tác; tách màu ô lệch; đủ bốn loại phòng ở 1366; bỏ Đóng bán khỏi bản đầu | đã sửa |
| chốt | 2026-12-30 | «chốt UI 3 bản mẫu đi, làm tiếp module Hotel Link» | chốt cả ba màn |
