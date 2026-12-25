# UI/UX — Shift «Ca làm việc» (thiết kế lại màn đã có mã)

> **Trạng thái:** bản 1 của `pt-ui` 2026-12-11 — thiết kế lại theo nhận xét của dev, TRONG luật lõi `ux/kinds` + `ux-global`; điểm khác đặc tả F-10 ghi ở mục 3b (chờ dev). Dev chốt bản mẫu 2026-12-11 (decisions #32); đã áp vào MÀN THẬT `features/main/shift` cùng ngày và xoá bản mẫu (mục 7b, 8) — dev CHƯA xem màn thật. Nguồn: `features/F-10-01…05`, `F-10-08` (R-10-…), `modules/Shift/{flow.md, screens.yaml, _session/decisions.md, ui-debt.md}`, `modules/ShiftCashMovement/`, A-108 / A-126, mã `features/main/shift*` và `ShiftService.Read.cs`. Nhìn ảnh: có — màn thật (`<lõi>/.local/ui-snap/20261211-0933`, `20261211-0935`) và bản mẫu (mục 7b).

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|---|
| «Ca của tôi» (F-10-01, F-10-02, F-10-08) | nghiệp vụ — nợ UI/UX A-104, nay dev yêu cầu | dev yêu cầu · màn nhập liệu chính · ô phụ thuộc · lưới con | 7 ô · 3 khối |
| «Tất cả ca» (F-10-05 M14 / M12) | nghiệp vụ | dev yêu cầu · hơn 8 cột | 8 cột hiện + 6 cột ẩn |
| «Chờ duyệt» (F-10-03 M8) | nghiệp vụ | dev yêu cầu (gộp vào một trang) | 8 cột hiện |

Chưa vẽ lại (còn nợ trong `ui-debt.md`): hộp Đóng cưỡng bức (M13), Báo cáo bàn giao (M15), Tham số ca (M16); hộp Nộp két / Chi, Sửa tiền đầu ca, Xem yêu cầu giữ như màn thật.

## 0b. Yêu cầu UI của dev (tích luỹ)
`đạt` = đạt trên bản mẫu theo tự kiểm. Bản mẫu đã được dev chốt 2026-12-11; màn thật mới áp, chưa chụp ảnh và dev CHƯA xem.

| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | «Phần ca này khá khó sử dụng» | lời dev, vòng mẫu-1 | mới (chỉ dev đánh giá được) |
| 2 | Vào «Ca làm việc» thấy ngay ca của mình trên trang, không còn hộp bật ra | đề xuất dev duyệt hướng | đạt |
| 3 | Ba chế độ trên cùng trang «Ca của tôi» (mặc định) · «Tất cả ca» · «Chờ duyệt»; không nhóm nút liền khối | như trên | đạt (tab gạch chân) |
| 4 | Dòng đầu: trạng thái + mở từ lúc nào; cảnh báo khi quá 24 giờ | như trên | đạt |
| 5 | Khối «Trong ca»: tiền đầu ca + Sửa; Nộp két · Chi tiền mặt; bảng giờ · loại · số tiền · trạng thái | như trên | đạt |
| 6 | Khối «Đóng ca» theo bước 1 đếm → 2 Xem chênh lệch → 3 Đóng ca; mỗi lúc một việc chính | như trên | đạt |
| 7 | Chưa mở ca: chỉ ô tiền đầu ca (+ chọn ca nếu màn thật có) + «Mở ca» | như trên | đạt (số bàn giao 1 dòng; lý do chỉ hiện khi khác số bàn giao; ghi chú gấp) |
| 8 | «Tất cả ca»: ca chưa đóng LUÔN hiện; bớt cột; «Bộ lọc nâng cao»; ô lọc ngày không cắt chữ | như trên | đã áp màn thật (D1 máy chủ lọc và sắp; D6 có «Bộ lọc nâng cao»), chờ dev xem |
| 9 | Đếm mù (A-108 / A-126): trước «Xem chênh lệch» không hiện kỳ vọng hay tổng suy ra được (đổi 2026-12-11: tiền mặt kỳ vọng hiện trước, decisions #38) | lời giao | đạt |
| 10 | Giữ nguyên: đếm lại có trần, vượt ngưỡng chờ duyệt + lý do, rút yêu cầu, khoản chi chờ chặn đóng, két chung chặn mở, quyền theo nút | lời giao | đạt (mô phỏng) |
| 11 | Bản mẫu xem từng ca qua `?state=` + ô đổi ca cuối trang | lời giao | đạt |
| 12 | Ở 1366 thấy bước đóng ca đầu tiên không cần cuộn; kiểm 1366 và 1920 | lời giao | đạt |
| 13 | Bám SRS và màn thật, không sáng tác chức năng; giải pháp đơn giản, control sẵn có | sở thích đã nêu | đạt (khác SRS: mục 3b) |
| 14 | Danh sách một dòng một bản ghi, ghim cột, cuộn trong khung, ô tên đủ rộng | sở thích đã nêu | đạt (tên quá dài: «…» + xem đủ khi rê chuột) |
| 15 | Ô hay nhập trước; các hàng ô thẳng cột theo một lưới | sở thích đã nêu | đạt |
| 16 | Một thao tác thì hiện thẳng, không giấu «…» | sở thích đã nêu | đạt |
| 17 | Chi tiết gọn, bảng phụ icon + chữ, không ô số to, không vạch thừa | sở thích đã nêu | đạt |
| 18 | Nạp không nháy; lỗi chỉ theo lõi | sở thích đã nêu | đạt (skeleton lần đầu); màn thật giữ nội dung cũ khi nạp lại |
| 19 | Không cột / ô lọc Khách sạn | sở thích đã nêu | đạt |
| 20 | «Trước mắt xem giao diện đang vỡ khá nhiều» — màn hẹp: hai cột xếp một cột dưới 1200px; «Tất cả ca» lọc trạng thái bằng hàng chip của lõi (bỏ ô lọc ở cột), cột Trạng thái đứng sau Người dùng | lời dev 2026-12-11 | đã áp màn thật (xếp một cột dưới 1200px; hàng chip của lõi), chờ dev xem; dev chưa chỉ rõ chỗ vỡ ; ô chọn Trạng thái ở cột ĐÃ KHÔI PHỤC ở #35 (bỏ nó là do thiết kế tự chọn, không phải lời dev — lời dev ở dòng này chỉ là «giao diện đang vỡ»). decisions Shift #54 |
| 21 | Màn thật «Ca của tôi»: «ko chuẩn lắm về bố cục» (khoanh dòng trạng thái + dải cảnh báo) — cảnh báo quá giờ thành nhãn cùng dòng trạng thái, các khối cách nhau | lời dev 2026-12-11 | đã sửa, dev đã xem một phần |
| 22 | «Check bố cục chứ nó sát nhau quá» (gạch dưới ba tiêu đề bước đóng ca) — mỗi thẻ và mỗi bước có khoảng cách (`g-stack` mặc định KHÔNG có khoảng, phải khai cỡ) | lời dev 2026-12-11 | đã sửa, chờ dev xem lại |
| 23 | «UI UX đóng ca vẫn chưa được tốt lắm, theo tôi có 1 nút Đóng ca mới show ra form bên phải» — bản mẫu `features/sample/shift-close` (dùng lại hai khối thật, dữ liệu giả; khối đóng ca có nút ×). Màn thật CHƯA đổi | lời dev 2026-12-11 | bị thay bởi #24 |
| 24 | «Dùng table slim border, đóng ca sẽ là nút bên dưới xong hiện form 100 xuống bên dưới» — bản mẫu: bảng gọn kẻ viền (`pms-table-bordered` + dense), nút «Đóng ca» dưới khối «Trong ca», form rộng hết trang ngay dưới, ba bước xếp ngang | lời dev 2026-12-11 | dev chốt, đã chuyển sang màn thật, xoá bản mẫu |
| 25 | «Nên cho xem con số Tiền mặt kỳ vọng trước khi xem chênh lệch» — dòng «Tiền mặt kỳ vọng» ở bước 1, trên ô tiền đếm; sau khi xem thì bảng phép tính nói số này | lời dev 2026-12-11 | đã sửa, chờ dev xem |
| 26 | «List trên còn khá rộng có thêm cột nào quan trọng không, box dưới nhìn khá sộc sệch» + «có thể nhiều bản ghi» — bản mẫu vòng 2 `sample/shift-close`: dải sáu số của ca, bảng thêm cột Loại / Người nhận, cuộn trong khung; khối đóng ca một lưới bốn cột, bỏ bước «Xem chênh lệch». Màn thật CHƯA đổi | lời dev 2026-12-11 | bị thay bởi #27 («lại đi khá xấu») |
| 27 | Dev chọn bố cục «phiếu hai cột bên dưới», bỏ «Xem chênh lệch», cho chụp màn — bản mẫu vòng 3: khoản trong ca ở trên (tiền đầu ca cùng hàng tiêu đề, cột Loại / Người nhận, cuộn trong khung); «Đóng ca» mở phiếu: trái bảng phép tính, phải ô đếm + chênh lệch cùng hàng, lý do, nút. Đã chụp 1920 / 1366 | lời dev 2026-12-11 | bản mẫu chờ dev chốt |
| 28 | «Ốp vào chính thức đi» — bản mẫu vòng 3 đã áp vào màn thật (decisions #39: `GetCloseSheet`, bỏ bước «Xem»), mẫu `sample/shift-close` đã xoá | lời dev 2026-12-11 | đã áp màn thật |
| 29 | «Tiền trong ca nên luôn show ở ca của tôi» (chọn bố cục bảng dọc bên phải) + «nút đóng ca phải nổi bật, kèm mô tả cho người dùng dễ hiểu» — màn thật: cột phải bảng tiền luôn hiện, dưới là «Kết thúc ca» ba bước + nút lớn. Đã chụp 1920 / 1366 | lời dev 2026-12-12 | đã áp, chờ dev xem |
| 30 | «Giờ ghi full ngày tháng năm» + «click vào đóng ca nên mở 1 popup nhập vào» + «click vào khoản tiền tổng nào show ra chi tiết» — màn thật: cột Giờ ghi dd/MM/yyyy HH:mm; «Đóng ca» mở HỘP nhập số đếm; số của thu / hoàn / nộp két / chi bấm mở hộp «Chi tiết». Đã chụp 1366 | lời dev 2026-12-12 | đã áp, chờ dev xem |
| 31 | «click vào tiền thu bạn lại ra ngày tạo như thế ko đúng đâu» + «1 dòng 1/12 sao có thể cùng sổ với 11/12 được nhỉ» + «đề xuất cách thế giới dùng» — SỔ CA bám ngày hệ thống: mọi mốc hiện «ngày hệ thống + giờ trong ngày» (hộp «Chi tiết» một cột ngày giờ ghép cho cả bốn loại, khối hoạt động, «Mở từ …», báo cáo bàn giao, hộp Nộp két / Chi và chi tiết khoản); giờ máy thật chỉ ở chú thích (rê chuột). Ca / khoản có từ trước khi có cột rơi về giờ thật. Dòng #32 làm tiếp hai danh sách. | lời dev 2026-12-12 | Chỉ sửa dòng thu / hoàn (decisions #42 cũ — để lệch 01/12 với 11/12 trong cùng ca) | đã áp, chờ dev xem |
| 32 | «có» (làm tiếp hai danh sách theo ngày hệ thống) — «Tất cả ca»: cột Mở ca / Đóng ca hiện ngày hệ thống + giờ, khoảng lọc theo ngày hệ thống lúc mở ca, khoảng mặc định kết thúc ở Ngày HT; danh sách khoản nộp két / chi và «Chi chờ xác nhận»: cột Giờ ghi hiện ngày hệ thống + giờ, lọc khoảng ngày theo ngày hệ thống lúc ghi. Giờ máy thật ở chú thích (rê chuột). Phiếu chờ duyệt + lịch sử sửa tiền đầu ca: xem #33. CHƯA đổi: «Bộ lọc nâng cao» theo OpenedAt / ClosedAt | lời dev 2026-12-12 | — | đã áp, chờ dev xem |
| 33 | «Làm đi» (làm tiếp phiếu chờ duyệt + lịch sử sửa tiền đầu ca theo ngày hệ thống) — tab «Chờ duyệt»: cột Giờ gửi / Giờ mở (ẩn) và hộp «Xem yêu cầu» (Giờ gửi, Giờ mở ca, Giờ quyết định) hiện ngày hệ thống + giờ; khối «Chờ duyệt» của «Ca của tôi» (Gửi lúc); báo cáo bàn giao (Thời điểm đếm lần đầu; bảng lịch sử sửa tiền đầu ca, cột Giờ sửa); chi tiết khoản (Giờ xác nhận / từ chối, Giờ huỷ). Giờ máy thật ở chú thích (rê chuột) của hai danh sách. KHÔNG đổi bố cục | lời dev 2026-12-12 | — | đã áp, chờ dev xem |
| 34 | «có» (sửa khoảng ngày mặc định của «Tất cả ca» khi nạp lại trang) — khoảng «Giờ mở» tự đặt lại theo Ngày HT khi Ngày HT tải xong, nếu người dùng chưa đổi lọc; không đổi bố cục | lời dev 2026-12-12 | — | đã áp, đã chụp màn (khoảng 25/11–01/12, ca 1 hiện) |
| 35 | «làm đi chú ý input search cột ko chuẩn core» — hai hộp danh sách: hàng lọc do lõi vẽ (ô có chữ gợi ý đọc được), thêm ô lọc Trạng thái / Người dùng / Giờ đóng / Loại đóng («Tra cứu ca») và Chủ ca / Giờ gửi («Chờ duyệt»), cột thao tác một nút, «Đóng cưỡng bức» chuyển vào hộp báo cáo ca | lời dev 2026-12-13 (điều phối chuyển) | — | đã làm (decisions Shift #54), chờ dev xem; chưa chụp màn |
| 36 | «Nộp két và chi tiền mặt review lại dễ sử dụng ui ux thực sự đúng chuẩn», «ok chốt cả gói, làm đi» — gom về «Ca làm việc»; hộp ghi hiện tiền trong két + còn lại + cảnh báo trước khi ghi; bảng «Trong ca» gọn (giờ hai dòng, trạng thái chỉ khi bất thường, gạch số khoản huỷ, nút «Huỷ», bấm dòng xem); hộp huỷ nêu loại + số tiền; chi chờ xác nhận thành hộp | dev 2026-12-13 (decisions #59) | màn thật đã áp, ảnh 1366 đã chụp 2026-12-13; chưa chụp: cảnh báo khi gõ số tiền, hộp xác nhận / từ chối; dev xem ảnh và báo lỗi icon tiêu đề nhóm (đã sửa) |
| 37 | dev 2026-12-24 chốt review UX (cụm D, FE, không đổi nghiệp vụ): S1 không mã ca / mã khoản trên màn (tiêu đề «của <tên>, mở <giờ>»); S2 «Tiền đầu ca hiện tại» kiểu Việt; S3 MỘT tên «Tiền phải có trong két», cột nút «Hành động»; S4 bảng trong hộp báo cáo `dense` + viền + `trackBy`; S5c «Đóng cưỡng bức» / «Tham số ca»: nút chính không khoá theo form, lõi tô đỏ + nhảy tới ô; S6 ô vẽ ngay khi mở (Tham số ca, Đóng ca, Nộp quỹ / Chi); S11 chính tả «Huỷ» / «Xoá»; D7 «Tra cứu ca» hai nút hiện thẳng, «Ca của bạn còn mở» ở lại «Ca của tôi» | dev 2026-12-24 (decisions #60) | đã áp trên mã + test nối dây; CHƯA chụp màn thật |

## 0c. Nguồn đã nhìn
- Ví dụ doc-v3 (đọc mã): `tabs/tabs-page-head`, `table/simple-table-custom`, `table/simple-table-rows`, `table/table-action-approve-reject`, `form/form-group-action`, `form/form-group-numbered`, `cards/cards-note`, `screens/screens-entry-form`. Không chụp riêng các trang `/doc-v3/…`.
- Ảnh màn thật: danh sách ca, nộp két / chi, yêu cầu đóng ca (`20261211-0933`), hộp «Ca của tôi» (`20261211-0935`). Thấy: ca mở từ 01/12 không có trong danh sách vì lọc 7 ngày; hộp «Ca của tôi» không có nút / danh sách nộp két - chi; ô lọc ngày cắt chữ; lưới rộng hơn khung (1876 / 1074).

## 1. Người dùng và việc chính
- Lễ tân / thu ngân: mở ca, ghi nộp két / chi, đếm tiền, đóng ca (mỗi ca một lượt). Quản lý: xem mọi ca, duyệt chênh lệch, đóng cưỡng bức.
- Lỗi hay gặp: quên đóng ca (bộ lọc ngày che mất ca cũ); đếm cho khớp số máy (từ 2026-12-11 chủ ca thấy tiền mặt kỳ vọng nên giao diện không còn chặn việc này, decisions #38); còn khoản chi chờ xác nhận nên không đóng được.

## 1b. Bối cảnh và chuẩn ngành
Phần mềm quản lý khách sạn, dùng ở quầy trên màn 1366–1920, thao tác nhanh, nhiều người luân ca. Mẫu thường gặp `[AI-PROPOSED]`:

| Mẫu | Vì sao dễ dùng | Áp dụng được? | Cách áp dụng |
|---|---|---|---|
| Ca của mình là trang làm việc, không phải hộp | không phải mở rồi đóng nhiều lớp | có | tab mặc định |
| Đếm trước, xem chênh lệch sau, theo bước đánh số | biết đang ở đâu, bước nào còn khoá | có | `g-badge` 1-2-3 |
| Việc còn dở luôn nằm đầu danh sách | không sót ca quên đóng | cần BE | sắp chưa đóng lên đầu |
| Hàng chờ duyệt ở cùng nơi, có số đếm | thấy ngay việc phải làm | có (đếm cần endpoint) | badge trên tab |

## 2. Thiết kế từng màn

### 2.1 Khung trang (U21)
**Từ 2026-12-13 (dev chốt, decisions #53) — thay hàng tab:** hàng đầu = tiêu đề trang của lõi (`g-header`: icon + «Ca làm việc») + nút bên phải «Làm mới» · «Tra cứu ca» · «Chờ duyệt (n)» (số chỉ khi > 0) · «Tham số ca»; nội dung trang = «Ca của tôi», bố cục không đổi. «Tra cứu ca» và «Chờ duyệt» mở HỘP `dialog-3xl` (`lookup/`; decisions #55) chứa đúng danh sách ở mục 2.3 / 2.4, bảng cao cố định cuộn trong khung, đầu bảng dính; hộp con mở chồng lên, đóng thì về hộp danh sách. Đóng hộp ⇒ đếm lại số chờ duyệt, có ghi thì «Ca của tôi» đọc lại. Quyền nút = quyền tab cũ (`Index`). Liên kết sâu `?view=list` · `?view=requests` · `?shiftId=` mở đúng hộp, đóng hộp thì gỡ tham số. Đổi khách sạn ⇒ hộp tự đóng.

### 2.2 «Ca của tôi»
| Khối | Vị trí | Nội dung | Luôn thấy 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| Dải trạng thái | hàng 1, cả bề ngang | pill trạng thái · «Mở từ HH:mm dd/MM/yyyy · Đã mở … · tên ca» | có | quá giờ: `g-note--warn` | `cards/cards-note` |
| Trong ca | hàng 2, cột TRÁI | một hàng đầu: số khoản · «Nộp két» · «Chi tiền mặt»; bảng giờ ghi (đủ dd/MM/yyyy HH:mm) · loại · nội dung (kèm người nhận) · số tiền · trạng thái · huỷ, mới nhất đứng đầu, KHÔNG dòng tổng, cuộn trong khung (60vh) | có | rỗng: chữ trong bảng; chờ duyệt / thiếu quyền: ẩn nút | `table/simple-table-custom`, `form/form-group-action` |
| Tiền trong ca | hàng 2, cột PHẢI, LUÔN hiện | phép tính: đầu ca + thu − hoàn − nộp két − chi = phải có trong két; nút «Sửa tiền đầu ca»; số của thu / hoàn / nộp két / chi là nút chữ có mũi tên — bấm mở hộp «Chi tiết» (các dòng cấu thành; số 0 không bấm) | có | đang nạp: `g-skeleton`; lỗi: cảnh báo + «Thử lại»; không quyền Close / chờ duyệt: chỉ dòng tiền đầu ca | `table/simple-table-rows`, `cards/cards-note` |
| Kết thúc ca → Đóng ca | cột phải, dưới bảng tiền | ba bước hướng dẫn + nút lớn hết ngang «Đóng ca»; bấm ⇒ HỘP «Đóng ca» (dialog-md, tự đọc phiếu): tiền phải có trong két, tiền đếm, chênh lệch, cảnh báo vượt ngưỡng, lý do, «Thêm ghi chú», câu nhắc sau khi đóng; nút «Đóng ca» / «Gửi duyệt» trong hộp là lời xác nhận (không hộp thứ hai) | có (1366×768) | còn khoản chi chờ: cảnh báo, khoá nút | `cards/cards-note` |
| Yêu cầu đang chờ (thay khối Đóng ca) | cột phải | Giờ gửi · Tiền đếm · Lý do · Ghi chú; «Rút yêu cầu đóng ca» (KHÔNG số két / chênh lệch) | có | ca `PendingClose` | `cards/cards-note` |
| Mở ca (chưa có ca) | một cột 520px | dòng số bàn giao · tiền đầu ca · lý do (khi khác) · Ca · «Thêm ghi chú» · «Mở ca» | có | bị chặn két chung: cảnh báo, «Xem ca chưa đóng», «Mở ca» khoá | `screens/screens-entry-form` |
| Vừa đóng | một cột 520px | tóm tắt + «Mở ca mới» · «Báo cáo bàn giao» | có | — | `cards/cards-note` |
| Đang tải / lỗi | thay thân | hai thẻ `g-skeleton` / `g-error-state` + «Thử lại» | — | — | — |

Dưới 960px hai cột xếp dọc (`.g-sidebar` của lõi). **Thứ tự Tab:** tab → nút trang → Nộp két → Chi tiền mặt → huỷ khoản từng dòng → Sửa tiền đầu ca → số của từng khoản (hộp Chi tiết) → «Đóng ca» (mở hộp: Tiền đếm → Lý do → Đóng ca). Không tự focus khi vào trang.

```
[Ca của tôi]  Tất cả ca  Chờ duyệt(2)                              [Làm mới] [Tham số ca]
(Đang mở) Mở từ 07:02 11/12/2026 · Đã mở 6h 25m · Ca sáng
+ Trong ca · 2 khoản           [Nộp két][Chi tiền mặt] +  + Tiền trong ca     [sửa đầu ca] +
| Giờ ghi | Loại    | Nội dung · người nhận | Số tiền | |  | Tiền đầu ca        2.000.000  |
| 11:20   | Chi     | …                     |  50.000 | |  | + Thu / − Hoàn / − Nộp / − Chi |
| 08:15   | Nộp két | …                     |       … | |  | Phải có trong két         …   |
+------------------------------------------------------+  +-------------------------------+
                                                          + Kết thúc ca ------------------+
                                                          | 1. Đếm  2. Nhập số  3. Đóng   |
                                                          | [          Đóng ca          ] |
                                                          +-------------------------------+
```

| # | Khối | Ô | Control | Tham số | Nhãn VI | Gợi ý | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Mở ca | `openingCash` | `ct-field money` | `maxDecimals=0` | Tiền mặt đầu ca | điền sẵn số bàn giao | có | — | R-10-01, UI-10-01-5 |
| 2 | Mở ca | `openingReason` | `ct-field textarea` | `rows=2` | Lý do khác số bàn giao | nút «Dùng số bàn giao» | khi khác | `openingCash` | R-10-01-12 |
| 3 | Mở ca | `shiftDefinitionId` | `ct-field select` | chọn sẵn ca chứa giờ máy chủ | Ca | không có danh mục: dòng chữ | không | danh mục ca | UI-10-01-3 |
| 4 | Mở ca | `openNote` | `ct-field textarea` | gấp | Ghi chú | — | không | — | F-10-01 M2 |
| 5 | Đóng ca | `countedCash` | `ct-field money` | — | Tiền mặt đếm thực tế | chênh lệch hiện cùng hàng khi gõ | có | — | R-10-02, decisions #39 |
| 6 | Đóng ca | `differenceReason` | `ct-field textarea` | `rows=2` | Lý do chênh lệch | — | khi chênh khác 0 | tiền đếm, phiếu đóng ca | R-10-02 |
| 7 | Đóng ca | `closeNote` | `ct-field textarea` | gấp | Ghi chú đóng ca | — | không | — | F-10-02 |

**Nút:** chính (một mỗi lúc): «Mở ca», hoặc «Đóng ca» (nút lớn hết ngang: mở hộp nhập số đếm, rồi «Đóng ca» / «Gửi duyệt» trong hộp). Viền: Nộp két, Chi tiền mặt, Rút yêu cầu. Chữ: Thêm ghi chú, Dùng số bàn giao. Icon: Sửa tiền đầu ca, huỷ khoản. Nút chính trong hộp Đóng ca là lời xác nhận — không còn hộp xác nhận thứ hai (decisions #41). Chữ có mũi tên: số của thu / hoàn / nộp két / chi.
**Chữ mới (`shift.*`):** `section.activity`, `section.money`, `end.*`, `lines.*`, `closedDone`, `movement.{item,type,content,count,typeDrop,typePayout}`, `calc.*`, `diffWord.*`, `openedSince`, `openNew`, `addNote`, `viewUnclosed`, `thresholdAhead`, `pendingPayoutHint`, `mineLoadError`, `tabAll`, `tabRequests`, `unclosedAlwaysShown`, `note.cancel`, `request.{decide,ownHint}`.
**Tiếp cận:** pill luôn có icon + chữ; lỗi nằm trên ô (lõi); dấu «ghi sau lần đếm đầu» có `aria-label`; đang tải `aria-busy`.

### 2.3 Hộp «Tra cứu ca» (kind `list` trong hộp)
- 8 cột hiện: STT · Mã ca · Người dùng (ghim) · Trạng thái (pill, «quá giờ») · Giờ mở · Giờ đóng · Chênh lệch (đỏ khi khác 0; ca chưa đóng «—») · Loại đóng. Ẩn: Tiền đầu ca, kỳ vọng, đếm, Số lần đếm lại, Người duyệt (UI-10-05-3).
- Lọc ở tiêu đề cột (L4; hàng lọc do LÕI vẽ theo `col.find`, decisions #54): Mã ca = ô số «Lọc theo mã» (tham số `id` = đúng một ca, bỏ khoảng ngày — cùng đường với mở sâu `?shiftId=` từ Đóng ngày, nên KHÔNG còn dòng chữ «Đang xem ca #…» phía trên bảng) · Người dùng = ô chọn nạp sẵn (người có ca ở khách sạn; chỉ tên, trùng tên mới kèm mã) · Trạng thái = ô chọn, cùng tham số `status` với hàng chip · Giờ mở, Giờ đóng = hai ô «Từ ngày – Đến ngày» của lõi như các danh sách khác, chọn xong nhấn Enter mới lọc (decisions #55) · Loại đóng = ô chọn. Có lọc Giờ đóng / Loại đóng thì ca chưa đóng không hiện; bắt đầu lọc «Giờ đóng» thì khoảng «Giờ mở» còn mặc định được bỏ (khoảng tự chọn giữ nguyên), thôi lọc thì đặt lại (decisions #58). Chênh lệch và các cột tiền KHÔNG BAO GIỜ có ô lọc (đếm mù). Chú thích «Ca chưa đóng luôn hiện, kể cả ngoài khoảng ngày; lọc theo Giờ đóng hoặc Loại đóng thì chỉ còn ca đã đóng» ở dấu «?» tiêu đề cột Trạng thái (dev 2026-12-12).
- Ca chưa đóng đứng đầu, rồi ca đã đóng theo giờ mở giảm dần (D1).
- Trong hộp (decisions #53): KHÔNG có «Bộ lọc nâng cao» / bộ lọc đã lưu — lõi chỉ dựng cho danh sách trang (GAP); hàng chip do màn đặt bằng `g-status-chips` ở khe `table-top` — nằm TRONG khung bảng, cùng nền + vạch chân như màn danh sách (decisions #55). Ô «Mã ca» chỉ gửi số nguyên dương; xoá ô sau khi vào bằng `?shiftId=` ⇒ đặt lại khoảng ngày mặc định.
- Cột thao tác HAI nút hiện thẳng (≈ 86px; dev 2026-12-24 chốt review UX D7 — thay «MỘT nút ≈ 54px» của #35): «Báo cáo bàn giao» (quyền Detail, mọi dòng) + «Đóng cưỡng bức» (quyền ForceClose, chỉ ca ĐANG MỞ của người khác); «Đóng cưỡng bức» vẫn còn ở chân hộp báo cáo. Hộp «Chờ duyệt» giữ MỘT nút (54px). Liên kết ?shiftId= = ca của chính mình không mở hộp này (ở lại «Ca của tôi»). Bề ngang dư của hộp dồn vào cột «Loại đóng» (hộp Chờ duyệt: «Lý do»). Không Xuất / Nhập, không cột Khách sạn.

### 2.4 Hộp «Chờ duyệt» (kind `list` trong hộp)
- 8 cột hiện: STT · Chủ ca (ghim) · Giờ gửi · Tiền kỳ vọng · Tiền đếm · Chênh lệch · Lý do · Trạng thái (dòng chờ: nút chữ «Từ chối» · «Duyệt»; dòng đã xử lý: pill). Mã ca ẩn mặc định (UI-10-03-6).
- Ô lọc ở tiêu đề cột (lõi vẽ): Chủ ca (ô chọn nạp sẵn) · Giờ gửi (hai ô «Từ ngày – Đến ngày», theo ngày hệ thống lúc gửi) · Trạng thái (mặc định «Chờ duyệt», chọn «Tất cả» để xem hết) · Mã ca khi bật cột. Không lọc cột tiền (đếm mù). Cũ nhất trước (như màn thật).
- Yêu cầu của chính mình: kỳ vọng / chênh lệch «—», chữ «Bạn không tự duyệt» (R-10-03-19). «Xem» mở hộp như màn thật.
- Hàng chip trạng thái trong khung bảng (màn thật, decisions #56): Tất cả · Chờ duyệt · Đã duyệt · Từ chối · Đã rút, mở sẵn «Chờ duyệt»; số trên chip theo cùng bộ lọc với danh sách (bỏ lọc trạng thái).

### 2.5 Đối chiếu SRS / đặc tả ↔ bản mẫu ↔ màn thật
| Hạng mục | SRS / đặc tả F-10 | Bản mẫu | Màn thật hiện tại |
|---|---|---|---|
| Vào màn | «Ca của tôi» là trang (UI-10-01-1) | trang, tab mặc định | hộp mở từ danh sách ca |
| Mở ca / đóng ca | hộp Mở ca; trang Đóng ca ba thẻ dọc (UI-10-02-1) | một trang: khối Mở ca tại chỗ; đang mở: hai cột (khoản · tiền trong ca + đóng ca) | hộp «Ca của tôi» + hộp Mở ca |
| Khoản của ca | bảng 7 cột + dấu «ghi sau lần đếm đầu» | 5 cột + nút huỷ; người nhận đi cùng nội dung; dấu icon | không có trong hộp «Ca của tôi» |
| Nộp két / Chi | hai nút, một hộp (UI-10-08-2) | hai nút trong khối Trong ca (hộp: bản mẫu chỉ báo) | ở màn Nộp két / chi riêng |
| Đếm mù | A-108 | giữ | giữ (2026-12-11 bỏ cho tiền mặt kỳ vọng, #38) |
| Ngưỡng sau khi xem | hiện «Ngưỡng cần duyệt» (UI-10-02-5) | cảnh báo khi vượt | không hiện trước khi đóng |
| Chờ duyệt, chủ ca xem | có kỳ vọng + chênh lệch | không | không (api.yaml `GetCurrent` không trả) |
| Danh sách mặc định | 7 ngày, giờ mở giảm dần (R-10-05-3) | chưa đóng luôn hiện, đứng đầu | 7 ngày, mất ca cũ còn mở |
| Cột danh sách | 8 hiện (UI-10-05-3) | 8 hiện | 14 cột theo lời dev |
| Lọc nhanh chưa đóng | chip trạng thái (UI-10-05-4) | ô lọc cột; bỏ nút «Ca chưa đóng» | nút «Ca chưa đóng» + ô lọc cột |
| Cảnh báo quá giờ trên lưới | dải `g-note` (UI-10-05-6) | không; dòng có «quá giờ» | không có |
| Yêu cầu đóng ca | trang riêng, chip trạng thái (UI-10-03-1) | tab, ô lọc cột | route riêng, ô lọc cột; nút icon Duyệt / Từ chối hiện ở mọi dòng (lỗi, mục 8) |

## 3. Lệch luật lõi (`ux/kinds`, `ux-global`) — CHỜ DEV DUYỆT
Không có.

### 3b. Khác đặc tả F-10 (đã duyệt 2026-11-21) — dev chốt 2026-12-11 (decisions #32)
| Điểm | Đặc tả | Đề xuất (đã vẽ trên bản mẫu) | Cần gì | Trạng thái |
|---|---|---|---|---|
| D1 | R-10-05-3 / 4: chỉ bỏ lọc ngày khi lọc Chưa đóng / Đang mở / Chờ duyệt | ca chưa đóng luôn hiện, đứng đầu | BE + đặc tả | dev duyệt 2026-12-11; đã làm BE + FE |
| D2 | F-10-02: chủ ca thấy kỳ vọng / chênh lệch khi chờ duyệt | không hiện (theo `api.yaml`, A-108) | sửa đặc tả | dev chốt GIỮ (chủ ca không thấy); đặc tả ghi theo |
| D3 | UI-10-02-5: hiện ngưỡng sau khi xem | cảnh báo «Vượt ngưỡng …» ở bước 2 | BE trả ngưỡng trong kết quả xem | dev duyệt; đã làm: kết quả xem trả `DifferenceThreshold`, nút thành «Gửi duyệt» |
| D4 | «Ca của tôi», Mở ca, «Yêu cầu đóng ca» là trang / hộp riêng (UI-10-01-2, UI-10-02-1, UI-10-03-1) | gộp một trang, mở ca tại chỗ; danh sách ca và yêu cầu đóng ca là hộp trên trang (2026-12-13, decisions #53 — thay ba tab) | chỉ FE + đặc tả | dev duyệt; đã làm |
| D5 | không có số đếm ngoài chip | số trên nút «Chờ duyệt» | endpoint đếm `[AI-PROPOSED]` | dev duyệt; đã làm KHÔNG thêm endpoint: lấy tổng của `SearchCloseRequests?status=0&pageSize=1` |
| D6 | danh sách không có «Bộ lọc nâng cao» được cài | có nút | BE áp `Filter` / `FilterMeta` (`ShiftService.Read.SearchPagedAsync` đang tự dựng điều kiện) | dev duyệt; BE đã làm (chỉ Id, Giờ mở, Giờ đóng, Trạng thái, Tiền đầu ca, Số lần đếm lại — không kỳ vọng / đếm / chênh lệch); trong hộp «Tra cứu ca» lõi không dựng nút nên màn hiện KHÔNG có (decisions #53) |

## 4. Ánh xạ cho `/analyst`
Một route `shift` (`?view=list|requests`, `?shiftId=` mở hộp tương ứng). Mã: `shift.component` (đầu trang + «Ca của tôi») · `mine/` + `parts/` (tại chỗ) · `lookup/` (hộp chứa danh sách) · `list/` («Tra cứu ca», lưới của lõi) · `close-request/` («Chờ duyệt», lưới của lõi) · `setting/` (Tham số ca). Mục 8 dưới đây là lượt áp dụng 2026-12-11 (bản ba tab) — phần khung trang đã được thay bằng mục 2.1.

## 5. CẦN CONTROL MỚI
Không.

### 5b. Đề xuất nâng lên lõi
Không.

## 6. Điểm cần dev quyết — đã chốt 2026-12-11 theo mặc định (decisions #32)
| Mã | Mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-SH-1 | Ca chưa đóng luôn hiện (D1) | giữ R-10-05-3, thêm chip «Còn n ca chưa đóng» (chỉ FE, gọi `Unclosed=true` để đếm) |
| UI-SH-2 | Có cảnh báo vượt ngưỡng ngay sau khi xem (D3) | chỉ báo sau khi gửi: bớt nguy cơ đếm cho vừa ngưỡng, người đóng bất ngờ hơn |
| UI-SH-3 | Chủ ca chờ duyệt không thấy kỳ vọng / chênh lệch (D2) | hiện theo SRS: phải sửa `api.yaml` và A-108 |
| UI-SH-4 | Tab gạch chân | tab pill: dễ nhầm với nhóm nút liền khối |
| UI-SH-5 | Nhãn gọn «Chi» trong bảng khoản | «Chi tiền mặt»: dài hơn, ô lý do bị cắt nhiều hơn |

## 7. Tự kiểm
- Mục 0b: #1 chờ dev; #2–#19 đạt trên bản mẫu; #8, #20 đã áp màn thật, chờ dev xem.
- 1366×768: bước 1 và «Xem chênh lệch» trong khung đầu; sau khi xem chênh lệch vượt ngưỡng, «Đóng ca» nằm quanh y≈780, phải cuộn nhẹ.
- Ví dụ doc-v3 ở 0c đều tồn tại. Luật đã đối chiếu: U21, U24, L4, L8, L10 (hai cột khai `// WIDTH-OK`), ≤ 8 cột (ux-global), UL25, UL35. `fe-layout-lint` 0 lỗi; grep chỗ giữ khuôn = 0.

## 7b. Bản mẫu
- Bản mẫu `features/sample/shift-work/` (route `sample/shift-work`) ĐÃ XOÁ 2026-12-11 sau khi áp vào màn thật; mô tả dưới đây giữ làm lịch sử.
- `parts/` đã CHUYỂN 2026-12-11 sang `features/main/shift/parts/`: `shift-activity-block`, `shift-close-block`, `shift-open-block`, `shift-pending-block`. `shift-list-view` thành `main/shift/list/shift-list.component` (viết lại trên lưới của lõi); cột và ô của `shift-requests-view` chuyển vào `main/shift/close-request/`; `shift-sample-bar` và dữ liệu giả đã bỏ.
- Ca `?state=`: `open` · `no-shift` · `blocked` · `overdue` · `pending-payout` · `viewed` · `over-threshold` · `recount-limit` · `pending-approval` · `just-closed` · `no-movement` · `locked` · `long-text` · `loading` · `error` · `list` · `list-filtered-empty` · `list-empty` · `list-one` · `list-many` · `list-loading` · `list-error` · `requests` · `requests-empty`.
- Ảnh (`<lõi>/.local/ui-snap/`): xem dòng vòng mẫu-1 ở mục 9; đủ 24 ca ở 1920 và 1366 (route nào dev server dựng không kịp đã chụp lại, lượt cuối mã thoát 0).
- Hộp trong bản mẫu: xác nhận Đóng ca, Mở ca, Rút yêu cầu, Duyệt / Từ chối dùng hộp lõi; Nộp két, Chi, Sửa tiền đầu ca, Báo cáo, Đóng cưỡng bức, Xem yêu cầu, Tham số ca chỉ báo «Bản mẫu: mở … của màn thật».
- Dữ liệu giả: tên người, số tiền, mã ca đều bịa; số trên tab «Chờ duyệt» (2) gồm cả yêu cầu của người xem để thấy ca «không tự duyệt».
- Khác màn thật về hình: hai lưới ở bản mẫu cao cố định (không có `[host]` của `BaseMainModuleComponent`) nên ở 1920 còn trống phía dưới; màn thật lấp khung (L9).
- Dev «chốt UI»: 2026-12-11 (decisions #32) · chuyển `parts/` + xoá trang mẫu: 2026-12-11.

## 8. Việc áp dụng — ĐÃ LÀM 2026-12-11
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| `main/shift/shift.component.*` | hàng tab + ba chế độ; đọc `?view=`, `?shiftId=`; bỏ ba nút trang cũ | `g-tabs headerOnly`; lưới giữ `[host]="this"` (L9), pill dùng `cellPill` / giữ `// WIDTH-OK` | mở sâu từ Đóng ngày (`FixLink`) |
| `main/shift/mine/`, `open/`, `difference-panel/` | thôi mở hộp; dùng các khối `parts/` tại chỗ | giữ `request-intent`, `ERR-STATE`, quyền; nạp lại giữ nội dung cũ (`stable-load.util`) | luồng đóng ca hai bước |
| `main/shift-cash-movement/` | khối «Trong ca» gọi hộp ghi / huỷ khoản có sẵn | không đổi API | quyền `ShiftCashMovement/*` |
| `main/shift/close-request/` | thành component con của tab; nút chữ trên dòng | giữ API; route cũ chuyển hướng | người dùng quen đường cũ |
| `ShiftService.Read.cs`, `api.yaml` | D1, D3, D5, D6 nếu dev duyệt | (ii) kéo theo BE | phân trang khi sắp chưa đóng lên đầu |
| **Lỗi có sẵn, sửa dù không đổi giao diện** | `shift.component.ts` (dòng nút «Đóng cưỡng bức») và `close-request/shift-close-request.component.ts` («Duyệt», «Từ chối») khai `visible:`; `g-row-actions` chỉ đọc `show` nên nút hiện ở mọi dòng (máy chủ vẫn chặn) | đổi `visible` thành `show` | thấp — đã sửa; nay nút Duyệt / Từ chối nằm trong ô Trạng thái, ẩn theo dòng và theo quyền |

## 9. Vòng duyệt
| Vòng | Ngày | Ảnh `ui-snap` | Dev nhận xét | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-11 | 1366: `20261211-1009`, `-1015`, `-1035` · 1920: `-1019`, `-1023`, `-1026`, `-1034`, `-1041` · bấm thử «Xem chênh lệch» `-1039`, «Đóng ca» `-1040` | chưa | — | chờ dev xem |
| mẫu-2 | 2026-12-11 | `20261211-1103` | «giao diện đang vỡ khá nhiều» → 20 | sửa bố cục màn hẹp | chờ dev xem. Hàng chip trên đầu trang tràn ở 1024 là khung ứng dụng (lõi), không sửa |
| áp màn thật | 2026-12-11 | chưa chụp (phiên điều phối chụp sau) | — | chuyển bản mẫu đã chốt | tsc / ngc / test node đạt; chờ dev xem trên dev server |
