# UI/UX — Folio (#31) — TRẢ NỢ UI/UX cho ba màn thu tiền dùng nhiều nhất: M1 · M5 · M10

## Yêu cầu UI của dev (tích luỹ)

| Vòng | Ngày | Yêu cầu | Hiệu lực |
|---|---|---|---|
| 1 | 2026-12-06 | «Review module FOLIO, thiết kế độc lập UI UX lại theo đúng nghiệp vụ, dễ sử dụng; tự chụp ảnh tự check» ⇒ bản **v2** dưới đây thay §2.1 (M1) và thêm mục sửa chung cho các hộp con | còn |
| 2 | 2026-12-06 | «chú ý là mỗi giao dịch đều có cấu hình giảm giá theo số tiền hay số % rồi chia rồi ⇒ con số cuối của giao dịch đó». Dev chọn CẢ HAI chỗ (cùng đánh «Khuyến nghị»): (1) hộp «Điều chỉnh một phần» (ĐÃ BỎ 2026-12-23, Folio #55 / #68) — bảng xem trước từng giao dịch ngay dưới ô nhập; (2) hộp «Chi tiết giao dịch» — khối «Cách tính». Kèm «giao diện sample vẽ trước khi thực hiện sửa UI» ⇒ **v2.5** dưới đây + bản mẫu `features/sample/folio-adjust-preview`; màn thật CHƯA sửa | còn (chờ dev xem bản mẫu) |
| 3 | 2026-12-06 | Dev xem hai hộp ở vòng 2 rồi nói «Thế phần folio đâu» → «phần Folio ko phải phần post giao dịch» (điều phối ghi: «Ý tôi là phần Folio, không phải phần post giao dịch») ⇒ chuỗi «cấu hình giảm giá (số tiền hay %) → chia → con số cuối của giao dịch» phải hiện ở MÀN FOLIO (bảng giao dịch của M1), nơi thu ngân XEM, không chỉ ở các hộp ghi. Giữ hai hộp đã vẽ (dev đã chọn); thêm khung nhìn `?view=folio` vào CÙNG bản mẫu ⇒ **v2.5.1** | còn (chờ dev xem bản mẫu) |
| 4 | 2026-12-06 | Nguyên văn dev: «Màn Folio gồm List, chi tiết, post dịch vụ vào, chọn folio nào thì khi add folio sẽ ko thể sửa folio tức active folio nào thì add sản phẩm sẽ mặc định chọn folio, tóm lại mục đích để giảm thiểu input phải chọn, tối ưu nhập dễ nhất — hãy review đề xuất thêm». ⇒ (a) bản mẫu gồm ĐỦ Màn Folio: List chọn đơn · Chi tiết (đã vẽ) · hộp Thêm dịch vụ · hộp Thanh toán; (b) QUY TẮC «Folio đang chọn là nơi ghi»: bỏ ô «Folio đích» + «Trang» khỏi năm hộp ghi, thay bằng dải ngữ cảnh chỉ đọc; «Phòng phát sinh» mặc định theo ngữ cảnh; (c) mục tiêu số một = ÍT Ô PHẢI CHỌN / NHẬP NHẤT; `pt-ui` toàn quyền trong luật lõi, đề xuất thêm (mỗi đề xuất ghi «chỉ FE» / «cần BE»). Bản mẫu vẽ trước khi sửa màn thật; dev duyệt trên bản mẫu | còn — bản mẫu vòng 4 (v2.5.8) dev KHÔNG duyệt, làm lại ở v2.6 |
| 5 | 2026-12-06 | Dev KHÔNG duyệt bản vòng 4. Nguyên văn: «Folio theo cả đơn kiến trúc gần như hiện tại chạy thật trong module» · «Vẽ lại đi, chỉ 1 số form nhập còn sử dụng được, chứ list, detail của bạn đang sai hoàn toàn». ⇒ v2.6: List chọn đơn, CẢ Màn Folio (M1), hộp Chi tiết giao dịch, hộp Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) vẽ lại TỪ ĐẦU như bản sao KIẾN TRÚC màn thật (cùng khối, thứ tự, lớp lõi, cột, tiêu đề, nút; chỉ thay dữ liệu giả); chỉ giữ hai hộp nhập (Thêm dịch vụ, Thanh toán) làm nền, nay mở như hộp thật phủ lên M1; chỉ ĐỔI ở 4 điểm đã chốt (Folio đang chọn = nơi ghi · hộp nhập gọn · List thêm Dư nợ · chuỗi giảm → chia → Số cuối chỉ khi có điều chỉnh); mỗi điểm đổi đánh dấu «mới, chờ dev duyệt» | còn (chờ dev xem bản mẫu) |
| 6 | 2026-12-06 | «Sáng tác UI nhưng cũng phải theo thiết kế SRS ban đầu, không phải cứ nghĩ ra là được». ⇒ hai nền bắt buộc theo thứ tự: (1) SRS MOD-08 đã duyệt, (2) màn thật đang chạy; MỖI phần tử của M1 · M2 · Điều chỉnh · hộp nhập có một dòng ở bảng «Thiết kế SRS ↔ Bản mẫu ↔ Màn thật» (v2.6.2) với kết luận KHỚP / LỆCH-có-duyệt / LỆCH-chưa-duyệt / SRS-im-lặng; mâu thuẫn SRS ↔ màn thật ghi ở v2.6.3 để dev quyết; điều pt-ui tự đề xuất tách riêng ở v2.6.4 «chờ dev duyệt» | còn |
| 7 | 2026-12-06 | «giao diện đang vẽ hơi thô và khô, không hợp với giao diện Material của ta lắm». ⇒ nâng HÌNH THỨC (không đổi cấu trúc / nội dung đã chốt) theo phong cách bản mẫu `features/sample/room-plan` («đúng hướng»), `reservation/detail` và doc-v3: thẻ bề mặt + bo + bóng nhẹ, đĩa icon tô nhạt, số to + nhãn phụ nhỏ, thang `--g-space-*`, pill có icon, trạng thái chọn rõ; chỉ token lõi (không màu / cỡ cứng, độ đậm tối đa 500). Mục v2.6.10 «Hình thức (Material)» ghi từng khối: đã nâng gì · token · còn thô ở đâu · GAP lõi · «cần sửa cả màn thật». Thứ tự: nội dung trước, Material sau, trên CÙNG một khung | còn (chờ dev xem bản mẫu) |
| 8 | 2026-12-06 | Hình phác tay của dev + «Có làm dạng tab như này được không, thì nó sẽ rõ ràng hơn». ⇒ cột Folio của «Màn Folio» làm dạng TAB DỌC liền khối (danh sách tablist của bản mẫu; xem hàng 10 về viền): MAIN đứng đầu, tab chọn cùng nền panel, nhãn 2 dòng (tên + chip trạng thái phòng + chip dư nợ), giữ tìm · lọc · chip có số · phân trang 10 của SRS; dãy thẻ rời giữ ở `?layout=cards` để so. Mục v2.6.12 (giống / khác hình phác) | còn (chờ dev chọn tab dọc hay thẻ rời) |
| 9 | 2026-12-06 | «Tôi lo dữ liệu các trang lồng nhau nhiều, sợ khách hàng không nhìn được» ⇒ tiêu chí số một của Màn Folio: NGƯỜI DÙNG LUÔN BIẾT MÌNH Ở TẦNG NÀO. ⇒ bản đồ tầng T1 Folio · T2 Trang · T3 giao dịch · T4 điều chỉnh / chi tiết, mỗi tầng MỘT ngôn ngữ (tab dọc liền khối · tab ngang folder liền khối · dòng bảng · dòng con thụt + vạch nối); đường dẫn «P.103 › Folio 10 › Trang n» luôn hiện (tiêu đề panel, dải «Ghi vào», tiêu đề Chi tiết); hàng «Trang» thu gọn khi một bill; điều chỉnh luôn hiện dưới gốc, một cấp thụt, gấp khi > 3; Chi tiết không mở hộp chồng (thay nội dung + «Quay lại»); ca `deep`; tự kiểm «nhìn năm giây». Mục v2.6.13 | còn (chờ dev xem bản mẫu) |
| 10 | 2026-12-06 | Dev gửi ảnh chụp bản mẫu «Màn Folio, tab dọc» khoanh đỏ (1) kẻ dọc bên PHẢI của cột Folio, (2) vạch đậm 3 px bên phải của tab đang chọn, ghi «Làm rõ viền lên, border right bỏ» ⇒ BỎ cả hai; tab đang chọn viền primary 2 px trên · trái · dưới, nền = nền panel, HỞ về phía panel (viền trái panel mất đúng đoạn cao của tab, không bậc thang / khe / viền kép); tab thường nền trũng + viền mảnh bốn cạnh; chiều cao không đổi, focus-visible, hover nhẹ; cùng luật cho hàng «Trang» (T2); không `!important` / `::ng-deep` mới (dựng danh sách tablist nếu `g-tabs vertical` không đạt); kiểm ảnh phóng 1366 · 1920 ca đầu / cuối / `many`. Mục v2.6.12 «Vòng sửa viền» | còn (chờ dev xem bản mẫu) |
| 11 | 2026-12-08 | «Phần border chọn tab cũng phải tô cả viền chứ đây chỉ tô mỗi chỗ tab» ⇒ viền primary chạy LIỀN NÉT quanh cả hình «tab chọn + khung nội dung của nó» (như nét đậm trong hình phác): T1 dày 2 px (tab Folio + toàn panel), T2 dày 1 px (tab Trang + khung bảng) để giữ thứ bậc; tab thường dừng ngay trước viền, không đè lên. Đã sửa ở `parts/folio-main-screen.component.scss`; ảnh `.local/ui-snap/folio-sample-outline-{default,main,deep}` (1366, ui-snap mã 0) | còn (chờ dev xem) |
| 12 | 2026-12-08 | «Chọn màu sao cho đỡ phô, thiết kế sao cho hiển thị hài hoà về màu» ⇒ luật màu: (a) viền khối đang chọn = primary pha 42% với outline-variant (T1 2 px, T2 1 px); (b) màu ngữ nghĩa CHỈ cho tiền nợ / thừa và cảnh báo ngày trễ — dạng CHỮ màu, không chip nền; «Đã cân», trạng thái phòng, nhãn «Điều chỉnh», «Tự chuyển ghi…» đều trung tính; (c) sáu đĩa icon dải tổng trung tính, riêng ô «Dư nợ» tô nhạt 4%; (d) dòng điều chỉnh bỏ nền xanh, vạch nối xám. Áp cho Màn Folio và List (khung `?layout=cards` giữ nguyên để so). Ảnh `.local/ui-snap/folio-sample-color-{default,deep,list}` (1366, ui-snap mã 0) | còn (chờ dev xem) |
| 13 | 2026-12-08 | «Chi tiết dịch vụ chưa đc UI UX lắm» ⇒ hộp Chi tiết giao dịch: tiêu đề đúng SRS «Giao dịch [Id] · [Dịch vụ]» + nhãn trang; cột «Tiền» đọc như phiếu tính, dòng cuối là Tổng; cột «Phát sinh» (3 ô một hàng) + «Liên kết»; không lặp vị trí / dịch vụ; ô trống không hiện; vừa một màn ở 1366. Thiếu so với SRS M2: pill `Nature` / `PaymentKind` (chưa có bảng nhãn), `ChargedToTime` (DTO không trả), cột «Kho» mới có mã số | còn (chờ dev xem) |
| 14 | 2026-12-08 | «FOLIO sẽ ko có điều chỉnh sai thì phải HỦY đi add lại» ⇒ bản mẫu GỠ hộp «Điều chỉnh một phần», dòng điều chỉnh, cột «Số cuối», mục «Điều chỉnh sau Check-out», ô «Chế độ ghi»; sửa sai = «Huỷ giao dịch» / «Huỷ và ghi lại». Thay hiệu lực các dòng 2, 3 và phần điều chỉnh của v2.5 / v2.6. Màn thật và BE (M6 AdjustPartial, F-08-08 Adjust) CHƯA đổi, chờ dev quyết (sau đó: M6 AdjustPartial ĐÃ BỎ 2026-12-23, Folio #55 / #68; F-08-08 Adjust GIỮ) | còn (màn thật chờ quyết) |
| 15 | 2026-12-08 | «Giao diện mini bar thường là items product đó» + «items hay ko phụ thuộc vào cấu hình dịch vụ» ⇒ theo `Service.BillType` («Cách ghi bill»), KHÔNG theo tên dịch vụ: «Theo từng sản phẩm» ⇒ hộp Thêm dịch vụ hiện danh sách món có nút − / + (R-08-02-14), tổng đứng cạnh tiêu đề danh sách, chưa gắn món thì báo rõ; hộp Chi tiết đưa bảng sản phẩm lên đầu, phiếu tính bỏ «Giá × SL». «Mặc định» ⇒ ô Giá + Số lượng như cũ. Bản mẫu chưa vẽ: sửa giá từng món khi `IsAllowEditPrice` (R-08-02-10; hộp thật đang có ô giá) | còn (chờ dev xem) |
| 16 | 2026-12-08 | «độc lập review lại giao diện này nhé» → «sửa cả 15 lỗi vào bản mẫu đi». Đã sửa trong BẢN MẪU (màn thật chưa đổi), đã bấm thử trên trình duyệt: (1) số tiền điền sẵn = số dư đúng trang; (2) «Lưu và thêm mới» hộp thu chi để trống số tiền, báo đã ghi; ghi có bước xác nhận nêu nơi ghi; (3) «Phòng phát sinh» theo Folio đang chọn; (4)(13) màn ≤ 1180 hoặc cao ≤ 760: dải tổng thấp, lọc giao dịch gấp vào «Lọc», ≤ 1180 xếp dọc còn đủ danh sách Folio + bảng; (5) chiết khấu % / tiền khoá chéo, ô Giá khoá khi không cho sửa; (6) Tổng đứng cạnh tiêu đề «Số tiền»; (7) lọc Folio không đổi nơi ghi (Folio đang xem được ghim); (8) đang tìm ở List thì bỏ qua chip «Đang ở · Còn nợ», cột «Dư nợ» đứng sớm; (9) bill không thừa tiền thì khoá «Hoàn tiền», nhập vượt báo đúng câu; (10) «Lưu và thêm mới» giữ dịch vụ + phòng; (11) vẽ hộp «Huỷ giao dịch» và «Huỷ và ghi lại» (điền sẵn, bắt lý do), dòng có nhãn «Thay #…»; (12) số lượng sản phẩm 0…100, giữ khi đổi dịch vụ; (14) số dư viết bằng chữ «Còn nợ / Thừa / Đã cân», không vạch đỏ như lỗi; (15) chi tiết phiếu thu chỉ một dòng tiền, Esc đóng được. Thêm ca `auto-move` (R-08-02-9). Khác màn thật cần chốt khi chuyển: chip số dư là `g-button` bật / tắt tự xuống dòng thay `g-status-chips`; câu xác nhận ghi nêu thêm Folio + trang. Chưa vẽ: cờ «tiền mặt thật» ở hộp Huỷ, mã tham chiếu bắt buộc theo phương thức (R-08-03-18), «Huỷ và ghi lại» cho phiếu thu / chi, bảng «Thay đổi» cũ → mới của hộp thật | còn (chờ dev xem) |
| 17 | 2026-12-08 | «áp bản mẫu vào màn thật đi» → «Làm đi»: **CHỐT UI** bản mẫu `folio-adjust-preview` (mặc định `layout=tabs`, `pages=auto`) để áp vào màn thật; GIỮ «Điều chỉnh sau Check-out / sau đóng ngày» (đường duy nhất sửa sau khi đóng); gỡ lối vào «Điều chỉnh một phần» (mã BE / FE / quyền SSO đã dọn 2026-12-23, Folio #55 / #68); CHƯA làm cột «Phòng» (API chưa trả mã phòng); phần bản mẫu chưa vẽ giữ như màn thật; chưa xoá bản mẫu (chờ dev xem màn thật) | đã áp màn thật 2026-12-08, chờ dev xem |
| 18 | 2026-12-08 | «sửa theo đề xuất, thu tiền vào chính Folio phòng đang xem»: đơn tự chuyển ghi, thu / hoàn / công nợ ở lại bill đang xem còn số dư (decisions #56); dải «Ghi vào» chỉ hiện huy hiệu tự chuyển ghi khi khoản thật sự bị chuyển, kèm chú thích ⓘ riêng cho trường hợp đó. Không thêm ô nhập | đã áp màn thật 2026-12-08, chờ dev xem |
| 19 | 2026-12-08 | «giao diện có 1 số đang vuông sắc quá ở cái tab, không phù hợp với bộ giao diện này»: tab Folio bo trái 12 px và tách khe 4 px (tab đang chọn vẫn liền khung phải, viền 2 px); khung phải bo 12 px; tab Trang bo đầu 8 px; khung bảng 8 px; nút thao tác dùng kiểu tròn có sẵn của lõi (`shape="pill"`) như «In phiếu» | đã áp màn thật 2026-12-08, chờ dev xem |
| 20 | 2026-12-08 | «bỏ cái info Chọn một đơn rồi bấm «Mở Folio»… thật thừa thãi»: bỏ câu hướng dẫn thường trực ở màn danh sách; giữ câu báo khi đang tìm | đã áp màn thật 2026-12-08, chờ dev xem |
| 21 | 2026-12-08 | «border radius phô quá, border như tab core thôi»: tab Folio / Trang và khung theo ĐÚNG tab folder của lõi (viền outline-variant 1 px, bo 4 px, tab không chọn không viền không nền, tab chọn nền surface chữ primary liền khung) — THAY dòng 19 và luật viền primary 42% ở dòng 12 (a); nút thao tác trả về kiểu mặc định | đã áp màn thật 2026-12-08, chờ dev xem |
| 22 | 2026-12-08 | «thêm đường kẻ mảnh giữa các tab đi» + «1 trang giao diện cũng giống nhiều trang để tránh nhảy form»: đường kẻ 1 px giữa các tab Folio; hàng tab Trang LUÔN hiện (bỏ chế độ gọn một bill; «+ Trang mới» nằm cạnh tab; Folio chưa có bill ghi «Trang 1»); hàng chân bảng luôn giữ chỗ. Đo trên trình duyệt: tab / hàng nút / đáy bảng trùng nhau ở Folio trống, một trang, hai trang | đã áp màn thật 2026-12-08, chờ dev xem |
| 23 | 2026-12-08 | «chỗ chọn bị đẩy xuống 1 row chưa chuẩn lắm»: cột Folio 281 → 328 px để bốn chip dư nợ nằm một hàng (đo 1366 / 1280 / 1920, cả khi số đếm hai chữ số); đệm ngang thân tab Trang thu từ 12 xuống 8 px để bảng giao dịch không tràn ở 1366 (ở 1280 bảng vốn đã cuộn ngang, nay cuộn thêm khoảng 39 px). «cơ bản các dịch vụ đều phải chọn phòng»: quy tắc không đổi (mọi loại dịch vụ doanh thu ở CSDL dev đã bắt chọn phòng); cột Phòng hiện «KXĐ» khi phòng chưa gán số thay vì «—». |
| 24 | 2026-12-08 | «đổi «P.KXĐ» thành «Chưa gán phòng» cho dễ hiểu»: thẻ Folio, đường dẫn đầu vùng phải, các ô chọn, hộp chi tiết và nhãn phiếu in ghi «Chưa gán phòng»; ô bảng dưới tiêu đề «Phòng» ghi «Chưa gán». Máy chủ trả mã phòng trống khi chưa gán, giao diện tự đặt chữ; ô tìm vẫn tìm được phòng chưa gán bằng chữ «chưa gán». |
| 25 | 2026-12-09 | Ảnh khối «Thêm: giảm giá · ghi chú» «đang lỗi»: các hàng ô đè nhau vì thân khối mở rộng không tự cách hàng — bọc `.g-form` ở hộp Thêm dịch vụ và hộp thu chi. «bỏ luôn ô lý do sửa giá đi»: gỡ ô «Lý do sửa giá». |
| 26 | 2026-12-09 | «butotn tác vụ nhanh trong list phải có kèm icon»: nút «Thu chi khác», «Ghi khác» (kèm mũi tên mở menu), bốn nút trên dải chọn dòng (Chuyển trang, Chuyển Folio, Huỷ và ghi lại, Huỷ giao dịch) và nút ở khung trống (Xoá bộ lọc, Thêm dịch vụ) đều có icon. |
| 27 | 2026-12-09 | «Thiết kế lại form thêm dịch vụ… chia dạng cột»: BẢN MẪU (`features/sample/folio-adjust-preview?view=post`) hộp 1200 px ba cột — loại dịch vụ (tab dọc, «Gần đây» đứng đầu) → dịch vụ (kèm ô tìm mọi loại) → ô nhập + «Giao dịch này», mép phải «Cả đơn» (tiền phòng, dịch vụ theo loại, phí huỷ, đền bù, đã thanh toán, dư nợ, dư nợ sau khi ghi). Dùng dữ liệu màn Folio đã có, không cần API mới. CHỜ DEV DUYỆT, chưa sửa màn thật. |
| 28 | 2026-12-09 | «bỏ cột cả đơn để có diện tích»: bản mẫu bỏ hẳn khối «Cả đơn» (thay phần này của dòng 27); cột 3 rộng hết còn lại, bảng sản phẩm hai cột, «Giao dịch này» ba cặp mỗi hàng. CHỜ DEV DUYỆT. |
| 29 | 2026-12-09 | «cột 1 và 2 cảm thấy nó khá dính form»: ba cột thành ba khối rời cách nhau 16 px, bỏ đường kẻ giữa các dòng; dòng đang chọn viền nhạt bo nhẹ nằm lọt trong khối. CHỜ DEV DUYỆT. |
| 30 | 2026-12-09 | Khoanh khối «Giao dịch này»: «thiết kế chưa được tốt» — thay lưới sáu cặp nhãn / số bằng một dải thấp: trái «Giá × số lượng» (hoặc «Tiền hàng») + giảm giá khi có, dòng nhạt trước thuế · phí phục vụ · thuế; phải «Tổng» cỡ lớn. CHỜ DEV DUYỆT. |
| 31 | 2026-12-09 | «vẫn cảm giác nó dại dại»: bỏ dải xanh «Ghi vào» (lên cạnh tiêu đề hộp, nút đổi «Phòng phát sinh» ở đó); hai cột chọn nền nhạt không viền, dòng chọn tô màu; cột nhập là thẻ trắng nổi; sản phẩm thành dòng kẻ mảnh, chưa lấy chỉ có nút +, đã lấy thành viên «− n +»; dải tiền bỏ «Giá × số lượng» lặp ô nhập. CHỜ DEV DUYỆT. |
| 32 | 2026-12-09 | «phần … items sản phẩm thì có hiển thị số tồn»: mỗi sản phẩm hiện «Tồn n» (kho của dịch vụ, trống thì Kho chính); hết hoặc bán vượt đổi màu cảnh báo, KHÔNG chặn (máy chủ cho bán âm); sản phẩm không theo dõi kho không hiện. Áp màn thật CẦN BE thêm số tồn vào `FolioProductOptionDTO`. CHỜ DEV DUYỆT. |
| 33 | 2026-12-09 | «mặc định lấy tất cả»: danh sách Folio mở ra KHÔNG bật sẵn chip «Đang ở» · «Còn nợ» (chip «Tất cả» sáng); bấm chip mới lọc. Đã áp MÀN THẬT và bản mẫu `?view=list`. Thay mặc định «Đang ở + Còn nợ» đề xuất trước đây ở tài liệu này (điểm 2 mục List, E2). |
| 34 | 2026-12-09 | «Độc lập đánh giá UI UX» hộp Thêm dịch vụ (+ «làm đi»): bản mẫu `?view=post` — mỗi dịch vụ giữ riêng phần đang nhập (giá, số lượng, giảm giá, ghi chú không lây sang dịch vụ khác); ô «Phòng phát sinh» luôn hiện góc phải cột 3 (thay nút đổi ở tiêu đề, dòng 31); giảm giá % / tiền và ghi chú luôn hiện (bỏ khối gấp); số đếm cam = món đã chọn chưa ghi; câu xác nhận liệt kê dịch vụ, phòng, giảm giá, tổng, nơi ghi và món chưa ghi; đóng hộp khi đã nhập thì hỏi. CHỜ DEV DUYỆT; hộp THẬT chưa đổi (đổi dịch vụ vẫn giữ giảm giá / ghi chú của dịch vụ trước). |
| 35 | 2026-12-09 | «Trang danh sách FOLIO nhìn sơ sài quá» (+ «làm đi»): bản mẫu `?view=list` vẽ lại — Mã đơn · Khách (+ điện thoại) · Lưu trú (+ phòng, khách) · Trạng thái (+ Đến / Đi hôm nay) · Số dư (+ dịch vụ, đã thu); chip Đang ở · Đi hôm nay · Còn nợ; bấm một lần mở Folio; «Cấu hình Folio» vào menu ⋮. CHỜ DEV DUYỆT. Cần BE: mã phòng, dòng «Folio còn nợ». Chip «Đi hôm nay» chưa có trong đặc tả. |
| 36 | 2026-12-09 | «ko có tìm product là ko ổn vì có thể có nhiều sản phẩm»: dịch vụ theo sản phẩm có ô tìm trong sản phẩm (không cần dấu; Enter = thêm một của món khớp đầu), nút «Đã chọn n» chỉ xem món đã lấy, chỉ danh sách món cuộn; tìm tên sản phẩm ở cột 2 thì cột 3 lọc sẵn. Mẫu Minibar 24 món. CHỜ DEV DUYỆT. |
| 37 | 2026-12-09 | Màn THẬT (lỗi, không phải bản mẫu): ghi giao dịch trong hộp Folio xong thì danh sách nạp lại đúng trang đang xem (số dư không còn cũ). |
| 38 | 2026-12-09 | «Mini bar làm dạng list 1 item / 1 row, number có input ở đơn đặt phòng rồi mà sao dùng cái khác»: mỗi món một dòng (tên · tồn · giá · số lượng); ô số lượng là `ct-stepper` của lõi như đơn đặt phòng (thay cụm nút tự ghép; thay bảng hai cột ở dòng 28 / 31). Áp màn thật lưu ý: `ct-stepper` chỉ nhận số NGUYÊN, hộp thật và máy chủ đang cho số lượng sản phẩm 3 số lẻ. CHỜ DEV DUYỆT. |
| 39 | 2026-12-09 | «áp vào màn thật đi»: **CHỐT UI** hộp Thêm dịch vụ (dòng 27–34, 36, 38) và danh sách (dòng 35) ⇒ áp MÀN THẬT kèm máy chủ (số tồn · mã phòng · Folio còn nợ); số lượng món chỉ số nguyên (decisions #59). Bản mẫu chưa xoá | đã áp màn thật 2026-12-09, chờ dev xem |
| 40 | 2026-12-10 | Nhận xét BỐ CỤC màn thật (nguyên văn): «+Trang mới là 1 cái tab có nội dung là + sẽ nhìn UI đẹp hơn» — dev nói thêm trước đó: «Thêm trang mới nó là 1 tab giả mới chờ sẵn mục đích để gần với style nó là 1 tab khác». ⇒ v2.8 (A): «+ Trang mới» thôi là chữ lơ lửng ngoài dải tab; thành MỘT tab giả chờ sẵn chỉ chứa dấu «+», cùng khuôn với các tab Trang (viền nét đứt, nhạt) | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 41 | 2026-12-10 | Nhận xét BỐ CỤC màn thật (nguyên văn): «+ Thêm dịch vụ => Phân chia ra nhiều button mỗi button là 1 loại dịch vụ khi đó vào modal ta chỉ chọn dịch vụ thôi». ⇒ v2.8 (B + C): bỏ MỘT nút «Thêm dịch vụ», thay bằng MỘT nút rời cho MỖI loại dịch vụ; bấm nút loại X mở hộp ĐÃ CHỌN SẴN loại X, bỏ cột «Loại dịch vụ» ⇒ hộp còn hai cột (dịch vụ → phần nhập) | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 42 | 2026-12-10 | Dev xem ảnh bản mẫu v2.8, nhận xét chung «hiển thị khá oke» (KHÔNG phải duyệt chốt), rồi giao thêm (điều phối chuyển lời dev — chưa có câu nguyên văn ngoài các trích dẫn): loại chỉ có MỘT dịch vụ ghi được ⇒ hộp mở từ nút loại TỰ CHỌN SẴN dịch vụ đó và BỎ cột dịch vụ; bấm nút loại là thấy ngay phần nhập (dịch vụ «Theo sản phẩm» thì thấy ngay danh sách sản phẩm với bộ «− n +»). Lý do (lời điều phối chuyển): bấm nút «Minibar và đồ uống» mà còn phải bấm thêm dòng «Minibar» là một cú bấm thừa — «vào modal ta chỉ chọn dịch vụ thôi». Loại ≥ 2 dịch vụ giữ hai cột. «Lưu và thêm mới» ở lại đúng dịch vụ + loại. Dữ liệu dev thật: «Minibar và đồ uống» và «Phụ phí và đền bù» mỗi loại 1 dịch vụ | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 43 | 2026-12-10 | Cùng lượt (lời điều phối chuyển): ẨN ô tìm của cột dịch vụ khi loại có ÍT dịch vụ; chỉ giữ ô tìm SẢN PHẨM trong khối nhập (danh sách dài, ví dụ 24 món); loại nhiều dịch vụ vẫn có ô tìm ở cột dịch vụ. Ngưỡng «ít» do pt-ui đề xuất = ≤ 6 (hằng `SERVICE_SEARCH_HIDDEN_UP_TO`, v2.8.7) | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 44 | 2026-12-10 | Dev nói khi xem ảnh hộp «Tiện ích và vận chuyển» (ô tìm cột trái bị cắt «Tìm trong Tiện ích và vận chuyể…», cột dịch vụ chỉ ≈ 272 px), nguyên văn: «Form trái hơi ngắn». pt-ui hiểu là cột dịch vụ bên TRÁI quá HẸP (chiều ngang) — vì ảnh dev nhìn là chữ bị cắt ở bề ngang; nếu dev muốn nói CHIỀU CAO thì điều phối hỏi lại (v2.8.7 mục D13) ⇒ ô tìm đổi chữ ngắn «Tìm dịch vụ, sản phẩm» (tên loại đã ở tiêu đề hộp), cột dịch vụ nới 272 → 320 px (đo, không đoán) | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 45 | 2026-12-10 | Dev nhận xét ô nhập hộp Thêm dịch vụ (nguyên văn): «inpu ko nên 1 row 2 chia đều, 1 row 3 chia đều theo tôi nếu row 1 nó 50 50 thì các row sau thì nó phải là 50 25 25 hoặc 25 25 25 25 cuối rỗng». ⇒ v2.8.8-A: MỌI hàng ô của khối nhập là `g-form-row--4` (một lưới 4 phần): Giá · Số lượng = 2+2; Chiết khấu % · Chiết khấu tiền · Ghi chú = 1+1+2; đầu khối Tên dịch vụ · Phòng phát sinh = 2+2 (mép trái ô Phòng = mép trái Số lượng); theo sản phẩm Ô tìm · «Đã chọn n» = 3+1. Quét các hộp khác chỉ LIỆT KÊ (D14) | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 46 | 2026-12-10 | Dev nhận xét (nguyên văn): «tab đã hủy style lại icon, với Folio nào có tab đã hủy thì tab nó cao hơn các folio khác ko có hủy». ⇒ v2.8.8-C: hộp icon trong tab Trang = cỡ glyph 16 px (không cao hơn dòng chữ) nên dải tab cao 38 px dù có hay không có tab «Đã huỷ» (trước: 42 / 38); tab «Đã huỷ» là tab phụ: icon `block` 16 px + chữ nhạt khi chưa chọn, chọn rồi vẫn đọc rõ. Lỗi này CÓ ở màn thật hôm nay | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 47 | 2026-12-10 | Dev nhận xét kèm ảnh hai nút «Thu chi khác ▾» và «Ghi khác ▾» (nguyên văn): «icon lệch ko vào giữa». ⇒ v2.8.8-D: mũi tên cuối nút menu có hộp = cỡ glyph theo `--_icon` của nút (16 px nút `sm`, 18 px nút `md`), tâm glyph trùng tâm chữ, khe chữ – mũi tên ngang khe chữ – icon đầu; đo hộp và ẢNH phóng ×4. Lỗi này CÓ ở màn thật hôm nay (hai nút) | `[dev duyệt 2026-12-10]` «áp vào thật đi» — đã áp màn thật (xem «Vòng duyệt màn thật — v2.8») |
| 48 | 2026-12-10 | Dev gạch đỏ nhãn «Thêm dịch vụ» đứng trước dãy nút loại trên màn thật, nguyên văn: «bỏ text này đi» ⇒ bỏ cả nhãn (chữ + icon `room_service`) ở màn thật và bản mẫu; tên nhóm vẫn còn cho trình đọc màn hình (`role="group"` + `aria-label`). Thay phần «nhãn Thêm dịch vụ ở hàng 1» của v2.8 và D1 | đã áp màn thật và bản mẫu 2026-12-10 |
| 49 | 2026-12-10 | Dev gửi ảnh hộp «Thêm dịch vụ · Ăn uống», nguyên văn: «Form bên trái rất xấu và thiếu search». ⇒ (a) cột dịch vụ LUÔN có ô tìm, dù loại ít dịch vụ — thay dòng 43 và bỏ ngưỡng ≤ 6; (b) cột thành thẻ trắng viền cùng kiểu cột nhập (bỏ nền xám), danh sách là `mat-action-list` của lõi (`list-hoverable list-divided`, mục đang chọn `.is-active`): dòng 1 tên, dòng 2 giá · gồm / chưa gồm thuế phí | đã áp màn thật và bản mẫu 2026-12-10, chờ dev xem |
| 50 | 2026-12-10 | Nói tiếp khi xem hộp: «Phụ thu và đền bù là 1 loại dụ bên trong có các danh sách dịch vụ» (hiểu: loại này gồm nhiều dịch vụ, hộp phải cho thấy danh sách). ⇒ loại chỉ còn MỘT dịch vụ ghi được vẫn có cột danh sách + ô tìm (dịch vụ chọn sẵn), mọi nút loại mở cùng một cỡ `dialog-xl`; bỏ ca «hộp một cột» của v2.8. **Còn chờ dev:** CSDL dev có 5 dịch vụ ở loại này, 4 cái không hiện ở hộp vì R-08-02-5 bắt ghi qua luồng riêng (Đền bù cho khách → «Ghi đền bù» · Phí huỷ phòng → Huỷ / NoShow · Phụ phí nhận sớm, trả muộn → tính tiền phòng) | phần cột danh sách đã áp 2026-12-10; 4 dịch vụ đặc biệt chờ dev quyết |
| 51 | 2026-12-10 | Dev gửi ảnh hộp thêm dịch vụ, gạch đỏ hàng «tên dịch vụ ǀ Phòng phát sinh», nguyên văn: «Form còn rất rộng sao phải di dít nút nhìn khó hiểu lắm». ⇒ tên dịch vụ thành tiêu đề riêng có đường kẻ (bỏ chữ «Đang ghi»); Phòng phát sinh xuống hàng riêng; dịch vụ thường mỗi hàng tối đa hai ô, ghi chú cả hàng hai dòng. Dịch vụ theo sản phẩm giữ hàng 3+1 và 1+1+2 để danh sách món còn chỗ. Thay phần «tên ǀ phòng = 2+2» của dòng 45 | đã áp màn thật và bản mẫu 2026-12-10, chờ dev xem |
| 52 | 2026-12-10 | Nguyên văn: «form thì có chọn trang form thì ko ko đồng nhất gì cả». Hiện trạng: Thêm dịch vụ và Thanh toán chỉ hiện «Ghi vào …»; Giảm giá toàn đơn, Ghi đền bù, Thanh toán thay khách bỏ đi, Huỷ và ghi lại cho chọn Folio + Trang | chờ dev quyết hướng thống nhất |
| 53 | 2026-12-10 | Nguyên văn: «xong thì review độc lập lại tất cả các form con của FOLIO tôi thấy đa số chưa ổn» | báo cáo ở `.local/ui-ops/folio-review/REVIEW.md` (tác nhân độc lập, chỉ đọc) |
| 54 | 2026-12-10 | Dev trả lời hai câu hỏi của dòng 52 và 50, nguyên văn: «1a, 2b». **1a:** mọi hộp ghi chỉ hiện «Ghi vào …» theo Folio / Trang đang đứng (bỏ ô «Folio đích» + «Trang»); riêng Đền bù và Thu thay, nếu chỗ đang đứng không còn nợ mà bill khác còn thì tự chọn bill còn nợ, hiện chữ kèm nút «Đổi». **2b:** dịch vụ không ghi tay được của loại «Phụ phí và đền bù» vẫn hiện trong danh sách, mờ, kèm nơi ghi; bấm vào mở đúng hộp. ⇒ vẽ khuôn hộp ghi đợt 1 ở bản mẫu, CHƯA sửa màn thật. Chưa trả lời (bản mẫu vẽ theo đề xuất để dev xem): đổi tên «Giảm giá toàn đơn» → «Giảm giá»; Thanh toán chọn sẵn tiền mặt | ĐÃ ÁP màn thật 2026-12-11 (#66): sáu hộp đợt 1 + «ghi ở chỗ khác» (máy chủ trả kèm); chờ dev xem |
| 55 | 2026-12-10 | Nguyên văn: «Chiết khấu theo tối để dạng thu lại và có lựa chọn là chiết khâu theo % hay số tiền, nó là chuẩn chung» (hiểu «theo tối» = «theo tôi»). ⇒ CHUẨN CHUNG mọi hộp có chiết khấu: thu gọn thành nút «Thêm chiết khấu»; mở ra một hàng «Theo % · Số tiền» + MỘT ô, «✕» bỏ và thu lại; giao dịch cũ đã có chiết khấu thì mở sẵn. Hộp «Giảm giá» (số giảm là ô chính, không thu) dùng cùng lựa chọn «Theo % · Số tiền» thay công tắc. Dịch vụ theo sản phẩm: «Ghi chú» lên cạnh «Phòng phát sinh» để không cuộn (chỉnh dòng 51). Tiền phòng / ghi theo số phòng / điều chỉnh sau CO áp khi làm tới | ĐÃ ÁP màn thật 2026-12-11 (#66) ở Thêm dịch vụ, Giảm giá, Huỷ và ghi lại; chờ dev xem |
| 56 | 2026-12-10 | Dev xem ảnh hộp Minibar, nguyên văn: «Mỗi cái phần hiển thị items product cho dịch vụ tôi chỉ thấy 1 điều là đang khá thiếu diện tích hiển thị cho danh sách sản phẩm, và chưa có cái mở rộng chiết khấu» (hiểu: kể cả chưa mở chiết khấu đã chật). ⇒ dịch vụ theo sản phẩm: «Phòng phát sinh · Ghi chú · Chiết khấu» chuyển sang đáy cột dịch vụ; cột phải chỉ còn ô tìm, danh sách sản phẩm và dải tiền (bỏ tiêu đề dịch vụ — tên đã có ở mục đang chọn). Thay phần «theo sản phẩm» của dòng 51 và 55 | ĐÃ ÁP màn thật 2026-12-11 (#66); đo ở 1366 × 768: thấy trọn 6 – 7 dòng, mở chiết khấu còn 5 – 6; chờ dev xem |
| 57 | 2026-12-10 | Dev, nguyên văn: «input searh dịch vụ và tìm trong sản phẩm đã dùng input sm chưa» ⇒ hai ô tìm của hộp Thêm dịch vụ = `ct-textbox` của lõi cỡ `sm` (32px). Lỗi chi tiết, sửa thẳng cả màn thật | đã làm 2026-12-10 ở màn thật và bản mẫu |
| 58 | 2026-12-10 | Dev, nguyên văn: «chiết khấu cũng có thể đóng ko chiết nữa thì phải th vào chứu» (đóng được và thu vào khi không chiết nữa) ⇒ MỘT nút ở MỘT chỗ: «Thêm chiết khấu» ⇄ «Bỏ chiết khấu» (bỏ = xoá số, thu lại); bỏ nút ✕ nhỏ cạnh ô nhập. Thay phần «✕» của dòng 55, cùng là chuẩn chung | ĐÃ ÁP màn thật 2026-12-11 (#66); chờ dev xem |
| 59 | 2026-12-11 | Dev vẽ mũi tên trên ảnh: kéo ô chiết khấu từ cột dịch vụ sang ngay trên dải tiền, nguyên văn: «cho qua đay nhưng cho form dài hơn» ⇒ chiết khấu ghim ngay trên dải tiền (một hàng: nút · «Theo % · Số tiền» · ô), cùng chỗ ở mọi loại dịch vụ; phòng · ghi chú vẫn ở cột dịch vụ; hộp neo cách đỉnh 2vh thay vì 8vh (biến `--g-dialog-top` của lõi) để thân cao thêm | ĐÃ ÁP màn thật 2026-12-11 (#66); chờ dev xem |
| 60 | 2026-12-11 | Dev, nguyên văn: «table slim đi để có head, còn có đơn vị là gì nữa chứ» ⇒ danh sách sản phẩm = bảng gọn `g-simple-table` của lõi, có đầu cột đứng yên: Sản phẩm · ĐVT · Tồn · Đơn giá · Số lượng | ĐÃ ÁP màn thật 2026-12-11 (#66), máy chủ trả `UnitName`; ô giá sửa được còn nhãn nổi «Giá» nên dòng cao 49 px (thường 35 px); chờ dev xem |
| 61 | 2026-12-11 | Dev, nguyên văn: «oke đồng ý cách đặt triế khâu như thế, cái phòng phải sinh ghi chú cho top bên phải nhé» ⇒ theo sản phẩm: «Phòng phát sinh · Ghi chú» (2+2) lên đầu cột phải, cột dịch vụ chỉ còn ô tìm và danh sách. Thay phần «phòng · ghi chú ở cột dịch vụ» của dòng 56 và 59 | ĐÃ ÁP màn thật 2026-12-11 (#66); chờ dev xem |
| 62 | 2026-12-11 | Dev khoanh thẻ cột phải, nguyên văn: «box này paddign chưa dc đẹp mắt» ⇒ đệm 16px đều bốn phía (cả hai cột, ô đầu thẳng hàng nhau), dải tiền thẳng mép với các ô, các khối cách nhau 12px, bỏ khoảng thừa dưới hàng «Phòng phát sinh» | ĐÃ ÁP màn thật 2026-12-11 (#66); chờ dev xem |
| 63 | 2026-12-11 | Dev xem ảnh ca được sửa giá, nguyên văn: «Thường sản phẩm trong đơn items là giá ko đổi», rồi «làm đi» ⇒ bán theo sản phẩm thì giá món luôn là giá sản phẩm, chỉ hiện bằng chữ ở hộp Thêm dịch vụ và «Huỷ và ghi lại», kể cả khi dịch vụ bật «Cho sửa giá»; máy chủ bỏ qua giá món gửi lên. |
| 64 | 2026-12-11 | Dev nguyên văn: «Hủy và ghi lại giao dịch => bỏ nhé tính năng đó ko cân thiết có thể khó khó dùng cho người sử dụng bình thường» ⇒ gỡ hộp «Huỷ và ghi lại» (M14) và mục trên dải chọn; dải chọn còn Chuyển trang · Chuyển Folio · Huỷ giao dịch. Ghi sai thì huỷ giao dịch rồi ghi mới. Giao dịch đã thay trước đây vẫn hiện «Đã thay bởi». | ĐÃ ÁP màn thật, máy chủ, bản mẫu 2026-12-11 (#68) |
| 65 | 2026-12-11 | Dev nguyên văn: «Mục đích tôi nhắc bạn là hiểu là Tiền DV, Tiền thanh toán, chứ ko chia Tiền Phòng Tiền dv tiền thanh toán», rồi «làm đi đối với con số tổng hợp thì thế còn việc báo cáo chia thì sau» ⇒ đầu Folio bỏ ô Tiền phòng, Phí huỷ phòng, Đền bù; còn Người đặt · Tiền dịch vụ (gồm tất cả) · Đã thanh toán · Dư nợ. Đầu đơn đặt phòng bỏ ô Tiền phòng. | ĐÃ ÁP màn thật + bản mẫu 2026-12-11 (#69) |
| 66 | 2026-12-11 | Dev nguyên văn: «Có chức năng chia nhỏ tiền thanh toán chưa … mà đã chót đặt cọc 1 số tiền lớn», «Ngày dịch vụ và ngày thanh toán ko thể sửa nhưng mà trang, Thanh toán cho phòng nào thì có thể thay đổi», rồi «sửa về logic và 1 chút giao diện liên quan đi nhé» ⇒ nút «Chia cho các phòng» ở thanh chọn (đúng một phiếu thu / đặt cọc); hộp: phiếu đang chia → bảng `g-simple-table` (Phòng / Folio · Còn nợ · ô Chia vào, điền sẵn) → chân «Ở lại [bill cũ]» → hỏi lại một lần. Phiếu gốc ở trang Đã huỷ ghi «Đã tách» (F-08-05 R-08-05-27…36). |
| 67 | 2026-12-11 | Dev nguyên văn: «item trong list dùng slim table có border» ⇒ mọi danh sách dòng trong hộp (Chuyển trang / Folio, Huỷ, Điều chỉnh, Điều chỉnh sau Check-out, Điều kiện trả phòng, Chi tiết giao dịch, Phiếu thanh toán, Tính tiền phòng, Ghi theo số phòng; Khiếu nại: Gắn đền bù / hoàn tiền) dùng bảng gọn có viền của lõi `g-simple-table dense`, bỏ bảng viết tay lớp `g-table` (không có kiểu). Ô chọn dòng ở hộp tiền phòng và ô «tiền mặt thật» ở hộp Huỷ đổi từ công tắc sang ô tick (công tắc tràn khỏi dòng gọn). | ĐÃ ÁP màn thật 2026-12-11 |
| 68 | 2026-12-11 | Dev nguyên văn: «Theo tôi tiền phòng hệ thống nên để lên trên nó bản chất là dịch vụ tiền phòng post tự động khi đó tiền phòng kia ko cần nữa», «Hãng dưới chủ yếu là Tiền thanh toán, hàng trên là tiền dịch vụ post vào» ⇒ hàng trên = Tiền DV («Tiền phòng ▾» · nút loại · «Ghi khác ▾»), hàng dưới = Tiền thanh toán (decisions #74) | đã làm ở màn thật |
| 69 | 2026-12-11 | Dev nguyên văn: «Thêm giao dịch theo ngày đêm chỉ có tác dụng trong đơn thôi ko dc chọn toàn khách sạn» ⇒ hộp tính tiền phòng bỏ phạm vi toàn khách sạn, ô lọc mã đơn, cột Đơn (decisions #73) | đã làm ở màn thật |
| 70 | 2026-12-11 | Dev trả lời «làm đi» cho đề xuất thêm nút ở Đóng ngày ⇒ màn Đóng ngày có nút «Tính tiền phòng toàn khách sạn» + nút trên dòng thiếu tiền phòng, mở cùng hộp ở phạm vi khách sạn (decisions #75) | đã làm ở màn thật |
| 71 | 2026-12-24 | Dev chốt «sửa theo danh sách review UX» (cụm C): hộp xác nhận ghi tiền hiện SỐ NGƯỜI GÕ + động từ theo loại; xác nhận Chuyển có dòng «Từ nguồn → đích»; «In phiếu» mở sẵn Folio + Trang; Id nội bộ không còn trên chữ chính (Phòng · Folio · «Sổ quỹ chung» · tên dòng); «Ghi chú» thay «Mã và thông điệp»; tỷ lệ «8,5%», bỏ «đồng»; một số một tên; `[trackBy]` mọi bảng có ô nhập ⇒ mục «Vòng 7» cuối tệp, decisions #87 – #90 | còn |
| 72 | 2026-12-25 | Dev gửi ảnh Folio phòng 503 khoanh dòng chân bảng («Thuế & phí» 137.037 đứng cạnh «Tổng» 0): «con số tổng nếu để như này có hợp lý» → «sửa ngay bản một dòng Tiền DV trong PMS» + «ở list không cần hiển thị số tiền thuế dv vì cần thì xem chi tiết là được, để tránh nhìn rối mắt; chỉ có cột phí DV, Thuế bao nhiêu % thôi» ⇒ (a) chân bảng giao dịch = «Tiền DV (n dòng)»: chỉ cộng Giảm giá + Tổng của các dòng DỊCH VỤ đang hiện, không cộng dòng thanh toán (số dư bill xem ở nhãn tab Trang); (b) bỏ cột số tiền «Thuế & phí», thay bằng hai cột hẹp «Phí» · «Thuế» ghi PHẦN TRĂM (nhãn «Phí», chú thích đầu cột «Phí phục vụ (%)»: «Phí DV» đủ chữ làm bảng tràn 16 px ở 1366 và dễ lẫn với «Tiền DV»), dòng thanh toán hiện dấu trống «—»; số tiền phí / thuế xem ở hộp Chi tiết giao dịch. Thay phần «Thuế & phí» và «Hàng cộng» của v2.3 #8, v2.4 #5 · #7 · #9 (decisions #93) | đã áp màn thật 2026-12-25, chờ dev xem |
| 73 | 2026-12-28 | Dev, nguyên văn: «Phần PHIẾU THANH TOÁN FOLIO quản lý thì + - thì oke, nhưng mà in cho khách hàng ko thế dc mà các con số phải là dương bạn đề xuất thêm nhé», xem ba bản PDF mẫu rồi «có đồng ý» ⇒ phiếu in và khung xem trước M20: không số nào âm; đầu phiếu sáu dòng (Khách hàng · Mã đặt phòng · Phòng · In lúc · Nhận phòng · Trả phòng); hai bảng «Dịch vụ đã sử dụng» · «Thanh toán»; cột «Chiết khấu» / «Hoàn lại khách» chỉ khi có số; phần tổng canh phải, «Phải thanh toán» và dòng cuối in đậm; câu phí / thuế bên trái; hai ô ký «Khách hàng» · «Thu ngân» ở cả khung xem trước; cột hoàn tiền đổi tên «Hoàn / huỷ» khi có khoản bị huỷ. Thay S3 của Vòng 7 ở riêng M20 (chữ trên phiếu là chữ cho KHÁCH: «Tiền dịch vụ», «Khách đã trả», «Còn phải trả») và R4 ở phần đầu phiếu (decisions #102) | đã áp màn thật 2026-12-28, chờ dev xem |
| 74 | 2026-12-28 | Dev gửi ảnh menu «Tiền phòng ▾» đang mở, nguyên văn: «có thể xử lý gọn 1 buitton ko thường là nó sẽ tính phòng này cần phải post dịch vụ gì», xem đề xuất rồi «đồng ý, làm theo hướng này luôn đi» ⇒ một nút «Tiền phòng» mở một hộp liệt kê sẵn khoản còn thiếu của mọi phòng đang ở trong đơn (Tiền đêm · Tiền giờ · Phí Check-in sớm · Phí Check-out muộn), tích sẵn khoản ghi được; khoản chờ giờ ra có «Nhập giờ ra» ngay tại dòng; đã ghi đủ thì một câu, không nút ghi; ghi hết thì đóng, còn khoản nào thì nói rõ và giữ lại trong danh sách. «Phụ thu thêm người» sang «Ghi khác ▾». Thay phần «Tiền phòng ▾» của dòng 68 (decisions #104) | đã làm ở màn thật; chờ dev xem |

## v2 — THIẾT KẾ LẠI 2026-12-06 (điều phối tự thiết kế theo yêu cầu dev; thay §2.1 bản 2026-12-01 chưa từng áp)

> **Nguồn nhìn thật:** ảnh `hms-pms/.local/ui-snap/folio-review-0b` (M1 1920) + `folio-rv-*` (hộp con) chụp 2026-12-06 bằng tài khoản thật. **Mẫu cùng họ đã duyệt:** hộp Chi tiết đơn Reservation v2 (decisions #108 / #111: dải `[summary-band]` 8 ô bằng nhau, `g-table-wrap` + `g-list-toolbar` + `g-simple-table` dính đầu / chân, khung `g-sidebar`). Folio mở TỪ hộp đó (nút «Folio») ⇒ hai màn phải cùng một ngôn ngữ.
> **Phạm vi:** CHỈ trình bày FE. GIỮ NGUYÊN API, tên trường form, quyền, luật ghi (RequestId, khoá, xác nhận), đường mở hộp con. Không thêm endpoint.

### v2.1 Phát hiện ở bản đang chạy (M1, ảnh 1920 × 1080)

| # | Phát hiện | Hậu quả cho thu ngân |
|---|---|---|
| P1 | Trước vùng làm việc có 4 dải chồng nhau: dòng «Người đặt», băng cảnh báo ngày HT trễ, 7 ô số cao 70 px, khối gập «Tổng theo loại dịch vụ» ⇒ bảng giao dịch bắt đầu ở y ≈ 770 / 1080 | Ở 1920 chỉ thấy 1–2 dòng giao dịch; ở 1366 × 768 bảng nằm dưới mép màn |
| P2 | Bốn ô lọc bảng (Phòng · Dịch vụ · Từ ngày · Đến ngày) xếp DỌC, mỗi ô rộng cả cột (≈ 210 px) | Tốn chỗ nhất màn cho việc ít dùng nhất |
| P3 | 15 nút ghi cùng một trọng lượng, xuống 2 hàng; 4 nút Thanh toán / Đặt cọc / Hoàn tiền / Công nợ mở CÙNG một hộp | Không thấy đâu là việc chính; dễ bấm nhầm |
| P4 | Thao tác trên dòng đã chọn (Chi tiết · Điều chỉnh · Huỷ · Huỷ và ghi lại · Chuyển trang · Chuyển Folio) giấu ở menu ⋮ ĐẦU HỘP | Chọn dòng xong không biết làm gì tiếp; xa chỗ chọn |
| P5 | Nhãn truy cập của ô chọn hiện thành CHỮ: «Chọn cả trang», «Chọn giao dịch 2» | Bảng rối, lệch cột |
| P6 | Cột trái: ô Tìm + nút Tìm + Trạng thái + 3 công tắc dư nợ (mỗi cái một hàng kèm dòng đếm) ≈ 330 px cho danh sách có 4 Folio | Thẻ Folio bị đẩy xuống đáy |
| P7 | Thẻ Trang VIẾT HOA «TRANG 1 (DN -2.000.000)», «CHƯA TẠO», kèm nút icon 👤 không chữ lặp ở mỗi thẻ | Khó đọc; không rõ nút 👤 làm gì |
| P8 | Ô «Tổng giảm giá toàn đơn (bill đang chọn)» nằm giữa 6 ô cấp ĐƠN — lẫn phạm vi; ô Dư nợ chỉ có màu, không có chữ nghĩa | Đọc sai số; −2.000.000 không nói «khách thừa tiền» |
| P9 | Thẻ MAIN ghi «MAIN / MAIN»; thẻ phòng «Folio 10 / 103 Đã đặt» — số phòng chìm ở dòng phụ | Thu ngân tìm theo SỐ PHÒNG, không theo mã Folio |
| P10 | Khối «Điều kiện trả phòng» (M24) chèn giữa thanh nút và bảng (ghi chú + bảng + danh sách) | Bảng bị đẩy xuống thêm ~250 px ở Folio phòng |
| P11 | Đổi bill / lọc ⇒ bảng thay bằng khung xương rồi vẽ lại | Nháy (trái memory «form gọi API không nháy») |

### v2.2 Phát hiện chung ở hộp con (ảnh `folio-rv-*`)

| # | Phát hiện | Nơi | Sửa |
|---|---|---|---|
| H1 | Nút chính ở chân hộp KHOÁ khi form chưa hợp lệ (thiếu `[jumpToInvalid]="true"`) — trái luật «Validate chỉ dùng lõi» | adjust · adjust-after · cancel · discount · move · page-info · pay-all · post-service · replace · service-by-room · setting (room-charge: soát theo chế độ) | thêm `[jumpToInvalid]="true"`; bỏ mọi `[disabled]` tự viết trên nút chính nếu có |
| H2 | Số tiền định dạng `| number` ⇒ «2,000,000» (dấu phẩy) lẫn với «2.000.000» của M1 | adjust · adjust-after · cancel · compensation · discount (+ mọi chỗ còn `| number` / `formatNumber` cho TIỀN) | một hàm định dạng tiền của module (`formatMoneyVi`, như `money()` của M1) |
| H3 | Chữ tiếng Anh trong nhãn: «Dịch vụ Payment (bill còn nợ)», «Dịch vụ Refund (bill đang thừa)», «Payment (thu)», «Refund (hoàn)» | pay-all (`i18n` vi) | «Dịch vụ thu (bill còn nợ)», «Dịch vụ hoàn (bill đang thừa)», «Thu», «Hoàn» |
| H4 | Giảm giá toàn đơn: công tắc «Giảm theo phần trăm» ở một hàng, rồi CẢ HAI ô «Số tiền» + «Phần trăm giảm» cùng hiện | discount | công tắc + MỘT ô số (tiền HOẶC %) CÙNG HÀNG; ô không áp dụng ẨN (memory thiết kế: ô phụ thuộc công tắc) |
| H5 | Chi tiết giao dịch (M2): «Ngày hệ thống 00:00:00 1/12/2026» (ngày mà hiện giờ), «Thời điểm ghi 11:13:21 4/12/2026» (giờ trước ngày), «Chế độ ghi 0» (số thô) | detail | Ngày HT `dd/MM/yyyy`; Thời điểm ghi `dd/MM/yyyy HH:mm:ss`; Chế độ ghi = chữ («Thường» / «Điều chỉnh») |
| H6 | «Điều chỉnh sau Check-out»: hộp TOÀN MÀN HÌNH mở trắng rồi mới hiện «Không mở được» chồng lên | adjust-after (lối mở ở M1) | nạp điều kiện TRƯỚC rồi mới mở (`openWhenReady` của `stable-load.util`); bị chặn ⇒ CHỈ hộp thông báo, không có hộp toàn màn hình phía sau |
| H7 | Menu «Tiền phòng hệ thống ▾» xếp 4 mục NGANG như một hàng nút | M1 | gộp vào «Ghi khác ▾» (v2.3 #6), mục xếp dọc |
| H8 | «Ghi dịch vụ theo số phòng» (M7): đơn KHÔNG có phòng đang ở vẫn hiện cả lưới nhập + «Xem trước»; tiêu đề cột lặp nhãn trong ô (Phòng / Dịch vụ), «Sản phẩm» / «Kiểm tra» xuống 2 dòng, thân hộp cuộn ngang | service-by-room | không có phòng đang ở ⇒ chỉ hộp nhắc + Đóng (ẩn lưới / nút Xem trước); ô trong lưới không nhãn nổi (nhãn ở tiêu đề cột, `aria-label` cho ô), tiêu đề một dòng, lưới vừa `dialog-xl` không cuộn ngang |
| H9 | Khối điều kiện của Folio phòng-đơn đổi theo trạng thái: Đã đặt ⇒ «Điều kiện huỷ phòng», Đang ở ⇒ «Điều kiện trả phòng» | M1 (v2.3 #5) | nút mở popover lấy CÙNG nhãn với tiêu đề khối (`titleKey` của `folio-checkout-condition`), không cố định «trả phòng» |

### v2.3 M1 — bố cục khối mới (`dialog-fullscreen`, không footer)

```
┌ g-dialog-header ── 🧾 Folio · BK-2026-00004 · Mr Trọng  [Ngày HT 01/12/2026 · trễ 5 ngày](badge warn) [Tự chuyển sổ quỹ chung](badge info)
│                                                                         [⟳] [🖨 In phiếu] [⋮ Cấu hình Folio · ─ · Xoá thông tin khách của đơn] [×]
├ [summary-band] g-card--band — 7 ô RỘNG BẰNG NHAU, khuôn nhãn / giá trị / dòng phụ (cùng khuôn dải Reservation v2) ─────────────────────────────
│ Người đặt        │ Tiền phòng │ Dịch vụ        │ Phí huỷ phòng │ Đền bù │ Đã thanh toán          │ Dư nợ của đơn
│ Phạm Văn Trọng   │ 0          │ 0              │ 0             │ 0      │ 2.000.000              │ −2.000.000  (màu theo dấu)
│ 4 Folio · 0 nợ   │            │ Σ theo loại DV │               │        │ Công nợ đối tác: 0     │ Khách thừa — cần hoàn / Khách còn nợ / Đã cân
└─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
┌ CỘT TRÁI 300 px (g-card) ─────────┐ ┌ CỘT PHẢI (g-card, giãn tới đáy hộp) ─────────────────────────────────────────────────────────────────┐
│ Folio của đơn (4)                 │ │ A. [Sổ quỹ chung](h6) [🔒 Đóng sổ]?  (Trang 1 · −2.000.000)(Trang mới)(Đã huỷ · 0)  [👤 Thông tin khách] [✓ Điều kiện huỷ / trả phòng]? │
│ [🔍 Folio, phòng      ][Tất cả ▾] │ │ B. [+ Thêm dịch vụ] [Thanh toán] [Đặt cọc] [Thu chi khác ▾] [Ghi khác ▾]                                                       │
│ (Tất cả 4)(Còn nợ 0)(Thừa 1)(Đã cân 3)│ ┌ g-table-wrap ──────────────────────────────────────────────────────────────────────────────────────────────┐
│ ┏ Sổ quỹ chung       −2.000.000 ┓ │ │ │ C. hàng công cụ: [Phòng ▾][Dịch vụ ▾][Từ ngày][Đến ngày] [Xoá lọc]?                       (dấu chờ nhỏ)      │
│ ┃ MAIN               Khách thừa ┃ │ │ │    ── KHI CÓ DÒNG CHỌN, cùng chỗ cùng cao: «Đã chọn 2» [Chuyển trang][Chuyển Folio][Điều chỉnh][Huỷ và ghi lại][Huỷ giao dịch] [Bỏ chọn] │
│ ┗━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━┛ │ │ │ D. ☐ │ Ngày HT │ Dịch vụ (+nhãn, ghi chú dòng 2) │ Phòng │ SL │ Đơn giá │ Giảm giá │ Thuế & phí │ Tổng │ Người ghi │ 👁 │
│ ┌ P.103 [Đã đặt]              0 ┐ │ │ │    … thân cuộn, tiêu đề dính …                                                                                      │
│ │ Folio 10              Đã cân  │ │ │ │    chân dính: «Cộng 1 dòng đang hiện»                        Σ giảm giá · Σ thuế & phí · Σ tổng                       │
│ └───────────────────────────────┘ │ │ └──────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
│ …                                 │ │ E. chân: «Đã chọn 0 / tối đa 200»                                                               « 1 / 1 »         │
│ « 1–4 / 4 » (ẩn khi ≤ 10 thẻ)     │ └──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
└───────────────────────────────────┘
```

**Thứ bậc:** (1) Dư nợ của ĐƠN ở ô cuối dải (giống «Số dư Folio» của dải Reservation) — màu + CHỮ nghĩa; (2) Folio đang chọn (cột trái) → bill đang chọn (hàng A) → việc ghi (hàng B, MỘT nút tô đặc) → bảng; (3) thao tác trên dòng chọn hiện ĐÚNG chỗ chọn (hàng C); (4) việc cấp đơn ít dùng ở đầu hộp.

| # | Khối | Quy tắc |
|---|---|---|
| 1 | Đầu hộp | Bỏ dòng «Người đặt» riêng (lên dải). Ngày HT = `g-badge` cạnh tiêu đề (`[title-suffix]`); trễ ≥ 2 ngày (`delayVisible`) ⇒ `g-badge--warn` + «· trễ n ngày», câu đầy đủ ở tooltip — BỎ băng cảnh báo toàn chiều ngang. «Tự chuyển sổ quỹ chung» = `g-badge--info` cạnh đó. Nút: Làm mới (icon) · **In phiếu** (viền, cấp đơn, chỉ đọc — rời khỏi thanh ghi) · ⋮ = Cấu hình Folio, Xoá thông tin khách của đơn (đỏ, cuối). Các mục cần dòng chọn RỜI khỏi ⋮ (về hàng C). |
| 2 | Dải tóm tắt | `[summary-band]` + `g-card g-card--band`, 7 ô bằng nhau (lưới 7 × 1fr; < 1280 px: 4 + 3), khuôn nhãn nhỏ / giá trị đậm / dòng phụ — dùng lại cách dựng dải của Reservation v2 (style màn chỉ token). Ô 1 Người đặt (phụ: «{n} Folio · {k} còn nợ» từ `countPositive`). Ô 3 Dịch vụ: dòng phụ là nút chữ «Σ theo loại dịch vụ» mở `gPopover` bảng nhỏ Loại DV · Số GD · Tổng (thay `mat-expansion-panel`). Ô 6 Đã thanh toán (phụ «Công nợ đối tác: x»). Ô 7 Dư nợ của đơn: màu theo dấu (> 0 lỗi · < 0 cảnh báo · = 0 thành công) + dòng phụ CHỮ «Khách còn nợ» / «Khách thừa — cần hoàn» / «Đã cân». BỎ ô «Tổng giảm giá (bill đang chọn)» khỏi dải (phạm vi bill ⇒ xem ở bảng). Nạp lại: giữ số cũ, mờ nhẹ; lần đầu: khung xương cùng cao. |
| 3 | Cột trái — đầu | Tiêu đề «Folio của đơn» + số. MỘT hàng: ô tìm `sm` (icon tìm ở đầu ô, Enter / rời ô = tìm; bỏ nút «Tìm») + ô Trạng thái phòng `sm` (rộng ~120). Hàng chip dư nợ `g-status-chips` CHỌN MỘT: Tất cả · Còn nợ · Thừa · Đã cân (số = `countPositive` / `countNegative` / `countZero`; «Tất cả» = cả ba ô form `true`, chip khác = chỉ ô đó `true`) — ba ô form `showZero/showNegative/showPositive` GIỮ tên, đặt giá trị một lượt rồi gọi `applyCardFilter()` MỘT lần. |
| 4 | Cột trái — thẻ | `g-card--pick g-card--compact`, `aria-current` cho thẻ chọn. Dòng 1: SỐ PHÒNG đậm («P.103»; MAIN ⇒ «Sổ quỹ chung») + pill trạng thái phòng-đơn `g-status g-status--sm` · bên phải số dư đậm có màu. Dòng 2 (mờ): «Folio 10» / «MAIN» + `g-badge` 🔒 «Đóng sổ» nếu có · bên phải chữ nghĩa số dư (Còn nợ / Thừa / Đã cân). Danh sách cuộn trong cột; phân trang CHỈ hiện khi > 1 trang. |
| 5 | Hàng A — Folio + bill | Trái: tên Folio đang chọn (h6, cùng chữ dòng 1 của thẻ) + 🔒 «Đóng sổ — chỉ xem» (`g-badge--warn`) khi `isClosed`. Giữa: thẻ bill = `g-status-chips` CHỌN MỘT (không chip «Tất cả»), nhãn CÂU THƯỜNG «Trang n · {số dư}», «Trang mới», «Đã huỷ»; số đếm = số giao dịch. Phải: MỘT nút viền «Thông tin khách» (cùng tên hộp M3; KHÔNG gọi «hoá đơn» để khỏi lẫn Hoá đơn điện tử #34) cho bill đang chọn (icon `how_to_reg` khi bill đã có, `person_add` khi chưa; khoá ở bill Đã huỷ) thay các nút 👤 lặp trên từng thẻ; Folio phòng-đơn Booked / Checkin + có quyền ⇒ nút viền «Điều kiện trả phòng» mở `gPopover` chứa NGUYÊN `app-folio-checkout-condition` (rời khỏi luồng — P10). |
| 6 | Hàng B — ghi | **[+ Thêm dịch vụ]** (tô đặc DUY NHẤT) · [Thanh toán] · [Đặt cọc] (viền) · [Thu chi khác ▾] = Hoàn tiền · Công nợ đối tác · ─ · Thanh toán các bill còn số dư · Thanh toán thay khách bỏ đi · [Ghi khác ▾] = Ghi đền bù · Giảm giá toàn đơn · Ghi theo số phòng · ─ · Tiền phòng hệ thống (4 biến thể) · ─ · Điều chỉnh sau Check-out (đỏ, cuối). Menu = `mat-menu` lớp `g-action-menu` (như đầu hộp Reservation) hoặc `gPopover` nút chữ; mục khoá giữ lý do (tooltip / dòng phụ). Mục thiếu quyền ẨN; Folio đóng sổ / bill Đã huỷ ⇒ nút ghi khoá + tooltip lý do (hàm `writeState` giữ nguyên). Cùng một hàm mở hộp như cũ (`openPostService`, `openPayment(kind)`, …). |
| 7 | Hàng C — công cụ bảng | `g-table-wrap` + `g-list-toolbar` (không `[host]`), khe `toolbar-actions`. Trạng thái THƯỜNG: 4 ô lọc `sm` CÙNG HÀNG (Phòng phát sinh · Dịch vụ · Từ ngày · Đến ngày) — đổi ô là lọc ngay (bỏ nút «Lọc»; giữ kiểm khoảng ngày `rangeIssue` ⇒ lỗi ĐỎ trên ô ngày); «Xoá lọc» chỉ hiện khi có lọc; dấu chờ nhỏ khi bảng nạp lại > 250 ms. Trạng thái CÓ DÒNG CHỌN (≥ 1): CÙNG chỗ, CÙNG cao thay bằng dải chọn: «Đã chọn n giao dịch» · [Chuyển trang] [Chuyển Folio] [Điều chỉnh một phần] (ĐÃ BỎ 2026-12-23, Folio #55 / #68) [Huỷ và ghi lại] [Huỷ giao dịch] (hai nút cuối màu đỏ) · [Bỏ chọn]; nút khoá có tooltip lý do (hàm `withRows` / `moveState` / `replaceAction` giữ nguyên). |
| 8 | Bảng D | `g-simple-table` `dense` `stickyHeader` `stickyFooter`, `[framed]="false"` trong `g-table-wrap`, thân cuộn tới đáy hộp. Cột: ☐ (44, ô chọn KHÔNG có chữ hiện — nhãn chỉ cho trình đọc) · Ngày HT (dd/MM/yyyy) · Dịch vụ (tên đậm + `g-badge` «Điều chỉnh» / «Đã huỷ»; ghi chú là dòng 2 mờ, cắt «…» + title) · Phòng · SL · Đơn giá · Giảm giá · Thuế & phí (= thuế + phí, title «Phí x · Thuế y») · Tổng (đậm; âm = tiền đã thu ⇒ màu thành công, không đỏ) · Người ghi · 👁 (iconOnly, `ariaLabel`, mở M2). Bấm đúp dòng = M2. Dòng trang Huỷ: mờ, ô chọn khoá. Chân dính: «Cộng {n} dòng đang hiện» + Σ Giảm giá · Σ Thuế & phí · Σ Tổng. Rỗng: bill chưa có giao dịch ⇒ `g-empty-state` «Bill này chưa có giao dịch» + nút «Thêm dịch vụ» (khi ghi được); rỗng do lọc ⇒ «Không có giao dịch khớp bộ lọc» + «Xoá lọc». **[2026-12-25: phần «Thuế & phí» / hàng cộng đã thay bởi dòng 72 của bảng «Yêu cầu UI của dev (tích luỹ)»]** |
| 9 | Chân E | «Đã chọn n / tối đa 200» (cảnh báo vượt trần thay chỗ, cùng cao) · `mat-paginator` (ẩn khi 1 trang). |
| 10 | Nạp | Lần mở: `LoadGate` (stable-load.util) — khung xương đúng chỗ dải + cột trái + bảng, hiện sau 250 ms. Đổi Folio / bill / lọc / sau khi ghi: GIỮ dải + bảng cũ, mờ nhẹ (`is-loading` lõi) + dấu chờ nhỏ ở hàng C, thay MỘT lượt; KHÔNG đặt lại `txState='loading'` thành khung xương. Tự làm mới 5 / 20 giây: im lặng như cũ. |
| 11 | Khung | Thân hộp = cột flex (như `rv-content` / `rv-fill` của Reservation): dải cố định, hàng `g-sidebar`-kiểu 2 cột (trái 300 px · phải 1fr) GIÃN tới đáy; cột trái cuộn danh sách thẻ, cột phải cuộn trong bảng. ≤ 1180 px xếp dọc. Style màn CHỈ token `--g-*` (không `!important`, không `::ng-deep` mới, không ghi đè cỡ icon). |

**Chữ (i18n, câu thường):** `folio.band.*` (orderer, ordererSub «{{n}} Folio · {{k}} còn nợ», room, service, byType, cancelFee, compensation, paid, paidSub, balance, state.due «Khách còn nợ», state.credit «Khách thừa — cần hoàn», state.even «Đã cân»), `folio.main.sysDate` «Ngày HT {{date}}», `folio.main.sysDelay` «· trễ {{days}} ngày», `folio.list.title`, `folio.list.chip.{all,due,credit,even}`, `folio.card.main` «Sổ quỹ chung», `folio.pageTab.{tab «Trang {{page}} · {{balance}}», new «Trang mới», cancelled «Đã huỷ»}`, `folio.pageTab.infoBtn` «Thông tin khách», `folio.btn.{morePay «Thu chi khác», moreWrite «Ghi khác», condition «Điều kiện trả phòng»}`, `folio.sel.{count «Đã chọn {{n}} giao dịch», clear «Bỏ chọn»}`, `folio.col.{taxFee «Thuế & phí», createdUser «Người ghi»}`, `folio.table.footer` «Cộng {{n}} dòng đang hiện», `folio.main.txEmptyBill`, `folio.main.txEmptyFiltered`. Khoá cũ không còn dùng thì xoá (gate i18n).

**Không đổi:** API / DTO / form control names / quyền / `writeState` · `withRows` · `moveState` · `replaceAction` · `clearInfoAction` · luồng mở hộp con, tự làm mới, khoá hàng, `RequestId`. Test node `folio-*wiring*.test.mjs` soi mẫu ⇒ sửa test theo bố cục mới, KHÔNG nới khẳng định nghiệp vụ.

**Nghiệm thu (điều phối tự chụp):** `ui-snap` 1920 + 1366: M1 (Folio MAIN và Folio phòng), bấm chọn 1 dòng ⇒ dải chọn, mở «Thu chi khác ▾», «Ghi khác ▾», «Σ theo loại dịch vụ», «Điều kiện trả phòng»; hộp con: Thêm dịch vụ · Thanh toán · Giảm giá toàn đơn · Thanh toán các bill còn số dư (`--probe-form` ⇒ bấm nút chính khi trống: mọi ô bắt buộc đỏ, con trỏ ô đầu, nút KHÔNG khoá). Đạt khi: ở 1366 × 768 thấy ≥ 6 dòng bảng không cuộn trang; không chữ cắt không tooltip; 0 lỗi Console; số tiền một kiểu «2.000.000».

### v2.4 Vòng duyệt màn thật (điều phối, 2026-12-06)

| Vòng | Ảnh (`hms-pms/.local/ui-snap/`) | Kết quả | Sửa giao `pt-dev` |
|---|---|---|---|
| 1 | `folio-v2-r1-*` (13 lượt, 1366 + 1920) | Đạt khung v2.3 (dải 7 ô, thẻ số phòng trước, một nút đặc, dải chọn, menu dọc, popover Σ / điều kiện, H1–H9, tiền «2.000.000», 4 probe-form XANH). ui-snap mã 1 «LẶP LẠI»: nhãn «Trạng thái phòng» cắt 29 px | R2-1 chip dư nợ tràn «+2» ⇒ `[hideZero]` + cột trái 320 px · R2-2 nhãn ngắn «Trạng thái» · R2-3 hàng C tự dựng `.fo-toolbar` (lọc TRÁI, rộng cố định, một dòng ở 1366, dải chọn cùng cao) · R2-4 bill = nút viên `g-button` (không số đếm) · R2-5 «Người ghi» ≥ 150 px · R2-6 bảng pay-all → `g-simple-table` + chân tổng · m1–m4 (nhãn «Tiền mặt thật», nhãn cột amount-summary, câu tham khảo theo loại điều kiện, dấu * ô dịch vụ hoàn) |
| 2 | `folio-v2-r2-*` (5 lượt) | ui-snap mã 0 cả 5 lượt; probe-form pay / pay-all XANH. Còn: «Phò…» thiếu 4 px; chân «Cộng 1 dòng đang hiện» 2 dòng ở 1366; khối Vướng của điều kiện HUỶ ghi «có thể Check-out»; bảng bill rỗng còn hàng tiêu đề | r3-1 cột Phòng 64 px · r3-2 «Cộng n dòng» · r3-3 `conditionNoIssueKey` · r3-4 ẩn bảng bill khi rỗng |
| 3 | `folio-v2-r3-*` + `folio-v2-r3-sel1366b` | ui-snap mã 0; 1366 và 1920 không chữ cắt; câu «có thể huỷ phòng ngay bây giờ» đúng. Một lượt 1366 hộp đóng sau bấm ô chọn, chạy lại KHÔNG lặp ⇒ coi là chập chờn của lượt chụp | — |

**Lệch khỏi v2.3 đã chấp nhận:** #3 cột trái **320 px** (không 300); #5 bill = dãy `g-button` viên (đang chọn tonal, còn lại viền, `aria-pressed`, bọc `role="group"` — không `tablist` vì nút bật / tắt trong tablist sai ARIA, D-R2a), KHÔNG dùng `g-status-chips` và KHÔNG số đếm; #7 hàng C = `.fo-toolbar` của màn (min-height `calc(32px + 2 * var(--g-space-2) + 1px)` theo cao ô `sm` 32 px, D-R2b), KHÔNG `g-list-toolbar` (khe phải duy nhất đẩy lọc sang phải); #8 chân bảng «Cộng {{n}} dòng»; pay-all chân bảng đặt nhãn ở cột Loại vì lõi không có colspan chân (D-R2c). Chưa nghiệm thu được «≥ 6 dòng ở 1366» bằng dữ liệu thật (đơn mẫu chỉ có 1 giao dịch); vùng thân bảng ở 1366 ≈ 364 px ≈ 7 dòng `dense`.

### v2.5 — Chuỗi «giảm giá → chia → số cuối» ở MÀN FOLIO + hộp Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) + hộp Chi tiết giao dịch (vòng 2–3, 2026-12-06)

> **Trạng thái:** ĐỀ XUẤT của `pt-ui` — CHỜ dev xem BẢN MẪU `features/sample/folio-adjust-preview` (mục «Bản mẫu (module sample)» ở cuối v2.5). Màn thật, BE, spec CHƯA sửa; chưa dòng nào của v2.5 được dev duyệt (`[dev duyệt …]` chỉ ghi sau khi dev nói «chốt»). Nguồn: dòng 2–3 của «Yêu cầu UI của dev (tích luỹ)»; `F-08-02` R-08-02-29 (chia số giảm cho nhiều giao dịch); `BE/Modules/App.Modules.PMS/Application/FolioMath.cs` (`Compute` / `Allocate` (đã xoá 2026-12-23, Folio #55 / #68)); `FolioTransactionDTO` · `FolioTransactionDetailDTO` ở `folio.model.ts`; ảnh thật `hms-pms/.local/ui-snap/folio-v2-r3-sel1366b`; luật `ux/` (ux-global, kinds/detail-dialog, kinds/form-dialog). **Nhìn ảnh thật: CÓ** (màn đang chạy ở 1366 + toàn bộ ảnh bản mẫu ở mục cuối).

**Phát hiện ở màn thật (ảnh `folio-v2-r3-sel1366b`):**
- **F1** Bảng M1: cột «Giảm giá» chỉ có SỐ TIỀN — không biết giao dịch giảm 10% hay giảm số tiền.
- **F2** Dòng điều chỉnh / giảm giá là dòng ÂM riêng (huy hiệu «Điều chỉnh», nối gốc qua `referentId`) nằm xa gốc ⇒ thu ngân KHÔNG thấy «con số cuối» của giao dịch gốc sau khi bị giảm; phải tự cộng.
- **F3** Hộp «Điều chỉnh một phần» (ĐÃ BỎ 2026-12-23, Folio #55 / #68): số giảm được CHIA cho từng giao dịch (R-08-02-29) nhưng trước khi bấm hộp chỉ có bảng gốc + ô nhập ⇒ người dùng không thấy từng giao dịch sẽ bị giảm bao nhiêu.
- **F4** Hộp «Chi tiết giao dịch»: CK / Phí / Thuế / Tổng rời rạc, không nói chúng nối với nhau thế nào.

#### v2.5.1 MÀN FOLIO (M1) — bảng giao dịch: cấu hình giảm · dòng điều chỉnh gắn gốc · «Số cuối» (ƯU TIÊN SỐ 1, dev vòng 3)

**Phạm vi:** CHỈ bảng D (cột, gom dòng, mở dòng). Đầu hộp, dải 7 ô, cột trái 320 px, hàng A / B / C / E, chọn dòng, nạp, rỗng, lỗi: GIỮ NGUYÊN v2.3 + v2.4. Bản mẫu chỉ vẽ CỘT PHẢI (hàng A–E) ở đúng bề rộng 989 px của 1366 vì dải 7 ô + cột trái không vừa khung nội dung của trang mẫu trong khung ứng dụng (xem DEV-3 ở «Điểm lệch»).

```
┌ CỘT PHẢI (g-card, 989 px ở 1366; bảng 954 px) ───────────────────────────────────────────────────────────────────────────┐
│ A. 🛏 P.103 (Trang 1 · −218.000)(Đã huỷ)(+ Trang mới)                                                  [👤 Thông tin khách] │
│ B. [+ Thêm dịch vụ] [Thanh toán] [Đặt cọc] [Thu chi khác ▾] [Ghi khác ▾]                                                    │
│ C. hàng lọc (Phòng · Dịch vụ · Từ ngày · Đến ngày)  ──HOẶC khi có dòng chọn──  «Đã chọn n giao dịch» […] [Bỏ chọn]         │
│ D. ☐│ Ngày HT        │ Dịch vụ               │Phòng│SL│Đơn giá │Giảm giá │Thuế&phí│    Tổng │ Số cuối │ 👁               │
│    ☐│ 05/12/2026     │ ▸ Ăn sáng buffet      │ 103 │ 2│ 625.000│ 250.000 │ 100.000│1.100.000│ 990.000 │ 👁   ◄ GỐC       │
│     │ Nguyễn Thu Hà  │   Khách đoàn A        │     │  │        │   20%   │        │         │ (nhấn)  │                    │
│    ☐│ 06/12/2026     │    ↳ [Điều chỉnh]     │ 103 │ 1│−110.000│    —    │    —   │ −110.000│    —    │ 👁   ◄ phần chia  │
│     │ Phạm Văn Trọng │      Khách góp ý…     │     │  │        │         │        │         │         │      thụt dưới gốc│
│    …  (Giặt ủi: giảm «50.000 / số tiền» → −55.000 → 495.000 · Minibar: «0» → −33.000 → 297.000 · Payment · dòng Đã huỷ mờ)│
│    ── Cộng 7 dòng ─────────────────────────────────────────────────── Σ giảm giá│ Σ thuế&phí│ Σ tổng                       │
│ E. ☐ Chọn cả trang · Đã chọn 0 / tối đa 200                                                                                 │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
Bấm ▸ ⇒ MỘT dòng mở ngay dưới gốc: khối «Cách tính» (Thành tiền → Giảm giá → Cơ sở → Phí → Thuế → Tổng → Đã giảm thêm → Còn lại).
```

| # | Khối | Quy tắc (nguồn) |
|---|---|---|
| 1 | Cột «Giảm giá» | Giữ SỐ TIỀN giảm (`totalDiscount`) + dòng phụ mờ = cấu hình của CHÍNH giao dịch: «20%» (`discountRate`) hoặc «số tiền» (`discountPrice`). Không giảm ⇒ «0» mờ, không dòng phụ. Payment · dòng điều chỉnh ⇒ «—». Tiêu đề có chú thích (`headerTooltip`). (yêu cầu dòng 2–3) |
| 2 | Cột «Số cuối» (MỚI) | `remainingTotal` = Tổng + Σ dòng điều chỉnh ĐÃ CHIA cho giao dịch đó (R-08-02-29): chữ đậm màu chính. Giao dịch chưa bị điều chỉnh · Payment · dòng điều chỉnh ⇒ «—». Cột CHỈ hiện khi trang có ≥ 1 giao dịch bị điều chỉnh (không ai bị ⇒ bảng như v2.3, ca `none`). Không có Σ riêng: Σ Tổng ở chân (đã gồm dòng điều chỉnh âm) chính là tổng các số cuối. |
| 3 | Dòng điều chỉnh gắn gốc (**PHƯƠNG ÁN MẶC ĐỊNH A**) | FE GOM theo `referentId`: dòng điều chỉnh đứng NGAY DƯỚI gốc, thụt một bậc, icon ↳, dòng 1 chỉ huy hiệu «Điều chỉnh» (tên dịch vụ đã ở gốc), dòng 2 = lý do. Vẫn là MỘT dòng thật: chọn được, có 👁, bấm đúp mở Chi tiết. Gốc không có trên trang (phân trang) ⇒ dòng «mồ côi» đứng nguyên chỗ, hiện đủ tên + huy hiệu. Máy chủ KHÔNG đổi thứ tự trả về. |
| 4 | Cách tính (mở dòng) | Giao dịch thu có chuỗi ⇒ nút ▸ (`aria-expanded` · `aria-controls`) trong ô Dịch vụ mở MỘT dòng ngay dưới: khối «Cách tính» — CÙNG part `folio-detail-calc` của hộp Chi tiết (không vẽ hai lần). Danh sách KHÔNG mang chuỗi: lấy khi mở dòng (endpoint chi tiết hiện có, thêm `calc` — v2.5.4). |
| 5 | Cột «Thuế & phí» | Như v2.3 (thuế + phí, tooltip «Phí x · Thuế y»). Giá đã gồm phí, thuế (`isNet`): số là phần TÁCH NGƯỢC nằm sẵn trong Tổng ⇒ chữ mờ + dòng phụ «đã gồm» (không bị đọc như số cộng thêm). **[2026-12-25: phần «Thuế & phí» / hàng cộng đã thay bởi dòng 72 của bảng «Yêu cầu UI của dev (tích luỹ)»]** |
| 6 | «Ngày HT» + «Người ghi» | GỘP thành một cột hai dòng (ngày / người ghi mờ, cắt «…» có `title`) để nhường chỗ cột «Số cuối» mà không cuộn ngang ở 1366. Đây là LỆCH khỏi v2.3 #8 (cột «Người ghi» ≥ 150 px) — **Q2**. |
| 7 | Hàng cộng | Σ Giảm giá · Σ Thuế & phí · Σ Tổng của dòng ĐANG HIỆN; dòng đã huỷ KHÔNG cộng (`[AI-PROPOSED]`: ở màn thật dòng huỷ nằm ở thẻ bill «Đã huỷ» nên một bảng hoặc toàn huỷ hoặc không có huỷ — bản mẫu để chung chỉ để xem dáng dòng mờ). **[2026-12-25: phần «Thuế & phí» / hàng cộng đã thay bởi dòng 72 của bảng «Yêu cầu UI của dev (tích luỹ)»]** |
| 8 | Chọn · tô · nạp · rỗng · lỗi | Như v2.3 #8–#10: ô chọn (không chọn dòng huỷ), dòng chọn tô nhấn, dòng huỷ mờ, nạp lại giữ dòng cũ + mờ + dấu chờ + khoá ô chọn, rỗng / lỗi như cũ. |
| 9 | Bề rộng cột (bảng 954 px ở 1366) | ☐ 40 · Ngày HT 124 · Dịch vụ ≥ 150 (nhận phần dư ≈ 182) · Phòng 64 · SL 44 · Đơn giá 88 · Giảm giá 88 · Thuế & phí 84 · Tổng 96 · Số cuối 92 · 👁 44 (tổng cố định 764 px; không «Số cuối»: 672 px). KHÔNG cuộn ngang. **[2026-12-25: phần «Thuế & phí» / hàng cộng đã thay bởi dòng 72 của bảng «Yêu cầu UI của dev (tích luỹ)»]** |

**Chiều cao ở 1366 × 768:** vùng bảng ≈ 392 px (v2.4 ghi ≈ 364 px; ảnh màn thật 1366 đo ≈ 392 px); dòng hai dòng chữ cao ≈ 49 px ⇒ thấy ≈ 6–7 dòng gồm tiêu đề + hàng cộng dính (đạt «≥ 6 dòng» của v2.3, nhưng mỗi giao dịch bị điều chỉnh tốn THÊM một dòng — cái giá của phương án A).

**Vì sao chọn A (gom dưới gốc), không phải B (ẩn dòng điều chỉnh, chỉ hiện trong ▸):** A giữ dòng điều chỉnh là dòng sổ cái thật (chọn / huỷ / xem như cũ, không đổi luật chọn, huỷ, phân trang ở BE) và cho thấy phép «Tổng → điều chỉnh → Số cuối» ngay, không phải bấm. B ngắn bảng hơn nhưng khó chọn / huỷ dòng điều chỉnh, hàng cộng phải giải thích vì sao không bằng tổng dòng thấy, và phải đổi BE phân trang. Nêu ở **Q1**.

#### v2.5.2 Hộp «Điều chỉnh một phần» (ĐÃ BỎ 2026-12-23, Folio #55 / #68) (`form-dialog` create-only, `dialog-lg` 720) — bảng xem trước từng giao dịch NGAY DƯỚI ô nhập

```
┌ 🎚 Điều chỉnh một phần ───────────────────────────────────────────── × ┐
│ 🎚 Điều chỉnh                                                            │
│ [Kiểu điều chỉnh ▾ Phần trăm      ] [Phần trăm giảm      10        %]    │ ← CÙNG hàng (g-form-row--2)
│ Số giảm: 198.000 (10% × 1.980.000)                                       │ ← dòng tóm tắt; chưa nhập ⇒ câu hướng dẫn mờ
│ Dịch vụ        │ Giảm sẵn │  Còn lại │ Phần giảm │  Số cuối  (đầu + Σ dính)│
│ Ăn sáng ×2     │      20% │ 1.100.000│  −110.000 │   990.000 │            │
│ Giặt ủi ×5     │   50.000 │   550.000│   −55.000 │   495.000 │            │
│ Minibar ×3     │        — │   330.000│   −33.000 │   297.000 │            │
│ Cộng           │          │ 1.980.000│  −198.000 │ 1.782.000 │            │
│ [Lý do* (textarea 3 dòng)]                                               │
├──────────────────────────────────────────────────────────────────────────┤
│ [× Đóng]                                                  [🎚 Điều chỉnh]│
└──────────────────────────────────────────────────────────────────────────┘
```

| # | Quy tắc |
|---|---|
| 1 | Kiểu «Phần trăm» / «Số tiền»: bảng xem trước thay bảng gốc cũ (đã GỘP): cột Dịch vụ (kèm × SL) · [Trang khi các gốc ở nhiều trang] · Giảm sẵn («20%» / «50.000» / «—») · Còn lại · Phần giảm · Số cuối; hàng Σ khi ≥ 2 giao dịch. Kiểu «Số lượng» / «Sản phẩm»: GIỮ bố cục hiện tại (bản mẫu chỉ giữ chỗ). |
| 2 | Chưa nhập / giá trị không hợp lệ ⇒ chỉ cột Giảm sẵn + Còn lại, KHÔNG báo lỗi ở bảng (lỗi nằm TRÊN ô nhập, đỏ theo lõi — «Validate chỉ dùng lõi»). |
| 3 | Nạp lại sau khi gõ: GIỮ bảng cũ, mờ nhẹ (`is-loading`), KHÔNG khung xương, không nháy (memory «form gọi API không nháy»). |
| 4 | Máy chủ lỗi: `g-note--error` + «Nạp lại» (lỗi không thuộc ô nào); bảng giữ tên + SL, ô tiền «—». |
| 5 | Số do MÁY CHỦ chia (R-08-02-29 ĐÃ BỎ 2026-12-23, Folio #55 / #68; `FolioMath.Allocate` đã xoá 2026-12-23: phần dư lớn nhất, có chặn trần, hoà thì Id lớn hơn); FE KHÔNG tính (DEV CHỐT 5). Endpoint xem trước ĐỀ XUẤT (không ghi) — v2.5.4. |
| 6 | Chiều cao thân ở 1366: ba giao dịch ≈ 420 px; mười giao dịch (bảng cuộn trong khung 17rem) ≈ 550 px — đều < 608 px (trần thân hộp của lõi ở 1366 × 768). |

#### v2.5.3 Hộp «Chi tiết giao dịch» (`detail-dialog`, `dialog-xl` 960) — khối «Cách tính» chèn GIỮA «Tiền» và «Liên kết»

- Chuỗi dọc, mỗi dòng: Khoản · Diễn giải · Số tiền — Thành tiền (`2 × 625.000`) → Giảm giá (`20% của thành tiền` / `Theo số tiền 50.000`) → Cơ sở → Phí phục vụ → Thuế → **Tổng**, rồi khi giao dịch đã bị giảm thêm: Đã giảm thêm → **Còn lại** (tô nhấn).
- Dòng KHÔNG áp dụng thì ẨN (không giảm ⇒ bỏ Giảm giá + Cơ sở; phí / thuế suất 0 ⇒ bỏ dòng). Giá `isNet`: «Trong đó: phí / thuế» MỜ (đã nằm trong cơ sở), Tổng = cơ sở. Payment: không có khối. Đã huỷ: thêm `g-note--warn` ở đầu hộp, chuỗi giữ nguyên.
- Thân hộp ở 1366 (đo trên ảnh ui-snap) ≈ 990–1.060 px ⇒ cuộn trong hộp (trần 608 px); khối «Cách tính» nằm ở nhóm thứ ba nên phải cuộn mới thấy — **Q5**.

#### v2.5.4 DTO ĐỀ XUẤT cho BE (CHƯA CÓ ở BE — chờ dev chốt; FE chỉ ĐỊNH DẠNG, không tính — DEV CHỐT 5)

| DTO | Thêm | Ghi chú |
|---|---|---|
| `FolioTransactionDTO` (danh sách `SearchTransactions`) | `discountRate?: number \| null` · `discountPrice?: number \| null` · `isNet: boolean` · `remainingTotal?: number \| null` | Hiện chỉ có `totalDiscount`. `FolioTransactionDetailDTO` ĐÃ có `discountRate` · `discountPrice` · `remainingTotal` ⇒ đưa lên danh sách. `remainingTotal` = Total + Σ dòng điều chỉnh tham chiếu giao dịch (null khi chưa điều chỉnh, và với Payment / dòng điều chỉnh). **`isNet` là trường THÊM ngoài ba trường dev nêu** (để ô «Thuế & phí» ghi «đã gồm»). |
| `FolioTransactionDetailDTO` (chi tiết) | `calc?: FolioCalcDTO` = { quantity, price, gross, discount{kind, value, amount}, basis, serviceRate, taxRate, service, tax, isNet, total, adjusted, remaining } | Chuỗi tính của `FolioMath.Compute`; Payment không có. Lấy khi MỞ dòng ở bảng hoặc mở hộp Chi tiết. |
| Xem trước điều chỉnh (endpoint MỚI, chỉ đọc) | Vào: kiểu (`percent` \| `amount`) + giá trị + các Id đã chọn. Ra: `FolioAdjustPreviewDTO` = { mode, input, discount, sumRemain, sumFinal, rows[{ id, serviceName, quantity, page, ownDiscount{kind, value}, remain, share, final }] } | `discount` null khi giá trị chưa hợp lệ (vẫn trả `sumRemain` + `remain`); KHÔNG ghi. |

Kiểu TypeScript của bản mẫu: `FE/src/app/features/sample/folio-adjust-preview/parts/folio-preview.model.ts` (xem trước + chuỗi tính) và `parts/folio-tx.model.ts` (hàng bảng); dev «chốt UI» ⇒ `pt-dev` gộp vào `folio.model.ts` và nối endpoint.

#### v2.5.5 Ánh xạ control + nguồn doc-v3 (mỗi khối ghép từ mẫu sống — đọc `.example.html`)

| Khối | Control / lớp lõi | Mẫu |
|---|---|---|
| Bảng giao dịch | `g-simple-table` `dense fixed [framed]="false" stickyHeader stickyFooter` + `gSimpleCell` + `rowTone` + `rowDetailTemplate`/`rowExpanded` + `fill` | `table/simple-table-row-detail` · `table/simple-table-custom` · `table/simple-table-basic` |
| Ô hai dòng · nút ▸ · huy hiệu | `.g-text--xs.g-text--muted` · `g-button text sm iconOnly [ariaExpanded] [ariaControls]` · `g-badge--warn` | `table/simple-table-row-detail` |
| Bảng xem trước | `g-simple-table` (`footer` + `footerLabelColumn`, `headerTooltip`) · `g-note--error` · `is-loading` | `table/simple-table-basic` · `states/states-lifecycle` · `cards/cards-loading` |
| Hộp + nhóm | `form-dialog` / `detail-dialog`; `section.g-fg` + `h3.g-h6` icon; `ct-info layout="table" bordered` | `dialog-parts/dialog-parts-size` · `form/fg-title-styles` · `ct-info/ct-info-layouts` |
| Hàng lọc / dải chọn / bill / ghi | NHƯ v2.3 (`.fo-toolbar` · `.fo-selbar` · `g-button` viên · `mat-menu`) | — (không đổi) |

Không control mới; không `!important`, không `::ng-deep` mới, không màu / cỡ cứng. Cột Giảm giá / Thuế & phí dùng ô hai dòng tự dựng bằng lớp lõi (xem «Đề xuất nâng lên lõi»).

#### v2.5.6 Điểm lệch · điểm cần dev quyết

**Lệch khỏi yêu cầu / khuôn (KHÔNG phải luật cứng `ux/` — không cần dòng ở mục 3):**
- **DEV-1** Bản mẫu đổi «giảm sẵn 10%» của «Ăn sáng buffet» thành **20%** (yêu cầu nêu 10%): để số học khớp với Tổng 1.100.000 (2 × 625.000 − 20% = 1.000.000 + thuế 10% = 1.100.000); 10% không cho ra số tròn với phí / thuế hợp lý. Chia 110.000 / 55.000 / 33.000 và số cuối 990.000 / 495.000 / 297.000 KHÔNG đổi. Cũng áp cho hộp Điều chỉnh (cùng ba giao dịch).
- **DEV-2** Cột «Ngày HT» + «Người ghi» gộp (mục 6 ở trên) — thay đổi cột đã duyệt ở v2.3 #8 để có chỗ cho «Số cuối».
- **DEV-3** Khung nhìn Màn Folio chỉ vẽ CỘT PHẢI, không vẽ dải 7 ô + cột trái 320 px (đề bài cho phép khung tĩnh): ở 1366 trang mẫu chỉ có ≈ 1.100 px nội dung nên không thể đặt hộp 1.366 px; vẽ nhỏ hơn thật sẽ làm sai phép đo bề rộng bảng.
- **DEV-4** Trường `isNet` và `calc` là THÊM ngoài ba trường dev nêu (`discountRate`, `discountPrice`, `remainingTotal`).
- **DEV-5** Ca «Chưa nhập» của hộp Điều chỉnh vẫn hiện cột Giảm sẵn + Còn lại (ẩn Phần giảm + Số cuối) `[AI-PROPOSED]`.

**Điểm cần dev quyết (mỗi câu có mặc định đã áp):**
- **Q1** Dòng điều chỉnh: GOM dưới gốc, thụt (**mặc định A**) hay ẨN, chỉ xem trong ▸ (phương án B) hay giữ như cũ và chỉ thêm cột «Số cuối» (phương án C — bảng ngắn nhất nhưng thu ngân phải tự dò gốc)?
- **Q2** Gộp «Người ghi» vào dòng 2 của «Ngày HT» (**mặc định**) hay giữ cột «Người ghi» và bỏ cột «Số cuối» (đặt số cuối ở dòng 2 của ô «Tổng»)?
- **Q3** Cột «Số cuối» chỉ hiện khi trang có giao dịch bị điều chỉnh (**mặc định**) hay luôn hiện?
- **Q4** BE bổ sung `discountRate` · `discountPrice` · `isNet` · `remainingTotal` vào danh sách, `calc` vào chi tiết và endpoint xem trước (**mặc định: đề xuất, chờ dev chốt**).
- **Q5** Hộp Chi tiết dài ≈ 1.000–1.060 px, «Cách tính» ở nhóm thứ ba phải cuộn: giữ giữa «Tiền» và «Liên kết» theo yêu cầu dev (**mặc định**) hay đưa lên đầu hộp?

#### v2.5.7 Bản mẫu (module sample) — `features/sample/folio-adjust-preview` (CHỈ FE, dữ liệu giả, route chỉ dev)

- **Link dev mở:** `https://localhost:4900/manage/QUAN_TRI-2038/sample/folio-adjust-preview?view=folio&state=chain` (`?view=folio|adjust|detail` · `&state=<ca>`; thanh chọn khung nhìn + ca ngay trên trang; nút «Đặt lại ca» dựng lại khung nhìn). Cùng trang cho cả ba khung nhìn (không có bản mẫu thứ hai).
- **Ca:** `folio`: `chain` · `open` · `none` · `net` · `empty` · `loading` · `error` · `long` · `selected` — `adjust`: `pct` · `amount` · `empty` · `loading` · `error` · `one` · `long` · `over` — `detail`: `pct` · `amount` · `net` · `adjusted` · `payment` · `cancelled` · `none`.
- **Ảnh ui-snap** (đủ ca, 1366 + 1920; tên tệp `manage-quan-tri-2038-sample-folio-adjust-preview-view-<khung nhìn>-<1366|1920>.jpg` trong thư mục `hms-pms/.local/ui-snap/folio-sample-<khung nhìn>-<ca>/`, KHÔNG vào git): xem bảng «Kết quả ui-snap» bên dưới (đóng vai mục 7b của mẫu).
- **Dữ liệu giả:** `folio-tx.sample-data.ts` (màn Folio, hình = `FolioTxRowDTO`), `folio-adjust-preview.sample-data.ts` (hộp Điều chỉnh + Chi tiết). Giả lập `FolioMath` chỉ để các ca có số khớp nhau; màn thật nhận số của máy chủ.
- **Parts thuần (Input / Output, không API) để CHUYỂN khi dev chốt:** `parts/folio-tx-table.component.*` → `features/main/folio/main/parts/` (bảng giao dịch) · `parts/folio-adjust-preview-table.component.*` → `features/main/folio/adjust/parts/` · `parts/folio-detail-calc.component.*` → `features/main/folio/detail/parts/` (dùng chung với bảng Folio ⇒ đặt ở `features/main/folio/shared/` nếu hai nơi cùng dùng) · `parts/folio-preview.model.ts` + `parts/folio-tx.model.ts` → gộp `folio.model.ts`. Sửa MỘT dòng import `../../../main/folio/folio.util` → `../../folio.util` ở mỗi part. Khung giả lập hộp + thanh chọn ca + khung cột phải CHỈ ở trang mẫu, XOÁ khi dev chốt.
- **i18n:** khoá MỚI thêm (không đổi tên / xoá khoá cũ) vào `features/main/folio/i18n/{vi,en}.json`: `folio.detail.calc.*`, `folio.adjustPreview.*` (gồm `sample.*` — xoá khi chốt), `folio.txTable.*`. Trang mẫu không có `i18n/` riêng (trùng namespace sẽ làm `i18n-build` hỏng).
- **Kiểm:** `ngc --noEmit` 0 lỗi · `fe-layout-lint` trên `features/sample` PASS · `check-ui-rules` · `check-module-parity` · `check-architecture` · `check-doc-v3` · `check-i18n` đều xanh · KHÔNG chạy `ng build` / dev server (ui-snap dùng dev server đang chạy của dev).

**Kết quả ui-snap** (chụp tuần tự, 1366 + 1920, tài khoản thật, đường dẫn `--out` tuyệt đối; thư mục `hms-pms/.local/ui-snap/folio-sample-<khung nhìn>-<ca>/`, KHÔNG vào git). Đã mở bằng Read ảnh 1366 của cả 24 ca và ảnh 1920 của `folio chain`, `folio long`, `adjust over`, `detail adjusted`. Ba ca ban đầu hỏng (`folio long` và `adjust amount` quá 120 giây nạp; `detail none` 1 lỗi mạng thoáng qua) đã chụp lại sạch mã 0; `detail pct` và `adjust over` chụp lại vì ảnh trắng / ảnh nhỏ bất thường (chụp quá sớm), nay sạch.

| Khung nhìn · ca | Mã thoát | Console | Mạng lỗi | Chữ cắt có chú thích 1366 / 1920 | Chữ cắt KHÔNG chú thích | Cuộn ngang | Chồng lấn | Cao ảnh 1366 (px) |
|---|---|---|---|---|---|---|---|---|
| Màn Folio · chain | 0 | 0 | 0 | 1 / 1 | 0 | không | 0 | 1029 |
| Màn Folio · open | 0 | 0 | 0 | 1 / 1 | 0 | không | 0 | 1136 |
| Màn Folio · none | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 868 |
| Màn Folio · net | 0 | 0 | 0 | 2 / 2 | 0 | không | 0 | 868 |
| Màn Folio · empty | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Màn Folio · loading | 0 | 0 | 0 | 1 / 1 | 0 | không | 0 | 1010 |
| Màn Folio · error | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Màn Folio · long | 0 | 0 | 0 | 9 / 9 | 0 | không | 0 | 1215 |
| Màn Folio · selected | 0 | 0 | 0 | 1 / 1 | 0 | không | 0 | 1010 |
| Hộp Điều chỉnh · pct | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Điều chỉnh · amount | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Điều chỉnh · empty | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Điều chỉnh · loading | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Điều chỉnh · error | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Điều chỉnh · one | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Điều chỉnh · long | 0 | 0 | 0 | 5 / 5 | 0 | không | 0 | 980 |
| Hộp Điều chỉnh · over | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Chi tiết · pct | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1428 |
| Hộp Chi tiết · amount | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1428 |
| Hộp Chi tiết · net | 0 (lượt 12:34) (b) | 0 | 0 | 0 / 0 | 0 | không | 0 | 1428 · ảnh 1366 có lớp lỗi dev-server (b) |
| Hộp Chi tiết · adjusted | 0 (lượt 12:36) (b) | 0 | 0 | 0 / 0 | 0 | không | 0 | 1485 · ảnh 1920 có lớp lỗi dev-server (b) |
| Hộp Chi tiết · payment | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1160 |
| Hộp Chi tiết · cancelled | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1498 |
| Hộp Chi tiết · none | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1371 |

(a) «Chữ cắt có chú thích» = chữ «…» có `title` / tooltip (thiết kế ô dài của lõi, đếm là bình thường); «KHÔNG chú thích» = vấn đề thật, 0 ở mọi ca. Không cuộn ngang ở cả 1366 và 1920, không chồng lấn. Chiều cao ảnh > 866 ở ca hộp Chi tiết là trang cuộn (thân hộp dài), không phải lỗi.

(b) HAI ảnh còn dính lớp lỗi biên dịch của dev-server do một sample KHÁC viết song song (`features/sample/room-plan/parts/room-plan-hk-result.component.html`, TS2322 — lỗi thoáng qua; `ngc --noEmit` chạy sau đó 0 lỗi): `folio-sample-detail-net` ảnh 1366 và `folio-sample-detail-adjusted` ảnh 1920 (nội dung phía sau vẫn đọc được; cùng ca ở bề rộng kia sạch). Chụp lại hai ca này BỊ CHẶN: đăng nhập báo «Thao tác không thành công, vui lòng thử lại» (mã 3 «cần người»; ui-snap tự không thử lại để khỏi khoá tài khoản; đã thử đúng một lần mỗi ca, dịch vụ SSO / FE vẫn trả 200) ⇒ cần dev / điều phối kiểm tài khoản rồi chụp lại; `report.json` của hai thư mục này nay ghi mã 3 của lần chụp lỗi, ảnh cũ vẫn còn.

**Đối chiếu yêu cầu tích luỹ (v2.5 thoả mọi dòng còn hiệu lực):**

| Dòng | Yêu cầu | Đạt? |
|---|---|---|
| 1 | Thiết kế lại độc lập, theo nghiệp vụ, dễ dùng, tự chụp ảnh tự kiểm | Đạt: giữ v2.3 / v2.4 nguyên (dải 7 ô, cột trái 320, A–E), chỉ thêm ở bảng D; ảnh đủ ca 1366 + 1920 |
| 2 | Mỗi giao dịch có cấu hình giảm (số tiền / %) → chia → số cuối: ở hộp Điều chỉnh (bảng ngay dưới ô nhập) VÀ hộp Chi tiết (khối Cách tính); vẽ sample trước | Đạt: v2.5.2 + v2.5.3; bản mẫu có trước khi sửa màn thật |
| 3 | Chuỗi đó phải hiện ở MÀN FOLIO (bảng giao dịch), giữ hai hộp, cùng một bản mẫu, ưu tiên Folio | Đạt: v2.5.1 (ô Giảm giá có cấu hình, cột Số cuối, dòng điều chỉnh gom dưới gốc, ▸ Cách tính, phần chia từng giao dịch); `?view=folio` cùng trang; khung nhìn đầu tiên |
| 4 | Màn Folio gồm List · Chi tiết · Post dịch vụ; Folio đang chọn là nơi ghi; ít ô phải chọn nhất; review đề xuất thêm | Đạt: v2.5.8 — `?view=list` · `post` · `pay` cùng một bản mẫu; dải ngữ cảnh chỉ đọc thay «Folio đích» + «Trang»; bảng «ô phải chạm» TRƯỚC / SAU (v2.5.8.4); đề xuất tách «chỉ FE» / «cần BE» (v2.5.8.7); L4 giữ nguyên, lệch dev ghi mục 3 |

**Đề xuất nâng lên lõi (không chặn; điều phối hỏi dev rồi mới ghi `_pending`):**
1. `g-simple-table`: **dòng con** (`[rowLevel]="(row) => 0 | 1"` thụt + icon ↳) — bảng Folio phải tự dựng thụt bằng lớp màn.
2. `g-simple-table`: **ô hai dòng** (`cellTwoLine`: giá trị + dòng phụ mờ, căn theo cột) — dùng ở Giảm giá / cấu hình, Thuế & phí / «đã gồm», Ngày / người ghi; hiện mỗi màn tự dựng `.fatx__cell2` / `.fatx__num2`.
3. `g-simple-table`: **nút mở dòng dựng sẵn** (`gSimpleExpander` — nút ▸ có `aria-expanded` / `aria-controls` đúng) thay vì mỗi màn tự đặt `g-button` + `detailId`.
4. `ct-field type="money"`: icon lỗi (đỏ) ĐÈ lên hậu tố tiền tệ «đ» (thấy ở ca `adjust` · `over`) — nên đẩy icon vào trong hoặc ẩn hậu tố khi lỗi.

#### v2.5.8 — List chọn đơn + hộp ghi «giảm nhập»: Folio đang chọn là nơi ghi (dev vòng 4, 2026-12-06) — **dev KHÔNG duyệt — thay bằng v2.6**

> **Trạng thái:** ĐỀ XUẤT của `pt-ui` — CHỜ dev xem BẢN MẪU (cùng `features/sample/folio-adjust-preview`, thêm ba khung nhìn `?view=list|post|pay`). Màn thật, BE, spec CHƯA sửa; chưa dev duyệt. Nguồn dữ kiện hiện trạng: mã `features/main/folio/{folio.component,post-service,payment}` (điều phối đã đọc; tôi đọc lại html hai hộp + `folio.component.html`).
> **Mục tiêu số một (dev):** ÍT Ô PHẢI CHỌN / NHẬP NHẤT, thao tác nhanh nhất cho thu ngân. Mọi quyết định dưới đây đo bằng «số ô phải chạm» và «số thao tác tối thiểu» (bảng v2.5.8.4).

#### v2.5.8.1 Quy tắc dev chốt — «Folio đang chọn là nơi ghi» (áp ở MỌI hộp ghi)

| # | Quy tắc | Cách vẽ | Ghi chú nguồn |
|---|---|---|---|
| 1 | Bỏ ô «Folio đích» + «Trang» khỏi FORM của năm hộp ghi (Thêm dịch vụ · Thanh toán / Đặt cọc / Hoàn tiền / Công nợ · Đền bù · Giảm giá toàn đơn · Thanh toán thay khách bỏ đi) | MỘT dải CHỈ ĐỌC ở đầu thân hộp: «Ghi vào: **P.103 · Folio 10** · **Trang 1**» (Folio MAIN: «Sổ quỹ chung · Trang 1»). Part dùng chung `folio-context-strip` (nền `g-note`); rê chuột hiện lý do: «Muốn ghi chỗ khác: đóng hộp rồi chọn Folio / bill khác» | Giá trị VẪN gửi như cũ (`folioReservationRoomId` + `page` do M1 truyền sẵn — API không đổi). Hộp mở từ M1 nên Folio / bill luôn có |
| 2 | «Phòng phát sinh» (`useReservationRoomId`, độc lập với Folio đích — hai trường đều hợp lệ) | Folio phòng ⇒ mặc định CHÍNH phòng đó, hiện CHỮ trong dải + nút chữ «Đổi» (mở ô chọn). Folio MAIN: đơn chỉ có MỘT phòng-đơn đang ở ⇒ tự chọn (chữ + «Đổi», ghi «tự chọn: …»); nhiều phòng mà dịch vụ đòi phòng ⇒ ô chọn BẮT BUỘC cạnh Dịch vụ. Dịch vụ không đòi phòng ⇒ «Cả đơn» (chữ + «Đổi»), không bắt chọn | Đổi dịch vụ ⇒ dải đổi theo ngay (sample: chọn «Đưa đón sân bay» ⇒ «Cả đơn»; chọn lại dịch vụ đòi phòng ⇒ P.103) |
| 3 | Bill «Đã huỷ» không mở hộp ghi (M1 đã khoá) | Không vẽ ca này | — |

Thanh nút hàng B của M1 thêm MỘT huy hiệu «Đang ghi vào: P.103 · Folio 10 · Trang 1» (cùng part, chế độ gọn) — nhất quán với dải của hộp; ba nút Thêm dịch vụ / Thanh toán / Đặt cọc của khung «Màn Folio» bấm được để sang hộp tương ứng trong bản mẫu.

#### v2.5.8.2 List chọn đơn (route `folio`, `kind: list`) — `?view=list`

```
┌ Folio ─────────────────────────────────────────────────────────── [header: tên màn] ┐
│ ⓘ Gõ mã · tên · số phòng · người đặt ở ô Tìm (cột Mã đặt phòng) rồi Enter: chỉ còn một đơn thì mở luôn │
│ (Tất cả 10) [Đang ở 7] [Còn nợ 5]   ⌧ Xoá bộ lọc          ← g-status-chips (nhiều giá trị, HOẶC) │
│ ┌ STT │ Mã đặt phòng      │ Tên đặt phòng │ Người đặt │ Phòng │ Trạng thái │ Dư nợ    │        ┐ │
│ │     │ [Mã·tên·phòng·người đặt ⏷]  ← MỘT ô tìm ở tiêu đề cột (L4)                             │ │
│ │ 1   │ RV-261204-017     │ Khách đoàn A  │ Lê Minh Q │ 103   │ (Đang ở)   │ 1.782.000│[Mở Folio]│ │
│ │ …   │                   │               │           │       │            │ Còn nợ   │         │ │
│ └ 1–8 / 8 đơn                                          Số dòng/trang 10 ▾   1-8/8  ⏮ ‹ › ⏭   ┘ │
```

| # | Quy tắc | Nguồn / ghi chú |
|---|---|---|
| 1 | **Ô tìm: MỘT, ở tiêu đề cột «Mã đặt phòng»** (`findText`), gõ khớp mã · tên đặt phòng · số phòng · người đặt (bỏ dấu, không phân biệt hoa thường). KHÔNG ô tìm riêng ngoài lưới | Luật L4 (ux/kinds/list.md): dev đề nghị «ô tìm nổi bật ngay đầu» ⇒ lệch L4 ⇒ ghi mục 3 (chờ dev duyệt); mặc định theo L4. Màn thật đã có ô này (`#findTpl`, khoá `keyword`) — chỉ mở rộng phạm vi khớp |
| 2 | **Chip lọc nhanh** `g-status-chips` (multi): «Đang ở» + «Còn nợ», sáng sẵn khi mở (HOẶC). «Tất cả» xoá lọc. Số trên chip = số đơn của nhóm, KHÔNG phụ thuộc chip đang chọn nhưng có tính ô tìm | L1-L3; nút «Xoá bộ lọc» chỉ khi đang lọc. [AI-PROPOSED] mặc định «Đang ở + Còn nợ» vì thu ngân mở Folio chủ yếu để thu / ghi cho đơn đang ở hoặc còn nợ; đơn đã trả phòng hết nợ ra bằng «Tất cả» — dev quyết (Q6) |
| 3 | **Cột (8, ≤ 8 theo luật)**: STT · Mã đặt phòng (mono, không «…» — L8) · Tên đặt phòng · Người đặt · Phòng (MỚI) · Trạng thái (pill) · **Dư nợ** (MỚI) · «Mở Folio». «Đối tác · Người tạo · Ngày tạo» ẩn mặc định (chọn cột của lõi) | Dư nợ: số + chữ «Còn nợ» (cam) / «Thừa» (xanh) / «—» khi cân — KHÔNG chỉ màu. Tiêu đề cột có tooltip giải nghĩa |
| 4 | **Mở Folio**: nút «Mở Folio» cuối dòng (đường vào BÀN PHÍM) · nhấp đúp dòng (lõi `rowDblClick` của `g-table-template` ĐÃ CÓ ở màn thật) · **Enter ở ô tìm khi chỉ còn MỘT đơn ⇒ mở luôn** (dòng nổi bật `primary`) | Hàng không nhận phím (xem GAP-1) |
| 5 | Ca: mặc định · đã tìm (một kết quả) · rỗng do lọc («Không có đơn nào khớp bộ lọc» + «Xoá bộ lọc», KHÁC câu «Chưa có đơn đặt phòng nào») · đang nạp lại (giữ dòng cũ, mờ nhẹ + dấu chờ nhỏ ở hàng chip, không khung xương) · lỗi (hộp lỗi + «Thử lại»; chip vẫn hiện) · nhiều đơn + tên dài (cắt «…» có `title`) | `states-lifecycle`; L6 |

**Mở ĐÚNG Folio** (đề xuất, chỉ FE — số dư các Folio đã có trong danh sách Folio của M1): từ List ⇒ Folio có **|số dư| lớn nhất** (khác 0); không Folio nào lệch ⇒ MAIN «Sổ quỹ chung» [AI-PROPOSED — phương án thay thế: luôn MAIN; Q7]. Từ chi tiết đơn của MỘT phòng ⇒ Folio phòng đó (tham số vào). Mở lại CÙNG đơn trong phiên ⇒ nhớ Folio + bill đã chọn (bộ nhớ trong của phiên, không ghi `localStorage`).

#### v2.5.8.3 Hộp «Thêm giao dịch dịch vụ» (`form-dialog` create-only, `dialog-xl` 960 — đúng cỡ hiện tại) — `?view=post`

```
┌ Thêm giao dịch dịch vụ ─────────────────────────────────────────────────── ✕ ┐
│ ⌖ Ghi vào  P.103 · Folio 10 · Trang 1      Phòng phát sinh  P.103  ✎ Đổi      │  ← chỉ đọc
│ ▣ Dịch vụ                                                                      │
│   Gần đây: (Ăn sáng buffet) (Giặt ủi) (Minibar) (Nước suối) (Spa …)  ← khi có │  ← MỘT chạm
│   [Dịch vụ* ▾ ………………………………] [Phòng phát sinh* ▾]  ← ô phòng chỉ khi MAIN nhiều phòng        │
│ ▣ Số tiền                                                                      │
│   [Giá* 625.000 đ]  [Số lượng* 1]                  ← điền sẵn khi chọn dịch vụ │
│   ▸ Thêm: giảm giá · ghi chú            Hiếm dùng   ← thu gọn (tự mở khi sửa giá) │
│ ▣ Tiền của giao dịch sẽ ghi:  Giá│SL│CK│Trước thuế│Phí│Thuế│Tổng  (máy chủ tính)  │
├────────────────────────────────────────────────────────────────────────────────┤
│ ✕ Đóng                                   [Lưu và thêm mới]  [✓ Lưu & đóng]     │
└────────────────────────────────────────────────────────────────────────────────┘
```

| # | Quy tắc | Phạm vi |
|---|---|---|
| 1 | Ô PHẢI chạm = **Dịch vụ** duy nhất (thêm «Phòng phát sinh» khi Folio MAIN nhiều phòng + dịch vụ đòi phòng). Giá = bảng giá, SL = 1 điền sẵn khi chọn dịch vụ (hiện trạng đã vậy) | chỉ FE |
| 2 | «Giảm giá %», «Giảm giá số tiền», «Ghi chú», «Lý do sửa giá» gom vào khối thu gọn «Thêm: giảm giá · ghi chú» (`mat-accordion` outlined `accordion-sm`). TỰ MỞ khi đơn giá khác giá bảng giá (hiện «Lý do sửa giá» — bắt buộc khi sửa giá, luật hiện hành) hoặc đã nhập một ô trong khối. Lỗi ở ô trong khối đóng ⇒ hộp thật PHẢI móc `beforeFocusInvalid` mở khối (form-dialog.md «Validate chuẩn form» mục 4) | chỉ FE |
| 3 | Hàng chip «Gần đây» (5 dịch vụ dùng gần nhất của NGƯỜI DÙNG trong phiên; MỘT chạm = chọn dịch vụ + điền giá / SL). Chưa có lịch sử phiên ⇒ KHÔNG vẽ hàng (không chiếm chỗ). Sau «Lưu và thêm mới» dịch vụ vừa ghi lên đầu hàng | chỉ FE (bộ nhớ phiên). «Hay dùng nhất của khách sạn» khi chưa có lịch sử = ĐỀ XUẤT BE (v2.5.8.7) |
| 4 | «Lưu và thêm mới» GIỮ dịch vụ + phòng (BR-M08-047, hiện có), SL về 1, xoá giảm giá / ghi chú; dải «Đã ghi. Số dư bill hiện tại: …» trên cùng | GIỮ |
| 5 | Tóm tắt tiền: vẽ ĐỦ ba phần ngay (tiêu đề + câu trạng thái + bảng một dòng), chưa có số ⇒ «—» (như khối tóm tắt thật) | GIỮ |
| 6 | Tải hộp: khung xương (`g-skeleton`); tải lỗi: hộp lỗi + «Thử lại» (đúng như hộp thật); hai nút «Lưu» bị khoá (`disabled`) khi đang tải / lỗi tải — không có dữ liệu thì không ghi | GIỮ |
| 7 | «Đổi» (dải «Ghi vào») mở ô chọn phòng ngay trong thân hộp: liệt kê các phòng của đơn, thêm «Cả đơn» khi dịch vụ không đòi phòng; từ lúc bấm «Đổi» ô chọn ở lại cạnh «Dịch vụ» (dải chỉ còn «Ghi vào …»). «Lý do sửa giá» là ô BẮT BUỘC có dấu * khi đơn giá khác giá bảng giá (cùng luật `priceReasonRequired` của hộp thật) | chỉ FE |

#### v2.5.8.4 So sánh «số ô phải chạm» TRƯỚC / SAU (đếm trên mã hiện tại và trên bản mẫu)

| Việc | Chỉ số | TRƯỚC (hiện trạng) | SAU (bản mẫu) |
|---|---|---|---|
| **Thêm dịch vụ** vào Folio phòng, dịch vụ đòi phòng | Ô hiển thị | 9 (Dịch vụ · Phòng phát sinh · Folio đích · Trang · Giá · SL · Giảm giá % · Giảm giá tiền · Ghi chú; + «Lý do sửa giá» khi sửa giá) | **3** (Dịch vụ · Giá · SL) + 1 khối thu gọn + dải chỉ đọc |
| | Ô PHẢI chạm | 2 (Dịch vụ · Phòng phát sinh — không điền sẵn); 4 ô điền sẵn vẫn hiện và sửa được (Folio đích · Trang · Giá · SL) | **1** (Dịch vụ) |
| | Thao tác tối thiểu đến khi ghi xong | **6**: mở ô Dịch vụ, chọn, mở ô Phòng, chọn, Lưu, xác nhận «Bạn có muốn tạo không?» | **4** (mở ô, chọn, Lưu, xác nhận) · **3** khi có chip «Gần đây» (chạm chip, Lưu, xác nhận) · **2** cho dịch vụ lặp (Lưu và thêm mới, xác nhận) |
| Thêm dịch vụ vào Folio MAIN, nhiều phòng | Ô PHẢI chạm | 2 | 2 (Dịch vụ · Phòng) — không tự đoán phòng |
| **Thanh toán trả hết nợ** | Ô hiển thị | 6 (Phương thức · Folio đích · Trang · Số tiền · Mã tham chiếu · Ghi chú) + nút «Tính số dư về 0» | **2** (Phương thức · Số tiền) hoặc **1** khi chỉ một phương thức + 1 khối thu gọn (Mã tham chiếu · Ghi chú) |
| | Ô PHẢI chạm | 2 (Phương thức — trống; Số tiền — trống) | **0** (số tiền điền sẵn = số còn nợ, phương thức = dùng gần nhất; thu ngân chỉ KIỂM số) |
| | Thao tác tối thiểu | **5**: mở ô Phương thức, chọn, «Tính số dư về 0», Lưu, xác nhận | **2** (Lưu, xác nhận) |
| **Đặt cọc** | Thao tác tối thiểu | 5 (như trên, gõ số thay «Tính số dư về 0») | **3** (gõ số, Lưu, xác nhận); phương thức = gần nhất |
| **Hoàn tiền** (đang thừa) | Ô PHẢI chạm | 2 | **0** (điền sẵn = số thừa, trần hoàn = số thừa) |
| **Mở Folio từ List** | Thao tác tối thiểu | tìm đơn (gõ ở cột Mã) + chọn dòng + «Mở Folio» = 3 | **2** (gõ ở ô tìm + Enter khi còn MỘT đơn) hoặc **1** khi đơn nằm ngay trong chip «Đang ở / Còn nợ» (nhấp đúp) |

(Số «thao tác» đếm lượt bấm / gõ có chủ đích; gõ số tiền tính 1. Không tính hộp xác nhận nào ngoài hộp «Bạn có muốn tạo không?» hiện có.)

#### v2.5.8.5 Hộp «Thanh toán · Đặt cọc · Hoàn tiền» (`form-dialog` create-only, `dialog-lg` 720 — đúng cỡ hiện tại) — `?view=pay`

```
┌ Thanh toán ───────────────────────────────────────────────── ✕ ┐
│ ⌖ Ghi vào  P.103 · Folio 10 · Trang 1                          │
│ ▣ Giao dịch                                                    │
│   [Phương thức* Tiền mặt ▾]   [Số tiền* 1.782.000 đ]  ← điền sẵn│
│   Số dư bill hiện tại 1.782.000 · Sau khi ghi 0   [⊘ Tính số dư về 0]← chỉ khi số ≠ điền sẵn│
│   ▸ Thêm: mã tham chiếu · ghi chú                              │
├────────────────────────────────────────────────────────────────┤
│ ✕ Đóng                       [Lưu và thêm mới]  [✓ Lưu & đóng]  │
└────────────────────────────────────────────────────────────────┘
```

| # | Quy tắc | Phạm vi |
|---|---|---|
| 1 | Số tiền ĐIỀN SẴN: Thanh toán = số còn nợ của bill; Hoàn tiền = số đang thừa (trần hoàn = số thừa — lỗi hiện TRÊN ô theo lõi); Đặt cọc = để TRỐNG (khách quyết định). Số dư đã có trong dữ liệu M1 | chỉ FE |
| 2 | Phương thức mặc định = phương thức DÙNG GẦN NHẤT của người dùng trong phiên (chưa có ⇒ đầu danh sách); chỉ có MỘT phương thức ⇒ ô ẩn, hiện chữ «Phương thức: Tiền mặt» | chỉ FE |
| 3 | «Tính số dư về 0» trở thành THỪA khi đã điền sẵn ⇒ chỉ HIỆN khi người dùng sửa số tiền khác số điền sẵn (nút «điền lại»); giữ nguyên chữ và biểu tượng | chỉ FE |
| 4 | «Mã tham chiếu · Ghi chú» vào khối thu gọn. [NEEDS CONFIRMATION: phương thức nào bắt buộc mã tham chiếu — mặc định không bắt buộc; nếu có ⇒ khối tự mở khi chọn phương thức đó và `beforeFocusInvalid` mở khối khi lỗi] | chỉ FE |
| 5 | Dải số dư giữ chữ cũ «Số dư bill hiện tại … · Sau khi ghi …» (phép cộng trừ đơn giản của hộp thật, không phải toán thuế phí). RIÊNG Hoàn tiền (bill đang thừa) hiện số thừa dạng dương, không dấu trừ: «Bill đang thừa 300.000 · Sau khi hoàn 0» (khoá MỚI `folio.pay.creditLine`) | GIỮ (đổi chữ ở ca thừa) |
| 6 | Công nợ đối tác (loại 3) cùng bố cục, không vẽ riêng | — |

#### v2.5.8.6 Hộp Đền bù · Giảm giá toàn đơn · Thanh toán thay khách bỏ đi

Cùng dải ngữ cảnh (`folio-context-strip` — KHÔNG vẽ lại), bỏ «Folio đích» + «Trang». Đền bù / Giảm giá có «Phòng phát sinh» theo quy tắc 2 (chữ + «Đổi»). Dịch vụ mặc định là dịch vụ DUY NHẤT khi danh sách chỉ có một (ô chọn ẩn, hiện chữ). Không vẽ riêng trong bản mẫu (cùng thành phần với hai hộp đã vẽ).

#### v2.5.8.7 Phân loại: chỉ FE hay cần BE

| Đề xuất | Loại |
|---|---|
| Dải ngữ cảnh chỉ đọc; bỏ ô Folio đích / Trang; Phòng phát sinh mặc định theo ngữ cảnh | **Chỉ FE** (API không đổi) |
| Số tiền điền sẵn; phương thức gần nhất theo phiên; ẩn ô khi một phương thức; nút điền lại; khối thu gọn; chip «Gần đây» theo phiên | **Chỉ FE** |
| Mở đúng Folio (số dư lệch nhất; nhớ theo phiên) | **Chỉ FE** (dùng số dư đã có trong `SearchFolios`) |
| List: cột **Dư nợ** (Σ số dư các Folio của đơn; đã có hàm gộp ở view Folio cho Reservation), cột **Phòng** (chuỗi số phòng) | **CẦN BE** (trường DTO danh sách mới) |
| List: chip «Đang ở» / «Còn nợ» = tham số lọc `status` nhiều giá trị (1 = đang ở, 2 = còn nợ; HOẶC) + `Count` cho chip | **CẦN BE** |
| List: ô tìm khớp thêm **số phòng** và **người đặt** (nếu `keyword` hiện chưa khớp) | **CẦN BE** (chưa kiểm — NOT VERIFIED) |
| Chip «hay dùng nhất của khách sạn» khi chưa có lịch sử phiên | **ĐỀ XUẤT BE** (không bắt buộc; mặc định KHÔNG làm) |

#### v2.5.8.8 Lệch luật lõi · GAP · điểm cần dev quyết

- **Lệch luật lõi (mục 3, chờ dev duyệt):** yêu cầu «ô tìm nổi bật ngay đầu» của dev chạm luật **L4** (CẤM ô tìm từ khoá riêng ngoài lưới) ⇒ bản mẫu GIỮ L4 (MỘT ô tìm ở tiêu đề cột Mã đặt phòng). Nếu dev vẫn muốn ô riêng ⇒ phải duyệt lệch L4 (dòng trong mục 3).
- **GAP-1** Phím trên dòng: `g-table-template` có `(rowDblClick)` nhưng hàng KHÔNG nhận phím (`g-simple-table` ghi rõ «hàng không nhận phím — phải đặt một nút thật»); đã tìm `rowDblClick` / `keydown` ở `g-table-template.component.{ts,html}` ⇒ không có Enter trên dòng. Cách gần nhất trong lõi: nút «Mở Folio» trong ô + Enter ở ô tìm khi còn một đơn (hypothesis).
- **GAP-2** «Enter = Ghi» ở hộp ghi: `g-dialog-footer` không có xử lý Enter và form không có `ngSubmit` (đã đọc `dialog-footer.component.html`). Cách gần nhất: Tab tới «Lưu & đóng»; không tự viết (hypothesis).
- **GAP-3** Lõi không có «dải ngữ cảnh chỉ đọc» (nhiều nhóm chữ trên một dòng + nút chữ ở cuối nhóm): dùng `g-note` + lớp xếp hàng của part (`.fcs__body`).
- **Không tự đặt con trỏ khi mở hộp** (UL31 `tu-focus-khi-mo`): bản vẽ KHÔNG dựa vào autofocus; thu ngân chạm ô đầu rồi làm tiếp.
- **Q6** Chip mặc định «Đang ở + Còn nợ» (mặc định) hay «Tất cả»?
- **Q7** Mở Folio từ List: Folio có số dư lệch nhất, không có ⇒ MAIN (mặc định) hay luôn MAIN?
- **Q8** «Mã tham chiếu» có bắt buộc với phương thức nào không (mặc định: không; khối thu gọn)?
- **Q9** Cột List: thêm «Phòng» + «Dư nợ», ẩn «Đối tác · Người tạo · Ngày tạo» mặc định (mặc định) hay giữ 8 cột cũ + thêm hai cột (vượt luật «≤ 8»)?
- **Q10** Hàng chip «Gần đây» chỉ theo phiên (mặc định) hay thêm «hay dùng nhất của khách sạn» (cần BE)?

#### v2.5.8.9 Bản mẫu vòng 4 — cùng `features/sample/folio-adjust-preview` (CHỈ FE, dữ liệu giả, route chỉ dev) — **dev KHÔNG duyệt, đã vẽ lại ở v2.6**

- **Link dev mở:** `https://localhost:4900/manage/QUAN_TRI-2038/sample/folio-adjust-preview?view=list&state=default` (thanh chọn: List · Màn Folio · Thêm dịch vụ · Thanh toán · Điều chỉnh · Chi tiết).
- **Ca:** `list`: `default` · `search` · `empty` · `loading` · `error` · `long` — `post`: `room` · `main-one` · `main-many` · `whole` · `more-open` · `recent` · `error` · `loading` — `pay`: `owe` · `credit` · `deposit` · `one-method` · `error`.
- **Parts thuần mới (Input / Output):** `parts/folio-context-strip.component.*` (dùng chung mọi hộp ghi + huy hiệu hàng B của M1) → `features/main/folio/shared/` · `parts/folio-post-body.component.*` → `post-service/parts/` · `parts/folio-pay-body.component.*` → `payment/parts/` · `parts/folio-order-list.component.*` → `features/main/folio/` (chuyển sang `g-table-template [host]` khi nối dữ liệu thật) · `parts/folio-write.model.ts`. Dữ liệu giả: `folio-write.sample-data.ts`. Sửa MỘT dòng import `../../../main/folio/folio.util` → `../../folio.util` (hoặc `../folio.util`) ở mỗi part.
- **i18n:** khoá MỚI thêm (không đổi tên / xoá) vào `features/main/folio/i18n/{vi,en}.json`: `folio.ctx.*` · `folio.post.recent.*` · `folio.post.more.*` · `folio.post.saveNew` · `folio.pay.*` (gồm `creditLine`) · `folio.orderList.*` · `folio.adjustPreview.sample.{view,state,hint}.{list,post,pay}` (khoá `sample.*` xoá khi chốt). Thay chữ khoá `sample.note` (khoá của chính bản mẫu).
- **Ghi chú bản mẫu:** List dùng `g-simple-table` + `g-status-chips` để vẽ đúng bố cục trong khung FE-only; màn thật dùng `g-table-template [host]` (lõi tự vẽ hàng chip + «Bộ lọc nâng cao»).
- **Kiểm:** `ngc --noEmit` 0 lỗi · `fe-layout-lint` trên `features/sample` PASS (66 tệp) · `check-architecture` · `check-module-parity` · `check-ui-rules` · `check-doc-v3` · `check-i18n` (đã `npm run i18n:build`) đều xanh · KHÔNG chạy `ng build` / dev server. Sample vẫn FE-only (không endpoint, DTO, SQL, spec, quyền).

**Kết quả ui-snap vòng 4** (chụp TUẦN TỰ, 1366 + 1920, tài khoản thật, `--out` tuyệt đối; thư mục `hms-pms/.local/ui-snap/folio-sample-<khung nhìn>-<ca>/`, KHÔNG vào git; tên tệp `manage-quan-tri-2038-sample-folio-adjust-preview-view-<list|post|folio>-<1366|1920>.jpg`, riêng `pay`: `…-view-pay-st-<1366|1920>.jpg`). Đã mở bằng Read ảnh 1366 của cả 20 ca dưới đây (ảnh cuối của mỗi ca, sau các sửa ở mục «Đã sửa sau khi nhìn ảnh»), và ảnh 1920 của `list · default`, `post · main-many`; các ảnh 1920 còn lại chỉ có số đo của `report.json` (chưa mở bằng mắt). Dòng tóm tắt: `ui-snap: mã 0 · 0 vấn đề · hms-pms/.local/ui-snap/folio-sample-{list,post,pay,folio}-<ca>/`.

| Khung nhìn · ca | Mã thoát | Lỗi console | Cảnh báo console | Mạng lỗi | Chữ cắt có chú thích 1366 / 1920 | Chữ cắt KHÔNG chú thích | Cuộn ngang | Chồng lấn | Cao ảnh 1366 (px) |
|---|---|---|---|---|---|---|---|---|---|
| List · default | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 984 |
| List · search | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| List · empty | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| List · loading | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 965 |
| List · error | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| List · long | 0 | 0 | 0 | 0 | 7 / 4 | 0 | không | 0 | 1065 |
| Hộp Thêm dịch vụ · room | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1028 |
| Hộp Thêm dịch vụ · main-one | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1009 |
| Hộp Thêm dịch vụ · main-many | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1001 |
| Hộp Thêm dịch vụ · whole | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1009 |
| Hộp Thêm dịch vụ · more-open | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1229 |
| Hộp Thêm dịch vụ · recent | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 1063 |
| Hộp Thêm dịch vụ · error | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Thêm dịch vụ · loading | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Thanh toán · owe | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Thanh toán · credit | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Thanh toán · deposit | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Thanh toán · one-method | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Hộp Thanh toán · error | 0 | 0 | 0 | 0 | 0 / 0 | 0 | không | 0 | 866 |
| Màn Folio · chain | 0 | 0 | 0 | 0 | 1 / 1 | 0 | không | 0 | 1051 |

Ghi chú: «Chữ cắt có chú thích» = chữ «…» có tooltip (thiết kế ô dài của lõi, tính bình thường; ca `list · long` cố ý có tên dài); «KHÔNG chú thích» = vấn đề thật, 0 ở mọi ca. Ca `folio · chain` chụp lại để xem chip «Đang ghi vào» ở hàng B (1 chữ cắt có chú thích là tên dịch vụ «Spa — massage đá nóng 90 phút», như v2.5.7).

**Đã sửa sau khi nhìn ảnh (vòng 4):** (1) dải «Ghi vào» xếp THÀNH MỘT HÀNG (lõi chưa có lớp «các nhóm chữ một hàng» ⇒ `.fcs__body` 5 dòng scss token) và đặt trong thân hộp để có lề với tiêu đề khối; (2) ô «Phương thức» của hộp Thanh toán bị gắn nhãn «Dịch vụ» (tên ô của DTO) ⇒ ghi đè `label`; (3) tiêu đề khối thu gọn của hộp Thanh toán bị xuống dòng vì có mô tả ⇒ bỏ mô tả; (4) `list`: ô tìm không hiện chữ đã gõ (khoá cột sai) ⇒ `bookingReference`; cảnh báo console của `g-simple-table` («fill» cần `width`) ⇒ cột Tên đặt phòng `width: 120px` + `fill`, chụp lại ⇒ 0 cảnh báo; (5) bảng tóm tắt tiền hiện «Không có dữ liệu» khi chưa chọn dịch vụ ⇒ một dòng «—»; (6) «Lý do sửa giá» chưa có dấu * dù bắt buộc ⇒ thêm validator điều kiện như hộp thật; (7) hai nút «Lưu» bị khoá khi hộp đang tải / lỗi tải; (8) hộp Hoàn tiền hiện «-300.000» ⇒ «Bill đang thừa 300.000 · Sau khi hoàn 0»; (9) «Phương thức:Tiền mặt» thiếu khoảng trắng ⇒ `g-cluster`; (10) ca `list · long` có 14 dòng mà phân trang 10 ⇒ đúng một trang 10 dòng / tổng 126; (11) pill trạng thái của List thiếu biểu tượng (UL25) ⇒ thêm biểu tượng theo trạng thái; (12) ô «Đổi» ở Folio phòng không có phòng nào để chọn ⇒ cấp danh sách phòng của đơn cho ca `room` · `whole` · `more-open` · `recent`.

**Lần chụp lỗi / trễ (không phải lỗi bản mẫu):** (a) `pay · credit` và `pay · one-method` có một lượt mã 2 «ứng dụng chưa dựng xong sau 120 giây» vì dev-server đang biên dịch lại sau khi tôi sửa tệp; chụp lại mã 0 (mã 3 — đăng nhập lỗi — KHÔNG xảy ra, không cần chạy lại đăng nhập). (b) `post · loading` lượt đầu chụp trúng màn chờ khởi động (cùng lý do), chụp lại đúng khung xương. (c) Hai ảnh của v2.5.7 (`detail · net` 1366 và `detail · adjusted` 1920) vẫn dính lớp lỗi dev-server của sample khác; chụp lại gặp mã 3 nên DỪNG, không chạy lại (tránh khoá tài khoản) — còn nợ.



### v2.6 — VẼ LẠI vòng 5 (2026-12-06): bản mẫu = bản sao KIẾN TRÚC của màn thật, chỉ đổi ở 4 điểm đã chốt; SRS trước, màn thật sau

> **Trạng thái:** ĐỀ XUẤT của `pt-ui`, CHỜ dev xem BẢN MẪU `features/sample/folio-adjust-preview` (CÙNG thư mục, VẼ LẠI vòng 5). **v2.5.8 (+ v2.5.8.9) = «dev không duyệt — thay bằng v2.6»**; v2.5.1–v2.5.7 giữ làm lịch sử. Màn thật, BE, spec CHƯA sửa; chưa có dev duyệt. Chỉ khi dev xem bản mẫu xong và chốt thì `/vibe` mới sửa màn thật.
> **Vì sao vòng 4 không được duyệt (dev, nguyên văn):** «Folio theo cả đơn kiến trúc gần như hiện tại chạy thật trong module» · «Vẽ lại đi, chỉ 1 số form nhập còn sử dụng được, chứ list, detail của bạn đang sai hoàn toàn» · «Sáng tác UI nhưng cũng phải theo thiết kế SRS ban đầu, không phải cứ nghĩ ra là được». Chẩn đoán: vòng 4 tự dựng khung giả (List giả, «Màn Folio» là bảng giả, Chi tiết / Điều chỉnh là khối tự nghĩ) thay vì sao chép màn thật.
> **Việc làm lại (đúng thứ tự dev đặt):** (a) List chọn đơn · (b) CẢ Màn Folio M1 · (c) hộp Chi tiết giao dịch · (d) hộp Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) — vẽ TỪ ĐẦU bằng ĐÚNG khối / lớp lõi / cột / tiêu đề / nút của màn thật (sao chép mã html + styles của `features/main/folio`, chỉ thay dữ liệu bằng dữ liệu giả); hộp Thêm dịch vụ + hộp Thanh toán giữ nền vòng 4 và nay MỞ NHƯ HỘP THẬT phủ lên M1 mờ.

#### v2.6.1 Hai nền bắt buộc và bốn điểm đổi duy nhất

| Ưu tiên | Nền | Đọc ở đâu | Cách dùng |
|---|---|---|---|
| 1 | Thiết kế SRS MOD-08 đã duyệt (mặc định A-81 dev duyệt 2026-11-21) | `_contracts/_architecture/features/F-08-01 … F-08-03` (mục «Màn và luồng», `UI-08-01-n`, `R-08-0x-n`), `ui-debt.md`, decisions #51 · #52 · #53 | Mỗi phần tử có dòng ở bảng v2.6.2. SRS nói gì thì vẽ đúng thế; chỗ SRS im lặng ghi «SRS-im-lặng» |
| 2 | Màn thật đang chạy | `FE/src/app/features/main/folio/**` + ảnh `hms-pms/.local/ui-snap/folio-v2-r4-*` | Lấy làm khung KIẾN TRÚC (thứ tự khối, lớp lõi `.fo-*`, cột, tiêu đề, nút). Khác SRS mà có duyệt (#51 / A-81) ⇒ «LỆCH-có-duyệt», vẽ theo màn thật |

| Điểm đổi | Nội dung | Tình trạng |
|---|---|---|
| Đ1 | «Folio đang chọn = nơi ghi»: thẻ Folio đang chọn nổi bật (đã có ở màn thật) + MỘT huy hiệu «Đang ghi vào: P.103 · Folio 10 · Trang 1» ở hàng B (nút ghi); bấm thẻ khác ⇒ nơi ghi đổi; bill «Đã huỷ» khoá các nút ghi (đã có ở màn thật, #51 D-R4b) | dev chốt (vòng 4); huy hiệu = «mới, chờ dev duyệt» |
| Đ2 | Hộp nhập: dải CHỈ ĐỌC «Ghi vào …» thay ô «Folio đích» + «Trang» (điền sẵn); mọi ô SRS khác giữ; bảng số tiền chỉ hiện khi đã chọn dịch vụ; Giá + SL (+ Thành tiền) một hàng; cỡ hộp nhỏ nhất đủ chỗ (`dialog-xl` Thêm dịch vụ vì còn bảng sản phẩm; `dialog-lg` Thanh toán) | dev chốt; SRS ghi Folio đích / Trang là ô (F-08-02 M1) ⇒ «LỆCH-có-duyệt» theo lời dev vòng 4 |
| Đ3 | List: thêm cột «Dư nợ» (+ «Phòng»), nêu cột bị bỏ ở 1366, Enter / nhấp đúp mở Folio, chip mặc định «Đang ở + Còn nợ» chỉ khi không méo bố cục | «mới, chờ dev duyệt» (SRS im lặng về List — D11) |
| Đ4 | Cấu hình giảm giá (% / số tiền) → chia giảm → «Số cuối» (mặc định Q1–Q5 của decisions #53 «chờ dev duyệt») CHỈ hiện khi giao dịch / đơn có điều chỉnh, đặt TRONG nhóm «Tiền» của M2 (SRS), không có khối riêng «Cách tính» | «mới, chờ dev duyệt» |

#### v2.6.2 Bám SRS — bảng «Thiết kế SRS ↔ Bản mẫu ↔ Màn thật» (từng phần tử)

Quy ước cột «KQ»: **KHỚP** = SRS = màn thật = bản mẫu · **LỆCH-có-duyệt (số quyết định)** = màn thật khác SRS nhưng đã có duyệt, bản mẫu vẽ theo màn thật · **LỆCH-chưa-duyệt (CHỜ DEV)** = khác SRS hoặc khác màn thật, chưa ai duyệt, nằm ở v2.6.3 / v2.6.4 · **SRS-im-lặng** = SRS không nói, bản mẫu theo màn thật (hoặc đề xuất ở v2.6.4). Nguồn: `F-08-01` = `_contracts/_architecture/features/F-08-01-folio-va-so-giao-dich-cua-don.md` (M1 dòng 160–162, M2 dòng 163, `UI-08-01-n` dòng 190–199); `F-08-02` dòng 209–213; `F-08-03` dòng 173–177.

| # | Phần tử | SRS nói (nguồn) | Màn thật là | Bản mẫu vẽ | KQ |
|---|---|---|---|---|---|
| **LIST — route `folio` «Chọn đơn»** | | | | | |
| L1 | Có màn List không | SRS không có màn riêng: M1 mở từ tab Giao dịch của hộp đơn / danh sách đơn F-06-01 / sơ đồ phòng (`F-08-01` dòng 36; D11 «không có màn xem riêng») | Có route `folio` (mục menu SSO «Folio») | Bản sao màn thật | SRS-im-lặng |
| L2 | Khối và thứ tự | — | `g-header` (Cấu hình Folio + ⋮) → `g-note` thông tin → `g-table-template` (+ ô lọc ở tiêu đề cột «Mã đặt phòng», L4) → `g-table-footer` + `mat-paginator` | Giống từng khối (`folio.component.html` ↔ `folio-list-screen.component.html`) | SRS-im-lặng |
| L3 | Cột | — | STT · Mã đặt phòng 150 · Tên đặt phòng 190 · Người đặt 190 · Đối tác 190 · Trạng thái 150 · Người tạo 170 · Ngày tạo 170 · hành động | Thêm «Phòng» 100 + «Dư nợ» 130 (Đ3); ẩn mặc định Đối tác · Người tạo · Ngày tạo ở 1366 (bật lại ở «Cấu hình cột»); bề rộng các cột còn lại giữ nguyên | SRS-im-lặng |
| L4 | Mở Folio | — | Nút «Mở Folio» cuối dòng + nhấp đúp (`rowDblClick`) | Giữ; thêm Enter ở ô lọc khi còn MỘT đơn (đề xuất, GAP: lõi chưa có `(rowEnter)`) | SRS-im-lặng |
| L5 | Chip lọc nhanh | — | Có «Tất cả n» (không chip lọc riêng) | Thêm «Đang ở» · «Còn nợ» (L1–L3 của `kinds/list.md`, đề xuất) | SRS-im-lặng |
| **M1 — Màn Folio (hộp toàn màn hình)** | | | | | |
| M1.1 | Hình thức | `detail-dialog` kiểu TRANG, `dialog-fullscreen`, không footer (`UI-08-01-1`, A-81) | Đúng thế | Đúng thế (MatDialog `dialog-fullscreen`) | KHỚP |
| M1.2 | Tiêu đề | «Folio · [BookingReference] · [BookingName]» (`F-08-01` M1) | Đúng thế | Đúng thế | KHỚP |
| M1.3 | Dòng phụ + cảnh báo ngày HT trễ | Dòng phụ «Khách sạn · Người đặt · Nhận sớm → Trả muộn nhất»; ngày HT trễ = `g-note` dưới thẻ chính (R-08-01-16) | Bỏ dòng phụ; «Ngày HT … · trễ n ngày» + «Tự chuyển ghi sang sổ quỹ chung» là HUY HIỆU cạnh tiêu đề (v2.3 #1) | Giống màn thật | LỆCH-có-duyệt (#51) |
| M1.4 | Nút đầu hộp | Làm mới · ⋮ (Hành động) · đóng ×; «In phiếu» ở thanh ghi (UI-08-01-5) | Làm mới · In phiếu (viền) · ⋮ · × | Giống màn thật | LỆCH-có-duyệt (#51) |
| M1.5 | Dải tóm tắt | `g-stat-tiles` 7 thẻ: Dư nợ · Thanh toán · Dịch vụ · Tiền phòng · Phí huỷ · Đền bù · Giảm giá toàn đơn; «Σ theo loại dịch vụ» thu gọn dưới dải | `.g-band-items` 7 ô bằng nhau: Người đặt · Tiền phòng · Dịch vụ (+ «Σ theo loại dịch vụ» popover) · Phí huỷ · Đền bù · Đã thanh toán (+ công nợ đối tác) · Dư nợ của đơn; «Giảm giá toàn đơn» dời xuống chân bảng | Giống màn thật | LỆCH-có-duyệt (#51) |
| M1.6 | Màu dư nợ | > 0 đỏ · < 0 cam · = 0 xanh (R-08-01-12) | `balanceTone` đúng thế | Đúng thế | KHỚP |
| M1.7 | Khung hai cột | Cột trái hẹp cố định, cột phải rộng; < 960 px xếp dọc (`UI-08-01-1`) | `.g-split` trái 320 px | Giống | KHỚP |
| M1.8 | Cột trái: ô tìm + chọn trạng thái | Ô «Tìm theo Folio, phòng» ≤ 50 ký tự · ô chọn «Trạng thái phòng» | Hai ô cùng một hàng (`size=sm`) | Giống | KHỚP |
| M1.9 | Cột trái: công tắc dư nợ | Ba công tắc (Dư nợ = 0 · < 0 · > 0) mỗi công tắc kèm số Folio | `g-status-chips` CHỌN MỘT, ẩn chip 0, quá 3 chip gom «+N» (v2.3 #3) | Giống | LỆCH-có-duyệt (#51) |
| M1.10 | Cột trái: thẻ Folio | MAIN đứng đầu; biểu tượng trạng thái, «Folio [mã]», mã phòng, DN tô màu; thẻ chọn nổi bật; phân trang 10 thẻ; kích đúp thẻ phòng-đơn Check-in / nút CHECKOUT nhỏ mở Check-out (F-06-07) (`F-08-01` dòng 158) | Thẻ `g-card--pick` xếp dọc (tên phòng + trạng thái + DN; dòng 2 mã Folio + «Còn nợ / Đã cân / Thừa»); phân trang khi > 10; CHƯA có kích đúp / nút CHECKOUT | **Phương án chính: TAB DỌC liền khối với panel** (`g-tabs vertical`, nhãn 2 dòng «P.103 · Folio 10» / chip trạng thái phòng + chip dư nợ; MAIN đứng đầu; tab chọn cùng nền panel) — dev đề xuất bằng hình phác 2026-12-06 «Có làm dạng tab như này được không, thì nó sẽ rõ ràng hơn». Phương án so sánh: dãy thẻ rời như màn thật (`?layout=cards`). Giữ đủ phần SRS: tìm · trạng thái phòng · chip dư nợ có số · phân trang 10. Kích đúp / CHECKOUT chưa vẽ (C6) | LỆCH-có-duyệt (dev đề xuất 2026-12-06; dev chọn tabs hoặc cards — mục v2.6.12) |
| M1.11 | Hàng A: tên Folio + bill | Hàng chip «Trang» «TRANG 1 (DN …)», «CHƯA TẠO», «HỦY»; nút «Thông tin khách» ở MỖI chip | Tên Folio + dãy nút bill viên CHỌN MỘT («Trang 1 · 1.830.000», «Trang mới», «Đã huỷ») + MỘT nút «Thông tin khách» + «Điều kiện huỷ / trả phòng» (popover) | Giống | LỆCH-có-duyệt (#51) |
| M1.12 | Hàng B: thanh nút ghi | Hai nhóm «Ghi dịch vụ» (Thêm dịch vụ chính · theo số phòng · đền bù · giảm giá toàn đơn · Tiền phòng hệ thống ▾) và «Thu chi» (Thanh toán · Đặt cọc · Hoàn tiền · Công nợ · Thanh toán các bill) + Hành động ▾ · In phiếu · Điều chỉnh sau Check-out (`UI-08-01-5`) | MỘT nút tô đặc «Thêm dịch vụ» · Thanh toán · Đặt cọc · «Thu chi khác ▾» · «Ghi khác ▾»; mục thiếu quyền ẨN, mục khoá giữ lý do ở tooltip (v2.3 #6) | Giống + huy hiệu «Đang ghi vào …» (Đ1); mục menu chưa có hộp bản mẫu = mờ + tooltip «chưa vẽ ở bản mẫu» | LỆCH-có-duyệt (#51) · huy hiệu = mới, chờ dev duyệt |
| M1.13 | Hàng C: lọc bảng | Phòng phát sinh · Dịch vụ · Từ ngày · Đến ngày · «Xoá lọc» | 4 ô bên trái + «Xoá lọc» khi có lọc (`.fo-toolbar`, #51 D-R2b lệch U19) | Giống | KHỚP (lệch U19 có duyệt #51) |
| M1.14 | Hàng C khi chọn dòng | `Hành động ▾` ở thanh ghi gom thao tác cần chọn dòng (`UI-08-01-5`) | Dải chọn `.fo-selbar` (n dòng đã chọn + nút theo trạng thái dòng + «Bỏ chọn») thay hàng lọc, CÙNG chỗ, CÙNG cao | Giống; «Điều chỉnh» mở hộp Điều chỉnh bản mẫu | LỆCH-có-duyệt (#51) |
| M1.15 | Bảng giao dịch | `child-grid` PHẲNG theo `searchPaged` (`UI-08-01-4`, A-81); cột chọn · STT · Dịch vụ (+ nhãn «Điều chỉnh», «Thay thế …») · Phòng · SL · Giá · Thuế · CK · Phí · Tổng · Ngày HT · Người tạo · Ghi chú · tác vụ; ≤ 8 cột hiện | `g-simple-table` dính đầu / chân: chọn · Ngày HT · Dịch vụ (ghi chú dòng 2, nhãn «Điều chỉnh») · Phòng · SL · Đơn giá · Giảm giá · Thuế & phí · Tổng · Người ghi · mắt | Giống màn thật (cột + nhãn + chân «Cộng n dòng») | LỆCH-có-duyệt (#51; ui-design §3 «M1 bảng 8 cột») |
| M1.16 | Màu số tiền dòng | «Số tiền âm màu đỏ, dương màu xanh» (`F-08-01` dòng 160) | Âm = xanh (khoản thanh toán), dương = đen | Giống màn thật | LỆCH-chưa-duyệt (CHỜ DEV) — mâu thuẫn C2 ở v2.6.3 |
| M1.17 | Dòng ở trang 100 / dòng đã huỷ | Dòng trang 100 xám, khoá hộp chọn | `rowTone` + `canPick` | Ca «Bill đã huỷ» | KHỚP |
| M1.18 | Chân E | «Đã chọn 3 / tối đa 200», chọn cả trang, giảm giá toàn đơn của bill, phân trang 50 dòng | `.fo-foot` đủ thế | Giống | KHỚP |
| M1.19 | Trạng thái nạp / rỗng / lỗi | `g-skeleton`; rỗng «Folio này chưa có giao dịch» + «Thêm dịch vụ»; rỗng do lọc «Xoá lọc»; `g-error-state` + «Thử lại» | Đúng thế (LoadGate 250 / 300 ms) | Ca `loading`, `empty`, `error`, `cancelled` | KHỚP |
| M1.20 | Cờ đọc | Đơn Check-out / Cancel / NoShow hoặc Folio đóng sổ ⇒ nút ghi khoá, lý do ở tooltip; «In phiếu», «Xem chi tiết» luôn mở | `writeAction` + `postState` | Ca `cancelled` khoá nút ghi, mắt còn mở | KHỚP |
| M1.21 | Đường dẫn tầng ở đầu panel | SRS im lặng (chỉ nêu tiêu đề hộp «Folio · [BookingReference] · [BookingName]»; dev 2026-12-06: «tôi lo dữ liệu các trang lồng nhau nhiều, sợ khách hàng không nhìn được») | Tên Folio ở hàng A; bill là dãy nút bên cạnh; không có đường dẫn | Tiêu đề panel = «P.103 › Folio 10 › Trang 1» (chữ phụ cho đoạn cha, nhấn đoạn bill đang xem) + chip trạng thái phòng; dải «Ghi vào» của hộp ghi và tiêu đề hộp Chi tiết cùng định dạng (v2.6.13) | SRS-im-lặng (đề xuất — v2.6.4 E9) |
| M1.22 | T2 «Trang»: hàng tab kiểu folder liền khung thân; thu gọn khi Folio chỉ có MỘT bill | Hàng chip «Trang» «TRANG 1 (DN …)», «CHƯA TẠO», «HỦY»; «Thông tin khách» ở mỗi chip (`F-08-01` dòng 159) | Dãy nút bill viên CHỌN MỘT + «Trang mới» + «Đã huỷ» (#51) | Từ 2 trang hoặc có giao dịch HỦY: `g-tabs variant="folder"` liền với khung thân (hàng ghi · lọc · bảng · chân); MỘT bill và không HỦY có giao dịch: KHÔNG vẽ hàng tab, «Trang 1» nằm trong đường dẫn + nút «+ Trang mới»; công tắc «Hàng Trang: Chỉ khi cần / Luôn hiện» ở thanh dev (`?pages=`) | LỆCH-chưa-duyệt (CHỜ DEV) — [AI-PROPOSED] v2.6.13 |
| M1.23 | T4: dòng điều chỉnh dưới giao dịch gốc | `child-grid` PHẲNG theo `searchPaged` (`UI-08-01-4`); nhãn «Điều chỉnh»; `ReferentId` trỏ về giao dịch gốc (`F-08-02` M2) | Dòng điều chỉnh nằm theo thứ tự ngày, có ↳ + nhãn + nền info nhạt | Dòng điều chỉnh xếp NGAY DƯỚI gốc, thụt MỘT cấp + vạch nối + ↳ + nhãn «Điều chỉnh» (không lặp tên dịch vụ); điều chỉnh của điều chỉnh vẫn xếp phẳng dưới gốc đầu tiên; gốc có > 3 điều chỉnh: hiện 3 + «+n dòng điều chỉnh» (gấp / mở) | LỆCH-chưa-duyệt (CHỜ DEV) — [AI-PROPOSED]; cần BE xếp «gốc rồi điều chỉnh» khi phân trang (v2.6.9) |
| **M2 — Hộp «Chi tiết giao dịch»** | | | | | |
| M2.1 | Hình thức | `detail-dialog` `dialog-xl` chỉ đọc, footer chỉ «Đóng» (`UI-08-01-7`) | Đúng thế | Đúng thế | KHỚP |
| M2.2 | Đầu hộp | «Giao dịch [Id] · [ServiceName]» + pill `Nature` / `PaymentKind` + nhãn trang (HỦY nếu trang 100) | Chỉ tiêu đề (không pill) | Tiêu đề + nhãn trang (vẽ theo SRS); pill `Nature` / `PaymentKind` CHƯA vẽ vì SRS không nêu bảng nhãn [NEEDS CONFIRMATION: nhãn của `Nature` / `PaymentKind`] | LỆCH-chưa-duyệt (CHỜ DEV) — C3 |
| M2.3 | Khung thân | `ct-info` kiểu bảng có khung, hai cột, gom nhóm Phát sinh · Tiền · Liên kết | Đúng thế (`ct-info` table bordered, 2 cột, nhãn 160 px) | Đúng thế | KHỚP |
| M2.4 | Nhóm «Phát sinh» | Phòng phát sinh · Folio · Trang · Ngày hệ thống · Ca · Người tạo · Thời điểm ghi | Thêm «Mã» + «Dịch vụ» ở đầu (9 dòng) | Giống màn thật (9 dòng) | KHỚP |
| M2.5 | Nhóm «Tiền» | Số lượng · Giá · Chiết khấu % · Chiết khấu tiền · Tổng chiết khấu · Tổng trước thuế phí · Phí phục vụ · Thuế · Tổng · giá đã gồm thuế phí hay chưa (10 dòng) | 7 dòng: SL · Giá · CK · Trước thuế phí · Phí · Thuế · Tổng — THIẾU CK %, CK tiền, «đã gồm thuế phí» | Vẽ ĐỦ 10 dòng theo SRS; khi giao dịch có điều chỉnh thêm «Điều chỉnh đã ghi» + «Số cuối» (Đ4, chờ dev duyệt) | LỆCH-chưa-duyệt (CHỜ DEV) — C3 |
| M2.6 | Nhóm «Liên kết» | `ReferentType` + giao dịch đối ứng có đường dẫn mở M2 kia · `PostMode` · `HasRealCash` · `PaymentRef` · `ChargedToTime` · ghi chú | 5 dòng + nhóm «Giao dịch liên kết» có nút mở giao dịch kia; THIẾU `ChargedToTime` (DTO chi tiết chưa có) | Giống màn thật | LỆCH-chưa-duyệt (CHỜ DEV) — thiếu ở màn thật, ghi v2.6.5 |
| M2.7 | Bảng sản phẩm | Bảng con `TransactionItem` (Sản phẩm · Kho · SL · Giá · Thành tiền) khi dịch vụ theo sản phẩm | Đúng thế | Đúng thế (ca «Dịch vụ theo sản phẩm» nằm trong ca `pct`) | KHỚP |
| M2.8 | Footer | Chỉ nút «Đóng» | Đúng thế | Đúng thế | KHỚP |
| M2.9 | Hộp Chi tiết: tiêu đề có đường dẫn + mở giao dịch đối ứng KHÔNG chồng hộp | «Giao dịch đối ứng có đường dẫn mở M2 kia» (`F-08-01` dòng 163) — SRS không nói mở chồng hay thay | Nút «Mở giao dịch …» thay nội dung trong cùng hộp (không nút lùi) | Tiêu đề «Giao dịch #3101 trong P.103 › Folio 10 › Trang 1»; mở giao dịch liên kết thay nội dung TRONG cùng hộp + nút «‹ Quay lại giao dịch #…» (không mở hộp thứ hai) | SRS-im-lặng (đề xuất — v2.6.4 E10) |
| **ĐIỀU CHỈNH MỘT PHẦN (F-08-02 M2)** | | | | | |
| A1 | Hình thức | `form-dialog` `dialog-lg`, nút «Điều chỉnh» (chính) + «Đóng», không «Lưu & thêm mới» | Đúng thế | Đúng thế | KHỚP |
| A2 | Đầu thân | Bảng chỉ đọc giao dịch gốc đã chọn: Dịch vụ · SL còn lại · Tổng còn lại · Folio · Trang (5 cột) | Bảng «Giao dịch gốc» 4 cột: Dịch vụ · SL · Tổng · Trang — THIẾU cột Folio, nhãn không ghi «còn lại» | Vẽ đủ 5 cột theo SRS (cột «Folio» = tên Folio của giao dịch gốc; số canh phải) | LỆCH-chưa-duyệt (CHỜ DEV) — thiếu ở màn thật, ghi v2.6.5 (T3) |
| A3 | Ô nhập | «Kiểu điều chỉnh» Số lượng · Phần trăm · Số tiền (Số lượng khoá khi chọn > 1 dòng) → ô theo kiểu → «Lý do» ≤ 500 | Đúng thế | Giống | KHỚP |
| A4 | Bảng xem trước | «Bảng xem trước các dòng điều chỉnh sẽ ghi (Gốc · Số lượng âm · Total âm) cập nhật khi nhập, tổng bằng đúng số giảm» | CHƯA có | Vẽ theo SRS, ngay dưới ô Lý do; số do «máy chủ giả» (FE không tính — DEV CHỐT 5) | LỆCH-chưa-duyệt (CHỜ DEV) — thiếu ở màn thật, ghi v2.6.5 (T4); cần endpoint xem trước (v2.6.9) |
| **THÊM DỊCH VỤ (F-08-02 M1) và THANH TOÁN (F-08-03 M1)** | | | | | |
| P1 | Hình thức | `form-dialog` `dialog-xl`, Lưu & đóng (chính) · Lưu & thêm mới · Đóng · biểu tượng hợp lệ | Đúng thế | `dialog-xl` MatDialog thật phủ lên M1 mờ; `g-dialog-footer` | KHỚP |
| P2 | Dải chỉ đọc đầu thân | `ct-info` ngang «Khách sạn · Phòng · Folio · Giờ nhận → giờ trả · Đối tác» + `g-note` «Đơn này tự chuyển ghi sang sổ quỹ chung» khi AutoMoveToMain | Dòng «Đơn BK-…» | Dải «Ghi vào: P.103 › Folio 10 › Trang 1» chỉ đọc (Đ2; CÙNG định dạng đường dẫn với tiêu đề panel) + giữ `g-note` tự chuyển | LỆCH-có-duyệt (lời dev vòng 4; Đ2) |
| P3 | Ô «Folio đích*» + «Trang*» | Ô điền sẵn theo DC-17, đổi được | 2 ô | BỎ, thay bằng dải chỉ đọc (Folio đang chọn là nơi ghi) | LỆCH-có-duyệt (lời dev vòng 4; Đ2) |
| P4 | Các ô còn lại | Dịch vụ* (nhóm theo loại, nhãn «Đã gồm / Chưa gồm thuế phí») · Phòng phát sinh* · Giá* · Số lượng* · Chiết khấu % / tiền (ô này khác 0 thì ô kia khoá) · Lý do sửa giá* · Ghi chú; kết quả chỉ đọc luôn thấy; bảng sản phẩm | Đủ | Đủ; Phòng phát sinh mặc định theo Folio đang chọn; bảng số tiền chỉ hiện khi đã chọn dịch vụ (Đ2) | KHỚP |
| P5 | Khối kết quả | «Tổng trước thuế phí · Phí phục vụ · Thuế · Tổng tiền thanh toán», tính lại ngay | `amount-summary` (decisions #50: số do MÁY CHỦ tính) | Giống (số giả) | KHỚP |
| P6 | Thanh toán: bốn kiểu + dải số dư | Tiêu đề theo nút; Thanh toán / Đặt cọc / Hoàn tiền / Công nợ; «Tính số dư về 0»; dải số dư (`F-08-03` dòng 173) | Đủ | Mở từ nút thật của M1 («Thanh toán», «Đặt cọc», «Thu chi khác ▾» → Hoàn tiền / Công nợ) | KHỚP |

#### v2.6.3 Mâu thuẫn SRS ↔ màn thật — dev quyết (mỗi dòng: hai phương án + mặc định đã vẽ)

| # | Chỗ mâu thuẫn | Phương án A — theo SRS | Phương án B — theo màn thật | Mặc định đã vẽ ở bản mẫu | Ai quyết |
|---|---|---|---|---|---|
| C1 | Sáu chỗ M1 đã được duyệt ở #51 (dải 7 ô thay `g-stat-tiles`; hai nhóm nút ghi thay bằng «Thu chi khác ▾» / «Ghi khác ▾»; chip bill thay hàng chip «TRANG n (DN …)»; ba công tắc dư nợ thay bằng `g-status-chips` «+N»; huy hiệu ngày HT thay `g-note`; dải chọn dòng thay «Hành động ▾») — dev nói «kiến trúc gần như hiện tại chạy thật» | Quay về đúng chữ SRS (`F-08-01` dòng 157–161) | Giữ bố cục màn thật (decisions #51, ui-design §3) | **B** (đã duyệt #51) | dev, chỉ khi muốn đổi lại |
| C2 | Màu số tiền ở dòng bảng giao dịch (M1.16) | `F-08-01` dòng 160: âm đỏ, dương xanh | Âm xanh (thanh toán), dương đen | **B**. Lý do: SRS tự mâu thuẫn — cùng màn, R-08-01-12 tô dư nợ DƯƠNG màu ĐỎ; nếu theo dòng 160 thì khoản nợ dương sẽ xanh, dư nợ tổng đỏ | dev |
| C3 | Hộp Chi tiết, nhóm «Tiền» + đầu hộp + «Liên kết» (M2.2, M2.5, M2.6) | 10 dòng «Tiền»; nhãn trang ở đầu hộp; pill `Nature` / `PaymentKind`; `ChargedToTime` | 7 dòng, không nhãn trang | **A cho phần SRS nói rõ** (10 dòng + nhãn trang HỦY); pill `Nature` / `PaymentKind` và `ChargedToTime` CHƯA vẽ vì thiếu bảng nhãn / DTO [NEEDS CONFIRMATION] | dev + coder |
| C4 | Hộp Điều chỉnh: bảng nguồn 5 cột (A2) + bảng xem trước (A4) | Có (`F-08-02` M2 dòng 213) | 4 cột, không xem trước | **A** | dev |
| C5 | Hộp Thêm dịch vụ / Thanh toán: ô «Folio đích*» + «Trang*» (P3) | Ô điền sẵn, đổi được (`F-08-02` M1 dòng 211) | Dải chỉ đọc (dev vòng 4: «chọn folio nào thì khi add folio sẽ ko thể sửa folio») | **B** | dev đã chốt vòng 4 |
| C6 | Thẻ Folio: kích đúp thẻ phòng-đơn Check-in / nút CHECKOUT nhỏ mở Check-out (M1.10) | Có (F-06-07) | Không có | **B** (không vẽ: hộp Check-out thuộc MOD-06, ngoài phạm vi UI này) | dev |
| C7 | Cột Folio: SRS «thẻ Folio xếp dọc» (`F-08-01` dòng 158) ↔ màn thật (thẻ rời) ↔ hình phác của dev (tab dọc liền khối) | Thẻ xếp dọc | Thẻ `g-card--pick` xếp dọc | **Tab dọc liền khối là phương án CHÍNH** (`?layout=tabs`, theo hình phác dev 2026-12-06); thẻ rời giữ ở `?layout=cards` để so | dev chọn một |
| C8 | Hàng chip «Trang» luôn hiện (SRS dòng 159) ↔ dev lo «sợ khách hàng không nhìn được» nhiều tầng ⇒ chỉ hiện hàng tab khi cần (một bill: thu thành nhãn trong đường dẫn) | Luôn hiện hàng chip | Luôn hiện hàng nút bill | **Chỉ khi cần** (`?pages=auto`); công tắc «Luôn hiện» ở thanh dev | dev |
| C9 | Dòng điều chỉnh: SRS `child-grid` PHẲNG theo `searchPaged` ↔ dev lo «lồng nhiều tầng» ⇒ dòng điều chỉnh dưới gốc, thụt một cấp | Phẳng theo ngày | Phẳng theo ngày có ↳ | **Dưới gốc, thụt một cấp** (cần BE sắp «gốc rồi điều chỉnh» và quy tắc cắt trang không tách gốc khỏi điều chỉnh) | dev + BE |

#### v2.6.4 Đề xuất thêm — chờ dev duyệt (TÁCH khỏi phần bám SRS; không có trong SRS lẫn màn thật; mỗi dòng đánh «mới, chờ dev duyệt»)

| # | Đề xuất | Chỉ FE hay cần BE | Vì sao | Nếu dev bác |
|---|---|---|---|---|
| E1 | List: cột «Dư nợ» (tổng số dư các Folio của đơn, tô màu R-08-01-12) + cột «Phòng» | Cần BE (hai cột mới ở `Reservation/SearchPaged`) | Thu ngân chọn đơn theo «ai còn nợ» và theo số phòng; hiện phải mở từng Folio mới biết | Bỏ hai cột, List = màn thật |
| E2 | List: hai chip «Đang ở» · «Còn nợ» (mặc định sáng cả hai) | Cần BE (`status` nhiều giá trị + `Count` theo chip) | Danh sách làm việc hằng ngày = đơn đang ở hoặc còn nợ; luật `kinds/list.md` L1–L3 | Chỉ còn «Tất cả» như màn thật |
| E3 | List: Enter ở ô lọc cột «Mã đặt phòng» khi chỉ còn MỘT đơn ⇒ mở Folio | Chỉ FE (GAP: lõi chưa có `(rowEnter)` cho dòng; bản mẫu bắt `keydown.enter`) | Mở Folio từ List 3 → 2 thao tác (1 với nhấp đúp) | Bỏ Enter, giữ nhấp đúp |
| E4 | List: ẩn mặc định Đối tác · Người tạo · Ngày tạo ở 1366 để «Dư nợ» luôn trong khung | Chỉ FE (`hidden: true`, bật lại ở «Cấu hình cột») | Thêm hai cột mới thì 1366 không đủ chỗ — đã chọn bỏ cột ít dùng nhất khi chọn đơn | Giữ cột, chấp nhận cuộn ngang như màn thật |
| E5 | M1: huy hiệu «Đang ghi vào: P.103 · Folio 10 · Trang 1» ở hàng B | Chỉ FE | Thấy ngay nút ghi sẽ ghi vào đâu (Đ1) | Bỏ huy hiệu |
| E6 | Hộp Thêm dịch vụ: hàng chip «Gần đây» (dịch vụ vừa ghi ở Folio đang chọn) | Chỉ FE nếu lấy từ giao dịch đã nạp của Folio; cần BE nếu muốn «phổ biến cả khách sạn» | Lặp lại dịch vụ 3 → 2 thao tác | Bỏ chip |
| E7 | Hộp Thanh toán: số tiền điền sẵn = dư nợ, nút «Trả hết nợ» khi còn nợ; Hoàn tiền điền sẵn số thừa | Chỉ FE (số dư lấy từ M1) | Trả hết nợ: ô phải chạm 2 → 0 | Ô số tiền để trống |
| E8 | M2 + bảng M1: «Điều chỉnh đã ghi» + «Số cuối» (cấu hình giảm % / số tiền → chia → số cuối) CHỈ khi có điều chỉnh, trong nhóm «Tiền» | Cần BE (`remainingTotal` đã có ở DTO chi tiết; danh sách cần thêm; endpoint xem trước) | Dev vòng 2: «mỗi giao dịch có cấu hình giảm giá … ⇒ con số cuối của giao dịch đó»; mặc định Q1–Q5 decisions #53 «chờ dev duyệt» | Chi tiết = 10 dòng SRS, không «Số cuối» |
| E9 | M1: đường dẫn «P.103 › Folio 10 › Trang 1» ở tiêu đề panel, dải «Ghi vào» và tiêu đề hộp Chi tiết cùng định dạng; bỏ huy hiệu «Đang ghi vào» riêng ở khung tab dọc (đường dẫn + tab sáng đã nói rõ nơi ghi; khung thẻ rời vẫn giữ huy hiệu) | Chỉ FE | Dev: «sợ khách hàng không nhìn được» khi dữ liệu lồng 4 tầng; một ngôn ngữ cho mọi tầng | Giữ huy hiệu E5 ở khung thẻ rời; tiêu đề chỉ có tên Folio |
| E10 | Hộp Chi tiết: mở giao dịch đối ứng thay nội dung trong cùng hộp + nút «‹ Quay lại giao dịch #…» (không mở hộp thứ hai chồng lên) | Chỉ FE | Không «hộp nổi trên hộp»; người dùng luôn lùi được | Nút «Mở giao dịch …» thay nội dung, không nút lùi |

#### v2.6.5 Màn thật THIẾU so với SRS (ghi nhận; chỉ vẽ phần SRS nói rõ — mục C3, C4)

| # | SRS nói | Màn thật | Bản mẫu |
|---|---|---|---|
| T1 | Thẻ Folio: kích đúp thẻ phòng-đơn Check-in / nút CHECKOUT nhỏ mở Check-out (`F-08-01` dòng 158) | Chỉ nhấp / Enter chọn thẻ | Không vẽ (MOD-06) |
| T2 | M2: nhãn trang ở đầu hộp; pill `Nature` / `PaymentKind`; ba dòng «Tiền» (CK %, CK tiền, đã gồm thuế phí); `ChargedToTime` ở «Liên kết» (`F-08-01` dòng 163) | Không có cả bốn | Vẽ nhãn trang + ba dòng «Tiền»; pill + `ChargedToTime` chờ [NEEDS CONFIRMATION] |
| T3 | Điều chỉnh: bảng nguồn 5 cột «Dịch vụ · SL còn lại · Tổng còn lại · Folio · Trang» (`F-08-02` dòng 213) | 4 cột, không có «Folio», không chữ «còn lại» | Vẽ đủ 5 cột |
| T4 | Điều chỉnh: bảng xem trước các dòng điều chỉnh (`F-08-02` dòng 213) | Không có | Vẽ |

#### v2.6.6 Bản mẫu vòng 5 — `features/sample/folio-adjust-preview` (CHỈ FE, dữ liệu giả, route chỉ dev)

- **Đường dẫn:** `/manage/QUAN_TRI-2038/sample/folio-adjust-preview?view=<khung nhìn>&state=<ca>` (dev server `https://localhost:4900`; route chỉ khớp ở môi trường dev). Cây tệp: trang điều phối `folio-adjust-preview.sample.component.{ts,html}` (chỉ đọc `?view` `?state` rồi dựng chồng hộp — KHÔNG khung giả, KHÔNG dữ liệu), `folio-sample.nav.ts`, ba tệp dữ liệu giả `folio-main.sample-data.ts` · `folio-write.sample-data.ts` · `folio-adjust-preview.sample-data.ts`, khối trình bày `parts/` (`folio-list-screen` · `folio-main-screen` · `folio-detail-box` · `folio-adjust-box` · `folio-post-box` · `folio-pay-box` + thân hộp nhập + bảng xem trước + dải ngữ cảnh + thanh dev). Không `BaseMainModuleComponent`, không `HttpClient`, không interceptor giả, không endpoint / DTO BE / SQL / spec / quyền. Mọi hộp là `MatDialog` thật với `g-dialog-header` + `g-dialog-footer` (`saveApi` trả `of({status:true})` — Lưu giả rồi đóng).
- **Hai tham số của khung «Màn Folio»:** `?layout=tabs|cards` (mặc định `tabs` = cột tab dọc liền khối; `cards` = dãy thẻ rời như màn thật, để so) · `?pages=auto|always` (chỉ khi `layout=tabs`; mặc định `auto` = hàng tab «Trang» chỉ hiện khi Folio có ≥ 2 trang hoặc có giao dịch HỦY; `always` = luôn hiện). Hai tham số đổi bằng nút «Khung Folio» · «Hàng Trang» ở thanh dev (giữ nguyên khung nhìn + ca).
- **Sáu khung nhìn (`?view=`) và các ca (`?state=`):** `list` (default · search · empty · loading · error · long) · `folio` = CẢ Màn Folio M1 (default · main · empty · cancelled · loading · error · selection · switched · adjusted · many = 16 Folio · long = tên phòng dài · deep = Folio 3 trang + HỦY, giao dịch có điều chỉnh chồng, đang ở Trang 2) · `detail` (pct · amount · net · adjusted · payment · cancelled · none · loading · error) · `adjust` (pct · amount · empty · loading · error · one · long · over) · `post` (room · main-one · main-many · whole · more-open · recent · error · loading) · `pay` (owe · credit · deposit · one-method · error). Hộp nhập / Chi tiết / Điều chỉnh mở CHỒNG lên M1 mờ (đóng M1 bằng × ⇒ về List).
- **Cách thử thật, không cần thanh dev:** List ⇒ nhấp đúp dòng / «Mở Folio» / gõ mã rồi Enter khi còn MỘT đơn ⇒ M1 (cả đơn mẫu BK-2026-00018). Ở M1: bấm tab Folio (hoặc phím mũi tên lên / xuống khi tiêu điểm ở cột tab) ⇒ tab sáng + đường dẫn «P.103 › Folio 10 › Trang 1» + bill đổi theo; bấm tab «Trang» ⇒ bảng đổi ⇒ «Thêm dịch vụ» / «Thanh toán» / «Đặt cọc» / «Thu chi khác ▾ → Hoàn tiền» mở hộp với dải «Ghi vào <đúng Folio đó>» ⇒ Lưu (giả) ⇒ đóng. Tích dòng ⇒ dải chọn ⇒ «Điều chỉnh một phần» (ĐÃ BỎ 2026-12-23, Folio #55 / #68) mở hộp Điều chỉnh với các giao dịch đã tích; bấm mắt / nhấp đúp ô Dịch vụ mở hộp Chi tiết.
- **Thanh dev MỎNG** (một hàng ở chân màn / hộp, vì hộp toàn màn hình phủ kín trang nên thanh phải nằm TRONG hộp): huy hiệu «Bản mẫu» · «Màn: …» · «Ca: …» (menu) · «Khung Folio: …» · «Hàng Trang: …» (hai nút chỉ hiện ở khung nhìn Màn Folio; «Hàng Trang» chỉ khi khung tab dọc) · «Đặt lại ca» · «Ghi chú ca» (popover đóng sẵn: mô tả ca + nút chưa vẽ). Không khung giả, không dòng chữ dài.
- **Việc đã kiểm:** `ngc --noEmit` · `fe-layout-lint features/sample` (UL35 giữ: tệp ngoài `features/sample/**` không import từ đây) · `check-i18n` · ảnh ui-snap từng ca (v2.6.7).

#### v2.6.7 Ảnh ui-snap tự chụp — bản mẫu vòng 5 (tab dọc liền khối, viền theo góp ý dev)

Chụp bằng `node scripts/ui-snap-jpg.mjs` trên dev server (`https://localhost:4900`, đăng nhập một lần, không gửi OTP); ảnh JPEG nằm ở `.local/ui-snap/folio-sample-<mã>/` (KHÔNG vào git; mỗi thư mục có `report.md`). Mỗi dòng: ảnh 1366 (và 1920 ở ca chính) + số liệu của lượt chụp + mã thoát (0 sạch · 1 có vấn đề · 2 không mở được app · 3 cần người). Tham số `?layout=tabs` là mặc định của khung «Màn Folio».

| Khung nhìn | Ca (`?…`) | Ảnh 1366 | Ảnh 1920 | Console · Mạng · Chữ cắt · Cuộn ngang | Mã ui-snap |
|---|---|---|---|---|---|
| List chọn đơn | `?view=list&state=default` | `.local/ui-snap/folio-sample-list-default/manage-quan-tri-2038-sample-folio-adjust-preview-view-list-s-1366.jpg` | `.local/ui-snap/folio-sample-list-default/manage-quan-tri-2038-sample-folio-adjust-preview-view-list-s-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| List chọn đơn | `?view=list&state=search` | `.local/ui-snap/folio-sample-list-search/manage-quan-tri-2038-sample-folio-adjust-preview-view-list-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| List chọn đơn | `?view=list&state=empty` | `.local/ui-snap/folio-sample-list-empty/manage-quan-tri-2038-sample-folio-adjust-preview-view-list-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| List chọn đơn | `?view=list&state=loading` | `.local/ui-snap/folio-sample-list-loading/manage-quan-tri-2038-sample-folio-adjust-preview-view-list-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| List chọn đơn | `?view=list&state=error` | `.local/ui-snap/folio-sample-list-error/manage-quan-tri-2038-sample-folio-adjust-preview-view-list-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| List chọn đơn | `?view=list&state=long` | `.local/ui-snap/folio-sample-list-long/manage-quan-tri-2038-sample-folio-adjust-preview-view-list-s-1366.jpg` | — | 0 · 0 · 6 · không | 1 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=default&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-default/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | `.local/ui-snap/folio-sample-folio-t-default/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=many&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-many/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | `.local/ui-snap/folio-sample-folio-t-many/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=long&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-long/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=deep&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-deep/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | `.local/ui-snap/folio-sample-folio-t-deep/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=main&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-main/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=empty&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-empty/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=cancelled&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-cancelled/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=loading&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-loading/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=error&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-error/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=selection&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-selection/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | `.local/ui-snap/folio-sample-folio-t-selection/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1920.jpg` | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=switched&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-switched/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | `.local/ui-snap/folio-sample-folio-t-switched/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| Màn Folio (M1) · tab dọc | `?view=folio&state=adjusted&layout=tabs` | `.local/ui-snap/folio-sample-folio-t-adjusted/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc · «Hàng Trang: Luôn hiện» | `?view=folio&state=deep&layout=tabs&pages=always` | `.local/ui-snap/folio-sample-folio-t-deep-always/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · tab dọc · «Hàng Trang: Luôn hiện» | `?view=folio&state=switched&layout=tabs&pages=always` | `.local/ui-snap/folio-sample-folio-t-switched-always/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · thẻ rời (đối chứng) | `?view=folio&state=default&layout=cards` | `.local/ui-snap/folio-sample-folio-c-default/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | `.local/ui-snap/folio-sample-folio-c-default/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| Màn Folio (M1) · thẻ rời (đối chứng) | `?view=folio&state=deep&layout=cards` | `.local/ui-snap/folio-sample-folio-c-deep/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · bấm tab Folio CUỐI (ảnh …-click1 sau khi bấm) | `?view=folio&state=default&layout=tabs · bấm .fo-vtabs [role=tab]:last-child` | `.local/ui-snap/folio-sample-folio-t-last/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | `.local/ui-snap/folio-sample-folio-t-last/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| Màn Folio (M1) · many + bấm tab cuối trang (ảnh …-click1) | `?view=folio&state=many&layout=tabs · bấm tab cuối trang` | `.local/ui-snap/folio-sample-folio-t-many-last/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · đổi tab Folio rồi «Thêm dịch vụ» (click1 = sau đổi tab, click2 = hộp) | `?view=folio&state=default&layout=tabs · bấm tab thứ 3 → Thêm dịch vụ` | `.local/ui-snap/folio-sample-folio-t-switch-post/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Màn Folio (M1) · đổi tab Trang rồi «Thêm dịch vụ» (click1 = sau đổi tab, click2 = hộp) | `?view=folio&state=deep&layout=tabs · bấm tab Trang thứ 3 → Thêm dịch vụ` | `.local/ui-snap/folio-sample-folio-t-t2-post/manage-quan-tri-2038-sample-folio-adjust-preview-view-folio-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch · mở giao dịch liên kết rồi «Quay lại» (click1 = giao dịch liên kết, click2 = đã quay lại) | `?view=detail&state=adjusted · bấm Mở giao dịch → Quay lại` | `.local/ui-snap/folio-sample-detail-nav/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=pct` | `.local/ui-snap/folio-sample-detail-pct/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=amount` | `.local/ui-snap/folio-sample-detail-amount/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=net` | `.local/ui-snap/folio-sample-detail-net/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=adjusted` | `.local/ui-snap/folio-sample-detail-adjusted/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=payment` | `.local/ui-snap/folio-sample-detail-payment/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=cancelled` | `.local/ui-snap/folio-sample-detail-cancelled/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=none` | `.local/ui-snap/folio-sample-detail-none/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=loading` | `.local/ui-snap/folio-sample-detail-loading/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Chi tiết giao dịch | `?view=detail&state=error` | `.local/ui-snap/folio-sample-detail-error/manage-quan-tri-2038-sample-folio-adjust-preview-view-detail-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=pct` | `.local/ui-snap/folio-sample-adjust-pct/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=amount` | `.local/ui-snap/folio-sample-adjust-amount/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=empty` | `.local/ui-snap/folio-sample-adjust-empty/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=loading` | `.local/ui-snap/folio-sample-adjust-loading/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=error` | `.local/ui-snap/folio-sample-adjust-error/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=one` | `.local/ui-snap/folio-sample-adjust-one/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=long` | `.local/ui-snap/folio-sample-adjust-long/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | `?view=adjust&state=over` | `.local/ui-snap/folio-sample-adjust-over/manage-quan-tri-2038-sample-folio-adjust-preview-view-adjust-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thêm dịch vụ | `?view=post&state=room` | `.local/ui-snap/folio-sample-post-room/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | `.local/ui-snap/folio-sample-post-room/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1920.jpg` | 0 · 0 · 0 · /0 · không · /không | 0 |
| Thêm dịch vụ | `?view=post&state=main-one` | `.local/ui-snap/folio-sample-post-main-one/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thêm dịch vụ | `?view=post&state=main-many` | `.local/ui-snap/folio-sample-post-main-many/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thêm dịch vụ | `?view=post&state=whole` | `.local/ui-snap/folio-sample-post-whole/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thêm dịch vụ | `?view=post&state=more-open` | `.local/ui-snap/folio-sample-post-more-open/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thêm dịch vụ | `?view=post&state=recent` | `.local/ui-snap/folio-sample-post-recent/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thêm dịch vụ | `?view=post&state=error` | `.local/ui-snap/folio-sample-post-error/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thêm dịch vụ | `?view=post&state=loading` | `.local/ui-snap/folio-sample-post-loading/manage-quan-tri-2038-sample-folio-adjust-preview-view-post-s-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thanh toán | `?view=pay&state=owe` | `.local/ui-snap/folio-sample-pay-owe/manage-quan-tri-2038-sample-folio-adjust-preview-view-pay-st-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thanh toán | `?view=pay&state=credit` | `.local/ui-snap/folio-sample-pay-credit/manage-quan-tri-2038-sample-folio-adjust-preview-view-pay-st-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thanh toán | `?view=pay&state=deposit` | `.local/ui-snap/folio-sample-pay-deposit/manage-quan-tri-2038-sample-folio-adjust-preview-view-pay-st-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thanh toán | `?view=pay&state=one-method` | `.local/ui-snap/folio-sample-pay-one-method/manage-quan-tri-2038-sample-folio-adjust-preview-view-pay-st-1366.jpg` | — | 0 · 0 · 0 · không | 0 |
| Thanh toán | `?view=pay&state=error` | `.local/ui-snap/folio-sample-pay-error/manage-quan-tri-2038-sample-folio-adjust-preview-view-pay-st-1366.jpg` | — | 0 · 0 · 0 · không | 0 |

**Đếm:** 57 ca; 56 ca có ảnh và mã 0; ca còn lại: list-long.

**Ghi chú về bảng:** (1) Ca `folio-t-*` = khung tab dọc (mặc định), `folio-c-*` = thẻ rời đối chứng (chụp trước vòng sửa viền, khung này không đổi), `…-always` = «Hàng Trang: Luôn hiện». (2) `list · long` mã 1 là CÓ CHỦ Ý: ca tên dài, ui-snap đếm 6 ô «…» (ô `g-cell` của lõi có `title`, như màn thật); không phải lỗi bản mẫu. (3) Hai ca bấm (`folio-t-last`, `folio-t-many-last`, `folio-t-switch-post`, `folio-t-t2-post`) có thêm ảnh `…-click1` / `…-click2` ngay trong thư mục.

**Đã sửa sau khi nhìn ảnh (vòng 5):** (a) dòng điều chỉnh ở 1366 mất huy hiệu vì tên dịch vụ chiếm chỗ ⇒ dòng điều chỉnh chỉ còn ↳ + nhãn «Điều chỉnh» + ghi chú (tên dịch vụ để `title` / chữ cho trình đọc); (b) ca `long`: ảnh đầu có mũi tên cuộn ngang ở đầu cột tab và chip bị cắt giữa chữ ⇒ nhãn tab co theo cột (`contain: inline-size`), tên cắt «…», chip xuống hàng, thêm `title` đủ chữ; chụp lại mã 0; (c) khung xương `loading` ban đầu theo khung thẻ 320 px, sai khung tab dọc ⇒ cột 281 px; chụp lại; (d) góp ý viền của dev (v2.6.12 «Vòng sửa viền»): bỏ kẻ dọc + vạch 3 px bên phải, tab chọn viền primary 2 px hở về phía panel, dựng danh sách tab riêng; chụp lại MỌI ca M1 khung tab dọc sau khi sửa; (e) hàng «Trang»: tab «Đã huỷ» có icon nên cao hơn các tab khác ⇒ ép các tab cùng cao; (f) cột tab có cuộn đẩy tab chọn ra khỏi panel (thanh cuộn chiếm chỗ) ⇒ thanh cuộn đặt bên trái; ca `many` xác nhận tab chọn vẫn chạm panel.

**Lần chụp lỗi / trễ (không phải lỗi bản mẫu):** (a) một thời gian dev server không dựng lại được vì lỗi biên dịch của một module KHÁC đang sửa dở (không thuộc `features/sample/folio-adjust-preview`) ⇒ ảnh chụp trong lúc đó là bản cũ, đã bỏ và chụp lại sau khi `ngc --noEmit` sạch; (b) vài lượt ui-snap mã 2 «ứng dụng chưa dựng xong sau 120 giây» (dev server đang biên dịch lại sau khi tôi sửa tệp) hoặc ảnh trắng (`folio-t-cancelled`, chụp trúng lúc dựng) ⇒ chụp lại, mã 0 (mã 3 — đăng nhập lỗi — không xảy ra); (c) lượt cuối chỉ thêm thuộc tính `title` cho tab Folio (không đổi hình) nên các ảnh M1 chụp ngay trước đó vẫn đúng hình.

#### v2.6.7a Đối chiếu «giống / khác» từng khối với màn thật (đã so ảnh bản mẫu với ảnh màn thật `folio-v2-r4-sel` · `folio-v2-r4-room` · `folio-v2-r4-detail`, và với mã `features/main/folio`)

| Màn | Khối | Giống màn thật | Khác màn thật (và vì sao) |
|---|---|---|---|
| List | Tiêu đề + nút đầu trang | `g-header` «Folio» + «Cấu hình Folio» ngoài, ⋮ (Tải lại · Xóa bộ lọc · Cấu hình cột) | — |
| List | Ghi chú thông tin | ~~`g-note--info` «Chọn một đơn rồi bấm …»~~ — bỏ theo dev 2026-12-08 (thừa: dòng đã có nút mở, nhấp đúp được); `g-note--info` chỉ còn khi đang tìm (chip tạm không áp dụng) | — |
| List | Bảng | `g-table-template`, ô lọc ở tiêu đề cột «Mã đặt phòng», ↻ ở cột hành động, nút «Mở Folio» cuối dòng, nhấp đúp mở, chân + phân trang | Đ3: thêm «Phòng», «Dư nợ» (tô màu R-08-01-12), chip «Đang ở» · «Còn nợ»; ẩn mặc định Đối tác · Người tạo · Ngày tạo ở 1366 (mới, chờ dev duyệt) |
| M1 | Đầu hộp + dải 7 ô | Y hệt (huy hiệu ngày HT, Tự chuyển, Làm mới · In phiếu · ⋮ · ×, Σ theo loại dịch vụ) | — |
| M1 | Cột trái (khung `?layout=cards`) | Y hệt (320 px, ô tìm + Trạng thái, chip dư nợ «+N», thẻ Folio nổi bật khi chọn) | — |
| M1 | Cột trái (khung `?layout=tabs`, mặc định) | Phần đầu cột y hệt (tìm · trạng thái · chip dư nợ có số · phân trang 10) | Thẻ rời → TAB DỌC liền khối 280 px (dev đề xuất bằng hình phác 2026-12-06 — «mới, chờ dev chọn»); ô tìm và ô Trạng thái xếp hai hàng vì cột hẹp |
| M1 | Hàng A (Folio + bill + Thông tin khách + Điều kiện) | Y hệt | — |
| M1 | Hàng A (khung tab dọc) | Nút «Thông tin khách» + «Điều kiện …» y hệt | Tiêu đề = đường dẫn «P.103 › Folio 10 › Trang 1» (thay tên Folio + dãy nút bill); hàng tab «Trang» (luật nét như cột tab dọc: tab chọn viền primary trên · trái · phải, thông xuống khung thân) chuyển xuống ngay trên khung thân, ẩn khi Folio chỉ có một bill (mới, chờ dev duyệt — M1.21, M1.22) |
| M1 | Hàng B (nút ghi) | Y hệt 3 nút + 2 menu ▾; bill Đã huỷ khoá nút + lý do | Khung thẻ rời: huy hiệu «Đang ghi vào: …» (Đ1). Khung tab dọc: BỎ huy hiệu (đường dẫn + tab sáng đã nói nơi ghi); bill Đã huỷ vẫn ghi «Bill đã huỷ chỉ để xem» |
| M1 | Hàng C (lọc / dải chọn) + bảng + chân E | Y hệt (`.fo-toolbar`, `.fo-selbar`, `g-simple-table` dính đầu / chân, «Chọn cả trang») | — |
| M1 | Bảng giao dịch | `g-simple-table` dính đầu / chân, cột của màn thật | Dòng điều chỉnh xếp ngay dưới gốc, thụt một cấp + vạch nối, không lặp tên dịch vụ; gốc có > 3 điều chỉnh gấp «+n dòng điều chỉnh» (mới, chờ dev duyệt — M1.23) |
| M1 | Trạng thái nạp / lỗi / rỗng | Y hệt (khung xương cùng bố cục, `g-error-state`, rỗng «Bill này chưa có giao dịch») | — |
| Chi tiết | Khung (đầu hộp, ba nhóm `ct-info`, liên quan, bảng sản phẩm, chân «Đóng») | Y hệt | Đ4 + SRS: nhóm «Tiền» đủ 10 dòng SRS (thêm Chiết khấu %, Chiết khấu tiền, đã gồm thuế phí); nhãn trang ở đầu hộp; «Điều chỉnh đã ghi» + «Số cuối» CHỈ khi có điều chỉnh (mới, chờ dev duyệt) |
| Điều chỉnh | Khung (nguồn → Kiểu → ô theo kiểu → Lý do, chân Đóng + Điều chỉnh) | Y hệt | SRS: bảng nguồn 5 cột «Dịch vụ · SL còn lại · Tổng còn lại · Folio · Trang» (màn thật 4 cột, thiếu «Folio»); bảng xem trước các dòng điều chỉnh (SRS-chưa-có-ở-màn-thật) |
| Thêm dịch vụ / Thanh toán | Khung hộp thật, footer lõi | Y hệt cấu trúc hộp thật | Đ2: dải «Ghi vào …» chỉ đọc, bỏ ô Folio đích + Trang, bảng số tiền chỉ hiện khi đã chọn dịch vụ, Giá + SL một hàng |

Ghi chú: ảnh màn thật của hộp Điều chỉnh KHÔNG chụp được (đơn thử BK-2026-00004 chưa có Folio đã đóng sổ nên màn thật báo «Không mở được»); khung hộp Điều chỉnh đối chiếu bằng mã `adjust/folio-adjust-form.component.html`.

#### v2.6.8 «Số ô phải chạm» TRƯỚC / SAU (số đếm vòng 4, không đổi ở vòng 5 vì hai hộp nhập giữ nguyên)

| Việc thu ngân | Trước (mã hiện tại) | Sau (bản mẫu) |
|---|---|---|
| Thêm dịch vụ vào Folio phòng — ô hiển thị | 9 | 3 |
| Thêm dịch vụ vào Folio phòng — ô phải chạm | 2 | 1 |
| Thêm dịch vụ vào Folio phòng — thao tác | 6 | 4 (3 với chip «Gần đây», 2 khi lặp lại dịch vụ) |
| Thanh toán trả hết nợ — ô hiển thị / ô phải chạm / thao tác | 6 / 2 / 5 | 2 / 0 / 2 |
| Đặt cọc — ô hiển thị | 5 | 3 |
| Hoàn tiền — ô phải chạm | 2 | 0 |
| Mở Folio từ List — thao tác | 3 | 2 (1 với nhấp đúp) |

#### v2.6.9 Cần BE · NÂNG LÊN LÕI · GAP · câu hỏi cho dev

**Cần BE (chỉ ghi nhận; bản mẫu KHÔNG thêm endpoint / DTO / SQL / spec):**
1. `Reservation/SearchPaged` (List): thêm hai trường `rooms` (chuỗi số phòng) + `balance` (tổng số dư các Folio của đơn) — cột «Phòng» + «Dư nợ» (E1).
2. `status` nhận NHIỀU giá trị (`1,3`) + `Count` theo chip (E2); `keyword` khớp mã đặt phòng, tên đặt phòng, số phòng, người đặt — CHƯA kiểm mã hiện tại khớp những cột nào.
3. (tuỳ chọn) dịch vụ phổ biến cả khách sạn cho chip «Gần đây» (E6); bản chỉ-FE lấy từ giao dịch đã nạp.
4. Danh sách giao dịch: `remainingTotal` (+ `discountRate`, `discountPrice`, `isNet`) và endpoint xem trước điều chỉnh (decisions #53 Q4) — cho «Số cuối» và bảng xem trước của hộp Điều chỉnh (E8, C4).

**NÂNG LÊN LÕI (đề xuất; `pt-ui` không ghi `_pending`, điều phối hỏi dev):**
1. `g-table-template`: output `(rowEnter)` khi bấm Enter trên dòng đang tiêu điểm (hiện chỉ có `(rowDblClick)`) — GAP bên dưới.
2. Cột bảng: tuỳ chọn ẩn theo bề rộng khung (kiểu `col('createdUser', { hideBelow: 1440 })`) để List không phải ẩn cột cứng cho mọi màn hình (hiện chỉ có `hidden` cố định).
3. `g-table-template` không host (bản mẫu / màn không kế thừa `BaseMainModuleComponent`): `g-list-toolbar` chỉ vẽ khi có host nên phải đặt vào khe `[table-top]` — cho phép khe thanh công cụ ở chế độ không host.

**GAP (giả thuyết, đã làm giải pháp gần nhất TRONG khung):** *«Mở Folio bằng Enter trên dòng»* — chỗ đã tìm: `src/Core/FE/platform/ui/table/g-table-template/g-table-template.component.ts` (outputs: `rowDblClick`, `retry`, `clearFilter`, không có `rowEnter`); đã làm: bắt `keydown.enter` ở ô lọc cột «Mã đặt phòng» và mở Folio khi chỉ còn MỘT đơn khớp; nhấp đúp giữ nguyên.

**Câu hỏi cho dev (mỗi câu có mặc định đã vẽ):**
1. List ở 1366: ẩn mặc định Đối tác · Người tạo · Ngày tạo để «Phòng» + «Dư nợ» luôn trong khung (bật lại ở «Cấu hình cột») — mặc định: ẩn (E4).
2. Màu số tiền dòng ở bảng giao dịch (C2) — mặc định: theo màn thật (âm xanh).
3. Chi tiết giao dịch: vẽ đủ 10 dòng «Tiền» + nhãn trang theo SRS (C3) — mặc định: đủ 10 dòng; pill `Nature` / `PaymentKind` + `ChargedToTime` chưa vẽ vì thiếu bảng nhãn.
4. «Số cuối» + «Điều chỉnh đã ghi» trong nhóm «Tiền» khi có điều chỉnh (E8) — mặc định: Q1–Q5 của #53, hiện CHỈ khi có điều chỉnh.
5. Chip mặc định «Đang ở + Còn nợ» ở List (E2) — mặc định: sáng cả hai.

**Bổ sung vòng 5 (tab dọc + phân tầng) — Cần BE:**
5. Cột Folio dạng tab: KHÔNG cần BE mới (cùng dữ liệu thẻ Folio: tìm, lọc trạng thái phòng, chip dư nợ, phân trang 10 — R-08-01-3).
6. Dòng điều chỉnh dưới gốc (M1.23): BE sắp «giao dịch gốc rồi các điều chỉnh của nó» và cắt trang KHÔNG tách gốc khỏi điều chỉnh (hoặc FE sắp trong trang như bản mẫu; điều chỉnh có gốc ở trang khác coi là dòng thường).
7. Hàng tab «Trang»: dùng `pages[].count` đã có để biết trang HỦY có giao dịch hay không (không thêm trường).

**Bổ sung vòng 5 — NÂNG LÊN LÕI (đề xuất):**
4. `g-tabs`: kiểu «folder dọc liền khối» (tab chọn viền primary 2 px trên · trái · dưới và HỞ về phía panel, tab thường nền trũng + viền mảnh bốn cạnh — dev, hình phác + «Làm rõ viền lên, border right bỏ»), cùng luật cho `folder` ngang; biến `--tabs-vertical-indicator` / `--tabs-vertical-divider` để tắt vạch 3 px và kẻ dọc bên phải; phím lên / xuống / Home / End + `aria-orientation="vertical"` tự động khi `vertical`; `GTabDef.tooltip`; khe `[tabs-end]` cuối hàng (nút «+ Trang mới»); thanh cuộn phủ (`scrollbar-gutter`) cho cột tab; token đệm tab (chi tiết ở v2.6.12).
5. `g-simple-table`: lớp «dòng con» (thụt một cấp + vạch nối) — `rowIndent` hoặc lớp `.g-row--child`.

**Bổ sung vòng 5 — Câu hỏi cho dev (mỗi câu có mặc định đã vẽ; thay thế danh sách năm câu ở trên khi trả lời gộp):**
1. Khung Folio: TAB DỌC liền khối (hình phác của dev) hay dãy thẻ rời — mặc định: tab dọc; thẻ rời giữ ở `?layout=cards`.
2. Hàng tab «Trang»: chỉ hiện khi Folio có ≥ 2 trang / có HỦY, hay luôn hiện — mặc định: chỉ khi cần (`?pages=`).
3. Dòng điều chỉnh xếp ngay dưới gốc, thụt một cấp, gấp khi > 3 (cần BE sắp xếp) — mặc định: có.
4. Bỏ huy hiệu «Đang ghi vào» ở khung tab dọc (đường dẫn đã nói) — mặc định: bỏ.
5. Hai câu cũ còn nguyên mặc định: List ẩn Đối tác · Người tạo · Ngày tạo ở 1366 (E4); «Số cuối» chỉ khi có điều chỉnh (E8).

#### v2.6.10 Hình thức (Material) — nâng bản mẫu vòng 5 (dev, 2026-12-06: «giao diện đang vẽ hơi thô và khô, không hợp với giao diện Material của ta lắm»)

> **Phạm vi:** CHỈ hình thức. Cấu trúc khối, nội dung, cột, thứ tự, thiết kế SRS và bốn điểm đổi Đ1–Đ4 KHÔNG đổi (vẽ MỘT khung, không vẽ hai lần). **Chuẩn tham chiếu:** bản mẫu `features/sample/room-plan` (dev: «đúng hướng»), `reservation/detail` và mẫu sống doc-v3 — thẻ nền bề mặt + bo `--g-radius-lg` + bóng `--g-shadow-xs/sm`, đĩa icon tô nhạt, số to + nhãn phụ nhỏ, thang `--g-space-*`. Ảnh tham chiếu đã xem: `.local/ui-snap/ref-room-plan/…-1366.jpg`, `ref-reservation-edit/…-1366.jpg`, so với ảnh bản mẫu ở v2.6.7.
> **Giữ đúng ràng buộc:** chỉ token lõi `--g-*` (không màu / cỡ cứng, không gradient, không `!important`, không `::ng-deep` mới; `color-mix(token, token)` chỉ dùng cho nền tông ô Dư nợ); độ đậm tối đa 500 (luật lõi — nhấn bằng nền + màu); mọi `.g-status` có icon (UL25); cỡ chữ nằm trong thang lõi; KHÔNG thêm hoạt ảnh riêng (nên cũng không phải xử lý «giảm chuyển động»; chuyển cảnh hover / focus là của lớp lõi `.g-card--pick`, `.g-btn`); đổi ca không nháy (nạp qua `stable-load`, giữ khung cũ).
> **Dấu «cần sửa cả màn thật»:** hình thức nào dev chốt thì phải sửa ở `features/main/folio/**` (khi đó `/vibe` làm, không phải `pt-ui`). Lõi chưa có lớp / token ⇒ làm bằng lớp gần nhất của lõi (không viết CSS dài), ghi GAP + «NÂNG LÊN LÕI».

| Khối | Đã nâng gì (hình thức) | Token / lớp lõi | Cần sửa cả màn thật? | Còn thô ở đâu · GAP lõi |
|---|---|---|---|---|
| List · cột Trạng thái | Pill trạng thái đơn có icon (khách chưa đến · đã đặt · huỷ · đang ở · đã trả) thay chữ đậm trần | `g-status g-status--sm` + `roomStatusTone` (tông cùng hàm với thẻ Folio của M1) | có | — |
| List · cột Dư nợ | Pill «Còn nợ / Thừa / Đã cân» có icon + số canh phải, chữ số đều nhau, tô theo R-08-01-12 | `g-status`, `.g-num`, `balanceTone`; scss riêng 1 dòng `.fls__bal` (`--g-space-2`) | có (cột mới Đ3) | — |
| List · chip lọc nhanh | Chip «Tất cả / Đang ở / Còn nợ» có số đếm; mặc định sáng «Đang ở + Còn nợ» | `g-list-toolbar` lõi | có (E2) | — |
| List · dòng bảng | Không đổi (bảng lõi) | — | — | Còn khô: hàng không có hover vì `g-table-template` chỉ rê dòng khi có `rowClick` (màn này mở bằng nhấp đúp); NÂNG LÊN LÕI: cờ `rowHover` + `(rowEnter)` |
| M1 · dải 7 ô | Đĩa icon tô nhạt đầu mỗi ô (tông: người đặt / phòng / dịch vụ = primary, phí huỷ · đền bù = cam, đã thanh toán = xanh), số cỡ `--g-text-lg`, nhãn phụ nhỏ | `--g-space-8`, `--g-radius-full`, `--g-surface-primary-subtle`, `--g-color-{warn,success,error}-bg` | có | Đĩa + lưới ô là scss riêng (8 dòng); NÂNG LÊN LÕI: `.g-band-item` có `icon` + `tone` |
| M1 · ô «Dư nợ của đơn» | Nổi bằng nền tông nhạt + vạch trái 3 px + bo lớn; đỏ nợ · cam thừa · xanh cân (R-08-01-12) | `--g-radius-lg`, `--g-color-{error,warn,success}`, `color-mix` với `--g-color-surface` | có | Cần tông động cho một ô lõi chưa có ⇒ NÂNG LÊN LÕI: `.g-band-item--tone-*` |
| M1 · thẻ Folio | Icon loại (sổ quỹ chung / phòng), pill trạng thái phòng + pill số dư có icon; thẻ chọn = nền primary-subtle + vạch trái 4 px + bóng sm; rê = bóng xs; focus-visible của lõi | `.g-card--pick`, `--g-shadow-xs/sm`, `--g-color-primary`, `g-status--sm` | có | — |
| M1 · hàng nút ghi | Vạch 1 px tách ba nhóm (Ghi dịch vụ · Thu chi · Ghi khác); pill «Đang ghi vào …» tông info | `--g-color-outline-variant`, `g-badge--info` | có (pill = Đ1, mới) | — |
| M1 · dải chọn dòng | Nền primary-subtle, «Đã chọn n giao dịch» màu primary (thay nền xám trơ) | `--g-surface-primary-subtle`, `--g-color-primary` | có | — |
| M1 · bảng giao dịch | Dòng điều chỉnh có icon ↳ + nền info nhạt; số âm xanh; tổng chân đậm 500 | `rowTone: info`, `--g-color-info` | có | Còn khô: tiêu đề cột không nền riêng, không hover dòng; ở 1366 cột «Dịch vụ» chỉ ≈ 120 px nên tên dài và nhãn «Điều chỉnh» bị cắt «…» (màn thật cũng vậy); cột «Người ghi» thu 150 → 120 px để KHÔNG cuộn ngang khi có thanh cuộn dọc (tổng cột 942 > khung 940 — lỗi có sẵn ở màn thật) |
| Hộp (4 hộp) · tiêu đề nhóm | Icon nằm trong đĩa tròn tô nhạt cạnh chữ | `_folio-visual.scss` `.fv-gh` (`--g-space-7`, `--g-radius-full`, `--g-surface-primary-subtle`) | có | NÂNG LÊN LÕI: lớp tiêu đề nhóm có đĩa icon (`.g-fg__title`); `g-dialog-header` chưa có đĩa icon — GAP |
| Thêm dịch vụ · Thanh toán · dải «Ghi vào» | Hai dòng: dòng 1 nơi ghi (+ phòng, «Đổi»), dòng 2 ba ô thông tin nhãn trên / giá trị dưới (thay ba hàng lệch nhau) | `g-note--info`, `ct-info layout=stacked [columns]=3` | có (Đ2) | — |
| Thanh toán · dải số dư | Khối nền nhạt bo góc + vạch trái theo tông số dư (đỏ nợ · cam thừa · xanh cân), nút điền số dư về 0 cùng hàng | `--g-color-surface-container-low`, `--g-radius-md`, `--g-color-{error,warn,success}` | có | — |
| Chi tiết giao dịch | «Tổng» · «Số cuối» nổi (`g-text--strong`); «Điều chỉnh đã ghi» tô xanh (giảm) / đỏ; nhãn trang là huy hiệu cạnh tiêu đề (cam khi đã huỷ); tiêu đề nhóm đĩa icon | `ct-info valueClass`, `g-badge`, `.fv-gh` | có | Còn khô: ba bảng `ct-info` viền cùng một kiểu, không có ô số lớn như dải của M1; tiêu đề hộp do lõi, chưa đĩa icon |
| Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | Bảng nguồn thay `table.g-table` thô bằng `g-simple-table` (số canh phải, tiêu đề dính, cuộn trong bảng ≥ 7 dòng); tiêu đề nhóm đĩa icon; hàng Σ của bảng xem trước có nền | `g-simple-table dense fixed stickyHeader`, `.fv-gh` | có | Còn khô: ba nhóm cùng nền trắng xếp dọc, ở 1366 phải cuộn để thấy bảng xem trước (hộp `dialog-lg` giữ cỡ) |
| M1 · cột Folio dạng tab dọc (T1) | Cột tab 281 px liền khối với panel (luật nét v2.6.12): tab chọn nền panel + viền primary 2 px trên · trái · dưới, HỞ về phía panel, không vạch / kẻ dọc bên phải; tab thường nền trũng + viền mảnh bốn cạnh; nhãn 2 dòng có icon + chip trạng thái phòng + chip dư nợ tô tông; MAIN đứng đầu icon ví | danh sách `role="tablist"` của bản mẫu; `--g-color-surface`, `--g-color-surface-container`, `--g-color-outline-variant`, `--g-color-primary`, `--g-surface-primary-subtle`, `g-badge--{success,warn,error,info}` | có | Còn thô: tab chọn không nhô ra trái như hình phác (vùng cuộn cắt); thanh cuộn nằm bên trái bằng `direction: rtl` (mẹo, GAP 5); không dùng được `g-tabs vertical` (GAP 1–2) nên ~25 dòng scss riêng thay vì lớp lõi |
| M1 · tiêu đề panel = đường dẫn | «P.103 › Folio 10 › Trang 1»: đoạn cha màu chữ chính, dấu › và đoạn bill chữ phụ / chính theo thứ bậc, chip trạng thái phòng cùng hàng | `--g-color-on-surface`, `--g-color-on-surface-muted`, `g-badge` | có | — |
| M1 · hàng tab «Trang» (T2) | Tab ngang liền khung thân, CÙNG luật nét với T1 xoay 90°: tab chọn viền primary 2 px trên · trái · phải, không viền dưới, thông xuống khung thân; tab thường nền trũng + viền mảnh; nút «+ Trang mới» cuối hàng | danh sách `role="tablist"` của bản mẫu; `--g-color-primary`, `--g-color-surface-container`, `--g-color-outline-variant`, `--g-radius-md` | có | Còn thô: nút «+ Trang mới» đặt tuyệt đối (lõi chưa có khe cuối hàng); không dùng `g-tabs variant="folder"` vì viền chọn của lõi mảnh và tab thường không có nền (GAP 1) |
| M1 · dòng điều chỉnh (T4) | Thụt một cấp + vạch nối trái màu info + ↳ + nhãn; không lặp tên dịch vụ | `--g-color-info`, `--g-space-2/3`, `rowTone: info` | có | Còn thô: chỉ vạch nối ngắn theo cao dòng (chưa nối liền với dòng gốc); lõi chưa có lớp dòng con |

**Tự kiểm hình thức:** (1) cỡ chữ / khoảng cách chỉ qua token (`check-ui-rules`: 0 vi phạm); (2) `.g-status` đều có icon (`fe-layout-lint` UL25: 0 lỗi); (3) M1 vừa 1366 × 768 không cuộn ngoài (ảnh ca mặc định); (4) tương phản AA: dùng cặp màu của lõi (pill / badge / note), KHÔNG đo bằng công cụ ở lượt này; (5) focus-visible: do lớp lõi (`.g-card--pick`, `g-button`), chưa thử bằng bàn phím trong ảnh tĩnh.

#### v2.6.12 Danh sách Folio dạng tab dọc liền khối — dev đề xuất bằng hình phác 2026-12-06; sửa viền theo góp ý «Làm rõ viền lên, border right bỏ»

> Cập nhật 2026-12-08 (dòng 11 bảng yêu cầu): mọi chỗ bên dưới nói «tab chọn viền primary 2 px trên · trái · dưới» nay hiểu là viền đó NỐI TIẾP quanh cả panel (bốn cạnh); hàng «Trang»: tab chọn + khung bảng cùng viền primary 1 px. Các ảnh chụp trước ngày này còn viền kiểu cũ.

> **Nguồn:** hình phác tay của dev (tệp ảnh dev gửi cùng lời nhắn; ngoài git, không chép vào kho) kèm câu «Có làm dạng tab như này được không, thì nó sẽ rõ ràng hơn». **Lý do dev nêu sau đó:** «tôi lo dữ liệu các trang lồng nhau nhiều, sợ khách hàng không nhìn được» ⇒ tiêu chí số một của Màn Folio là NGƯỜI DÙNG LUÔN BIẾT MÌNH ĐANG Ở TẦNG NÀO (xem bản đồ tầng ở v2.6.13). **Góp ý sau khi dev xem bản mẫu:** ảnh chụp bản mẫu có khoanh đỏ (1) đường kẻ dọc bên PHẢI của cột Folio chạy suốt chiều cao và (2) vạch đậm 3 px bên phải của tab đang chọn, kèm «Làm rõ viền lên, border right bỏ» ⇒ mục «Vòng sửa viền» dưới đây.
> **Nhìn hình phác trước khi đề xuất:** một cột các ô xếp dọc bên trái ghép với khung lớn bên phải; ô đầu viền xám (có một nét ngang — hiểu là MAIN / sổ quỹ chung, [NEEDS CONFIRMATION]), ô «P101» là ô đang chọn: viền ĐEN đậm, lồi ra bên trái một chút, MỞ về phía khung phải (khung phải mất đoạn viền trái đúng chiều cao ô này; viền trên và viền dưới của ô chạm thẳng vào viền khung); ô «P102» viền xám, hộp kín bốn cạnh, cạnh phải chạm khung; mỗi ô chỉ có tên phòng.
> **Tình trạng:** phương án CHÍNH của khung «Màn Folio» ở bản mẫu (`?layout=tabs`, mặc định); dãy thẻ rời hiện có giữ ở `?layout=cards` để dev so. SRS dòng 158 nói «thẻ Folio xếp dọc» ⇒ ở bảng v2.6.2 dòng M1.10 = **LỆCH-có-duyệt (dev đề xuất 2026-12-06)**; dev chọn MỘT trong hai phương án (câu hỏi 1 ở v2.6.9). Chưa có dev duyệt cho phần HÌNH THỨC cụ thể dưới đây.

**Phương án 1 — TAB DỌC liền khối (đã vẽ, mặc định):**

| Việc | Cách làm (control lõi · lớp · token) | Cần BE? |
|---|---|---|
| Cột tab | Danh sách `role="tablist"` (`aria-orientation="vertical"`) gồm các `button role="tab"` do BẢN MẪU dựng (`.fo-vtabs` / `.fo-tab`), rộng 281 px, MỘT panel dùng chung bên phải. Lý do không dùng `g-tabs vertical`: xem «Vòng sửa viền» và GAP 1–2. Nhãn 2 dòng: dòng 1 icon (phòng `bed` · MAIN `account_balance_wallet`) + «P.103 · Folio 10» / «Sổ quỹ chung»; dòng 2 chip trạng thái phòng (`g-badge` tông `roomStatusTone`) + chip dư nợ «Còn nợ 1.984.000» (đỏ) / «Thừa …» (cam) / «Đã cân 0» (xanh) + «Đóng sổ» khi đã đóng sổ (chip xuống hàng khi không đủ chỗ). MAIN luôn đứng đầu, khác loại bằng icon ví | Không (cùng dữ liệu thẻ Folio) |
| Phần SRS giữ NGUYÊN phía trên cột tab | Ô «Tìm theo Folio, phòng» (≤ 50 ký tự; Enter / rời ô lọc) · ô chọn «Trạng thái» phòng · chip dư nợ CHỌN MỘT có số đếm (ẩn chip 0, quá 3 chip gom «+N») · dưới cột: phân trang 10 Folio khi > 10; lọc xong mà Folio đang chọn không còn trong trang ⇒ chọn Folio đầu của trang (panel luôn khớp một tab sáng) | Không (BE đã lọc / phân trang thẻ — R-08-01-3) |
| Cuộn | Danh sách tab cuộn trong khung (`.fo-tabscroll`), đầu cột (tìm · lọc · chip) và phân trang đứng yên. Thanh cuộn nằm bên TRÁI (`direction: rtl` ở vùng cuộn, `ltr` ở danh sách) để mép phải của tab chọn luôn chạm panel dù có cuộn | Không |
| Bàn phím + trình đọc | Mũi tên lên / xuống · Home · End đổi tab (kích hoạt tự động), tiêu điểm đi theo (`onTabKeys`); mỗi tab chỉ MỘT điểm dừng Tab (roving `tabindex`: tab chọn = 0, còn lại = −1); `aria-selected`, `aria-controls="fo-panel"`; tên tab đọc đủ «P.103 · Folio 10, Khách đã CheckIn, Còn nợ 1.984.000»; vòng tiêu điểm nằm TRONG viền (cách 2 px) để vùng cuộn không cắt | Không |
| Đổi tab không nháy | Tab + đường dẫn đổi NGAY; bảng giữ nội dung cũ mờ 180 ms (`.is-loading` của lõi) rồi thay — không khung xương, không nhảy bố cục (đúng tinh thần `stable-load`) | Không |
| Tiêu đề panel | KHÔNG nhắc lại tên Folio dạng thẻ: là ĐƯỜNG DẪN «P.103 › Folio 10 › Trang 1» (v2.6.13) + chip trạng thái phòng; huy hiệu «Đang ghi vào» bỏ ở khung này vì tab sáng + đường dẫn đã nói nơi ghi (E9) — giữ chữ «Bill đã huỷ chỉ để xem» khi bill HỦY | Không |
| Hộp mở từ panel | Dải «Ghi vào: P.103 › Folio 10 › Trang 1» chỉ đọc đúng Folio của tab đang chọn | Không |

**Vòng sửa viền (góp ý dev 2026-12-06 «Làm rõ viền lên, border right bỏ», ảnh khoanh đỏ) — LUẬT NÉT dùng chung T1 (cột Folio) và T2 (hàng Trang):**

| # | Yêu cầu của dev | Bản mẫu làm thế nào (token `--g-*`; không `!important`, không `::ng-deep` mới) |
|---|---|---|
| 1 | BỎ border-right của cột tab và vạch nhấn 3 px bên phải của tab chọn; đừng thay bằng vạch khác bên phải | Cột trái không còn là thẻ có viền (nền trong suốt, không kẻ bên phải); `g-tabs vertical` (nguồn của vạch 3 px + kẻ dọc) được thay bằng danh sách tab của bản mẫu nên không còn vạch nhấn |
| 2 | Tab chọn: viền RÕ ~2 px primary ở TRÊN · TRÁI · DƯỚI, không viền phải, nền = nền panel, viền trái của panel «hở» đúng đoạn cao của tab; viền trên / dưới nối thẳng viền panel, không bậc thang / khe / viền kép | `.fo-tab.is-sel`: nền `--g-color-surface`, viền `--g-color-primary` (1 px thật + `inset box-shadow` 1 px = 2 px, bề dày thật không đổi), `border-inline-end-width: 0`. Cột trái đè lên viền trái của panel đúng 1 px (`margin-inline-end: -1px`) nên nền tab chọn che đúng nét đó; hai nét ngang của tab kết thúc ở cột pixel của viền panel (chữ T, không khe, không kép) |
| 3 | Tab khác: nền trũng nhạt, viền mảnh trung tính đủ bốn cạnh (kể cả cạnh phải chạm panel — hộp kín như hình phác) | `.fo-tab`: `--g-color-surface-container` + `1px solid --g-color-outline-variant`; tab kề nhau chồng 1 px (`margin-block-start: -1px`) nên giữa hai tab chỉ còn MỘT nét; cạnh phải trùng đúng cột pixel của viền panel nên liền một nét |
| 4 | Chiều cao tab chọn = tab thường; focus-visible rõ; hover tab thường nhẹ | Chiều cao không đổi (viền thật vẫn 1 px, nét thứ hai là `inset box-shadow`; ở T2 tab chọn bù 1 px đệm dưới). Tiêu điểm: vòng 2 px primary TRONG viền (`outline-offset: -4px`) thay vòng ngoài — vòng ngoài bị vùng cuộn của cột cắt ở mép trái. Hover: nền `--g-surface-primary-subtle` |
| 5 | Cùng luật cho T2 (hàng tab Trang ngang): tab chọn viền rõ trên / trái / phải, KHÔNG viền dưới | `.fo-t2tab.is-sel`: viền primary trên · trái · phải, `border-block-end-width: 0`, nền bề mặt; hàng đè lên nét viền TRÊN của khung thân đúng 1 px nên tab chọn thông xuống khung thân; tab thường nền trũng + viền mảnh, nét dưới của chúng chính là nét trên của khung thân. Đã bỏ `g-tabs variant="folder"` (viền chọn của lõi mảnh, tab thường không nền) |
| 6 | Nếu `g-tabs vertical` không đạt mà không dùng `!important` / `::ng-deep` mới: dựng danh sách `role="tablist"` trong parts, chỉ token; ghi GAP + NÂNG LÊN LÕI | Đã dựng như vậy (T1 ~25 dòng scss, T2 ~10 dòng); GAP 1–2 + NÂNG LÊN LÕI mục 4 ở v2.6.9 |
| 7 | Kiểm: ảnh phóng vùng biên tab–panel ở 1366 và 1920; đọc ảnh; ca tab chọn ĐẦU danh sách (Sổ quỹ chung), CUỐI danh sách, ca `many` (cuộn); ghi giống / khác hình phác | Bảng «Kết quả kiểm viền» ngay dưới |

**Kết quả kiểm viền (đã đọc ảnh `ui-snap` + ảnh phóng 3× / 10× cắt từ chính ảnh đó; ảnh phóng chỉ dùng để đọc, không lưu vào kho):**

| Ca (`?view=folio&layout=tabs&state=…`) | Bề rộng | Tab chọn | Thấy gì | Kết luận |
|---|---|---|---|---|
| `default` — Folio ở GIỮA danh sách | 1366 · 1920 | «P.103 · Folio 10» | Viền primary 2 px trên · trái · dưới; phải hở thông panel; không còn kẻ dọc bên phải cột ngoài đoạn tab thường; ảnh phóng 10× chỗ biên: hai nét ngang kết thúc đúng cột pixel của viền panel, viền panel mất đúng chiều cao tab, không khe, không viền kép | đạt |
| `main` — tab chọn ĐẦU danh sách | 1366 | «Sổ quỹ chung» | Nét trên của tab đóng kín ở đầu danh sách; viền panel phía trên vẫn chạy tới góc panel (cột đầu cột có phần tìm · lọc nằm trên) | đạt |
| `default` + bấm tab CUỐI (`.fo-vtabs [role="tab"]:last-child`) | 1366 · 1920 | «P.302 · Folio 13» | Nét dưới của tab đóng kín ở cuối danh sách, đường dẫn đổi «P.302 › Folio 13 › Trang 1»; viền panel tiếp tục bên dưới | đạt |
| `many` (16 Folio, trang 1 có 10 tab, cột cuộn) | 1366 · 1920 | «P.103 · Folio 10» | Thanh cuộn nằm bên trái, tab chọn vẫn chạm panel (không bị thanh cuộn đẩy ra); phân trang «1 - 10 / 16» ở chân cột | đạt (1920 không cần cuộn) |
| `many` + bấm tab cuối trang (`:last-child`) | 1366 | «P.202 · Folio 18» | Cột tự cuộn tới tab cuối, nét dưới đóng kín sát chân vùng cuộn | đạt |
| T2 — `default` (Trang 1 chọn), `deep` (Trang 2 chọn), `cancelled` (tab Đã huỷ chọn cuối hàng) | 1366 (+1920 default · deep) | «Trang …» · «Đã huỷ» | Tab chọn: primary 2 px trên · trái · phải, KHÔNG viền dưới, nối thông xuống khung thân; tab thường nền trũng + viền mảnh; ảnh phóng 3× không thấy khe 1 px ở chân tab chọn; icon «Đã huỷ» làm tab cao hơn ⇒ đã ép các tab cùng cao (`align-items: stretch`) | đạt |

**Phương án 2 — dãy thẻ rời (`?layout=cards`):** giữ nguyên bản vòng 5 (thẻ `g-card--pick` 320 px, huy hiệu «Đang ghi vào …»). Không đổi gì ngoài việc dùng chung danh sách đã lọc / phân trang.

**Giống / khác hình phác của dev (sau vòng sửa viền; so ảnh `folio-sample-folio-t-default` · `folio-sample-folio-t-main` · `folio-sample-folio-t-last` · `folio-sample-folio-t-many` với hình phác `1.png`):**

| | Hình phác dev | Bản mẫu | Giống / khác |
|---|---|---|---|
| Hình khối | Cột ô dọc ghép khung lớn bên phải | Cột tab 281 px ghép panel; cột và panel chung một mép | **giống** |
| Tab đang chọn: mở về phía panel | Mở; viền trên và dưới chạm thẳng viền khung; khung mất đoạn viền trái | Mở; hai nét ngang kết thúc đúng cột viền panel; viền panel mất đúng đoạn cao của tab; không vạch nhấn / kẻ dọc bên phải | **giống** |
| Tab đang chọn: nét viền | Đen đậm | Primary 2 px (trên · trái · dưới) | **giống** về độ rõ (màu theo theme) |
| Tab đang chọn lồi ra trái | Có (ô «P101» nhô trái ~12 px) | Không nhô: cùng mép trái với tab khác; chỉ viền dày hơn | **khác** (cố ý: cột có vùng cuộn cắt ngang nên phần nhô sẽ bị cắt; viền 2 px thay chỗ «nhô» để chọn vẫn nổi) — dev bảo thì thêm đệm trái |
| Các tab khác | Hộp xám bốn cạnh, rời nhau, cạnh phải chạm khung | Hộp nền trũng + viền mảnh bốn cạnh, cạnh phải chạm khung; hai tab kề nhau dùng chung MỘT nét (không có khe giữa hai hộp) | **giống** (khác nhỏ: liền nhau, không hở) |
| Nội dung ô | Chỉ tên phòng | Hai dòng: tên + chip trạng thái phòng + chip dư nợ (để không phải mở tab mới biết ai còn nợ) | **khác** (thêm thông tin; dev duyệt hay bỏ ở câu hỏi 1) |
| Ô đầu (nét ngang) | Ô khác loại | MAIN / «Sổ quỹ chung» đứng đầu, icon ví | **giống** (diễn giải [NEEDS CONFIRMATION]) |

**GAP lõi + NÂNG LÊN LÕI của khung tab dọc (giả thuyết; chỗ đã tìm: `src/Core/FE/platform/ui/tabs/g-tabs.component.{ts,html}` · `theme/styles/_custom.scss` mục «VARIANT H: tabs-vertical» dòng ≈ 3625–3760 và «VARIANT C: tabs-folder»):**
1. Lõi chỉ có `vertical` kiểu «kẻ dọc bên phải cột + nền primary-container» và `folder` NGANG; chưa có «folder dọc liền khối» (tab chọn hở về phía nội dung, tab thường hộp kín) ⇒ bản mẫu dựng danh sách `role="tablist"` riêng (không `!important`, không `::ng-deep` mới). NÂNG LÊN LÕI: `variant="folder"` + `vertical` với luật nét ở bảng trên (tab chọn viền primary 2 px trên · trái · dưới, tab thường nền trũng + viền mảnh), và cho `folder` NGANG cùng luật (tab chọn viền primary, tab thường có nền).
2. Vạch nhấn 3 px bên phải và kẻ dọc `border-right` của `vertical` đặt bằng `!important` ⇒ không tắt được từ ngoài; chính chúng bị dev gạch bỏ. NÂNG LÊN LÕI: biến `--tabs-vertical-indicator` (tắt / đổi màu) và `--tabs-vertical-divider`.
3. Lõi không xử lý phím mũi tên LÊN / XUỐNG (Material chỉ ngang) và không đặt `aria-orientation="vertical"` ⇒ bản mẫu tự viết `onTabKeys` (~10 dòng) + khai thuộc tính trong mẫu. NÂNG LÊN LÕI: tự làm khi `vertical`.
4. Nhãn tab tuỳ biến của `g-tabs` nằm trong vùng `pointer-events: none` ⇒ `title` / tooltip KHÔNG hiện. NÂNG LÊN LÕI: `GTabDef.tooltip`. (Danh sách của bản mẫu có `title` nên không vướng.)
5. Thanh cuộn của cột tab chiếm bề ngang bên trong ⇒ tab chọn không chạm panel khi có cuộn; bản mẫu đặt thanh cuộn bên trái bằng `direction: rtl`. NÂNG LÊN LÕI: `scrollbar-gutter` / thanh cuộn phủ (overlay) cho cột tab.
6. Nhãn 2 dòng cần `.g-tab-stack` + `small`; chip (`g-badge`) trong nhãn phải tự canh — lõi chưa có mẫu «tab 2 dòng có chip».

#### v2.6.13 Phân cấp / lồng tầng — người dùng luôn biết mình ở tầng nào (dev, 2026-12-06: «tôi lo dữ liệu các trang lồng nhau nhiều, sợ khách hàng không nhìn được»)

> **Chẩn đoán:** dữ liệu của Màn Folio lồng 4 tầng — Folio (phòng / sổ quỹ chung) → Trang (bill 1…99, HỦY) → giao dịch → dòng điều chỉnh / hộp Chi tiết. Màn thật và bản mẫu vòng 5 vẽ MỖI tầng một kiểu khác nhau (thẻ rời, nút viên, bảng, dòng ngang hàng, hộp nổi) nên khó thấy quan hệ cha–con. Tab dọc liền khối chỉ giải tầng đầu; mục này thiết kế CẢ chuỗi. Mọi quy tắc dưới đây là [AI-PROPOSED] trừ khi ghi nguồn; chỗ ngoài SRS đã ghi ở bảng v2.6.2 (M1.21–M1.23, M2.9) và v2.6.4 (E9, E10).

**Bản đồ tầng** (cha bao con; MỘT ngôn ngữ hình thức cho mỗi tầng, không có kiểu thứ tư):

```
T1  Folio        TAB DỌC liền khối với panel          «P.103 · Folio 10» · «Sổ quỹ chung»       danh sách role="tablist" của bản mẫu (cột trái)
 └─ T2  Trang    TAB NGANG liền khung thân (cùng luật nét) «Trang 1 · 1.830.000» · «Đã huỷ»       danh sách role="tablist" của bản mẫu (đầu khung thân)
     └─ T3  Giao dịch   DÒNG BẢNG                       «Ăn sáng buffet … 1.100.000»              g-simple-table
         └─ T4  Điều chỉnh / Chi tiết   DÒNG CON thụt + vạch nối + ↳ + nhãn «Điều chỉnh»          cùng bảng; hộp Chi tiết = xem MỘT dòng T3 / T4
Đường dẫn luôn hiện (tiêu đề panel · dải «Ghi vào» · tiêu đề hộp Chi tiết):  P.103 › Folio 10 › Trang 2
```

| Tầng | Ngôn ngữ hình thức | Vì sao | Control lõi / lớp |
|---|---|---|---|
| T1 Folio | Tab dọc, tab chọn cùng nền panel (liền khối); nhãn 2 dòng | Tầng gốc: một khối ngăn «Folio nào» với «trong Folio đó có gì» | danh sách `role="tablist"` của bản mẫu (v2.6.12, vì lõi không tắt được vạch nhấn / kẻ dọc) |
| T2 Trang | Tab ngang liền khung thân, tab chọn cùng nền khung thân bên dưới — CÙNG ẩn dụ «tab liền khối» như T1 (đã xoay 90°) | Bill là con của Folio: tab nằm TRONG panel của tab cha | danh sách `role="tablist"` của bản mẫu, CÙNG luật nét với T1 (viền chọn primary 2 px, hở xuống khung thân) |
| T3 Giao dịch | Dòng của bảng | Lá thông thường | `g-simple-table` |
| T4 Điều chỉnh | Dòng con: thụt MỘT cấp + vạch nối trái màu info + ↳ + nhãn «Điều chỉnh» + nền info nhạt (`rowTone`) | Con của dòng T3 ngay trên nó | `.fo-cell2--adj` (scss 1 dòng) + `rowTone` |

**Quy tắc thu gọn (giảm tầng phải nhìn):**
1. **T2:** Folio chỉ có MỘT bill (Trang 1) và không có giao dịch HỦY ⇒ KHÔNG vẽ hàng tab; «Trang 1» nằm trong đường dẫn + nút «+ Trang mới». Hàng tab chỉ hiện khi có ≥ 2 trang, hoặc đang xem trang HỦY / trang mới chưa có giao dịch, hoặc có giao dịch ở trang HỦY. Công tắc «Hàng Trang: Chỉ khi cần | Luôn hiện» ở thanh dev (`?pages=auto|always`) để dev so (C8). [AI-PROPOSED]; SRS dòng 159 nói hàng chip «Trang» ⇒ LỆCH-chưa-duyệt.
2. **T4:** điều chỉnh LUÔN hiện ngay dưới giao dịch gốc (không giấu sau nút mở). Tối đa MỘT cấp thụt: điều chỉnh của điều chỉnh (`ReferentId` trỏ vào một dòng điều chỉnh) vẫn xếp PHẲNG dưới gốc đầu tiên của chuỗi — bản mẫu lần theo `ReferentId` tới gốc. Gốc có hơn 3 điều chỉnh: hiện 3 dòng + nút «+n dòng điều chỉnh» (gấp / mở, `aria-expanded`). Điều chỉnh mà gốc không có trên trang đang xem: coi như dòng thường (không thụt).
3. **T1:** quá 10 Folio ⇒ phân trang 10 (R-08-01-3) + cột cuộn; lọc / tìm không làm mất tab sáng (chọn Folio đầu của trang).
4. **Hộp mở từ Màn Folio** (Thêm dịch vụ · Thanh toán · Điều chỉnh · Chi tiết) dùng CÙNG định dạng đường dẫn: dải «Ghi vào: P.103 › Folio 10 › Trang 1»; Chi tiết: «Giao dịch #3101 trong P.103 › Folio 10 › Trang 1». Pill «Đang ghi vào» riêng bỏ ở khung tab dọc vì thừa (E9); giữ ở khung thẻ rời.
5. **Không hộp chồng hộp:** từ Chi tiết, mở giao dịch liên kết (đối ứng / thay thế / điều chỉnh) thay nội dung TRONG cùng hộp, có nút «‹ Quay lại giao dịch #…» (lùi nhiều bước). Hộp ghi không mở hộp con. (Hộp Chi tiết / ghi mở trên Màn Folio là cấu trúc hộp của màn thật — không đổi.)

**Tự kiểm «NHÌN NĂM GIÂY»** — chỉ nhìn ảnh, trả lời ba câu: (1) đang ở Folio nào? (2) Trang nào? (3) giao dịch này của Folio / Trang nào và có điều chỉnh gì? Nhìn từng ảnh ở 1366 và 1920 rồi ghi «đạt» hay «chưa đạt vì…»:

| Ca (`?view=folio&state=`) | Bề rộng | (1) Folio nào? | (2) Trang nào? | (3) Giao dịch thuộc Folio / Trang nào, điều chỉnh gì? | Kết quả |
|---|---|---|---|---|---|
| `default` (P.103, 2 trang + HỦY) | 1366 · 1920 | Tab dọc «P.103 · Folio 10» sáng, liền khối với panel + tiêu đề «P.103 › Folio 10 › Trang 1» | Tab «Trang 1 · 1.830.000» sáng, liền khung bảng; tiêu đề nói lại «Trang 1» | Bảng nằm ngay dưới tab sáng, 7 dòng không có điều chỉnh. Ở 1366 dòng thứ 7 bị mép cuộn che nửa (thanh cuộn hiện, không làm lẫn tầng) | **đạt** cả hai |
| `deep` (Folio 10 · Trang 2 · gốc có 2 và 3+1 điều chỉnh) | 1920 | như trên, «Trang 2» sáng | Tab «Trang 2 · 135.350» sáng + tiêu đề «› Trang 2» | 8 dòng đủ; điều chỉnh thụt một cấp, vạch nối + ↳ + nhãn «Điều chỉnh», nền nhạt; gốc «Đưa đón sân bay» có 3 dòng + «+1 dòng điều chỉnh» thấy luôn | **đạt** |
| `deep` | 1366 | như trên | như trên | Dòng điều chỉnh thứ ba của «Đưa đón sân bay» bị mép cuộn cắt, nút «+1 dòng điều chỉnh» nằm dưới nếp cuộn ⇒ phải cuộn một dòng mới biết còn điều chỉnh | **chưa đạt một phần** (1, 2 đạt; 3 cần cuộn). Không sửa được bằng bố cục: khung 1366×768 chỉ chứa ~7 dòng cao 49 px — nêu ở ca-sâu để dev biết |
| `deep` + «Hàng Trang: Luôn hiện» | 1366 | như trên | như trên | như dòng trên | như dòng trên |
| `many` (16 Folio) | 1366 · 1920 | Tab dọc sáng «P.103 · Folio 10» + tiêu đề; cột có thanh cuộn + «1 - 10 / 16» + mũi tên trang | Tab «Trang 1» sáng + tiêu đề | Bảng 7 dòng của Trang 1 | **đạt** cả hai. Ca Folio sáng ở CUỐI trang (`folio-t-many-last`, bấm tab cuối): cột tự cuộn tới tab, tab «P.202 · Folio 18» thấy rõ, đường dẫn «P.202 › Folio 18 › Trang 1» — **đạt** |
| `switched` (đổi sang P.105, một bill) | 1366 · 1920 | Tab dọc «P.105 · Folio 11» sáng + «P.105 › Folio 11 › Trang 1» | KHÔNG vẽ hàng tab (một bill); «Trang 1» nằm trong đường dẫn, kèm «+ Trang mới» | 3 dòng của Folio 11 | **đạt** (bớt một tầng đúng như yêu cầu 3) |
| `switched` + «Luôn hiện» | 1366 | như trên | Hàng «Trang 1 · 0» + «Đã huỷ» hiện lại | như trên | **đạt** (công tắc đối chứng) |
| `main` (Sổ quỹ chung có thanh toán) | 1366 | Tab dọc «Sổ quỹ chung» sáng + «Sổ quỹ chung › Trang 1» | «Trang 1» trong đường dẫn, không hàng tab | Dòng «Đặt cọc tiền mặt −500.000» thuộc sổ quỹ chung; cột Phòng «—» | **đạt** |
| `cancelled` (xem bill HỦY) | 1366 | Tab dọc P.103 sáng | Tab «Đã huỷ» sáng + «P.103 › Folio 10 › Đã huỷ» + dòng «Bill đã huỷ chỉ để xem», nút ghi mờ | Dòng «Ăn sáng buffet [Đã huỷ]» + lý do | **đạt** |
| `adjusted` (một giao dịch có điều chỉnh) | 1366 | như default | như default | Dòng ↳ «Điều chỉnh −110.000» thụt dưới «Ăn sáng buffet»; ghi chú bị «…» ở 1366 nhưng nhãn + số + vị trí đủ hiểu | **đạt** |
| `selection` (chọn 3 dòng) | 1366 | như default | như default | Thanh «Đã chọn 3 giao dịch» nằm TRONG khung bảng, không giống tầng khác | **đạt** |
| `long` (tên phòng dài, nhiều phòng nối thông, thêm chip «Đóng sổ») | 1366 | Tên phòng cắt «…» (đủ chữ ở `title` và ở đường dẫn khi chọn); tab sáng «P.103 · Folio 10» thấy ngay | không đổi | không đổi | **đạt** (ảnh chụp lại sau khi sửa: hết mũi tên cuộn ngang, chip xuống hàng thay vì cắt giữa chữ) |
| Hộp «Thêm dịch vụ» mở sau khi ĐỔI TAB (`folio-t-switch-post`: bấm tab P.105 rồi «Thêm dịch vụ»; `folio-t-t2-post`: bấm tab «Trang 3» rồi «Thêm dịch vụ») | 1366 | Dải «Ghi vào: **P.105 › Folio 11 › Trang 1**» chỉ đọc, đúng Folio của tab vừa bấm | Dải «Ghi vào: P.103 › Folio 10 › **Trang 3**» đúng bill vừa bấm | Hộp Chi tiết (`detail · net`): tiêu đề «Giao dịch #3104 trong P.103 › Folio 10 › Trang 1» | **đạt** (cả hai hộp ghi theo tab, không có ô chọn Folio / Trang để quên; Chi tiết nói giao dịch thuộc tầng nào ngay ở tiêu đề). Chi tiết «‹ Quay lại giao dịch #…» xem dòng kế |
| Hộp Chi tiết · mở giao dịch liên kết (`detail-nav`: ca `adjusted` mở #3101 → bấm «Mở giao dịch 3107» → bấm «Quay lại giao dịch #3101») | 1366 | tiêu đề «Giao dịch #3107 trong P.103 › Folio 10 › Trang 1» | cùng Trang 1 (chip «Trang 1» ở tiêu đề) | Nội dung thay TRONG cùng một hộp (không hộp chồng), «‹ Quay lại giao dịch #3101» nằm đầu thân hộp; thân hộp tự cuộn về đầu để thấy nút (đã sửa sau lần chụp đầu, nơi nút nằm ngoài khung vì hộp còn cuộn giữa) | **đạt** |

**Lệch SRS của mục này:** M1.10 (tab dọc thay thẻ xếp dọc — LỆCH-có-duyệt, dev đề xuất), M1.22 (hàng tab «Trang» chỉ khi cần — LỆCH-chưa-duyệt), M1.23 (điều chỉnh dưới gốc, thụt, thu gọn — LỆCH-chưa-duyệt), M1.21 / M2.9 (đường dẫn; Chi tiết thay nội dung — SRS-im-lặng). **GAP lõi:** xem v2.6.12 (mục 1–6) và v2.6.9; riêng T2: lõi có `folder` ngang nhưng không có khe «nút cuối hàng» (nút «+ Trang mới» đặt tuyệt đối ở cuối hàng — NÂNG LÊN LÕI: khe `[tabs-end]`); riêng T4: lõi chưa có lớp «dòng con» cho `g-simple-table` (NÂNG LÊN LÕI: `rowIndent` + vạch nối).

#### v2.6.11 Kiểm tích luỹ — bản v2.6 đối chiếu TỪNG dòng «Yêu cầu UI của dev (tích luỹ)» (bảng đầu tệp)

| Dòng | Yêu cầu (rút gọn) | Bản v2.6 thoả thế nào | Kết quả |
|---|---|---|---|
| 1 | Thiết kế lại M1 theo nghiệp vụ, dễ dùng; tự chụp ảnh tự kiểm | M1 = bản sao kiến trúc màn thật (v2.3, #51); các ca M1 (khung tab dọc: default · many · long · deep · main · empty · cancelled · loading · error · selection · switched · adjusted, + «Luôn hiện» + thẻ rời đối chứng) có ảnh 1366, ca chính thêm 1920 — v2.6.7 | thoả |
| 2 | «Mỗi giao dịch có cấu hình giảm giá (số tiền / %) rồi chia ⇒ con số cuối»; hộp Điều chỉnh có bảng xem trước + hộp Chi tiết có khối tính | Điều chỉnh: bảng xem trước ngay dưới ô Lý do (A4); Chi tiết: «Điều chỉnh đã ghi» + «Số cuối» TRONG nhóm «Tiền» của M2 (Đ4) thay khối «Cách tính» riêng — theo SRS M2 (v2.6.1) | thoả; **khác vòng 2**: không còn khối «Cách tính» riêng (dev vòng 5: theo SRS + màn thật) — chờ dev xác nhận |
| 3 | Chuỗi giảm → chia → số cuối phải hiện ở MÀN FOLIO (bảng giao dịch M1) | Bảng M1 giữ cột của màn thật: «Giảm giá» (đã chia) + «Tổng» (số cuối) + dòng điều chỉnh gắn gốc (↳, nền info, số âm xanh) ở ca `adjusted`; **cột «Số cuối» riêng của v2.5.1 BỎ** vì màn thật không có | thoả một phần — **CHỜ DEV**: có muốn thêm cột / nhãn «Số cuối» ở bảng M1 không (mặc định: không, giữ cột màn thật) |
| 4 | Màn Folio gồm List · Chi tiết · Thêm dịch vụ; Folio đang chọn là nơi ghi, ít ô nhất | Có đủ List, M1, Chi tiết, Điều chỉnh, Thêm dịch vụ, Thanh toán; Đ1 + Đ2: không còn ô Folio đích / Trang, dải «Ghi vào» chỉ đọc; số ô ở v2.6.8 | thoả |
| 5 | Dev không duyệt vòng 4: vẽ lại List, M1, Chi tiết, Điều chỉnh như màn thật; chỉ giữ hai hộp nhập | Bốn khối là bản sao kiến trúc, khác ở Đ1–Đ4 (đánh «mới, chờ dev duyệt»); bảng giống / khác từng khối ở v2.6.7a; hai hộp nhập mở như hộp thật phủ lên M1 | thoả; **hộp Điều chỉnh chưa so ảnh màn thật** (không chụp được) — chỉ so bằng mã |
| 6 | Theo thiết kế SRS ban đầu, không tự nghĩ | Bảng «SRS ↔ Bản mẫu ↔ Màn thật» 47 dòng (v2.6.2): KHỚP 21 · LỆCH-có-duyệt 11 · LỆCH-chưa-duyệt 8 · SRS-im-lặng 7; mâu thuẫn C1–C9 (v2.6.3, thêm C7–C9 từ tab dọc / tầng); đề xuất mới tách ở v2.6.4 | thoả |
| 7 | Hình thức thô và khô, không hợp Material | v2.6.10: đĩa icon tô nhạt, thẻ chọn có vạch + bóng, dải số dư tông, pill có icon, bảng nguồn `g-simple-table`; còn thô ở đâu + GAP lõi ghi thật | thoả một phần — ghi rõ chỗ còn khô |
| 8 | Hình phác tay của dev: «Có làm dạng tab như này được không, thì nó sẽ rõ ràng hơn» (tab dọc liền khối) | Phương án CHÍNH của khung «Màn Folio» (`?layout=tabs`): danh sách tab dọc của bản mẫu (viền chọn primary 2 px trên · trái · dưới, hở về phía panel), nhãn 2 dòng, MAIN đứng đầu, giữ tìm · lọc · chip · phân trang 10 của SRS; thẻ rời giữ ở `?layout=cards`; ca `many` / `long` / `deep`; giống / khác hình phác ở v2.6.12 | thoả một phần — khác hình phác: tab chọn không nhô ra trái, thêm chip trạng thái + dư nợ trong nhãn; CHỜ DEV chọn tabs hay cards |
| 9 | «Tôi lo dữ liệu các trang lồng nhau nhiều, sợ khách hàng không nhìn được» ⇒ tiêu chí số một: luôn biết mình ở tầng nào | Bản đồ tầng T1–T4 + một ngôn ngữ hình thức mỗi tầng; đường dẫn «P.103 › Folio 10 › Trang n» ở tiêu đề panel, dải «Ghi vào», tiêu đề Chi tiết; hàng «Trang» chỉ khi cần; điều chỉnh dưới gốc thụt một cấp, gấp khi > 3; Chi tiết thay nội dung trong cùng hộp + «Quay lại»; ca `deep`; bảng «nhìn năm giây» ở v2.6.13 | thoả theo bảng «nhìn năm giây»; chỗ «chưa đạt» ghi thật ở đó |
| 10 | «Làm rõ viền lên, border right bỏ» (ảnh khoanh đỏ: kẻ dọc bên phải cột Folio + vạch 3 px bên phải tab chọn) ⇒ bảy ý của coordinator: bỏ kẻ dọc + vạch nhấn; tab chọn viền primary 2 px trên · trái · dưới, hở về phía panel; tab thường nền trũng + viền mảnh bốn cạnh; chiều cao không đổi, focus-visible, hover nhẹ; cùng luật cho T2; dựng danh sách tablist nếu lõi không đạt; kiểm ảnh phóng 1366 · 1920 các ca đầu / cuối / `many` | Cột trái không còn thẻ có viền; `g-tabs vertical` được thay bằng danh sách tablist của bản mẫu (GAP 1–2); luật nét ở v2.6.12 «Vòng sửa viền» (bảng 7 ý) + bảng «Kết quả kiểm viền» + «Giống / khác hình phác» | thoả (đã đọc ảnh các ca đầu · giữa · cuối · `many` · T2); khác hình phác: tab chọn không nhô ra trái |


> **Lý do chạy dù prompt 31 còn `chua-sinh`:** `_plan/prompts/31-Folio.md` giữ `trang_thai: chua-sinh` vì còn đợt 3 (decisions #1, #19), nhưng M1, M5, M10 ĐÃ CÓ MÃ từ đợt 1–2 (`FE/src/app/features/main/folio/{main,post-service,payment}`) ⇒ điều phối cho trả nợ ba màn này (`/ui-design Folio --tra-no`, 2026-12-01). Các màn nợ khác của `ui-debt.md` KHÔNG thuộc lượt này.
>
> **Trạng thái:** đề xuất của `pt-ui` 2026-12-01 — CHỜ dev duyệt (câu hỏi duyệt Q-64; `[dev duyệt …]` chỉ ghi sau khi dev nói «chốt»). Nguồn: `features/F-08-01` (mục Giao diện M1, UI-08-01-1…10, R-08-01-*), `F-08-02` (M1 = màn M5 của module, UI-08-02-1…8), `F-08-03` (M1 = màn M10, UI-08-03-1…8) — đọc bằng `feature-section.mjs --for fe`; `screens.yaml` (FolioMain · FolioPostServiceForm · FolioPaymentForm); `_session/decisions.md` (#1–#38, A-110, A-111); `ui-debt.md`; luật `_bmad/custom/fe/ux/**` (ux-global U1–U24, kinds detail-dialog · form-dialog · multi-tab-dialog «Khung 1·2» · master-detail-dialog); `fe-ui-catalog.yaml`; `fe-control-inputs.md`; `platform/CHANGELOG.md` 2.33–2.37; mã lõi `platform/ui` + `theme/styles/_custom.scss`. Mẫu nhất quán: `features/main/hotel/edit` (dải `g-card--band`, hộp `xl` + footer — dev 2026-11-22), `reservation/detail` (`ct-info table`), `hotel.component` (`g-status-chips`).
> **Nhìn ảnh thật: KHÔNG** — thiết kế từ mô tả đã duyệt + mã đang có + mẫu sống của lõi, chưa nhìn ảnh.
> **Chế độ:** TRẢ NỢ — GIỮ NGUYÊN tên trường, route (không có route riêng), API (23 endpoint), quyền (`Folio/*`), luật nghiệp vụ, khoá / `RequestId` / `ExpectedDate`, cấu trúc modal (M1 `dialog-fullscreen`, M5 `dialog-xl`, M10 `dialog-lg`); chỉ đổi TRÌNH BÀY.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|
| M1 Màn Folio của đơn (`FolioMain`, UI-08-01-1, UI-08-01-2) | detail-dialog nhiều khối + lưới con + khung 1·2 không có mẫu `ux/kinds` | 7 ô tổng hợp · 9 ô lọc (4 thẻ Folio + 4 bảng + 1 tìm) · 2 danh sách (thẻ Folio 10/trang, giao dịch 50/trang) · 15 nút ghi / hành động |
| M5 Thêm giao dịch dịch vụ (`FolioPostServiceForm`, UI-08-02-1) | ô phụ thuộc (phòng theo `RequireRoom`, giá khoá theo `IsAllowEditPrice`, lý do sửa giá, chiết khấu loại trừ nhau) + lưới con (bảng sản phẩm `BillType` 1) | 10 ô · 3 nhóm (đề xuất) · 1 bảng con |
| M10 Hộp thanh toán (`FolioPaymentForm`, UI-08-03-1) | ô phụ thuộc (mã tham chiếu bắt buộc theo dịch vụ, trần theo loại) + 4 loại theo nút + số dư trước / sau | 6 ô · 1 lưới (không chia nhóm — C30) |

## 1. Người dùng và việc chính
- **Actor:** THU_NGAN — Thu ngân (luồng phẳng: lễ tân cũng dùng; A-22, D12). Màn M1 mở suốt ca ở quầy, nhiều lần mỗi giờ; M5 / M10 là hộp ghi tiền mở chồng lên M1.
- **Việc chính:** (1) nhìn ngay ĐƠN còn nợ bao nhiêu và bill nào nợ (M1); (2) ghi dịch vụ / bán sản phẩm (M5, có «Lưu và thêm mới» để ghi liên tiếp); (3) thu tiền / đặt cọc / hoàn tiền / công nợ đối tác, thường «thu đủ số dư» (M10); (4) chọn dòng để huỷ / chuyển / điều chỉnh.
- **Tần suất:** nhập nhanh nhiều lần, bàn phím là chính; màn hình quầy 1280–1920 px, laptop 1366×768 hay gặp.
- **Lỗi hay gặp (từ bảng Ngoại lệ của F-08-02 / F-08-03):** ghi nhầm bill / Folio (Folio đóng sổ — `FOLIO_CLOSED`), quên mở ca khi thu tiền mặt (`CA_CHUA_MO`), thiếu mã tham chiếu (`PAYMENTREF_REQUIRED`), hoàn tiền / công nợ vượt trần (`REFUND_CAP` / `RECEIVABLE_CAP`), sửa giá không ghi lý do (`REASON_REQUIRED`), ngày hệ thống đổi giữa chừng (`ERR-DAY`), bấm hai lần (`ERR-DUP` — đã có RequestId).

## 1b. Bối cảnh và chuẩn ngành
- **Loại phần mềm:** PMS khách sạn (PRD Folio §0: «sổ cái chỉ ghi thêm», tiền mặt gắn ca MOD-10, dữ liệu theo khách sạn). **Ngữ cảnh:** quầy lễ tân đông khách, thao tác bàn phím, hộp ghi tiền phải nhanh nhưng không được ghi nhầm; M1 tự làm mới 5 / 20 giây (R-08-01-15) nên bố cục không được nhảy.
- Mẫu thiết kế của phần mềm CÙNG LOẠI `[AI-PROPOSED]` (hiểu biết chung về PMS; không viện dẫn sản phẩm cụ thể):

| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được ở khung này? | Cách áp dụng / vì sao không |
|---|---|---|---|
| Cửa sổ Folio chia trái (danh sách Folio / phòng + số dư) – phải (các «cửa sổ bill» + lưới bút toán) | Thấy cả đơn và bill đang làm trong một màn, không mất ngữ cảnh | Có | `.g-split` + `.g-pick-list` + `g-card--pick` (lõi theme) — đúng mã hiện có; chỉ sắp lại hàng và khối |
| Số dư luôn nhìn thấy, có màu + CHỮ nói nghĩa («khách còn nợ / khách thừa / đã cân») | Thu ngân đọc trong 1 giây, không chỉ dựa màu | Có | `g-stat-tile--error/--warn/--primary` + nhãn đổi theo dấu (ux-global §4 «màu không là tín hiệu duy nhất») |
| «Cửa sổ bill» là hàng thẻ / tab có số dư từng bill | Chọn bill bằng một lần bấm, thấy bill nào còn nợ | Có | `g-status-chips` (nhóm nút bật / tắt có `aria-pressed`, có số đếm) thay hàng `g-button` tự xếp |
| Hộp ghi phí: ô tìm mã dịch vụ → số lượng → giá (sửa giá phải có lý do) → ghi liên tiếp | Thuận tay, ít di chuột | Có | thứ tự ô theo luồng nhập; «Lưu và thêm mới» giữ dịch vụ (BR-M08-047) |
| Hộp thu tiền: chọn phương thức → nút «thu đủ số dư» → mã tham chiếu; hiện số dư trước / sau | Tránh tính nhẩm, tránh thu thiếu / thừa | Có | dải `ct-info` «Số dư hiện tại · Sau khi ghi» + nút «Tính số dư về 0 (số tiền)» ngay cạnh |
| Thao tác trên bút toán đã chọn (huỷ / chuyển / điều chỉnh) gom một chỗ ngay trên lưới | Không phải lên đầu cửa sổ tìm menu | Có | nút «Hành động (n) ▾» cuối thanh công cụ cột phải, nội dung bằng `gPopover` (đúng UI-08-01-5) |
| Phím tắt chức năng (ghi phí, thu tiền, lưu) | Quầy đông, bàn phím nhanh hơn chuột | **Chưa** | lõi KHÔNG có cơ chế phím tắt (đã tìm `platform/ui`: chỉ có phím trong control) ⇒ không tự gắn ở màn; đề xuất lõi (mục 5b) |
| Tổng thuế phí tính ngay trong hộp ghi phí | Thấy số khách phải trả trước khi lưu | **Đạt (dev 2026-12-03 — UI-08-02-9 (b))** | công thức chỉ ở BE (`FolioMath.Compute`, DEV CHỐT 5) ⇒ hiện tỷ lệ + kết quả sau khi ghi; dev quyết (UI-08-02-9) |

## 2. Thiết kế từng màn

### 2.1 M1 — Màn Folio của đơn (`detail-dialog` kiểu TRANG, `dialog-fullscreen`, KHÔNG footer — UL10; khung 1·2 bên trong)
**Thứ bậc thông tin:** (1) tiêu đề đơn + Người đặt (đầu hộp); (2) Tổng dư nợ + Tổng thanh toán (`ui.emphasis` của `screens.yaml`) ở hai ô đầu hàng số; (3) Folio đang chọn (cột trái) → bill đang chọn (hàng chip) → thao tác ghi → bảng giao dịch; (4) cấu hình, xoá thông tin khách: menu ⋮.

**Hình phác (1366 × 768, chiều cao thân ≈ 650 px):**
```
┌ [receipt_long] Folio · BK-000123 · Đoàn ABC   Người đặt: Nguyễn Văn A  [Tự chuyển ghi sang sổ quỹ chung]     [⟳] [🖨 In phiếu] [⋮] [×] ┐
│ ┌Tổng dư nợ──────┐┌Tổng thanh toán──┐┌Dịch vụ sử dụng┐┌Tiền phòng──┐┌Phí huỷ phòng┐┌Đền bù──┐┌Giảm giá (bill đang chọn)┐           │
│ │▌1.250.000 đ    ││ 3.000.000 đ      ││ 450.000 đ      ││ 3.800.000 đ ││ 0 đ         ││ 0 đ    ││ −100.000 đ               │           │
│ │ Khách còn nợ   ││ Công nợ ĐT: 0 đ  ││                ││             ││             ││        ││                          │           │
│ ┌─ Cột trái ≈ 380 px (tự cuộn) ───────┐ ┌─ Cột phải (bill + giao dịch) ──────────────────────────────────────────────────────┐│
│ │[!] Ngày hệ thống 19/11/2026 trễ 2   │ │ (Trang 1 · 1.250.000 đ  12)(Trang 2 · 0 đ  3)(Chưa tạo  0)(Huỷ  1)  [Σ Theo loại DV][👤 Thông tin khách] ││
│ │    ngày so với hôm nay.             │ │ [🔒 Đóng sổ]? [+ Thêm dịch vụ][Ghi khác ▾] │ [Thanh toán][Đặt cọc][Hoàn tiền][Công nợ][Thu chi khác ▾]   [Hành động (2) ▾] ││
│ │Tìm [Folio, phòng ][🔍] TT [Tất cả▾] │ │ Phòng [Tất cả▾] Dịch vụ [Tất cả▾] Từ ngày [__/__] Đến ngày [__/__] [Áp dụng] [Xoá lọc]                 ││
│ │(Dư nợ = 0 · 1)(Dư nợ < 0 · 0)(> 0 · 2)│ │ ☐  #  Dịch vụ                     Phòng  SL   Đơn giá     Tổng         Ngày HT     Người tạo   [👁]  ││
│ │┌MAIN · Sổ quỹ chung            0 đ ┐│ │ ☑  1  Tiền phòng                  101    1    800.000     880.000      20/11/2026  hethong     [👁]  ││
│ │└───────────────────────────────────┘│ │        Đêm 20/11 (ghi chú — một dòng mờ, title đủ chữ)                                            ││
│ │┏Folio 101 · P101         1.250.000 ┓│ │ ☐  2  Minibar [Điều chỉnh]        101    −1   15.000      −17.325      20/11/2026  thungan1    [👁]  ││
│ │┗Đang ở                             ┛│ │  … (thân bảng tự cuộn; tiêu đề + chân bảng đứng yên)                                             ││
│ │┌Folio 102 · P102               0 đ ┐│ │ Đã chọn 2 / tối đa 200 · [Bỏ chọn]                                « 1 2 3 »  50 dòng / trang      ││
│ │└Đã đặt · [Đóng sổ]                 ┘│ └─────────────────────────────────────────────────────────────────────────────────────────────────┘│
│ │ « 1 2 »  10 Folio / trang            │                                                                                                    │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
 Hành động (2) ▾ (gPopover, bẫy focus): Xem chi tiết · Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) · Chuyển trang · Chuyển FOLIO · ─── · Huỷ và ghi lại (đỏ) · Huỷ giao dịch (đỏ)
   mục khoá hiện CHỮ lý do ngay dưới nhãn (vd «Chọn đúng một giao dịch») — đọc được bằng bàn phím, không chỉ tooltip.
 Ghi khác ▾: Ghi đền bù · Giảm giá toàn đơn · ─── · (khoá, chữ «Làm ở đợt sau») Ghi dịch vụ theo số phòng · Tiền phòng hệ thống · Điều chỉnh sau Check-out
 Thu chi khác ▾: Thanh toán các bill còn số dư · Thanh toán thay khách bỏ đi (nhạy cảm, cuối)
 Σ Theo loại DV (gPopover): g-simple-table «Loại dịch vụ · Số giao dịch · Tổng» + hàng tổng
 ⋮ đầu hộp: Cấu hình Folio · ─── · Xoá thông tin khách của đơn (đỏ, cuối)
```
Ở 1280 px: cột trái ≈ 360 px, cột phải ≈ 860 px — thanh nút ghi xuống dòng tối đa một nút (flex-wrap của `.g-cluster`); ≤ 1100 px lõi tự xếp dọc (`.g-split` @media).

**Khối và control (thứ tự DOM = thứ tự Tab)**
| # | Khối | Phần tử | Control (tên thật) | Tham số | Nhãn VI / khoá | Ghi chú | Nguồn |
|---|---|---|---|---|---|---|---|
| 1 | Đầu hộp | Tiêu đề | `g-dialog-header [title]` | `icon="receipt_long"` | `folioMainTitle` «Folio · {ref} · {name}», phần nào trống thì bỏ cả dấu ngăn | giữ | F-08-01 M1 |
| 2 | Đầu hộp | Người đặt + nhãn tự chuyển sổ | slot `[title-suffix]` của `g-dialog-header` (ui/dialogs 2.8.0) | `span.g-text--muted` + `.g-badge.g-badge--info` | `folio.main.orderer` · `folio.main.autoMove` | bỏ hàng `<p>` riêng ⇒ lấy lại ≈ 40 px (E4: «đầu hộp tối đa hai dòng, bỏ dòng phụ») | E4 · U4 |
| 3 | Đầu hộp | Làm mới | `[actions]` `out: true`, `loading`, `readSafe` | tooltip «Làm mới · tự cập nhật mỗi {n} giây · lần cuối {HH:mm:ss}» | `folio.refresh` (+ `folio.refreshTip` mới) | giờ cập nhật nằm trong tooltip — KHÔNG dòng chữ trong luồng (U9) | R-08-01-15 · U9 · HeaderAction.loading (2.37) |
| 4 | Đầu hộp | In phiếu | `[actions]` `out: true`, `icon: 'print'`, `readSafe`, `show: receiptRoleOk` | nhãn chữ | `folio.btn.receipt` | chuyển từ thanh công cụ lên đầu hộp: thao tác cấp ĐƠN, chỉ đọc, luôn mở (F-08-01 «In phiếu luôn mở») | decisions #35 · UI-08-01-5 |
| 5 | Đầu hộp | Menu ⋮ | `[actions]` `out: false` | Cấu hình Folio → Xoá thông tin khách của đơn (`color: 'danger'`, cuối) | `folio.menu.setting` · `folio.menu.clearInfo` | các mục cần chọn dòng RỜI khỏi menu này (xuống «Hành động ▾», #17) | ux-global §2 · D2 |
| 6 | Hàng số | 7 ô tổng hợp | `.g-stat-tiles` > `.g-stat-tile` (`--error` > 0 · `--warn` < 0 · `--primary` = 0 cho ô Tổng dư nợ) | luôn đủ 7 ô; đang tải ⇒ giá trị «—» (KHÔNG «0»: 0 dư nợ nghĩa là «đã cân» — nguy hiểm) + `aria-busy` trên lưới | `folio.tile.*`; ô 1 thêm dòng nghĩa theo dấu: «Khách còn nợ» / «Khách thừa — cần hoàn» / «Đã cân» (khoá mới `folio.tile.balanceState.*`) | ô 2 chữ phụ «Công nợ đối tác: {n}» tách khỏi nhãn | U22 · ux-global §4 màu + chữ · UI-08-01 M1 |
| 7 | Cột trái | Cảnh báo ngày hệ thống trễ | `.g-note.g-note--warn.g-note--pulse` (nháy hữu hạn) | chỉ khi `delayDays ≥ 2` | `folio.main.delay` | dời từ dải ngang đầu thân xuống ĐẦU CỘT TRÁI (hộp toàn màn hình: box `g-note` ở cột trái) | R-08-01-16 · detail-dialog «Vị trí box» · U4 |
| 8 | Cột trái | Ô Tìm + nút tìm | `ct-field type="text" size="sm"` + `g-button iconOnly size="sm" icon="search"` (`ariaLabel` + `matTooltip`) | Enter = tìm; ≤ 50 ký tự | `folio.search` «Tìm theo Folio, phòng» | ô + ô chọn Trạng thái CÙNG một hàng (`.g-cluster`) ⇒ bớt một hàng | R-08-01-3 · U12 · gButtonIconOnly |
| 9 | Cột trái | Trạng thái phòng | `ct-field type="select" size="sm"` | `[dataSource]=roomStatusOptions` | `folio.roomStatus` | giữ | R-08-01-3 |
| 10 | Cột trái | Ba công tắc dư nợ | `g-status-chips` (bật / tắt từng chip, `[isActive]` đọc 3 ô `showZero/showNegative/showPositive`, `(chipSelect)` đảo ô tương ứng) | chip `{ key, id: 0/1/2, name: 'Dư nợ = 0' …, count: countZero… }` | `folio.filter.zero/negative/positive` + `groupLabelKey="folio.filter.balanceGroup"` | thay 3 `ct-field type="toggle"` xếp 3 hàng ⇒ một hàng, số đếm do control vẽ; 3 ô form giữ nguyên tên | R-08-01-3 · @ui/status-chips |
| 11 | Cột trái | Thẻ Folio (10 / trang) | `.g-split__scroll.g-pick-list` > `.g-card.g-card--pick.g-card--compact` (`tabindex=0`, `role=button`, Enter) | dòng 1: «Folio {mã} · {phòng}» + DN (tô theo dấu, có dấu trừ); dòng 2: trạng thái phòng-đơn + `.g-badge` «Đóng sổ» (icon `lock`) ; MAIN đứng đầu «MAIN · Sổ quỹ chung» | `folio.main.folio` · `folio.main.closed` | giữ; thêm `aria-current="true"` cho thẻ đang chọn | R-08-01-2 · UI-08-01-2 |
| 12 | Cột trái | Phân trang thẻ | `mat-paginator.paginator-table` `[hidePageSize]` | sát đáy cột | — | giữ | UI-08-01-2 |
| 13 | Cột phải · hàng bill | Thẻ Trang (bill) | `g-status-chips` một lựa chọn (`isActive = chip.id === page`) | `name` = «Trang {n} · {DN}» / «Chưa tạo» / «Huỷ»; `count` = số giao dịch (`FolioPageTabDTO.count`); `ariaKey="folio.pageTab.aria"` («{label}, {count} giao dịch») | `folio.pageTab.*` đổi sang CÂU THƯỜNG | thay `g-button` tự xếp; dấu «có thông tin khách» chuyển vào nút ở #15 | R-08-01-4 · UI-08-01-3 · ux-global §3 (cấm VIẾT HOA cả chữ) |
| 14 | Cột phải · hàng bill | Tổng theo loại dịch vụ | `g-button type="text" size="sm" icon="functions"` + `[gPopover]` (nội dung: `g-simple-table` 3 cột + hàng tổng, `caption`) | dữ liệu = `groups` hiện có | `folio.main.byType` | thay `mat-expansion-panel` cố định 48 px dưới hàng số | UI-08-01 M1 «dải thu gọn được» · @ui/popover · @ui/simple-table |
| 15 | Cột phải · hàng bill | Thông tin khách của bill đang chọn | `g-button type="outlined" size="sm"`, icon `how_to_reg` khi bill có thông tin, `person_add` khi chưa | khoá ở chip «Huỷ» (tooltip lý do); quyền `Index` như cũ | `folio.pageTab.info` (+ `folio.pageTab.infoHas`) | MỘT nút cho bill đang chọn thay nút nhỏ lặp ở mỗi chip | UI-08-01-8 · decisions #24 (G5) |
| 16 | Cột phải · thanh ghi | Nhãn Folio đóng sổ | `.g-badge.g-badge--warn` + `mat-icon lock` «Đóng sổ — chỉ xem» | chỉ khi `card.isClosed`, đứng ĐẦU hàng nút (không thêm hàng) | `folio.lock.closedBadge` | lý do khoá thấy được bằng mắt và bàn phím, không chỉ tooltip trên nút khoá | R-08-01-18 · UI-08-01-2 |
| 17 | Cột phải · thanh ghi | Nhóm «Ghi» | `g-button` (MỘT nút tô đặc DUY NHẤT của M1) «Thêm dịch vụ» + `g-button type="outlined" size="sm"` «Ghi khác ▾» `[gPopover]` `gPopoverTrapFocus` | popover: Ghi đền bù · Giảm giá toàn đơn · (khoá, chữ «Làm ở đợt sau») ghi theo số phòng · tiền phòng hệ thống · điều chỉnh sau Check-out | `folio.btn.*` + `folio.btn.moreWrite` | bỏ dòng chữ `folio.main.laterNote` khỏi luồng (U9) — chuyển vào popover | UI-08-01-5 · ui-debt UI-08-01-2 |
| 18 | Cột phải · thanh ghi | Nhóm «Thu chi» | 4 `g-button type="outlined" size="sm"` (Thanh toán · Đặt cọc · Hoàn tiền · Công nợ) + «Thu chi khác ▾» `[gPopover]` (Thanh toán các bill còn số dư · Thanh toán thay khách bỏ đi — cuối) | nút khoá bọc `span [matTooltip]` lý do (giữ cách hiện có) | `folio.btn.*` + `folio.btn.morePay` | nhóm có `role="group"` + `aria-label` | UI-08-01-5 · UI-08-03-4 |
| 19 | Cột phải · thanh ghi | Hành động trên dòng đã chọn | `g-button type="outlined" size="sm" icon="checklist"` «Hành động ({n}) ▾» + `[gPopover]` `gPopoverTrapFocus` | mục: Xem chi tiết · Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) · Chuyển trang · Chuyển FOLIO · `mat-divider` · Huỷ và ghi lại (`color="danger"`) · Huỷ giao dịch (`color="danger"`); mục khoá ⇒ `disabled` + dòng chữ lý do `g-text--sm g-text--muted` NGAY DƯỚI; mục thiếu quyền ⇒ ẩn (như `roleCheck`) | `folio.menu.*` + `folio.btn.rowActions` | dời từ menu ⋮ đầu hộp (mã hiện tại) về cuối thanh công cụ (đúng UI-08-01-5 đã duyệt) | UI-08-01-5 · UI-08-01-12 (mới) · R-08-01-18 |
| 20 | Cột phải · lọc | 4 ô lọc + 2 nút | `ct-field size="sm"` (select · select · date · date) + `g-button size="sm"` «Áp dụng» (`tonal`) · «Xoá lọc» (`text`) | Từ ngày – Đến ngày CÙNG hàng; lỗi khoảng ngày = `g-note--error` một dòng NGAY dưới hàng lọc | `folio.filter.*` | giữ (lệch U19 — mục 3) | R-08-01-10 · U12 · U14 |
| 21 | Cột phải · bảng | Bảng giao dịch | `table.g-table` (giữ — xem UI-08-01-11) trong `.g-split__body` (thân cuộn; tiêu đề `th` + chân bảng đứng yên) | 8 cột dữ liệu mặc định: ☐ · # · Dịch vụ (+ nhãn `g-badge--warn` «Điều chỉnh» / «Đã huỷ», ghi chú là dòng 2 `g-text--sm g-text--muted` có `title`) · Phòng · SL · Đơn giá · Tổng (đỏ âm / xanh dương, `.g-num`, `title` = «Thuế … · Phí … · CK …») · Ngày HT · Người tạo · nút 👁 `iconOnly` | `folio.col.*` | bỏ 4 cột Thuế · CK · Phí · Ghi chú khỏi hàng ngang (ux-global §4 ≤ 8 cột) — số vẫn đọc được ở `title` và M2; dòng trang 100 `is-muted` + ô chọn khoá; bấm đúp dòng = Xem chi tiết (L5) | UI-08-01-4 · R-08-01-11 · ux-global §4 |
| 22 | Cột phải · chân | Số đã chọn + phân trang | `.g-cluster.g-cluster--between`: «Đã chọn {n} / tối đa {max}» + `g-button type="text" size="sm"` «Bỏ chọn» · `mat-paginator` | cảnh báo «tối đa 200» là `g-note--warn` thay chỗ dòng đếm (cùng chiều cao) | `folio.main.selected` · `folio.lock.tooMany` | — | UI-08-01 M1 |
| 23 | Cột phải | Khối «Điều kiện trả phòng» (M24) | `app-folio-checkout-condition` (giữ nguyên) | vị trí giữ lượt này | — | thiết kế lại thuộc UI-08-09-1 (KHÔNG trong lượt này) — gợi ý ở mục 3 | ui-debt UI-08-09-1 |

**Trạng thái:** rỗng — thẻ: `g-empty-state compact` «Không có Folio nào khớp bộ lọc»; bảng: Folio chưa có giao dịch ⇒ `g-empty-state` «Folio này chưa có giao dịch» + `actionLabel` «Thêm dịch vụ» (khi ghi được); rỗng do lọc ⇒ «Không có giao dịch khớp bộ lọc» + «Xoá lọc» (F-08-01 «Trạng thái»). Đang tải lần đầu — `g-skeleton` cột trái + bảng; hàng số KHÔNG skeleton (U22). Tải lại khi đã có dữ liệu (đổi bill / trang / lọc) — GIỮ bảng cũ + `g-loading` phủ vùng bảng (ux-global §1), KHÔNG thay bằng skeleton (mã hiện đặt `txState='loading'` ⇒ bảng nháy). Làm mới tự động — im lặng, giữ Folio / bill / dòng đã chọn (R-08-01-15, mã đã đúng). Lỗi — `g-error-state` + Thử lại (cả màn / riêng bảng). Chỉ xem (Folio đóng sổ, đơn Checkout / Cancel / NoShow) — nhãn #16 + nút ghi `disabled` + tooltip; In phiếu, Xem chi tiết, Thông tin khách (chỉ xem) vẫn mở (F-08-01 «Chế độ đọc»).
**Nút:** một nút tô đặc DUY NHẤT «Thêm dịch vụ»; còn lại viền / chữ `size="sm"` trong thân (UL9); đầu hộp giữ cỡ mặc định; nút đỏ chỉ trong popover «Hành động» và menu ⋮, đứng cuối sau vạch.
**Chữ giao diện:** câu thường mọi nhãn (bỏ «TRANG», «HỦY», «CHƯA TẠO» viết hoa — ux-global §3; «Huỷ» theo i18n lõi đang dùng trong module); khoá mới `folio.tile.balanceState.{due,credit,even}`, `folio.refreshTip`, `folio.filter.balanceGroup`, `folio.pageTab.aria`, `folio.pageTab.infoHas`, `folio.lock.closedBadge`, `folio.btn.{moreWrite,morePay,rowActions}`, `folio.main.txEmptyFiltered`, `folio.later` («Làm ở đợt sau»).
**Tiếp cận:** Tab: đầu hộp → hàng số (không focus) → cột trái (tìm → trạng thái → chip dư nợ → thẻ → phân trang) → cột phải (chip bill → Σ → Thông tin khách → nút ghi → Hành động → lọc → bảng → chân). Thẻ Folio `role=button` + Enter (đã có) + `aria-current`; chip có `aria-pressed` (lõi); popover có `gPopoverLabel`; nút icon-only có `ariaLabel` + `matTooltip`; ô chọn dòng có nhãn «Chọn giao dịch {id}» (đã có).

### 2.2 M5 — Thêm giao dịch dịch vụ (`form-dialog` create-only, `dialog-xl` + `g-dialog-footer` — giữ cấu trúc; 3 cột `.g-form-row--3`)
**Thứ bậc thông tin:** Dịch vụ (ô quyết định) → số lượng / giá → chiết khấu, ghi chú → bill ghi vào (đã điền sẵn theo DC-17, ít khi đổi nên xuống cuối, kèm số dư bill). Ngày hệ thống (= `ExpectedDate`, R-08-02-19) luôn thấy ở dải tóm tắt.

**Hình phác (dialog-xl):**
```
┌ [add_shopping_cart] Thêm giao dịch dịch vụ                                                                       [×] ┐
│ Đơn: BK-000123 · Ngày hệ thống: 20/11/2026                         (!) Còn thiếu 1 trường bắt buộc · * Trường bắt buộc │  ← g-card--band
│ [ⓘ Đơn này tự chuyển ghi sang sổ quỹ chung]   [⛔ lỗi chặn / lỗi máy chủ — chỉ khi có, giữ mọi giá trị]                  │  ← g-note đầu thân
│ ◉ Dịch vụ                                                                                                            │
│   Dịch vụ* [ Minibar › Nước suối 500ml                                                          ▾ (gõ để tìm) ]       │
│   Giá niêm yết 15.000 đ · Phí phục vụ 5% · Thuế GTGT 10% · Chưa gồm thuế phí                (ghi chú dưới ô)         │
│   Phòng phát sinh* [ 101 · P101 ▾ ]     Số lượng* [ 2        ]     Đơn giá* [ 15.000 đ ]                              │
│   Lý do sửa giá* [ ________________________________________________ ]   ← chỉ khi đơn giá ≠ niêm yết                   │
│   (dịch vụ BillType 1: thay hàng SL/Đơn giá bằng bảng)                                                               │
│   Sản phẩm               Giá niêm yết    Số lượng     Đơn giá                                                        │
│   Nước suối 500ml        15.000 đ        [ 2   ]      [ 15.000 đ ]                                                    │
│   Bia lon                25.000 đ        [ 0   ]      [ 25.000 đ ]                                                    │
│ ◉ Chiết khấu và ghi chú                                                                                              │
│   Chiết khấu % [ 0 % ]          Chiết khấu tiền [ 0 đ ]  «Đang dùng chiết khấu %» (khi khoá)                          │
│   Ghi chú [ _________________________________________________________________________________________ ]  0/500      │
│ ◉ Ghi vào bill                                                                                                       │
│   Folio đích* [ 101 · P101 ▾ ]     Trang* [ 1 ]     Số dư bill hiện tại: 1.250.000 đ (ct-info inline)                 │
├──────────────────────────────────────────────────────────────────────────────── [Đóng] [Lưu và thêm mới] [Lưu & đóng] ┤
```
**Nhóm và thứ tự ô**
| # | Nhóm | Ô | Control | `controlOptions` / tham số | Nhãn VI | Gợi ý / ví dụ | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 0 | Dải tóm tắt | Đơn · Ngày hệ thống · chỉ báo đủ / thiếu | `.g-card.g-card--band` + `ct-info layout="inline" labelWidth="0px" [dense]="true"` + `.g-note.g-note--plain` | `context.systemDate`, `data.bookingReference` | «Đơn» · «Ngày hệ thống» · «Còn thiếu {n} trường bắt buộc» / «Đã đủ trường bắt buộc» | thay `<p>` «Đơn …» và «biểu tượng hợp lệ» của bản duyệt | — | — | E4 · mẫu `hotel/edit` · UI-08-02 M1 |
| 1 | Dịch vụ (`room_service`) | `serviceId` | `ct-field type="select"` (searchable sẵn của `ct-select-for-storage`) | `[dataSource]` nhãn «{Loại} › {Tên}»; `[note]` = «Giá niêm yết {price} · Phí phục vụ {serviceCharge}% · Thuế GTGT {taxRate}% · {Đã/Chưa gồm thuế phí}» `noteMode="normal"` (chỉ khi đã chọn) | Dịch vụ | gõ tên để tìm | ✓ | — | R-08-02 · UI-08-02-2 · ct-field `note` (2.33) |
| 2 | Dịch vụ | `useReservationRoomId` | `ct-field type="select"` | thêm mục «Cấp cả đơn (không chọn phòng)» khi không `RequireRoom` (giữ) | Phòng phát sinh | — | ✓ khi `RequireRoom` | sau `serviceId` | R-08-02 · ROOM_REQUIRED |
| 3 | Dịch vụ | `quantity` | `ct-field type="money"` `[maxDecimals]="3"` `[currency]="''"` | ẩn khi `BillType` 1 | Số lượng | mặc định 1 | ✓ | `serviceId` | QTY_INVALID |
| 4 | Dịch vụ | `price` | `ct-field type="money"` `[maxDecimals]="0"` | `disabled` khi không cho sửa giá + `[note]` «Giá niêm yết — dịch vụ không cho sửa giá» `noteMode="float"` | Đơn giá | — | ✓ | `serviceId` | E7 · PRICE_INVALID |
| 5 | Dịch vụ | `priceReason` | `ct-field type="textarea" [rows]="2"` `g-col-full` | chỉ hiện khi giá ≠ niêm yết (giữ) | Lý do sửa giá | «Khách quen, giảm theo thoả thuận» | ✓ khi hiện | `price` | REASON_REQUIRED |
| 6 | Dịch vụ | Bảng sản phẩm (BillType 1) | `table.g-table` + `ct-money class="input-sm"` mỗi dòng (giữ — xem mục 5) | cột: Sản phẩm · Giá niêm yết (chỉ đọc, `.g-num` mờ) · Số lượng · Đơn giá; lỗi tổng dưới bảng `g-note--error` | — | SL mặc định 0 | ≥ 1 dòng ≠ 0 | `serviceId` | UI-08-02-1 · NO_PRODUCT_LINKED |
| 7 | Chiết khấu và ghi chú (`sell`) | `discountRate` | `ct-field type="money"` `[maxDecimals]="3"` `[currency]="'%'"` | khoá khi `discountPrice` ≠ 0 + `[note]` «Đang dùng chiết khấu tiền» `float` | Chiết khấu % | 0–100 | — | `discountPrice` | R-08-02-11 · E7 |
| 8 | Chiết khấu và ghi chú | `discountPrice` | `ct-field type="money"` `[maxDecimals]="0"` | khoá khi `discountRate` ≠ 0 + `[note]` «Đang dùng chiết khấu %» `float` | Chiết khấu tiền | cho cả dòng | — | `discountRate` | R-08-02-11 · OQ-M08-011 |
| 9 | Chiết khấu và ghi chú | `note` | `ct-field type="textarea" [rows]="2"` `g-col-full` | ≤ 500 | Ghi chú | — | — | — | UI-08-02 M1 |
| 10 | Ghi vào bill (`receipt`) | `folioReservationRoomId` | `ct-field type="select"` | điền sẵn Folio đang xem (DC-17) | Folio đích | — | ✓ | — | DC-17 |
| 11 | Ghi vào bill | `page` | `ct-field type="number"` | 1…CF-08 (`rangeWithMessage`) | Trang | — | ✓ | — | PAGE_INVALID |
| 12 | Ghi vào bill | Số dư bill hiện tại (chỉ đọc) | `ct-info layout="inline"` | `billBalance(context.bills, folio, page)` (hàm sẵn có); sau mỗi lần ghi ngữ cảnh nạp lại ⇒ số tự cập nhật | Số dư bill hiện tại | — | — | 10, 11 | UI-08-02-7 (cùng cách M8/M9) |

**Tổng thuế phí (DEV CHỐT 5):** KHÔNG tính ở FE. Trước khi ghi: ghi chú dưới ô Dịch vụ nêu đúng các tỷ lệ máy chủ sẽ dùng (dữ liệu sẵn trong `FolioServiceOptionDTO`: `price`, `serviceCharge`, `taxRate`, `isNET`). Sau khi ghi: đọc lại giao dịch vừa ghi bằng `GetTransaction(transactionIds[0])` (endpoint có sẵn, chỉ khi người dùng có quyền `Detail`) để toast nêu «Đã ghi {Dịch vụ} × {SL} · Tổng {Total} · Số dư bill {X}»; thiếu quyền ⇒ toast như hiện nay (số dư bill). Phương án khác ở UI-08-02-9.
**Trạng thái:** đang tải `g-skeleton`; lỗi nạp `g-error-state` + Thử lại; chặn mở (`canOpen=false`) ⇒ `g-note--error` đầu thân + nút lưu khoá (giữ); lỗi máy chủ (GATE-09, ERR-STATE/BUSY/DAY/INPUT, MOD-09/10) ⇒ `g-note` đầu thân, giữ giá trị (giữ — `FolioWriteBase.submit`); **bỏ** khối `lastResult` «Đã ghi…» chèn đầu thân sau «Lưu và thêm mới» (đẩy cả form xuống — U9; trùng toast) ⇒ thông tin đó nằm ở toast + ô «Số dư bill hiện tại» đã nạp lại; đang lưu: footer quay vòng + form `inert` (giữ).
**Nút:** footer chuẩn `Đóng` · `Lưu và thêm mới` · `Lưu & đóng` (chính) (UL22 — không `hideSaveNew`); hai nút lưu KHOÁ khi form chưa hợp lệ (bản duyệt UI-08-02 M1 — KHÔNG bật `jumpToInvalid`); `[canClose]` + `confirmDiscard` khi form đã sửa và chưa lưu (UL26; nút Đóng của footer đi qua cùng cửa).
**«Lưu và thêm mới»:** GIỮ dịch vụ, phòng phát sinh, Folio, trang; đặt lại số lượng 1, đơn giá niêm yết, chiết khấu 0, ghi chú / lý do trống (UI-08-02-3 = BR-M08-047). Mã hiện tại BỎ dịch vụ đã chọn ⇒ lệch bản duyệt (DEVIATIONS D3).
**Xác nhận «Bạn có muốn tạo không?»:** giữ câu SRS, thêm dòng dữ kiện (message nhiều dòng `\n`): «Dịch vụ: … · Số lượng: … · Đơn giá: … · Ghi vào: Folio … · Trang …»; nút `Tạo` / `Quay lại`; focus mặc định xem UI-08-03-10.
**Tiếp cận:** Tab = thứ tự bảng trên; dải tóm tắt không nhận focus; ghi chú ô gắn `aria-describedby` (lõi `ct-field note`); bảng sản phẩm có `caption` ẩn «Số lượng từng sản phẩm».

### 2.3 M10 — Hộp thanh toán (`form-dialog` create-only, `dialog-lg` + `g-dialog-footer` — giữ; một lưới 3 cột, không chia nhóm — C30)
**Thứ bậc thông tin:** loại (tiêu đề + biểu tượng theo nút bấm) → phương thức → số tiền với số dư trước / sau và nút thu đủ → mã tham chiếu → ghi chú. Bill đích điền sẵn.

**Hình phác (dialog-lg):**
```
┌ [payments] Thanh toán      (Đặt cọc: savings · Hoàn tiền: undo · Ghi công nợ đối tác: handshake)            [×] ┐
│ Đơn: BK-000123 · Ngày hệ thống: 20/11/2026                                              * Trường bắt buộc     │ ← g-card--band
│ [⛔ Đơn chỉ có đối tác mặc định Khách lẻ, không ghi công nợ đối tác được.]  (chặn / lỗi máy chủ — chỉ khi có)   │
│ Phương thức* [ Tiền mặt ▾ ]            Folio đích* [ 101 · P101 ▾ ]        Trang* [ 1 ]                       │
│ Tiền mặt — cần ca đang mở của bạn (ghi chú dưới ô, chỉ khi IsCash)                                            │
│ Số tiền* [ 1.250.000 đ ]               Mã tham chiếu [ ______________ ]    (*) khi phương thức đòi             │
│ Số dư bill hiện tại: 1.250.000 đ   Sau khi ghi: 0 đ                [Tính số dư về 0 (1.250.000 đ)]             │
│ Ghi chú [ __________________________________________________________________________________ ]                │
│ (chỉ hộp Thanh toán, đơn có ≥ 2 bill còn số dư)  Thanh toán chung các bill còn số dư của đơn →                │
├─────────────────────────────────────────────────────────────── [Đóng] [Lưu và thêm mới] [Lưu & đóng] ┤
```
**Thứ tự ô**
| # | Ô | Control | `controlOptions` / tham số | Nhãn VI | Gợi ý | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|
| 0 | Dải tóm tắt | `.g-card.g-card--band` + `ct-info inline dense` | Đơn · Ngày hệ thống · «* Trường bắt buộc» | — | — | — | — | E4 · mẫu `hotel/edit` |
| 1 | `serviceId` | `ct-field type="select"` | nhãn mục «{Tên} (Tiền mặt)» khi `IsCash` (giữ); `[note]` «Tiền mặt — cần ca đang mở của bạn» khi chọn dịch vụ `IsCash`; «Phương thức này bắt buộc mã tham chiếu» khi `RequirePaymentRef` | Phương thức | — | ✓ | — | R-08-03-1 · CA_CHUA_MO (GATE-09) · PAYMENTREF_REQUIRED |
| 2 | `folioReservationRoomId` | `ct-field type="select"` | điền sẵn (DC-17) | Folio đích | — | ✓ | — | DC-17 |
| 3 | `page` | `ct-field type="number"` | 1…CF-08 | Trang | — | ✓ | — | PAGE_INVALID |
| 4 | `amount` | `ct-field type="money"` `[maxDecimals]="0"` | trần theo loại = validator sẵn có mang `messageKey` ⇒ lõi tự hiện câu dưới ô | Số tiền | — | ✓ | 2, 3 | R-08-03-5 · REFUND_CAP / RECEIVABLE_CAP |
| 5 | `paymentRef` | `ct-field type="text"` | ≤ 50 | Mã tham chiếu | «Số giao dịch thẻ / chuyển khoản» | ✓ khi `RequirePaymentRef` | 1 | R-08-03-19 |
| 6 | Dải số dư + nút | `ct-info layout="inline"` 2 mục («Số dư bill hiện tại» · «Sau khi ghi», `valueClass` `g-text--error` khi vượt trần) + `g-button type="outlined" size="sm" icon="exposure_zero"` «Tính số dư về 0 ({số})» | `.g-cluster.g-cluster--between`, một hàng `g-col-full`; nút `disabled` + tooltip khi bill không có số dư đúng chiều | — | — | — | 2, 3, 4 | UI-08-03-2 · UI-08-03-3 |
| 7 | `note` | `ct-field type="textarea" [rows]="2"` `g-col-full` | ≤ 500 | Ghi chú | — | — | — | UI-08-03 M1 |
| 8 | Liên kết M12 | `g-button type="text" size="sm" icon="receipt_long"` | chỉ hộp Thanh toán (`kind` 0), đơn có ≥ 2 bill `balance ≠ 0` (từ `context.bills`), có quyền `PostPaymentAllBills` | Thanh toán chung các bill còn số dư của đơn | — | — | — | UI-08-03-6 (đã duyệt, CHƯA có ở mã) |

**Đổi so với mã:** nút «Tính số dư về 0» rời khỏi ô Số tiền (mã đang bọc `ct-field` + nút trong `.g-cluster` NẰM TRONG một ô lưới ⇒ ô tiền co lại, lệch cột) sang hàng số dư, nhãn kèm số tiền sẽ điền (người dùng thấy trước số được điền); câu lỗi trần chỉ hiện MỘT nơi — dưới ô Số tiền (lõi tự vẽ từ `messageKey`), dải số dư chỉ đổi màu (U6, mã đang lặp câu ở cả hai nơi); nhóm có tiêu đề «Giao dịch» bỏ (6 ô cùng một nghĩa — C30 «một cụm ⇒ một lưới, không heading»); biểu tượng đầu hộp theo loại; `lastResult` bỏ như M5.
**Trạng thái:** như M5; `partnerBlocked` (công nợ, đối tác mặc định) = `g-note--error` đầu thân + nút lưu khoá (giữ); cảnh báo trùng mã tham chiếu = hộp «Vẫn ghi / Quay lại» (giữ, R-08-03-19, UI-08-03-7).
**Nút:** footer chuẩn `Đóng` · `Lưu và thêm mới` · `Lưu & đóng` (chính); `[canClose]` + `confirmDiscard` (UL26). «Lưu và thêm mới» giữ Folio, trang; xoá phương thức, số tiền, mã tham chiếu, ghi chú; dải số dư đọc lại (UI-08-03 M1 + Luồng bước 6 «nhiều phương thức: mỗi phương thức một giao dịch» — mã hiện có đã đúng, giữ).
**Xác nhận:** «Bạn có muốn tạo không?» + dòng dữ kiện: «Loại · Phương thức · Số tiền ghi sổ (có dấu: −1.250.000 đ) · Ghi vào Folio … Trang …»; `variant` `warn` cho Hoàn tiền (tiền ra), `primary` cho ba loại còn lại.
**Tiếp cận:** Tab: Phương thức → Folio → Trang → Số tiền → Mã tham chiếu → nút «Tính số dư về 0» → Ghi chú → liên kết M12 → footer; dải số dư `role="status"` `aria-live="polite"` (đã có) để đọc số sau khi ghi.

## 3. Khác với khuôn mặc định (`ux/kinds`)
| Điểm | Khuôn mặc định | Đề xuất | Lý do | Luật liên quan |
|---|---|---|---|---|
| M1 khung 1·2 | `multi-tab-dialog` «Khung 1·2»: trái thẻ `ct-info`, phải `g-tabs`; `master-detail-dialog`: `dialog-2xl` + child-grid (scaffold, chưa có mẫu sống) | trái = danh sách thẻ chọn được (`.g-split__aside` + `.g-pick-list`), phải = hàng chip bill + bảng; trong `dialog-fullscreen` | bản ghi «cha» ở đây là danh sách Folio, không phải thẻ thông tin; GAP G1 | U4 · multi-tab «Khung 1·2» · `.g-split` (theme) |
| M1 hàng ô số trên thân hộp | U4: không dải ngang trên đầu thân hộp toàn màn hình | GIỮ hàng `g-stat-tiles` (KPI) ngang trên khung 1·2 | detail-dialog «kiểu TRANG: hàng KPI» cho phép; `ui.emphasis` = totalBalance, totalPaid; `g-note` thì đã dời xuống cột trái | detail-dialog «Chọn đúng khuôn» · U4 |
| M1 lọc bảng giao dịch | U19: tìm ở TIÊU ĐỀ CỘT (`isShowFindRow`) | GIỮ hàng lọc riêng `size="sm"` phía trên bảng | bảng là `table.g-table` tay (UI-08-01-11) — chưa có hàng tìm cột; khi chuyển child-grid thì đổi sang `find:` | U19 · UL15 |
| M1 bảng 8 cột | UI-08-01 M1 liệt kê 12 cột «≤ 8 hiện mặc định» (tự mâu thuẫn), còn lại bật qua chọn cột | 8 cột cố định; Thuế · CK · Phí ở `title` ô Tổng + M2; ghi chú là dòng 2 | không có «Cấu hình cột» với bảng tay | ux-global §4 |
| M1 thao tác dòng đã chọn | mã hiện tại: menu ⋮ đầu hộp | nút «Hành động (n) ▾» cuối thanh công cụ (đúng UI-08-01-5 đã duyệt) | gần ô chọn dòng; lý do khoá đọc được bằng bàn phím | UI-08-01-5 · D2 |
| M1 nhãn bill | SRS «TRANG n (DN …)», «HỦY», «CHƯA TẠO» viết hoa | câu thường «Trang n · …», «Huỷ», «Chưa tạo» | ux-global §3 cấm VIẾT HOA toàn bộ trong chuỗi i18n | ux-global §3 · I18N-TITLE |
| M1 khối M24 | (chưa có luật) | lượt này giữ chỗ; đề xuất cho UI-08-09-1: một dòng tóm tắt «Trả phòng: không vướng / vướng {n}» + `gPopover` mở đủ khối — tránh đẩy bảng xuống ở laptop 768 px | ngoài phạm vi lượt này | detail-dialog «Vị trí box» |
| M5 / M10 cỡ hộp | Bất biến 6 + E1 mở rộng: màn PHỨC TẠP ⇒ EDIT FULL MODAL `dialog-fullscreen` | giữ `dialog-xl` (M5) / `dialog-lg` (M10) + `g-dialog-footer` | hộp ghi nhanh mở CHỒNG lên M1 toàn màn hình; 10 / 6 ô; dev đã duyệt tiền lệ `hotel/edit` `xl` + footer (E1); UI-08-02-10 | E1 · E3 · «Footer theo cỡ hộp» |
| Hộp ghi đợt 1 (bản mẫu vòng 6): cỡ `dialog-lg` / `dialog-xl` + `g-dialog-footer` | Bất biến 6 + E1 mở rộng: màn PHỨC TẠP thì `dialog-fullscreen` | giữ `lg` / `xl` có footer, kể cả «Huỷ và ghi lại» hai cột `xl` (UI-08-04-3 ghi `2xl`) | hộp ghi nhanh mở chồng lên Màn Folio toàn màn hình, ít ô, không cuộn ở 768 px. **Trạng thái: chờ dev** | E1 · UI-08-04-3 |
| M5 / M10 dải tóm tắt | E4 dành cho EDIT FULL MODAL | dùng `g-card--band` ở hộp `xl` / `lg` | tiền lệ `hotel/edit` (`xl` + footer, dev 2026-11-22) | E4 |
| List chọn đơn — ô tìm | L4: tìm Ở TIÊU ĐỀ CỘT, CẤM ô «Tìm» từ khoá riêng ngoài lưới | Dev (vòng 4) đề nghị «MỘT ô tìm nổi bật ngay đầu». **Đề xuất của tôi: GIỮ L4** — MỘT ô tìm ở tiêu đề cột «Mã đặt phòng» (đã có ở màn thật), gõ mã · tên · số phòng · người đặt; KHÔNG ô riêng. **Trạng thái: chờ dev duyệt** — nếu dev vẫn muốn ô riêng thì phải duyệt lệch L4 (đến lúc đó màn thật xây theo L4) | ô riêng ngoài lưới làm hai chỗ tìm, lệch hàng lọc / chip của lõi (L9); vẫn đạt «tìm một dòng ≤ 2 thao tác» (gõ + Enter mở luôn khi còn một đơn) | L4 · L9 · «Tự soi» của list.md |
| M1 cột Folio + hàng «Trang» dạng tab liền khối | control lõi `g-tabs` (`vertical` / `folder`); không dựng tay thứ lõi đã có | bản mẫu dựng danh sách `role="tablist"` + `button role="tab"` (cột Folio ≈ 25 dòng scss, hàng Trang ≈ 10 dòng; chỉ token `--g-*`) | dev (hình phác + «Làm rõ viền lên, border right bỏ»): tab chọn viền primary 2 px trên · trái · dưới, HỞ về phía panel, tab thường nền trũng + viền mảnh; `g-tabs vertical` vẽ vạch nhấn 3 px bên phải + kẻ dọc bằng quy tắc ép buộc nên không tắt được từ ngoài (v2.6.12 GAP 1–2). Điều phối cho dựng tay + ghi GAP; khi lõi có kiểu «folder dọc» thì đổi về `g-tabs` | **dev duyệt 2026-12-08** (yêu cầu kiểu tab, chốt bản mẫu `layout=tabs`, «áp bản mẫu vào màn thật» / «Làm đi») — ux-global (control đã có) · v2.6.12 |

**Đề xuất sửa luật (dev quyết):** thêm vào `ux/kinds/detail-dialog.md` một khuôn «danh sách chọn bên trái + chi tiết / bảng bên phải trong hộp toàn màn hình» (`.g-split` + `.g-pick-list`) với mẫu sống M1 Folio, để lượt sau không còn là GAP G1.

## 4. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
- `FolioMain`: KHÔNG đổi `screens.yaml` (node `detail` giữ nguyên; bố cục là việc của FE).
- `FolioPostServiceForm`: chia MỘT `kind: form` thành BA khối có `title` (C30): `{ kind: form, title: folio.post.group.service, icon: room_service, nodes: [serviceId, useReservationRoomId, quantity, price, priceReason] }` · `{ kind: form, title: folio.post.group.discount, icon: sell, nodes: [discountRate, discountPrice, note] }` · `{ kind: form, title: folio.post.group.target, icon: receipt, nodes: [folioReservationRoomId, page] }`. Tên trường / `control` giữ nguyên. Bảng sản phẩm: không biểu diễn được bằng node SLS hiện có (lưới con nhập trong form) ⇒ analyst ghi GAPS (G5).
- `FolioPaymentForm`: không đổi (một khối, không tiêu đề).

## 5. CẦN CONTROL MỚI
| Tên đề xuất | Dùng cho | Vì sao control có sẵn chưa đủ | Phương án vòng bằng control có sẵn | Tái dùng ở module nào |
|---|---|---|---|---|
| `g-table-template` chọn dòng có điều kiện + trần (`colSelect({ selectable: (row) => boolean, max: n, maxMessage })`) | Bảng giao dịch M1 dạng child-grid (UI-08-01-4) | `colSelect()` (`ui/base/table-builders.ts:59`) không khoá ô chọn theo dòng và không có trần — Folio cần khoá dòng trang 100 / dòng `canSelect=false` và trần 200 | giữ `table.g-table` tay + `ct-checkbox` (mã hiện có) | Reservation (chọn phòng-đơn), Shift, các lệnh hàng loạt có trần |
| Bảng dòng nhập trong form (`g-line-editor`: cột chỉ đọc + cột nhập `ct-money` / `ct-numberbox`, lỗi theo dòng, hàng tổng, `caption`) | Bảng sản phẩm M5 (`BillType` 1); sau này M6 / M14 | `g-simple-table` cấm sửa tại chỗ; `g-table-template` là lưới danh sách | `table.g-table` + `ct-money class="input-sm"` `[ngModel]` từng ô (mã hiện có) | Stock #38, POS, Reservation dịch vụ kèm |
| Lớp `.g-col-3` (span 3 của `g-form-row--4`, ≤ 960 px cả hàng) — **vòng 3, dòng 45** | Hàng «ô tìm món (3/4) + Đã chọn n (1/4)» của khối nhập hộp Thêm dịch vụ | lõi có `g-col-2` và `g-col-full` nhưng không có span 3 | `.fpc__span-3` cục bộ (tạm, ghi chú «CHỜ LÕI») trong scss của khối nhập | mọi form dùng lưới 4 phần (Reservation, Customer…) |
| `g-button` thêm icon CUỐI (`iconEnd`) hoặc `menu` (mũi tên menu theo `--_icon`) — **vòng 3, dòng 47** | Nút «Thu chi khác ▾», «Ghi khác ▾», «Khác (n) ▾», «Thêm dịch vụ ▾» | `g-button` chỉ nhận MỘT icon (`icon` + `iconPosition`); màn tự đặt `mat-icon` cuối ⇒ hộp 24 × 24 lệch tâm chữ | `.fo-menuic` cục bộ lấy `--_icon` của nút | mọi nút mở menu của PMS |
| Sửa `.icon-sm` thắng `.mat-icon` của Material (hoặc thêm `g-icon-sm`) — **vòng 3, dòng 46 · GIẢ THUYẾT** | Mọi `mat-icon.icon-sm` (hộp 24 × 24 thay vì 18 × 18, làm hàng chứa nó cao thêm 4 px) | `.icon-sm` nằm trong `@layer base`, `.mat-icon` của Material không layer nên thắng (đã đo hộp 24 × 24 ở 7 nơi trong màn Folio; CHƯA thử dời luật) | `.fo-t2ic`, `.fo-menuic` cục bộ cho hai chỗ đã gặp | mọi module dùng `icon-sm` |

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI (KHÔNG chặn màn này; điều phối ghi `_pending`, lõi quyết)
| Tên đề xuất | Vì sao hay (người dùng được gì) | Mẫu ở phần mềm cùng loại | Phương án vòng hôm nay (control có sẵn) | Module dùng lại được |
|---|---|---|---|---|
| Phím tắt dùng chung: `HeaderAction.shortcut` / `g-button [shortcut]` + `g-dialog-footer [saveShortcut]` (Ctrl+Enter = Lưu & đóng, Ctrl+Shift+Enter = Lưu và thêm mới), hiện phím trong tooltip; signal + `DestroyRef`, không bắt phím khi đang gõ ô chọn / lịch | Thu ngân ghi phí / thu tiền không rời bàn phím | PMS quầy có phím chức năng cho ghi phí / thu tiền `[AI-PROPOSED]` | Tab + Enter trên nút; không gắn phím ở màn | mọi hộp nhập; Folio, Reservation, Shift, POS |
| `ct-money` nút hành động hậu tố TRUY CẬP ĐƯỢC (`suffixAction: { icon, ariaLabel, tooltip, disabled }` vẽ `button` thật) | «Tính số dư về 0» nằm ngay trong ô tiền, không thêm hàng | hộp thu tiền có nút «thu đủ» cạnh ô số tiền `[AI-PROPOSED]` | `suffixIcon` + `(suffixClick)` hiện là `mat-icon` không nhận Tab ⇒ dùng `g-button` ở hàng số dư | Folio M8 / M9 / M11, Shift (nộp quỹ), AR #32 |
| Thanh công cụ có nhóm + tràn (`g-toolbar`: nhóm `role=group`, nút quá chỗ gom vào «Khác ▾», mục khoá có DÒNG lý do đọc được) | Thanh nút dài (15 nút) không xuống hai dòng ở 1280 px; lý do khoá đọc được bằng bàn phím | thanh nút có nhóm + tràn của các PMS `[AI-PROPOSED]` | `.g-cluster` + `g-button` + `gPopover` (popover tự dựng nội dung) | Reservation hộp đơn, RoomPlan, Housekeeping |
| Khuôn «danh sách chọn + chi tiết trong hộp toàn màn hình» có mẫu sống (doc-v3 + `ux/kinds`) | Hết GAP G1; các màn kiểu cửa sổ Folio / sơ đồ phòng dùng chung | cửa sổ Folio, màn tra cứu khách `[AI-PROPOSED]` | `.g-split` + `.g-pick-list` + `g-card--pick` | Folio, Reservation (UI-06-01-1), Customer |
| `g-stat-tile` có dòng NGHĨA theo dấu (`state: 'due' | 'credit' | 'even'` ⇒ màu + chữ) | Số dư đọc bằng chữ, không chỉ màu | ô số dư có chữ «Khách nợ / Khách thừa» `[AI-PROPOSED]` | `g-stat-tile--error/--warn/--primary` + `.g-stat-tile__label` đổi chữ ở màn | Folio, Reservation, AR #32, Shift |

> Ưu tiên control + style CÓ SẴN của lõi (Angular hiện hành, theme token): không CSS / màu / component riêng. Cột «Phương án vòng» bắt buộc điền.

## 6. Điểm cần dev quyết
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-08-01-11 | Bảng giao dịch M1 GIỮ `table.g-table` tay: 8 cột, ghi chú dòng 2, Thuế · CK · Phí ở `title` ô Tổng + M2, hàng lọc riêng `sm`; ô chọn giữ luật hiện có (khoá trang 100, trần 200) | Chuyển `g-table-template` child-grid đúng UI-08-01-4 (cấu hình cột, tìm ở cột U19): cần lõi thêm `colSelect({ selectable, max })` (mục 5) và soát làm mới tự động không nháy — chờ lõi |
| UI-08-01-12 | Thao tác trên dòng đã chọn = nút «Hành động (n) ▾» cuối thanh công cụ cột phải (`gPopover`, lý do khoá hiện chữ); menu ⋮ đầu hộp chỉ còn Cấu hình Folio + Xoá thông tin khách của đơn; «In phiếu» thành nút riêng ở đầu hộp | Giữ như mã hiện tại (mọi thao tác dòng ở menu ⋮ đầu hộp): ít sửa mã nhưng xa ô chọn dòng, lệch UI-08-01-5, lý do khoá chỉ ở tooltip |
| UI-08-02-9 | M5 KHÔNG tính thuế phí ở FE: ghi chú dưới ô Dịch vụ nêu giá niêm yết + % phí + % thuế + đã / chưa gồm thuế phí; sau khi ghi đọc lại `GetTransaction` (khi có quyền `Detail`) để toast nêu Tổng; ô «Số dư bill hiện tại» nạp lại | (b) BE thêm endpoint xem trước `PreviewService` gọi chính `FolioMath.Compute` (đúng SRS «tính lại ngay»; +1 endpoint ⇒ 24/25, đổi `api.yaml` + BE + test) · (c) BE trả thêm `Total` trong `FolioPostResultDTO` (đổi hợp đồng nhỏ, bớt một lần gọi) — **dev 2026-12-03 CHỌN (b), mở rộng cho MỌI hộp chọn dịch vụ** («Tất cả các dịch vụ, chọn dịch vụ đều SHOW thông tin trước thuế, sau thuế, thuế, tiền thuế — nhìn giống màn hình bill»): GET `AmountPreview` (tên thay `PreviewService` vì dùng cho cả đền bù / giảm giá / huỷ và ghi lại) + khối `folio/amount-summary` — xem F-08-02 UI-08-02-9, decisions #50 |
| UI-08-02-10 | M5 giữ `dialog-xl`, M10 giữ `dialog-lg`, cả hai CÓ `g-dialog-footer` + dải `g-card--band` (mở chồng lên M1, ghi nhanh) | EDIT FULL MODAL `dialog-fullscreen` theo bất biến 6: che hết M1 (mất số dư / bảng phía sau), nút lên đầu hộp — chậm hơn cho thao tác lặp |
| UI-08-03-10 | Hộp xác nhận ghi (M5, M10) nêu đủ dữ kiện (loại · phương thức / dịch vụ · số tiền có dấu · bill) và focus sẵn nút «Tạo» (`focusOk: true`, biến thể không phá huỷ) ⇒ Enter, Enter là ghi; phím tắt chờ lõi (5b) | Giữ focus ở «Quay lại» (mặc định an toàn của lõi): thêm một Tab mỗi lần ghi; hoặc bỏ hộp xác nhận (lệch SRS BR-M08-025) |

## 7. Tự kiểm
Luật đã đối chiếu: U1 (nhóm `.g-fg` trong `.body-modal`, không cha có gap) · U4 (g-note cột trái ở hộp toàn màn hình) · U6 (câu lỗi trần một nơi) · U9 (bỏ `lastResult`, `laterNote` khỏi luồng; giờ làm mới vào tooltip) · U12 / UL6 (ô lọc `sm`) · U14 / UL11 (Từ – Đến cùng hàng) · U19 / UL15 (lệch có lý do — mục 3) · U22 / UL18 (hàng số luôn đủ ô, «—» khi tải) · U24 / UL21 (hàng ô trong `.g-form-row`, không `g-stack--sm` bọc hàng ô) · E1 / E3 / E4 (mục 3) · E7 (ô khoá có ghi chú lý do) · UL10 (M1 fullscreen không footer) · UL22 (M5 / M10 không `hideSaveNew`) · UL23 (không checkbox đúng / sai trong form) · UL24 (nhóm M5 dùng khuôn `g-fg__head` icon + tiêu đề) · UL25 (không `.g-status` thiếu icon; dùng `.g-badge`) · UL26 (`[canClose]` khi hỏi bỏ thay đổi) · C30 (M5 ba nhóm có tiêu đề + icon; M10 một lưới) · D2 (đầu hộp ≤ 5 nút) · «Footer theo cỡ hộp» · ux-global §2 (nút đỏ cuối, sau vạch) · §3 (câu thường) · §4 (một nút tô đặc mỗi vùng, ≤ 8 cột).
Số đo: M5 10 ô nhập + bảng (≤ trần `xl`, 3 nhóm có tiêu đề); M10 6 ô (`lg`, một lưới); M1 7 ô số, 9 ô lọc, 8 cột bảng. Mọi ô bắt buộc của lệnh (`PostFolioServiceCommand`, `PostFolioPaymentCommand`) đều có chỗ; không thêm / bớt trường.
Soát chỗ giữ chỗ còn sót (mẫu grep của bước 6 trong `ui-design.prompt.md`: dấu đô-la + ngoặc nhọn, hai ngoặc nhọn liền, ngoặc vuông kép) trên tệp này = 0 dòng (tham số i18n viết dạng `{n}`); lệnh và kết quả ghi ở báo cáo bàn giao.

## 8. VIỆC ÁP DỤNG (chế độ trả nợ — áp bằng `/vibe` SAU khi dev duyệt; `spec-update` cho phần (ii), `dev-frontend`, `fe-review`, `gate-code-reviewer` đối chiếu tệp này)
**(i) Chỉ FE (HTML / TS) — GIỮ NGUYÊN tên trường, route, API, quyền, cấu trúc modal**
| Tệp | Thay đổi | Cách làm (control / lớp có sẵn) | Rủi ro |
|---|---|---|---|
| `main/folio-main.component.html` | Người đặt + nhãn tự chuyển sổ lên đầu hộp; bỏ `<p>` dòng phụ | slot `[title-suffix]` của `g-dialog-header` | thấp |
| `main/folio-main.component.html` | Hàng số: nhãn nghĩa theo dấu ở ô Tổng dư nợ; «—» khi đang tải; `aria-busy` | `.g-stat-tiles` / `.g-stat-tile--*` + `money(null)` sẵn có | thấp |
| `main/folio-main.component.html` | Bỏ `mat-expansion-panel` «Tổng theo loại dịch vụ» ⇒ nút Σ + popover bảng | `g-button` + `[gPopover]` + `g-simple-table` (`caption`, hàng tổng) | thấp |
| `main/folio-main.component.html` | Cảnh báo ngày trễ dời vào đầu cột trái, nháy hữu hạn | `.g-note.g-note--warn.g-note--pulse` trong `section.g-split__aside` | thấp |
| `main/folio-main.component.html` + `.ts` | Ô Tìm + Trạng thái cùng hàng; ba công tắc dư nợ ⇒ một hàng chip có số | `.g-cluster` + `ct-field size="sm"` + `g-button iconOnly`; `g-status-chips` (`chips` dựng từ `counts`, `isActive` đọc 3 ô form, `chipSelect` đảo ô) — 3 ô form giữ tên | trung bình (đổi cách bật / tắt; kiểm `applyCardFilter` vẫn chạy qua `valueChanges`) |
| `main/folio-main.component.html` + `.ts` | Thẻ bill ⇒ `g-status-chips` một lựa chọn; một nút «Thông tin khách» cho bill đang chọn | `g-status-chips` (`count` = `tab.count`, `ariaKey` riêng) + `g-button outlined sm`; giữ `selectTab` / `openPageInfo` | trung bình (`TabVm` cần `count` — `FolioPageTabDTO.count` đã có) |
| `main/folio-main.component.html` + `.ts` | Thanh công cụ: «Thêm dịch vụ» (tô đặc) + «Ghi khác ▾»; 4 nút thu chi + «Thu chi khác ▾»; «Hành động (n) ▾» (dời 6 mục từ `headerActions`); nhãn «Đóng sổ»; bỏ `laterNote` khỏi luồng | `g-button` + `[gPopover]` `gPopoverTrapFocus` (nội dung `ng-template` gồm `g-button type="text"` + dòng lý do `g-text--sm g-text--muted` + `mat-divider`); `.g-badge--warn` + `mat-icon lock`; hàm `writeState` / `withRows` / `moveState` / `replaceAction` / `clearInfoAction` GIỮ NGUYÊN | trung bình (đường mở hộp không đổi; chỉ đổi nơi đặt nút) |
| `main/folio-main.component.ts` | `headerActions`: còn Làm mới (`loading`, tooltip có giờ cập nhật) · In phiếu (`out: true`, `show: receiptRoleOk`) · ⋮ Cấu hình · Xoá thông tin khách (danger cuối) | `DialogHeaderAction` (`out`, `show`, `loading`, `readSafe`, `color`) | thấp |
| `main/folio-main.component.html` | Bảng 8 cột; ghi chú dòng 2; `title` ô Tổng; nút 👁 `iconOnly`; bấm đúp dòng = Xem chi tiết; chân bảng «Bỏ chọn» | `table.g-table` + `.g-num` + `g-button iconOnly` (`ariaLabel` + `matTooltip`) + `(dblclick)` | thấp |
| `main/folio-main.component.ts` / `.html` | Tải lại bảng giữ dữ liệu + phủ vùng (không skeleton lại); rỗng do lọc có câu + nút riêng | `g-loading` trên vùng bảng; `g-empty-state` `actionLabel` | trung bình (tách cờ «lần đầu» / «tải lại» trong `loadTransactions`) |
| `post-service/folio-post-service-form.component.html` | Dải `g-card--band` (Đơn · Ngày hệ thống · đủ / thiếu); ba nhóm khuôn `g-fg__head`; thứ tự ô mục 2.2; ghi chú dưới ô Dịch vụ / Đơn giá / chiết khấu khoá; ô «Số dư bill hiện tại»; cột «Giá niêm yết» ở bảng sản phẩm; bỏ khối `lastResult` | `ct-info inline dense` · `section.g-fg` + `.g-fg__head` · `ct-field [note] [noteMode]` · `.g-form-row--3` / `g-col-full` | thấp |
| `post-service/folio-post-service-form.component.ts` | `afterResetForNext` GIỮ dịch vụ / phòng / Folio / trang, đặt SL 1 · giá niêm yết · CK 0 (BR-M08-047); sau OK đọc `GetTransaction` để toast Tổng (khi có `Detail`); câu xác nhận có dữ kiện; `[canClose]` | `service.transaction(id)` sẵn có; `confirmDiscard` (`@ui/dialogs/unsaved-changes`) | trung bình (footer «Lưu và thêm mới» đưa form về giá trị lúc mở TRƯỚC `afterResetForNext` ⇒ phải đặt lại `serviceId` + `selectedService` trong móc, kiểm `RequestId` mới cho ý định kế) |
| `payment/folio-payment-form.component.html` | Dải `g-card--band`; bỏ tiêu đề nhóm; Số tiền đứng một ô; hàng số dư `ct-info` + nút «Tính số dư về 0 ({số})»; ghi chú dưới Phương thức (tiền mặt / mã bắt buộc); bỏ câu trần lặp; liên kết M12 | `ct-info inline` (`valueClass`) · `g-button outlined sm` · `ct-field [note]` | thấp |
| `payment/folio-payment-form.component.ts` | Biểu tượng đầu hộp theo loại; câu xác nhận có dữ kiện + `variant` theo loại; liên kết M12 = đóng hộp rồi M1 mở M12 mang phương thức + mã (UI-08-03-6); `[canClose]` | `g-dialog-header [icon]`; `ConfirmationDialogData` (`message` nhiều dòng, `variant`, `focusOk` theo UI-08-03-10); `dialogRef.close({ openPayAll })` + `openPayAll()` sẵn có ở M1 | trung bình (luồng đóng-mở M12 mới ở M1) |
| `folio.write-base.ts` | Bỏ hiển thị `lastResult` ở mẫu (giữ trường cho toast); thêm `autoMoveToMain` + nhãn bill vào `FolioWriteData` từ M1 | trường dữ liệu truyền hộp con (FE) | thấp |

**(ii) Kéo theo `screens.yaml` / i18n / `api.yaml`**
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| `_contracts/modules/Folio/screens.yaml` | `FolioPostServiceForm`: một `kind: form` ⇒ ba khối có `title` + `icon` (mục 4); tên trường / control giữ | `/spec-update` + `screens-check` (C30) | thấp |
| `folio/i18n/vi.json` + `en.json` | khoá mới mục 2.1 / 2.2 / 2.3 (`folio.tile.balanceState.*`, `folio.refreshTip`, `folio.filter.balanceGroup`, `folio.pageTab.aria`, `folio.pageTab.infoHas`, `folio.lock.closedBadge`, `folio.btn.{moreWrite,morePay,rowActions}`, `folio.main.txEmptyFiltered`, `folio.later`, `folio.post.group.{discount,target}`, `folio.post.service.rateNote`, `folio.post.priceLocked`, `folio.post.discountLocked.*`, `folio.post.billBalance`, `folio.post.payment.{cashNote,refRequiredNote,zeroWith,payAllLink}`, `folio.post.*.confirmFacts`); `folio.pageTab.*` đổi câu thường | gate I18N vi + en | thấp |
| `_contracts/modules/Folio/api.yaml` | KHÔNG đổi ở mặc định; CHỈ khi dev chọn UI-08-02-9 (b) hoặc (c) | — | (b) cao / (c) thấp |

Áp xong và `fe-review` sạch ⇒ `ui-debt.md` các mục UI-08-01-1, UI-08-01-2, UI-08-02-1, UI-08-03-1: `trang_thai: da-tra` + `tra_ngay`; thêm một dòng `D-xx` ở `MODULES.md` (điều phối làm).

### Vòng duyệt màn thật — áp bản mẫu `folio-adjust-preview` (điều phối, 2026-12-08)

Xem trên dev server bằng thao tác thật (lệnh ghi bị chặn ở trình duyệt) + `ui-snap` 1366 / 1920 + `--probe-form` hộp «Thêm dịch vụ» (sạch, xanh; ảnh ở `.local/ui-snap/folio-vibe-post/`).

| Thấy ở màn thật | Xử lý |
|---|---|
| Danh sách có 3 chip chỉ hiện số «1», «2», «4» | đã sửa: chỉ giữ số đếm Tất cả · Đang ở · Còn nợ |
| Chú thích nổi của dải «Ghi vào» tự bật, che ô «Dịch vụ» | đã sửa: chuyển sang biểu tượng nhỏ |
| Hộp Chi tiết chưa chia thẻ, ô Folio hiện «MAIN» | đã sửa |
| Trạng thái ở danh sách chưa là huy hiệu | đã sửa |
| Nhãn «Σ theo loại dịch vụ» bị cắt | đã sửa: «Theo loại dịch vụ» |
| Sau «Quay lại» ở câu xác nhận, tiêu điểm ra ngoài hộp | hành vi của lõi, không vá (`backlog.md`) |

Chưa xem được trên dữ liệu dev: bảng sản phẩm (Minibar chưa gắn sản phẩm) và «Lưu và thêm mới» (phải ghi thật).

### Vòng duyệt màn thật — hộp «Thêm dịch vụ» ba cột + danh sách Folio (điều phối, 2026-12-09)

Xem trên dev server bằng thao tác thật (lệnh ghi bị chặn ở trình duyệt), API PMS đã khởi động lại bản mới. Ảnh: `.local/ui-snap/folio-review/play/real-*.jpg`.

| Thấy ở màn thật | Kết quả |
|---|---|
| Danh sách: mã phòng, «1 Folio còn nợ» lấy từ dữ liệu thật; bấm một lần mở Folio | đạt |
| Chip «Còn nợ 0» trong khi một dòng báo Folio còn nợ (chip tính theo số dư cả đơn) | nêu cho dev, không đổi |
| Hộp: chưa chọn dịch vụ mà Lưu; đổi dịch vụ qua lại giữ số riêng; đóng dở thì hỏi; chỉ chọn rồi đóng thì không hỏi | đạt |
| Danh sách món: tồn, «vượt tồn», ô tìm + Enter, câu xác nhận (món gắn thử trong trình duyệt vì CSDL dev chưa gắn sản phẩm cho Minibar) | đạt |
| «Lưu và thêm mới» (phản hồi giả, không ghi): giữ dịch vụ + phòng, đặt lại phần còn lại, hiện câu «Đã ghi …» | đạt |
| Dòng nơi ghi của câu xác nhận bắt đầu bằng chữ thường khi chưa có tổng | đã sửa |

### v2.7 — Danh sách Folio theo câu hỏi của thu ngân (dev 2026-12-09) — BẢN MẪU `?view=list`; ĐÃ áp màn thật 2026-12-09 («áp vào màn thật đi»)

Yêu cầu dev: còn nhiều bề ngang mà mỗi ô hai dòng; phải tìm được theo thứ khách trả lời; nhiều phòng thì rút gọn «…». Góp ý tiếp: bỏ cột «Khách trong đơn» (chỉ hiện được một tên), rà lại ô tìm.

| Điểm | Chốt trên bản mẫu |
|---|---|
| Dòng | Mỗi ô một dòng |
| Cột (trái → phải) | Phòng · Tên đặt phòng · Người đặt · Điện thoại · Mã đơn · Trạng thái · Còn phải thu · Ngày nhận · Ngày trả · Tiền dịch vụ · Đã thu · Đối tác |
| Ô lọc theo cột (dev: cột nào lọc được thì có ô) | Chữ: Phòng `roomCode` · Tên đặt phòng `bookingName` (CẦN máy chủ) · Người đặt `keyword` (cả khách chưa trả phòng, công ty) · Điện thoại `ordererPhone` · Mã đơn `bookingReference`. Chọn nhiều: Trạng thái `status` · Đối tác `partnerId` (`Reservation/SearchPartners`). Khoảng ngày: `arrival…` · `departure…` · `createdDate…` (cột ẩn) |
| Bỏ / chưa có | Bỏ cột «Khách trong đơn». Ba cột tiền KHÔNG có ô lọc: máy chủ không lọc theo số tiền, nút «Còn nợ» thay |
| Rút gọn phòng | Tối đa 3, nhiều hơn ⇒ 2 + «… +n»; rê chuột thấy đủ; phòng khớp ô tìm đứng trước |
| Thứ tự dòng | ĐỀ XUẤT: Đang ở → Đã đặt → còn lại. CẦN máy chủ (nay xếp theo `Id` giảm dần) |
| Đến / Đi hôm nay | Tô màu chính ngày đó trong cột Nhận → Trả |
| Folio còn nợ bị số gộp che | Dấu cảnh báo trước số tiền, rê chuột thấy số |
| 1366 | Năm ô chữ, Trạng thái và «Còn phải thu» thấy ngay; ngày, hai cột tiền chi tiết, đối tác cuộn ngang |

Khi áp màn thật: thêm tham số `BookingName` cho tìm đơn; đang gõ ô CHỮ nào cũng bỏ chip như `keyword` (`pickerQuery`), ô chọn / ngày thì lọc cùng chip. Không ghim cột: hai cột ghim sát nhau của bảng lõi hở khe làm chữ phía dưới lọt ra.

Vòng duyệt màn thật (2026-12-09): `BookingName` và thứ tự đang-ở-trước (`InHouseFirst`) đã thêm ở máy chủ. Khác bản mẫu đúng ba điểm: chưa đọc được phần Folio thì ô Phòng ghi «n phòng · m khách»; «… +n» tính cả phòng chưa gán số; đơn có nhiều phòng mà chưa gán cái nào ghi «n phòng chưa gán» (một phòng ⇒ «Chưa gán phòng»). Đo ở 1920 (đo lại sau khi thêm chữ mới, 2026-12-09): cột Phòng nới 120 → 132 px để «n phòng chưa gán» vừa một chữ số, cột đối tác bớt 152 → 146 px để bù; 14 cột vừa khít, không cuộn ngang; mỗi dòng 39 px; ô Phòng và ô «n phòng · m khách» đều có chú giải rê chuột, từ 10 phòng chưa gán trở lên chữ bị cắt «…» nhưng rê chuột thấy đủ; không ô nào khác cắt chữ ngoài tên đối tác dài.

### v2.8 — Tab giả «+» · nút theo LOẠI dịch vụ · hộp Thêm dịch vụ hai cột / MỘT cột (dev 2026-12-10, dòng 40 – 47) — ĐÃ áp màn thật 2026-12-10 («áp vào thật đi»)

**Trạng thái: `[dev duyệt 2026-12-10]`** («áp vào thật đi» — bản mẫu v2.8, gồm vòng 3 ở v2.8.8). Đã áp vào màn thật (`features/main/folio`), `screens.yaml` và F-08-01 · F-08-02; kết quả ở mục «Vòng duyệt màn thật — v2.8» cuối tệp. Bản mẫu giữ nguyên tới khi dev «chốt UI». Vòng 1 (dòng 40 · 41: tab giả, nút theo loại, hộp hai cột) số bề ngang là ước tính; vòng 2 (dòng 42 – 44) ĐO THẬT bằng `getBoundingClientRect` trên bản mẫu đang chạy (1366 × 768, Edge / Chrome không giao diện qua DevTools Protocol, chỉ đọc) — bảng ở v2.8.7. Vòng 3 (dòng 45 – 47: lưới 4 phần của khối nhập, dải tab Trang cao đều + tab «Đã huỷ» nhạt, mũi tên cuối nút menu thẳng tâm) cũng ĐO bằng `getBoundingClientRect` — mục v2.8.8; sơ đồ khối nhập có tỉ lệ từng hàng ở v2.8.8-A.

#### v2.8.1 Xem ở đâu (`/manage/<vai trò>/sample/folio-adjust-preview`, chỉ môi trường dev)

| Muốn xem | Địa chỉ (sau dấu `?`) | Thấy gì |
|---|---|---|
| Màn Folio mặc định | `view=folio` | Tab giả «+» sau tab Trang cuối; hàng «Thêm dịch vụ» có 4 nút loại ĐÚNG như CSDL dev: Ăn uống (3 dịch vụ) · Tiện ích và vận chuyển (4) · **Minibar và đồ uống (1)** · **Phụ phí và đền bù (1)** |
| Hộp HAI cột, loại ≤ 6 dịch vụ (không ô tìm dịch vụ) | `view=folio` bấm «+ Ăn uống» hoặc «+ Tiện ích và vận chuyển» · hoặc `view=post&state=room` | Hộp `dialog-xl`, cột «DỊCH VỤ» (không ô tìm) → phần nhập; tiêu đề «Thêm dịch vụ · Ăn uống» |
| Hộp HAI cột, Minibar 2 dịch vụ (ca hai cột cũ) | `view=post&state=minibar` (hoặc `view=folio&types=many` rồi nút «Minibar và đồ uống») | 2 dịch vụ ⇒ vẫn hai cột; dịch vụ «Theo sản phẩm» có ô tìm sản phẩm + «Đã chọn n» |
| Hộp HAI cột, loại NHIỀU dịch vụ (> 6) có ô tìm | `view=post&state=many-services` | «Spa & giải trí» 7 dịch vụ ⇒ cột dịch vụ CÓ ô «Tìm dịch vụ, sản phẩm» |
| Hộp MỘT cột, một dịch vụ theo sản phẩm | `view=post&state=one-product` (hoặc `view=folio` bấm «+ Minibar và đồ uống») | `dialog-lg`, dịch vụ «Minibar» đã chọn sẵn, thấy ngay ô tìm sản phẩm + 24 món có «− n +» |
| Hộp MỘT cột, một dịch vụ giá × số lượng | `view=post&state=one-simple` (hoặc `view=folio` bấm «+ Phụ phí và đền bù») | `dialog-lg`, «Phụ thu giường phụ» đã chọn sẵn, thấy ngay Giá · Số lượng · giảm giá · ghi chú; thân ôm vừa nội dung |
| Hộp một cột, dịch vụ chưa gắn sản phẩm | `view=post&state=no-product` | Ghi chú `link_off` «chưa gắn sản phẩm», không ghi được (đúng dữ liệu dev hiện nay) |
| Các ca còn lại của hộp | `view=post&state=main-one · main-many · whole · long-type · error · loading` | như v2.8 vòng 1 (`long-type` = loại tên rất dài, 2 dịch vụ) |
| Kịch bản «Nhiều loại» | `view=folio&types=many` (hoặc nút «Loại dịch vụ: …» trên thanh mẫu) | 9 loại ⇒ 4 nút + «Khác (5) ▾»; trong bộ này Minibar và Phụ phí có 2 dịch vụ (ca hai cột) |
| Bill đã huỷ · rỗng · thiếu quyền · nạp / lỗi nạp loại | `view=folio&state=cancelled · empty · no-post-role · types-loading · types-error` | như vòng 1 |
| Hộp ba cột còn lại | `view=folio` → chọn dòng → «Huỷ và ghi lại» | Hộp `dialog-2xl` ba cột (D8), có ô tìm xuyên mọi loại |

#### v2.8.2 Sơ đồ khối (1366 × 768, thứ tự đọc = thứ tự Tab)

Màn Folio (`dialog-fullscreen`, không footer — UL10):

```
┌ Đầu hộp: Folio · BK-… · Người đặt … (đầu hộp như màn thật)                           [×] ┐
│ Dải tổng (6 ô, ô «Dư nợ» tô nhạt)                                                         │
│ ┌ T1 cột Folio 328 px ──┐ ┌ Panel phải ───────────────────────────────────────────────┐ │
│ │ Tìm · lọc · chip      │ │ P.103 › Folio 10 › Trang 1            [Tổng loại] [Khách]  │ │
│ │ ▌P.103 · Folio 10     │ │ ┌T2┐┌──────┐┌──────┐ ┌───┐   ← hàng tab: tab thật + MỘT     │ │
│ │  P.105 · …            │ │ │Tr1││ Tr 2 ││ HỦY  │ │ + │     tab giả «+» (nét đứt, nhạt)  │ │
│ │  …                    │ │ ├───┴┴──────┴┴──────┴─┴───┴──────────────────────────────┐ │ │
│ │  phân trang 10        │ │ │ Hàng 1  Thêm dịch vụ  [+ Ăn uống][+ Tiện ích…][+ Minibar │ │ │
│ │                       │ │ │                       và đồ uống][+ Phụ phí và đền bù]    │ │ │
│ │                       │ │ │                       (≤5 nút; hơn ⇒ 4 nút + Khác (n) ▾) │ │ │
│ │                       │ │ │ Hàng 2  [Thanh toán][Đặt cọc][Thu chi khác ▾]│[Ghi khác ▾]│ │ │
│ │                       │ │ │         [Lọc]                                             │ │ │
│ │                       │ │ │ Hàng lọc / dải chọn dòng (cùng chỗ, cùng cao)            │ │ │
│ │                       │ │ │ Bảng giao dịch … (cuộn trong khung)                       │ │ │
│ │                       │ │ │ Chân: Đã chọn n · phân trang 50                           │ │ │
│ └───────────────────────┘ │ └───────────────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────────────────────────────┘
```

Hộp «Thêm dịch vụ» CA HAI CỘT — loại có 2…n dịch vụ (`dialog-xl` 960 px; `g-dialog-footer` giữ nguyên):

```
┌ Thêm dịch vụ · X                      Ghi vào P.103 › Folio 10 › Trang 1          [×] ┐
│ ┌ Cột dịch vụ 320 px ───────┐ ┌ Cột nhập 588 px — thẻ trắng nổi ─────────────────────┐ │
│ │ ≤ 6 dịch vụ: tiêu đề      │ │ Tên dịch vụ (2/4)  ·  Phòng phát sinh (2/4)          │ │
│ │   «DỊCH VỤ» (KHÔNG ô tìm) │ │ Giá 2 · SL 2  │  CK % 1 · CK tiền 1 · Ghi chú 2  (/4)  │ │
│ │ > 6 dịch vụ: ô «Tìm dịch  │ │ (theo sản phẩm: ô tìm món + «Đã chọn n» + danh sách  │ │
│ │   vụ, sản phẩm»           │ │  món, mỗi món «tên · tồn · giá · − n +»)             │ │
│ │ ▸ Dịch vụ 1  giá  thuế    │ │ ─────────────────────────────────────────────────── │ │
│ │ ▸ Dịch vụ 2 (đang chọn)   │ │ Dải tiền ghim đáy: Trước thuế … phí … thuế … │ TỔNG  │ │
│ │ …  (chỉ loại X, cuộn)     │ │                                                      │ │
│ └───────────────────────────┘ └──────────────────────────────────────────────────────┘ │
│ [Đóng]                                         [Lưu và thêm mới]  [Lưu & đóng]        │
└──────────────────────────────────────────────────────────────────────────────────────┘
```

Hộp «Thêm dịch vụ» CA MỘT CỘT — loại chỉ có 1 dịch vụ (`dialog-lg` 720 px; dịch vụ đã chọn sẵn, KHÔNG có cột dịch vụ):

```
┌ Thêm dịch vụ · Minibar và đồ uống     Ghi vào P.103 › Folio 10 › Trang 1          [×] ┐
│ ┌ Cột nhập 680 px (cột duy nhất) — thẻ trắng nổi ──────────────────────────────────┐ │
│ │ Minibar (2/4)                                      [Phòng phát sinh* P.103 ▾] (2/4)│ │
│ │ Đang ghi · Đã gồm thuế phí                                                        │ │
│ │ [🔍 Tìm trong 24 sản phẩm (3/4)                    ] [Đã chọn 0] (1/4)             │ │
│ │ Bia lon 330ml …… Tồn 24   100.000   [− 0 +]   (danh sách món cuộn)                │ │
│ │ [Chiết khấu % (1/4)] [Chiết khấu tiền (1/4)] [Ghi chú (2/4)]      (luôn hiện)     │ │
│ │ Dải tiền ghim đáy: Trước thuế … + Phí … + Thuế …                  Tổng  —        │ │
│ └───────────────────────────────────────────────────────────────────────────────────┘ │
│ [Đóng]                                         [Lưu và thêm mới]  [Lưu & đóng]        │
└──────────────────────────────────────────────────────────────────────────────────────┘
(dịch vụ giá × số lượng: thay khối món bằng hàng «Giá · Số lượng»; thân ôm vừa nội dung, không kéo cao)
```

#### v2.8.3 Thiết kế SRS ↔ Bản mẫu ↔ Màn thật (chỉ phần ĐỔI ở v2.8)

| Phần tử | SRS (nguồn) | Bản mẫu v2.8 | Màn thật hiện tại | Kết luận |
|---|---|---|---|---|
| Tab «Trang mới» | F-08-01 R-08-01-8 · mục Cột phải: hàng chip Trang có «CHƯA TẠO»; SRS không nói hình dạng nút «+ Trang mới» | Tab giả: `button.fo-t2tab.fo-t2tab--new` chỉ có icon `add`, nét đứt + nhạt, `aria-label` + `matTooltip` «Trang mới», đứng NGOÀI `role=tablist` nhưng liền hàng sau tab cuối; tab thật «Trang mới» (khi đã có sẵn trong danh sách) vẫn là tab thường | `g-button type="text"` «+ Trang mới» nằm cạnh hàng tab (`folio-main.component.html:174`) | SRS-im-lặng · LỆCH-do-dev-yêu-cầu (dòng 40), chờ duyệt |
| Nút «Thêm dịch vụ» | F-08-01 UI-08-01-5 «MỘT nút chính duy nhất `Thêm dịch vụ`»; F-08-01 M1 trạng thái rỗng «kèm nút `Thêm dịch vụ`» | MỘT `g-button` tonal `sm` + icon `add` cho MỖI loại (tên loại = nhãn), tối đa 5 trực tiếp, nhiều hơn ⇒ 4 + «Khác (n) ▾»; khung rỗng giữ MỘT nút «Thêm dịch vụ ▾» (menu các loại) | một `g-button` «Thêm dịch vụ» (`folio-main.component.html:182`, rỗng: `:285`) | LỆCH-do-dev-yêu-cầu (dòng 41), chờ duyệt; khi áp phải cập nhật UI-08-01-5 |
| Hộp Thêm dịch vụ — loại NHIỀU dịch vụ | F-08-02 UI-08-02-1 «`dialog-2xl` ba cột (loại → dịch vụ → nhập)» · UI-08-02-2 · R-08-02-4 «chia nhóm theo loại dịch vụ» | Mở từ nút loại: `dialog-xl` HAI cột (dịch vụ của loại + nhập); tên loại ở tiêu đề «Thêm dịch vụ · X»; bỏ «Gần đây» | `dialog-2xl` ba cột (`folio-main.component.ts:1143`) | LỆCH-do-dev-yêu-cầu (dòng 41), chờ duyệt; R-08-02-4 vẫn đúng (nhóm theo loại = mỗi nút một loại) |
| **A.** Hộp Thêm dịch vụ — loại MỘT dịch vụ | F-08-02 luồng bước 2 «Chọn dịch vụ (theo nhóm loại dịch vụ, có ô tìm)»; UI-08-02-2 «chọn dịch vụ bằng danh sách theo loại + ô tìm» | Dịch vụ duy nhất TỰ CHỌN SẴN (ô `serviceId` điền sẵn), BỎ cột dịch vụ ⇒ hộp MỘT cột `dialog-lg`; «Lưu và thêm mới» ở lại đúng dịch vụ + loại; không bỏ khối tiền ghim đáy, «Phòng phát sinh», giảm giá, ghi chú | chưa có (hộp ba cột, luôn phải bấm chọn dịch vụ) | LỆCH-do-dev-yêu-cầu (dòng 42), chờ duyệt; luật ghi (R-08-02-7 phòng bắt buộc, R-08-02-10 sửa giá, R-08-02-14 sản phẩm) KHÔNG đổi |
| **B.** Ô tìm của cột dịch vụ | F-08-02 R-08-02-4 «có ô tìm theo tên»; UI-08-02-2 | Loại ≤ 6 dịch vụ (`SERVICE_SEARCH_HIDDEN_UP_TO = 6`) ⇒ KHÔNG có ô tìm, cột có tiêu đề «DỊCH VỤ»; > 6 ⇒ có ô tìm; ô tìm SẢN PHẨM ở khối nhập giữ nguyên (không theo ngưỡng); hộp ba cột («Huỷ và ghi lại») luôn có ô tìm xuyên mọi loại | ô tìm luôn hiện | LỆCH-do-dev-yêu-cầu (dòng 43), chờ duyệt; ngưỡng 6 do pt-ui đề xuất (D10) |
| **C.** Bề rộng cột dịch vụ + chữ gợi ô tìm | SRS-im-lặng (UI-08-02-1 chỉ nói ba cột) | Cột dịch vụ `20rem` = 320 px (trước 272 px); gợi ô tìm «Tìm dịch vụ, sản phẩm» (bỏ tên loại vì đã ở tiêu đề); một biến `--fpc-svc-w` dùng chung hộp hai và ba cột | cột `17rem` + gợi «Tìm trong {loại}» (bản mẫu vòng 1) · hộp thật 3 cột `17rem` | SRS-im-lặng · đổi theo yêu cầu dev (dòng 44) |
| «Huỷ và ghi lại» | F-08-02 (hộp thay thế, R-08-0x huỷ + ghi lại) | Vẫn hộp ba cột `dialog-2xl` (dịch vụ thay thế có thể thuộc loại khác) | như bản mẫu | KHỚP, không đổi (D8) |
| Quyền ghi dịch vụ | F-08-02 `PostService` · mục thiếu quyền ẨN (ux-global) | Thiếu quyền ⇒ hàng nút loại ẨN (không khoá); bill huỷ / Folio đóng sổ ⇒ KHOÁ + lý do tooltip như nút cũ | như bản mẫu cho một nút | KHỚP |
| Nguồn danh sách loại | F-08-02 `GetPostContext` | Bản mẫu: dữ liệu giả `serviceTypesOf(…)` | `loadFilterContext()` đã gọi `postContext(reservationId,'service')`, trả `services[]` kèm `serviceTypeId/serviceTypeName` ⇒ nhóm theo loại, đếm số dịch vụ mỗi loại ngay trên FE | Không cần API / BE mới (D7) |

#### v2.8.4 Tự kiểm: TẤT CẢ dòng yêu cầu 1–47 (v2.8 phải thoả mọi dòng còn hiệu lực)

| Dòng | Kết quả | Ghi chú |
|---|---|---|
| 1 | giữ | v2 chung, không đổi |
| 2 · 3 | đã thay bởi 14 | không còn điều chỉnh / chuỗi số cuối; v2.8 không đụng |
| 4 | THOẢ, tốt hơn | nơi ghi vẫn = Folio + trang đang xem; bấm nút loại chọn sẵn loại, loại một dịch vụ chọn sẵn luôn dịch vụ ⇒ ít ô / ít cú bấm phải chọn nhất |
| 5 · 6 | THOẢ | khối mới cùng kiến trúc màn thật; bản mẫu đã đồng bộ lại với màn thật (cột Folio 328 px, tab bo 4 px, tab thường không nền); bảng SRS ↔ mẫu ↔ thật ở v2.8.3 |
| 7 | THOẢ | chỉ token lõi (`--g-space-*`, `--g-color-*`), không `!important`, không `::ng-deep` mới; biến `--fpc-svc-w` có `var(…, 20rem)` mặc định |
| 8 | giữ | tab dọc Folio không đổi |
| 9 | THOẢ | tab giả cùng ngôn ngữ tầng T2; tên loại ở tiêu đề hộp + đường dẫn «Ghi vào …» ⇒ biết đang ghi vào đâu |
| 10 · 11 | đã thay bởi 21 | tab giả theo luật viền hàng 21 |
| 12 | THOẢ | nút loại `tonal` (màu chính, không phải màu ngữ nghĩa); tab giả trung tính; không thêm chip màu |
| 13 | giữ | hộp Chi tiết không đổi |
| 14 | giữ | không có nút điều chỉnh; «Huỷ và ghi lại» vẫn có (hộp ba cột) |
| 15 | giữ | `BillType` vẫn quyết định bảng món; loại một dịch vụ theo sản phẩm thấy ngay bảng món |
| 16 | THOẢ | (2)(10) «Lưu và thêm mới» giữ dịch vụ + phòng, ở lại ĐÚNG loại — bấm thử trên bản mẫu cả hộp một cột giá × số lượng («Đã ghi Phụ thu giường phụ × 1 · 231.000») lẫn một cột theo sản phẩm («Đã ghi Minibar: 2 × Bia lon 330ml · 200.000»), tiêu đề + dịch vụ giữ nguyên, không hiện cột dịch vụ; (3) phòng phát sinh theo Folio; (4)(13) màn ≤ 1180 hoặc cao ≤ 760: hàng nút ghi tự xuống dòng (`g-cluster` flex-wrap); hộp vừa 1280 × 720 (đáy hộp 668 px) |
| 17 · 18 | giữ | đã áp màn thật; ca `auto-move` vẫn có |
| 19 | đã thay bởi 21 | |
| 20 | giữ | không thêm câu hướng dẫn thường trực |
| 21 | THOẢ | tab giả: viền `outline-variant` 1 px, bo như tab Trang; chỉ khác nét đứt + nhạt |
| 22 | THOẢ (thiết kế; chưa đo lại chiều cao hàng nút ở vòng 2) | «+» nằm cạnh tab, hàng Trang luôn hiện; chống nhảy: hàng nút ghi luôn 2 hàng, nạp loại dùng khung xương cùng chiều cao 30 px, loại không đổi theo Folio; vòng 3: dải tab Trang đo 38 px đều có / không có tab «Đã huỷ» (trước 42 / 38) — dòng 46, v2.8.8-C |
| 23 | THOẢ (ước tính) | tab giả ≈ 40 px thay cụm chữ «+ Trang mới» ≈ 110 px ⇒ hàng tab hẹp hơn, bảng không tràn thêm (số tab giả chưa đo riêng) |
| 24 | giữ | «Chưa gán phòng» không đổi |
| 25 | giữ | thân hộp dùng lại, `.g-form` bọc như cũ |
| 26 | THOẢ | nút loại có icon `add`; «Khác (n) ▾» icon `more_horiz`; nút «Thêm dịch vụ ▾» ở khung rỗng icon `add`; «Tải lại» icon `refresh`; vòng 3: mũi tên cuối nút menu 16 × 16 (nút `md` 18 × 18) thẳng tâm chữ — dòng 47, v2.8.8-D |
| 27 | THAY MỘT PHẦN | ba cột chỉ còn ở «Huỷ và ghi lại»; mở từ nút loại: hai cột (nhiều dịch vụ) hoặc MỘT cột (một dịch vụ); «Gần đây» không còn ở hộp khoá loại (D3) |
| 28 | giữ | không có khối «Cả đơn» |
| 29 | giữ | các khối rời; ĐO thực tế khe giữa hai khối = 12 px (`--g-space-3`); «16 px» ở dòng 29 là số cũ của lúc vẽ, không đổi ở v2.8 |
| 30 · 31 | giữ | dải tiền thấp; tiêu đề hộp nay thêm tên loại; ô phòng phát sinh góc phải cột nhập, luôn hiện ở cả hộp một cột |
| 32 | giữ | «Tồn n» ở danh sách món |
| 33 | giữ | danh sách Folio, không đụng |
| 34 | giữ | đổi dịch vụ TRONG loại nhiều dịch vụ vẫn giữ phần nhập riêng; đóng hộp khi đã nhập thì hỏi; hộp một cột chỉ có một dịch vụ nên không có chuyện lây số liệu |
| 35 | giữ | trang danh sách không đụng |
| 36 | THOẢ, đổi hệ quả | ô tìm món (khối nhập) giữ nguyên ở cả hộp một cột; ô tìm dịch vụ chỉ còn khi loại > 6 dịch vụ và chỉ tìm TRONG loại («Tìm dịch vụ, sản phẩm» khớp tên dịch vụ lẫn tên sản phẩm của loại đó) — muốn món ở loại khác phải đóng hộp, bấm nút loại khác (D4) |
| 37 | giữ | lỗi màn thật, không liên quan |
| 38 | giữ | `ct-stepper` mỗi món một dòng; ở hộp một cột có thêm chỗ (cột tên 276 px) |
| 39 | THAY MỘT PHẦN | phần «chốt UI hộp Thêm dịch vụ ba cột» bị thay bởi dòng 41 – 44 cho lối mở từ nút loại; chờ dev duyệt |
| 40 | THOẢ | tab giả «+» (A của vòng 1) |
| 41 | THOẢ | nút theo loại (B) + hộp hai cột (C) của vòng 1; vòng 2 chỉ thêm ca một cột và bỏ ô tìm khi ít dịch vụ |
| 42 | THOẢ | loại một dịch vụ ⇒ hộp MỘT cột, dịch vụ chọn sẵn, cột dịch vụ BỎ; loại ≥ 2 dịch vụ giữ hai cột; «Lưu và thêm mới» ở lại đúng dịch vụ + loại (bấm thử); cỡ `dialog-lg` đo ở v2.8.7; không bỏ khối tiền ghim đáy / phòng phát sinh / giảm giá / ghi chú; có ca bán theo sản phẩm lẫn giá × số lượng |
| 43 | THOẢ, chờ dev chốt ngưỡng | loại ≤ 6 dịch vụ ⇒ không ô tìm dịch vụ; > 6 ⇒ có (ca `many-services`); ô tìm sản phẩm giữ nguyên |
| 44 | THOẢ theo cách hiểu «ngang» (chờ dev xác nhận) | ô tìm không còn bị cắt chữ; cột dịch vụ 272 → 320 px (đo); nếu «ngắn» là chiều CAO thì D13 |
| 45 | THOẢ | khối nhập hộp Thêm dịch vụ (MỘT cột, HAI cột, ba cột «Huỷ và ghi lại») đều `g-form-row--4`: 2+2 · 2+2 · 3+1 · 1+1+2, ĐO 0 px lệch so với bốn đường chia ở 1366 × 768 và 1280 × 720 (bảng v2.8.8-A); mép trái ô Phòng = Số lượng = Ghi chú. Hộp khác: chỉ liệt kê (D14), chưa sửa; `g-col-3` thiếu ở lõi ⇒ lớp tạm `.fpc__span-3` (D15) |
| 46 | THOẢ | dải tab Trang 38 px đều (đo 4 ca, lệch 0; trước 4 px); tab «Đã huỷ» icon `block` 16 px + chữ nhạt chưa chọn, primary khi chọn (ảnh x3); chưa sửa màn thật (lỗi có hôm nay) |
| 47 | THOẢ | bốn mũi tên cuối nút menu: hộp 16 × 16 (nút `md` 18 × 18), cy mũi tên − cy nút = 0,0; ảnh phóng ×4 xem: glyph ngang tâm chữ; chưa sửa màn thật (lỗi có hôm nay ở 2 nút) |

#### v2.8.5 Điểm cần dev quyết (mỗi điểm đã vẽ SẴN mặc định trên bản mẫu)

| # | Câu hỏi | Mặc định đã vẽ | Cách đổi nếu không đồng ý |
|---|---|---|---|
| D1 | Bề ngang 1366: nút loại + nút thu chi có vừa MỘT hàng không? | KHÔNG (ước ≈ 1160 px so với ≈ 946 px chỗ trống) ⇒ HAI hàng cố định: hàng 1 «Thêm dịch vụ» + nút loại, hàng 2 Thanh toán · Đặt cọc · Thu chi khác · Ghi khác · Lọc. Ước 4 loại ≈ 707 px, 5 loại ≈ 830 px, vẫn một hàng (số ước tính vòng 1) | gộp một hàng chỉ khi ≤ 2 loại; hoặc đưa «Thanh toán» lên đầu hàng 1 |
| D2 | Nhiều loại / tên loại dài? | ≤ 5 loại: tất cả nút trực tiếp; ≥ 6: 4 nút + «Khác (n) ▾» (menu, mỗi mục có icon + `title`). Loại không có dịch vụ nào thì KHÔNG có nút. Ca tên rất dài ở NÚT TRỰC TIẾP chưa vẽ (ca «Nhiều loại» đặt tên dài vào menu); nút dài tự xuống dòng nhờ `g-cluster` | dev cho ngưỡng khác (ví dụ 4 hoặc 6); hoặc yêu cầu cắt «…» tên dài trên nút (cần quy ước lõi, hiện chưa có) |
| D3 | «Gần đây» còn không? | BỎ ở hộp khoá loại (không còn cột loại để đặt). Hộp «Huỷ và ghi lại» (ba cột) giữ như cũ | thêm hàng «Gần đây» ngay trên danh sách dịch vụ của loại — cần dev xác nhận có cần |
| D4 | Ô tìm trong hộp khoá loại? | Tìm CHỈ trong loại đã chọn, và chỉ có khi loại > 6 dịch vụ (D10); gợi «Tìm dịch vụ, sản phẩm» | cho tìm mọi loại (nhưng loại đã bỏ khỏi tiêu đề thì dễ nhầm) |
| D5 | Khung rỗng của bill? | MỘT nút «Thêm dịch vụ ▾» (outlined) mở menu các loại — đúng SRS «rỗng kèm nút Thêm dịch vụ», không chép dãy nút | hiện luôn dãy nút loại ở khung rỗng |
| D6 | Bill huỷ / đóng sổ / thiếu quyền? | Bill huỷ · Folio đóng sổ ⇒ KHOÁ cả hàng + lý do tooltip (như nút cũ). Thiếu quyền `PostService` ⇒ ẨN hàng nút loại (mục thiếu quyền ẩn, không khoá). Loại + MAIN nhiều phòng: ô «Phòng phát sinh» ở cột nhập như cũ (ca `main-one` · `main-many` · `whole`) | không |
| D7 | Danh sách loại lấy từ đâu? | Từ `postContext(..., 'service')` mà màn thật đã gọi để nạp ô lọc «Dịch vụ» (nhóm theo `serviceTypeId` / `serviceTypeName`); nạp riêng ⇒ có khung xương và «Tải lại» (ca `types-loading` · `types-error`), cả màn không chờ | không cần API mới |
| D8 | «Huỷ và ghi lại» dùng hộp nào? | Vẫn hộp ba cột (dịch vụ thay thế có thể thuộc loại khác) | khoá theo loại của giao dịch gốc (hộp hai cột) nếu dev chốt chỉ được thay trong cùng loại |
| D9 | Kiểu nút loại: `tonal` hay tô đặc? | `tonal` (SRS «MỘT nút tô đặc duy nhất»; nhiều nút tô đặc lấn át) trên nền hàng 2 `outlined` | một nút tô đặc cho loại hay dùng nhất — đòi dữ liệu «hay dùng», chưa có |
| D10 | Ngưỡng ẨN ô tìm dịch vụ (dòng 43)? | `SERVICE_SEARCH_HIDDEN_UP_TO = 6`: loại ≤ 6 dịch vụ KHÔNG ô tìm, > 6 có. Lý do (đo ở 1280 × 720, vùng danh sách 360 px khi chưa có ô tìm, mỗi dịch vụ cao 56 px + khe 2 px): 6 dịch vụ = 346 px nhìn trọn không cuộn; 7 dịch vụ = 404 px phải cuộn ⇒ lúc đó cần ô tìm | dev nêu số khác (một hằng ở `parts/folio-write.model.ts`, màn thật đặt cùng hằng); hoặc luôn hiện ô tìm khi loại có ≥ 2 dịch vụ |
| D11 | Cỡ hộp MỘT cột (dòng 42)? | `dialog-lg` 720 px: cột nhập 680 px (rộng hơn 588 px của hộp hai cột), cột tên sản phẩm 276 px, ba ô giảm giá / ghi chú 205 px; `dialog-md` 480 px KHÔNG đủ (tính từ số đo hộp `lg`: cột nhập ≈ 440 px, cột tên sản phẩm ≈ 36 px sau khi trừ «tồn · giá · − n +») — lõi chỉ có sm 360 · md 480 · lg 720 · xl 960 · 2xl 1200 | không có cỡ giữa 480 và 720 nếu không thêm lớp cỡ mới ở lõi (phiếu lõi) |
| D12 | Bề rộng cột dịch vụ (dòng 44)? | `20rem` = 320 px (đo 5 mức, v2.8.7): chữ gợi không cắt từ 17rem; tên dịch vụ dài nhất của mẫu («Spa — massage đá nóng 90 phút») chỉ còn 1 tên xuống 2 dòng; cột nhập còn 588 px, cột tên sản phẩm 184 px so với tên mẫu dài nhất 135 px | `21rem` (336 px) để mọi tên mẫu một dòng nhưng cột nhập còn 572 px (tên sản phẩm 168 px); hoặc giữ `17rem` (chỉ đổi chữ gợi) |
| D13 | «Form trái hơi ngắn» là NGANG hay CAO? | pt-ui hiểu là NGANG vì ảnh dev nhìn là chữ ô tìm bị cắt «…» và cột chỉ ≈ 272 px; «ngắn» của ô / cột thường nói về bề ngang. Nếu dev muốn nói CHIỀU CAO (cột trái chỉ 3 – 4 dòng, phần nền xám bên dưới trống): đề xuất thay thế — cột dịch vụ ôm vừa danh sách, hoặc hàng «Gần đây» lấp chỗ trống | điều phối hỏi lại dev; sửa nhỏ ở bản mẫu |
| D14 | Hộp nào khác cũng đổi sang lưới 4 phần (dòng 45)? | CHỈ LIỆT KÊ ở v2.8.8-B: 4 hộp VI PHẠM (Thêm dịch vụ màn thật, Chiết khấu toàn đơn, Thanh toán thay khách bỏ đi, Huỷ và ghi lại — mỗi hộp có 3 đều rồi 2 đều), 5 hộp lệch nhẹ, 2 khối chỉ đọc; chưa hộp nào ngoài Thêm dịch vụ (bản mẫu) bị sửa | dev chọn hộp nào áp; đề xuất 4 hộp VI PHẠM cùng một lượt, hộp lệch nhẹ để sau |
| D15 | Lõi chưa có lớp span 3 | `.fpc__span-3` TẠM ở scss bản mẫu (ghi chú «TẠM, CHỜ LÕI»), xin lõi `.g-col-3` (v2.8.8-F) | dev / điều phối quyết có tạo phiếu lõi; nếu không thì giữ lớp cục bộ ở màn thật |
| D16 | Tab «Đã huỷ»: icon và độ nhạt (dòng 46) | giữ icon `block` 16 px; chữ + icon `--g-color-outline` khi chưa chọn, primary khi chọn; lý do: `cancel` giống nút đóng tab, `do_not_disturb_on` đọc như «xoá bớt» | đổi icon, hoặc bỏ độ nhạt (cùng màu các tab Trang) nếu dev muốn tab huỷ ngang hàng |
| D17 | Khe chữ – mũi tên của nút menu (dòng 47) | hộp mũi tên theo `--_icon`, lề 0: khe nhìn thấy ≈ 4 px (dấu v tự chừa 4 px mỗi bên) | thêm `margin-inline-start: var(--g-space-1)` nếu dev thấy sát (≈ 8 px nhìn thấy) |

#### v2.8.6 Việc áp màn thật (CHỈ sau khi dev duyệt bản mẫu; do `/vibe`, không phải pt-ui)

| Việc | Tệp |
|---|---|
| Tab giả «+»: thay `data-fo="bill-new"` bằng nút tab giả trong hàng T2; thêm `.fo-t2tab--new` vào scss | `features/main/folio/main/folio-main.component.{html,scss}` (dòng 174) |
| Hàng nút theo loại: nhóm `ctx.services[]` theo `serviceTypeId`, `typeButtons` / `typeMore`, `openPostService(typeId?)` truyền `typeId` qua `writeData()`; khung rỗng đổi sang menu | `folio-main.component.{html,ts}` (dòng 182 · 285 · 1141) |
| Hộp khoá loại: `FolioPostBodyComponent` nhận `lockedType`, ẩn cột loại, tìm trong loại; tiêu đề «Thêm dịch vụ · X» | `features/main/folio/post-service/folio-post-body.component.{ts,html,scss}`, `folio-post-service-form.component.{ts,html}`, `folio.write-base.ts` (thêm `typeId?` vào `FolioWriteData`) |
| **(vòng 2) Tự chọn dịch vụ khi loại chỉ có 1 dịch vụ:** hộp (form cha) đặt sẵn `serviceId` = dịch vụ duy nhất của loại khi `ctx.services.filter(serviceTypeId === typeId).length === 1`; thân tính `single` = đã khoá loại && đúng 1 dịch vụ ⇒ bỏ cột dịch vụ, thêm lớp `fpc__cols--single`; dịch vụ giá × số lượng thêm `fpc__cols--fit` (thân ôm nội dung) | cùng ba tệp trên |
| **(vòng 2) Cỡ hộp theo số dịch vụ:** nơi mở quyết cỡ — 1 dịch vụ ⇒ `dialog-lg`, nhiều ⇒ `dialog-xl`, «Huỷ và ghi lại» ⇒ `dialog-2xl` (hộp ba cột) | `folio-main.component.ts` `openPostService` (dòng 1143 hiện `dialog-2xl`) |
| **(vòng 2) Ẩn ô tìm dịch vụ theo ngưỡng:** hằng `SERVICE_SEARCH_HIDDEN_UP_TO = 6` (số dev chốt ở D10); khi ẩn, cột có tiêu đề «DỊCH VỤ» (`folio.postCols.services`); hộp ba cột luôn có ô tìm | `folio-post-body.component.{ts,html}` + một hằng ở `folio.util.ts` hoặc đầu thân |
| **(vòng 2) Bề rộng cột trái:** `.fpc__cols` / `--locked` dùng `var(--fpc-svc-w, 20rem)` (số dev chốt ở D12) thay `17rem`; gợi ô tìm dùng `folio.postCols.search` («Tìm dịch vụ, sản phẩm»), khoá `folio.postCols.searchType` không còn dùng | `folio-post-body.component.{scss,ts}` |
| **(vòng 2) Chữ ô trống của hộp hai cột:** hộp khoá loại dùng `folio.postCols.pickServiceLeft` («Chọn một dịch vụ ở danh sách bên trái»); hộp ba cột giữ `pickService` («… ở cột giữa») | `folio-post-body.component.html` |
| **(vòng 2) Dữ liệu dev:** dịch vụ Minibar ở CSDL dev đang «Chưa gắn sản phẩm» ⇒ khi áp, bấm «Minibar và đồ uống» sẽ thấy ghi chú `link_off` (`folio.post.products.notLinked`) và không ghi được cho tới khi dev gắn sản phẩm cho dịch vụ (cấu hình dữ liệu, KHÔNG phải lỗi mã) | — |
| Khoá i18n đã THÊM (không đổi / xoá khoá cũ): `folio.main.typesLoading` · `typesError` · `typesRetry`, `folio.btn.addServiceType` · `moreTypes`, `folio.post.service.titleType`, `folio.postCols.searchType` (vòng 1, nay không dùng), **`folio.postCols.pickServiceLeft` (vòng 2)** | `features/main/folio/i18n/{vi,en}.json` (đã có; vi / en cùng 926 khoá) |
| Tệp thử nối dây cần cập nhật khi áp | `FE/scripts/tests/folio-wiring.test.mjs` (thêm kiểm: nút theo loại, tab giả không `role=tab`, hộp khoá loại, loại một dịch vụ tự chọn + không cột dịch vụ, ngưỡng ô tìm) |
| `screens.yaml` + SRS cùng đồng bộ | `_contracts/modules/Folio/screens.yaml` — `FolioPostServiceForm.dialog.size` `2xl` ⇒ `xl` (nhiều dịch vụ) / `lg` (một dịch vụ) khi mở theo loại + chú thích `# dev 2026-12-10`; F-08-01 UI-08-01-5 · F-08-02 UI-08-02-1 / UI-08-02-2 / R-08-02-4 qua `spec-update` (mỗi dòng ghi `[dev …]` chỉ SAU khi dev duyệt) |
| **(vòng 3) Lưới 4 phần khối nhập (dòng 45):** hàng Giá · Số lượng (dòng 110) → `g-form-row--4` + `g-col-2` ×2; hàng Chiết khấu % · tiền · Ghi chú (dòng 116) → `g-form-row--4`, Ghi chú `g-col-2`; đầu khối tên dịch vụ `g-col-2` + ô Phòng phát sinh `g-col-2` (bỏ bề rộng cố định của ô phòng); hàng theo sản phẩm: ô tìm span 3 (`.fpc__span-3` tạm nếu lõi chưa có `g-col-3`, D15) + nút «Đã chọn n» `g-button fullWidth`; mẫu: `features/sample/folio-adjust-preview/parts/folio-post-body.component.{html,scss}` | `features/main/folio/post-service/folio-post-body.component.{html,scss}` |
| **(vòng 3) Dải tab Trang cao đều + tab «Đã huỷ» (dòng 46) — LỖI CÓ Ở MÀN THẬT HÔM NAY, sửa độc lập được khi dev gật:** thêm luật `.fo-t2tab > .fo-t2ic.mat-icon { font-size: var(--g-text-lg); inline-size: 1em; block-size: 1em; line-height: 1 }`, đổi `.fo-t2row { align-items: stretch }`, thêm `.fo-t2tab--cancelled:not(.is-sel) { color: var(--g-color-outline) }`; HTML dòng 169: `class="icon-sm"` → `class="fo-t2ic"` và tab huỷ thêm `[class.fo-t2tab--cancelled]="tab.kind === 'cancelled'"` | `features/main/folio/main/folio-main.component.{ts (styles nội tuyến ≈ dòng 113 – 143),html (dòng 169)}` |
| **(vòng 3) Mũi tên cuối nút menu (dòng 47) — LỖI CÓ Ở MÀN THẬT HÔM NAY, sửa độc lập được khi dev gật:** đúng HAI chỗ — dòng 190 (`morePay`) và 213 (`moreWrite`): `class="icon-sm g-ml-1"` → `class="fo-menuic"`; thêm vào `styles`: `.fo-menuic.mat-icon { font-size: var(--_icon, 16px); inline-size: var(--_icon, 16px); block-size: var(--_icon, 16px); line-height: var(--_icon, 16px); margin-inline-start: 0; vertical-align: middle }` (biến `--_icon` do `g-button` đặt theo cỡ nút). Khi lõi có `iconEnd` / `menu` cho `g-button` (v2.8.8-F) thì bỏ lớp này | `features/main/folio/main/folio-main.component.{html,ts}` |
| **(vòng 3) Tệp thử nối dây khi áp:** thêm kiểm «không còn `icon-sm` trong `g-button` / tab Trang», «khối nhập không còn `g-form-row--2` / `--3`» | `FE/scripts/tests/folio-wiring.test.mjs` |
| Bản mẫu | giữ nguyên tới khi dev xem màn thật; xoá khi dev chốt |

#### v2.8.7 Số đo bản mẫu (vòng 2, `getBoundingClientRect`, bản mẫu đang chạy; ảnh ở `.local/ui-ops/folio-v28-mot-dv/`, không vào git)

Đo cách: Edge / Chrome không giao diện nối DevTools Protocol (cùng bộ nối của `scripts/ui-ops`), mở bản mẫu qua `/manage/QUAN_TRI-2038/sample/folio-adjust-preview`, bấm nút loại ở `view=folio`, đọc `getBoundingClientRect` của hộp và các cột; chỉ đọc, không bấm nút ghi, bản mẫu không có API. Mọi số là px.

| Hộp (mở từ Màn Folio, không thanh dev) | Khung nhìn | Hộp (rộng × cao) | Cột dịch vụ | Cột nhập | Cột tên sản phẩm | Ba ô giảm giá / ghi chú (mỗi ô) |
|---|---|---|---|---|---|---|
| Hai cột — Tiện ích và vận chuyển (4 dịch vụ) | 1366 × 768 | 960 × 658 (đáy 719) | **320** (trước 272) | **588** (trước 636) | — | — |
| Hai cột — Minibar 2 dịch vụ (ca `minibar`, có thanh dev) | 1366 × 768 | 960 × 659 | 320 | 588 | 184 (trước 232) — tên sản phẩm mẫu dài nhất 135, không cắt | 174 (trước 190) |
| Một cột — Minibar và đồ uống (theo sản phẩm) | 1366 × 768 | 720 × 658 (đáy 719) | không có | **680** | 276 — không cắt | 205 |
| Một cột — Phụ phí và đền bù (giá × số lượng, thân ôm nội dung) | 1366 × 768 | 720 × 428 | không có | 680 | — | 205 (Giá · Số lượng 313 mỗi ô) |
| Một cột — Minibar và đồ uống | 1280 × 720 | 720 × 610 (đáy 668) | không có | 680 | 276 | — |
| Hai cột — Tiện ích và vận chuyển | 1280 × 720 | 960 × 610 (đáy 668) | 320 | 588 | — | — |
| Một cột — Minibar và đồ uống | 1920 × 1080 | 720 × 762 | không có | 680 | 276 | — |

Chọn bề rộng cột dịch vụ (ca `many-services`, 7 dịch vụ, 1366): đặt biến `--fpc-svc-w` ngay trên trang rồi đo —

| `--fpc-svc-w` | Cột dịch vụ | Cột nhập | Tên dịch vụ xuống 2 dòng (trong 7) | Cột tên sản phẩm (Minibar) | Mỗi ô giảm giá |
|---|---|---|---|---|---|
| 17rem (cũ) | 272 | 636 | 2 | 232 | 190 |
| 19rem | 304 | 604 | 1 | 200 | 179 |
| **20rem (chọn)** | **320** | **588** | **1** | **184** | **174** |
| 21rem | 336 | 572 | 0 | 168 | 169 |
| 22rem | 352 | 556 | 0 | 152 | 163 |

Ô tìm dịch vụ (loại > 6 dịch vụ): chữ gợi «Tìm dịch vụ, sản phẩm» rộng 140 px, ô nhập 246 px ở 20rem (198 px ở 17rem) ⇒ không cắt. Ảnh dev khoanh chữ cũ «Tìm trong Tiện ích và vận chuyể…» cắt ở ô 198 px; nguyên nhân là tên loại trong chữ gợi, nên bỏ tên loại là cách đơn giản nhất — nới cột chỉ thêm cảm giác thoáng (D12).

Hộp ba cột («Huỷ và ghi lại», `dialog-2xl` 1200): cột loại 192 + cột dịch vụ 320 + khe 24 ⇒ cột nhập 624 px (tính, chưa chụp lại; trước 672 px) — hộp ba cột dùng cùng biến nên cùng đổi.

**CẦN CONTROL MỚI (v2.8 vòng 1 – 2): không** (vòng 3 có ba mục nhẹ — v2.8.8-F). Mọi khối dựng bằng `g-button` (tonal / outlined / text, `sm`), `g-cluster`, `g-skeleton`, `g-empty-state`, `mat-menu.g-action-menu`, `matTooltip`, `ct-stepper`, `g-dialog-header/footer` có sẵn. Cắt chữ «…» cho nhãn nút quá dài là việc lõi chưa có ⇒ ghi ở D2, KHÔNG tự dựng. Cỡ hộp một cột nằm giữa `dialog-md` 480 và `dialog-lg` 720 không có trong lõi ⇒ D11 (dùng `dialog-lg`).

**Kiểm bản mẫu (2026-12-10, vòng 2):** `ngc --noEmit` — 0 lỗi ở `features/sample/folio-adjust-preview` và `features/main/folio` (còn lỗi ở các thư mục mẫu khác `features/sample/e-invoice-*` do lượt việc song song, không thuộc phạm vi này); `fe-layout-lint` trên `folio-adjust-preview` — PASS (35 tệp), trên cả `features/sample` còn 2 lỗi UL23 / UL34 ở `e-invoice-adjustment-edit` (không phải của Folio); `check:i18n` mã 0 sau `node scripts/i18n-build.mjs` (bundle `assets/i18n-platform` là tệp sinh, nằm trong `.gitignore`); `check:module-parity`, `check:ui-rules` mã 0; `folio-wiring` 35/35, `folio-dot2-wiring` 18/18, `folio-dot3-wiring` 8/8, `folio-util` 54/54 qua. Khoá i18n `adjustPreview.sample.state.post.recent` / `hint.post.recent` còn nhưng không còn ca tương ứng (luật «chỉ thêm khoá», dọn khi xoá bản mẫu).

#### v2.8.8 Vòng 3 (dev 2026-12-10, dòng 45 – 47) — lưới 4 phần của khối nhập · dải tab Trang cao đều + tab «Đã huỷ» nhạt · mũi tên cuối nút menu thẳng tâm — ĐÃ áp màn thật 2026-12-10

**Trạng thái: `[dev duyệt 2026-12-10]`**, đã áp màn thật. Mọi số bên dưới ĐO bằng `getBoundingClientRect` trên bản mẫu đang chạy (Edge / Chrome không giao diện qua DevTools Protocol, chỉ đọc), ảnh phóng ở `.local/ui-ops/folio-v28-luoi4/` và `.local/ui-ops/folio-icon-lech/` (không vào git). Ba việc cùng chạm `features/sample/folio-adjust-preview/parts/` và KHÔNG chạm màn thật, `screens.yaml`, SRS, lõi.

##### v2.8.8-A Lưới 4 phần của khối nhập hộp Thêm dịch vụ (dòng 45)

**Nguyên tắc dev chốt (dòng 45):** các hàng ô nhập của MỘT khối phải nằm trên CÙNG MỘT lưới. Hàng 1 chia 50 / 50 thì hàng sau chỉ được 50 · 25 · 25 hoặc 25 · 25 · 25 · 25 (ô cuối có thể trống) — không có «hàng 2 ô chia đều rồi hàng 3 ô chia đều». Cách làm: MỌI hàng ô của khối nhập là `.g-form-row--4` của lõi (4 cột bằng nhau, khe cột 12 px, khe hàng 24 px); ô nào rộng 2 phần thì `.g-col-2` (lớp lõi, đã có). Các hàng cùng nằm trong một khối nên cùng bề rộng và cùng khe cột ⇒ bốn đường chia TRÙNG nhau ở mọi hàng, không cần một thùng lưới chung.

```
 Khối nhập — mọi hàng dùng CÙNG bốn đường chia (1 phần = 150,5 px ở hộp MỘT cột 720; 127,5 px ở hộp HAI cột 960; khe 12 px)
 ┌────────────────┬────────────────┬────────────────┬────────────────┐
 │ 1/4            │ 1/4            │ 1/4            │ 1/4            │
 ├────────────────┼────────────────┼────────────────┼────────────────┤
 │ Tên dịch vụ  (2/4)              │ Phòng phát sinh* ▾  (2/4)       │   ← đầu khối
 │ Giá*  (2/4)                     │ Số lượng*  (2/4)                │   ← dịch vụ giá × số lượng
 │ Ô tìm: Tìm trong n sản phẩm  (3/4)                │ Đã chọn n (1/4)│   ← dịch vụ THEO SẢN PHẨM (thay hàng Giá · Số lượng)
 │ CK %  (1/4)    │ CK tiền  (1/4) │ Ghi chú  (2/4)                  │   ← giảm giá · ghi chú (luôn hiện)
 │ Lý do*  (4/4) — chỉ ở «Huỷ và ghi lại»                            │   ← 100 % luôn khớp lưới
 └────────────────┴────────────────┴────────────────┴────────────────┘
 Mép trái ô «Phòng phát sinh» = mép trái «Số lượng» = mép trái «Ghi chú» = đường 50 %; mép trái «Chiết khấu tiền» = đường 25 %; mép trái «Đã chọn n» = đường 75 %.
```

| Hàng | Ô (số phần / 4) | Lớp dùng | Ghi chú |
|---|---|---|---|
| Đầu khối | Tên dịch vụ (2) · Phòng phát sinh (2) | `g-form-row--4` + `g-col-2` ×2 | trước: tên dịch vụ `flex: 1` và ô Phòng rộng cố định 13rem ⇒ mép trái ô Phòng không trùng mép «Số lượng» |
| Giá · Số lượng | Giá (2) · Số lượng (2) | `g-form-row--4` + `g-col-2` ×2 | trước: `g-form-row--2` |
| Theo sản phẩm | Ô tìm món (3) · «Đã chọn n» (1) | `g-form-row--4`, ô tìm `.fpc__span-3` (**TẠM**), nút `g-button fullWidth` | lõi chưa có `g-col-3` — v2.8.8-F |
| Giảm giá · ghi chú | Chiết khấu % (1) · Chiết khấu tiền (1) · Ghi chú (2) | `g-form-row--4` + `g-col-2` cho Ghi chú | trước: `g-form-row--3` (ba ô bằng nhau) |
| Lý do («Huỷ và ghi lại») | một ô cả hàng (4) | `g-form-row--1` (giữ) | 100 % tương thích mọi lưới |

Ở khung nhìn ≤ 960 px lõi đưa `g-col-2` về cả hàng; `.fpc__span-3` được viết theo cùng quy tắc (`@media (max-width: 960px)` cả hàng) để hai lớp ứng xử như nhau.

**Số đo (0 px lệch).** Mép trái – phải của MỌI ô ở mọi hàng so với bốn đường chia tính từ khối nhập: lệch 0 px ở cả các ca dưới đây. Ca: hộp MỘT cột (`one-simple`, `one-product`), hộp HAI cột (`many-services` sau khi chọn dịch vụ đầu, `minibar`), thêm MAIN nhiều phòng, cả đơn và hộp ba cột «Huỷ và ghi lại» (đo ở lượt trước, cũng 0 px). Chiều cao hộp không đổi so với trước lưới (một cột giá × số lượng 427,6 px không kể thanh dev; một cột theo sản phẩm 658 px; hai cột 658 px ở 1366 × 768; số 476,6 px trong bảng đo là CÓ thanh dev 49 px).

Hộp MỘT cột (`dialog-lg` 720; khối nhập trong [364–1002] ở 1366 × 768 và [321–959] ở 1280 × 720; đường trái 364 / 526,5 / 689 / 851,5 và 321 / 483,5 / 646 / 808,5; đường phải 514,5 / 677 / 839,5 / 1002 và 471,5 / 634 / 796,5 / 959):

| Hàng | Ô [trái – phải] ở 1366 × 768 | Ô [trái – phải] ở 1280 × 720 |
|---|---|---|
| Đầu khối | Tên dịch vụ [364–677] · Phòng phát sinh [689–1002] | [321–634] · [646–959] |
| Giá · Số lượng | Giá [364–677] · Số lượng [689–1002] | [321–634] · [646–959] |
| Theo sản phẩm | Ô tìm [364–839,5] · Đã chọn [851,5–1002] | [321–796,5] · [808,5–959] |
| Giảm giá · ghi chú | CK % [364–514,5] · CK tiền [526,5–677] · Ghi chú [689–1002] | [321–471,5] · [483,5–634] · [646–959] |

Hộp HAI cột (`dialog-xl` 960; cột nhập trong [576–1122] ở 1366 × 768 và [533–1079] ở 1280 × 720; đường trái 576 / 715,5 / 855 / 994,5 và 533 / 672,5 / 812 / 951,5; đường phải 703,5 / 843 / 982,5 / 1122 và 660,5 / 800 / 939,5 / 1079):

| Hàng | Ô [trái – phải] ở 1366 × 768 | Ô [trái – phải] ở 1280 × 720 |
|---|---|---|
| Đầu khối | Tên dịch vụ [576–843] · Phòng phát sinh [855–1122] | [533–800] · [812–1079] |
| Giá · Số lượng | Giá [576–843] · Số lượng [855–1122] | [533–800] · [812–1079] |
| Theo sản phẩm | Ô tìm [576–982,5] · Đã chọn [994,5–1122] | [533–939,5] · [951,5–1079] |
| Giảm giá · ghi chú | CK % [576–703,5] · CK tiền [715,5–843] · Ghi chú [855–1122] | [533–660,5] · [672,5–800] · [812–1079] |

Một lệch nhỏ CHƯA sửa: ở hộp hai cột, mép phải của DANH SÁCH món (≈ 1104) ngắn hơn mép phải các ô (1122) 18 px vì danh sách có cột cuộn và đệm riêng; đó là danh sách chứ không phải ô nhập, báo để dev biết.

**Sửa kèm (lỗi dữ liệu mẫu, không phải thiết kế):** hộp ba cột «Huỷ và ghi lại» ở lượt trước hiện TRÙNG tên loại («Minibar và đồ uống», «Phụ phí và đền bù» mỗi tên hai lần: id 4 / 8 của bộ nhiều loại và id 13 / 14 của bộ ít loại). Hàm `servicesFor(set)` ở `folio-write.sample-data.ts` loại bộ trùng theo `?types=`; đã mở lại hộp ở cả `few` và `many`, mỗi tên loại một lần.

##### v2.8.8-B Quét các hộp còn lại — CHỈ LIỆT KÊ, KHÔNG SỬA (điểm cần dev quyết D14)

Quét `parts/*.html` của bản mẫu và `features/main/folio/*/*.html` của màn thật, từng hàng `g-form-row--N` trong cùng hộp. «Vi phạm» = trong MỘT hộp có hai hàng chia đều khác nhau (2 đều và 3 đều); «lệch nhẹ» = chỉ có hàng 3 đều đơn lẻ hoặc ô chiếm 1/3 (không khớp lưới 4 phần dùng ở hộp Thêm dịch vụ); «chỉ đọc» = không phải ô nhập.

| Hộp (tệp) | Hiện nay (hàng → cách chia) | Đánh giá | Lưới 4 phần đề xuất |
|---|---|---|---|
| Thêm dịch vụ — màn thật (`post-service/folio-post-body.component.html` 110 · 116) | Giá · Số lượng 2 đều → Chiết khấu % · tiền · Ghi chú 3 đều | **VI PHẠM** (đúng chỗ dev chỉ) | 2+2 → 1+1+2 (đã vẽ ở bản mẫu; áp ở v2.8.6) |
| Chiết khấu toàn đơn (`discount/…form.component.html` 28 – 52) | Dịch vụ 1 → Phòng phát sinh · Folio nhận · Trang 3 đều → công tắc «Theo %» · Giá trị 2 đều → Lý do 1 | **VI PHẠM** (3 đều rồi 2 đều) | Dịch vụ 4 → Phòng (2) · Folio (1) · Trang (1) → Công tắc (2) · Giá trị (2) → Lý do 4 |
| Thanh toán thay khách bỏ đi (`on-behalf/…`) | Dịch vụ · Folio · Trang 3 đều → Số tiền · Mã tham chiếu 2 đều → Lý do 1 | **VI PHẠM** | Dịch vụ (2) · Folio (1) · Trang (1) → Số tiền (2) · Mã tham chiếu (2) → Lý do 4 |
| Huỷ và ghi lại — màn thật (`replace/…`) | Dịch vụ 1 → Phòng · Folio · Trang 3 đều → (thu chi) Số tiền · Mã tham chiếu 2 đều hoặc (doanh thu) Số lượng · Giá 2 đều → Chiết khấu % · tiền 2 đều → Ghi chú 1 → Lý do 1 | **VI PHẠM** (3 đều rồi 2 đều, hai lần) | Dịch vụ 4 → Phòng (2) · Folio (1) · Trang (1) → Số lượng (2) · Giá (2) → Chiết khấu % (1) · tiền (1) · Ghi chú (2) → Lý do 4 (bản mẫu hộp ba cột đã theo lưới này ở khối nhập) |
| Đền bù (`compensation/…`) | Phòng phát sinh · Folio nhận · Trang 3 đều → Số tiền 1 → Lý do 1 | lệch nhẹ (3 đều đơn lẻ) | Phòng (2) · Folio (1) · Trang (1) → Số tiền (2) · trống (2) → Lý do 4 |
| Thu / hoàn / ghi nợ hàng loạt (`pay-all/…`) | Phương thức thu · Phương thức hoàn · Mã tham chiếu 3 đều (ô ẩn không giữ chỗ) | lệch nhẹ; **chưa đo** bề rộng 1/4 trong hộp của nó | Thu (1) · Hoàn (1) · Mã tham chiếu (2) — cần đo tên phương thức dài trong 1/4 trước khi chốt |
| Điều chỉnh sau (`adjust-after/…` 102 – 105) | `g-form-row--3` chứa Trang (1/3) rồi Lý do `g-col-full` | lệch nhẹ (ô 1/3) | `g-form-row--4`: Trang (1) · trống (3) → Lý do 4 |
| Ghi phí theo phòng hàng loạt (`room-charge/…` 78 – 81) | `g-form-row--3`: Trang (1/3) rồi Ghi chú `g-col-full` | lệch nhẹ (ô 1/3) | `g-form-row--4`: Trang (1) → Ghi chú 4 |
| Ghi theo phòng (`service-by-room/…` 30) | `g-form-row--3` chỉ một ô Trang | lệch nhẹ | `g-form-row--4`: Trang (1) |
| Thanh toán · Đặt cọc · Hoàn tiền (bản mẫu `folio-pay-body.component.html` 16 – 37; màn thật `payment/…` 38 – 66) | Phương thức · Số tiền 2 đều (hoặc Số tiền 1) → Mã tham chiếu 1 → Ghi chú 1 | TUÂN THỦ (2 đều = 2+2; 1 = 4) | giữ |
| Dải ngữ cảnh chỉ đọc của hộp Thanh toán (bản mẫu `folio-context-strip.component.html` 30: `ct-info` `columns=3`) | 3 cột đều, nằm TRÊN hàng nhập 2 đều | chỉ đọc, lệch nhẹ | `[columns]="4"` (lõi nhận 1 – 4 cột) để cột chữ trùng đường chia 4 phần |
| Thông tin khách (`page-info/…`) | Tên · Mã số thuế 2 đều → Địa chỉ 1 → Điện thoại · Email 2 đều → Ghi chú 1 | TUÂN THỦ (2+2 và 4) | giữ |
| Huỷ giao dịch (bản mẫu `folio-cancel-box…` 33; màn thật `cancel/…`) | chỉ Lý do 1 | TUÂN THỦ | giữ |
| Điều chỉnh một phần (`adjust/…`; ĐÃ BỎ 2026-12-23, Folio #55 / #68) | mọi hàng 1 ô cả hàng (Chế độ · Số lượng · % / số tiền · Lý do) | TUÂN THỦ | giữ (hộp này không còn nút mở theo dòng 14) |
| Biên lai (`receipt/…` 16) | Folio · Trang 2 đều | TUÂN THỦ | giữ |
| Chuyển trang / Chuyển Folio (`move/…`), Cài đặt Folio (`setting/…`) | mọi hàng 1 ô cả hàng | TUÂN THỦ | giữ |
| Chi tiết giao dịch (bản mẫu `folio-detail-box.component.scss` 8 · 18) | hai thẻ 1,1fr / 1fr (≈ 52 / 48) → bảng «sự kiện» 3 đều (2 đều ≤ 720 px) | chỉ đọc, lệch nhẹ | hai thẻ 2+2 (`1fr / 1fr`), bảng sự kiện 2 đều — để dev quyết, mức thấp |

Tổng: 4 hộp VI PHẠM (màn thật: Thêm dịch vụ, Chiết khấu toàn đơn, Thanh toán thay khách bỏ đi, Huỷ và ghi lại), 5 hộp lệch nhẹ, 2 khối chỉ đọc lệch nhẹ, còn lại tuân thủ. Mức ưu tiên đề xuất: sửa 4 hộp VI PHẠM cùng một lượt «lưới 4 phần» khi dev gật (đều là đổi lớp `g-form-row--N` + `g-col-2`, không đổi nghiệp vụ); hộp lệch nhẹ làm sau hoặc thôi. Không hộp nào trong danh sách này đã được sửa ở bản mẫu hay màn thật (trừ hộp Thêm dịch vụ ở bản mẫu).

##### v2.8.8-C Dải tab «Trang» cao đều + tab «Đã huỷ» nhạt (dòng 46)

**Nguyên nhân (đo, không đoán).** Mọi `mat-icon.icon-sm` trong màn có HỘP 24 × 24 (font 18 px, `line-height` 18 px), không phải 18 × 18 như tên lớp: lớp `.icon-sm` của lõi (`platform/theme/styles/_base.scss`) nằm trong `@layer base`, còn luật `.mat-icon` của Material không nằm trong layer nào nên thắng bất kể độ ưu tiên (đọc `FE/src/styles.scss`: `@layer material, libs, base;` và `@import "platform/theme/styles/base"` trong `@layer base`; đo `getComputedStyle` ra 24 × 24). Trong tab «Đã huỷ» hộp 24 px cao hơn dòng chữ 20 px ⇒ nội dung tab 24 thay vì 20, và `.fo-t2 { align-items: stretch }` kéo MỌI tab lên cùng chiều cao ⇒ Folio CÓ tab «Đã huỷ» có dải tab cao 42 px, Folio KHÔNG có cao 38 px ⇒ đổi Folio thì dải nhảy 4 px (đúng điều dev đòi ở dòng 22: «1 trang giao diện cũng giống nhiều trang để tránh nhảy form»; dòng 22 đã đo hàng tab trùng nhau giữa các Folio nhưng CHƯA có ca Folio có / không có tab huỷ). Tab giả «+» cũng chỉ có icon 24 px ⇒ cao 41 px.

**Sửa ở bản mẫu** (`parts/folio-main-screen.component.{html,scss}`): hộp icon trong tab = cỡ glyph, KHÔNG cao hơn dòng chữ (lớp cục bộ `.fo-t2ic`: `font-size: var(--g-text-lg)` = 16 px, `inline-size / block-size: 1em`, `line-height: 1`); hàng `.fo-t2row` đổi `align-items: flex-end` → `stretch` để tab giả «+» luôn cao bằng dải chữ dù nội dung của nó cao hay thấp. Tab «Đã huỷ» thêm lớp `.fo-t2tab--cancelled` (theo `x.kind === 'cancelled'`): khi CHƯA chọn, chữ + icon màu `--g-color-outline` (117, 118, 132; tương phản ≈ 4,6 : 1 so với nền bề mặt, đạt AA), rê chuột thì lên `--g-color-on-surface-muted`; khi ĐANG chọn, ăn màu primary của tab đang chọn ⇒ đọc rõ. Vì sao không dùng `on-surface-muted`: đo trong hộp, `--g-color-on-surface-muted` = (69, 70, 82) đúng bằng màu chữ tab thường kế thừa ⇒ không nhạt hơn được.

**Icon:** GIỮ `block` (vòng tròn gạch chéo = «đã vô hiệu / huỷ»), cỡ 16 px, nhạt. Không đổi sang `cancel` (dấu × trong vòng tròn trông như nút ĐÓNG tab ⇒ gợi một thao tác không có) hay `do_not_disturb_on` (dấu trừ trong vòng tròn đọc như «xoá bớt»). Ảnh phóng ×3: `.local/ui-ops/folio-icon-lech/tab-trang-x3-default.png` (tab huỷ chưa chọn) và `tab-trang-x3-cancelled.png` (đang chọn).

**Số đo dải tab (`.fo-t2`; có tab «Đã huỷ» so với gỡ tab đó khỏi DOM, cùng Folio, đọc không ghi):**

| Khung nhìn · ca | TRƯỚC: có huỷ / không huỷ / lệch | SAU: có huỷ / không huỷ / lệch |
|---|---|---|
| 1366 × 768 · `view=folio` (Folio 10, đang ở Trang 1) | 42 / 38 / **4 px** | 38 / 38 / **0** |
| 1366 × 768 · `view=folio&state=cancelled` (đang chọn tab huỷ) | 42 / 38 / **4 px** | 38 / 38 / **0** |
| 1280 × 720 · `view=folio` | 42 / 38 / **4 px** | 38 / 38 / **0** |
| 1280 × 720 · `view=folio&state=cancelled` | 42 / 38 / **4 px** | 38 / 38 / **0** |

Sau sửa: hộp icon trong tab 16 × 16 (trước 24 × 24); tab đang chọn cao 38, các tab còn lại 37 + 1 px lề dưới = 38; tab giả «+» 37 + 1 = 38 (trước 41 + 1). Hàng `.fo-t2row` cao 38 ở cả bốn ca. Cả năm Folio của bản mẫu (Sổ quỹ chung · P.103 · P.105 · P.203 · P.302, kể cả «Trang mới» + «Đã huỷ» chỉ hai tab) đều 38 px.

Bản mẫu luôn có tab «Đã huỷ» ở mọi Folio vì `buildTabs` (`folio.util.ts`) đẩy tab huỷ mỗi khi DTO có trang 100 (F-08-01 R-08-01-8: «trang 100 ghi "HỦY"»), và dữ liệu mẫu luôn có trang 100 ⇒ bản mẫu tự nó KHÔNG cho thấy hai kiểu cao khác nhau; số «không huỷ» đo bằng cách gỡ tab khỏi DOM như điều phối đã làm. **Lỗi này CÓ ở màn thật hôm nay**: `features/main/folio/main/folio-main.component.ts` (`styles` nội tuyến, dòng ≈ 113 – 143) có đúng các luật `.fo-t2row` / `.fo-t2 { align-items: stretch }` / `.fo-t2tab`, và `folio-main.component.html` dòng 169 dùng `<mat-icon class="icon-sm">block</mat-icon>`; sửa độc lập được khi dev gật (v2.8.6).

**Quét các chỗ khác có `mat-icon` cạnh chữ mà hộp 24 px làm hàng cao lên (LIỆT KÊ; ngoài tab Trang thì KHÔNG sửa):**

| Nơi | Hộp thật | Có làm hàng cao không đều giữa các ca? |
|---|---|---|
| Tab dọc Folio `.fo-tab__l1` (bản mẫu `folio-main-screen.component.html` 106; màn thật 109) — `account_balance_wallet` · `bed` | 24 × 24, dòng chữ 20 | KHÔNG: thẻ Folio nào cũng có icon nên cùng cao 24; chỉ cao hơn cần thiết 4 px |
| Nhãn «Thêm dịch vụ» `.fo-wlabel` (bản mẫu 230) — `room_service` | 24 × 24, dòng chữ 20 | KHÔNG: hàng có nút 30 px nên nhãn 24 px không quyết chiều cao |
| Ô tìm sản phẩm `.fpc__search` (bản mẫu `folio-post-body.component.html`) — `search` | 24 × 24 trong ô cao 42 | KHÔNG: ô cao cố định |
| Dải tổng `.fo-bi__ic` (màn thật 26 – 65, 7 icon) | 24 × 24 trong vòng tròn cỡ cố định | KHÔNG |
| Màn thật `post-service/folio-post-body.component.html` 10 (`history`) · 58 | 24 × 24 | chưa xét kỹ — ghi để áp cùng lượt nếu dev muốn |
| `features/sample/e-invoice-common/parts/e-invoice-lines-table.component.html` 36 (module khác) | `icon-sm` trong ô bảng | ngoài phạm vi, chỉ ghi |
| **Tab Trang «Đã huỷ» + tab giả «+»** | 24 × 24 | **CÓ — đã sửa ở bản mẫu (mục này)** |

##### v2.8.8-D Mũi tên cuối của nút menu thẳng tâm (dòng 47)

**Nguyên nhân (đo trên màn thật bởi điều phối, đo lại trên bản mẫu).** `g-button` chỉ nhận MỘT icon (`icon` + `iconPosition`), nên màn tự đặt `<mat-icon class="icon-sm g-ml-1">expand_more</mat-icon>` sau nhãn. Hộp icon đó 24 × 24 với glyph 18 px, `line-height` 18 px nằm sát đỉnh hộp ⇒ tâm HỘP trùng tâm nút (cy 312) nhưng GLYPH cao hơn tâm chữ ≈ 3 px (đúng như ảnh phóng ×4 dev gửi), cộng đệm 3 px mỗi bên của glyph 18 trong hộp 24 ⇒ khe chữ – mũi tên to hơn khe chữ – icon đầu. Khuôn của lõi (`g-button.component.scss`): `.g-btn__icon { font-size / width / height / line-height: var(--_icon) }` (nút `sm` = 16 px, `md` = 18 px) — «line-height = cỡ icon, thiếu thì glyph lệch xuống».

**Sửa ở bản mẫu** (bốn chỗ trong `parts/folio-main-screen.component.html`: «Khác (n) ▾», «Thu chi khác ▾», «Ghi khác ▾», «Thêm dịch vụ ▾» ở bill rỗng): đổi `class="icon-sm g-ml-1"` thành lớp cục bộ `.fo-menuic` (scss của bản mẫu): `font-size / inline-size / block-size / line-height: var(--_icon, 16px)` — lấy lại ĐÚNG biến `--_icon` của nút (biến CSS kế thừa qua DOM kể cả nội dung chiếu) nên nút `sm` ra 16 px, nút `md` ra 18 px, không số cứng riêng; `margin-inline-start: 0` (dấu v của glyph đã chừa 4 px mỗi bên trong hộp 16 px, icon đầu chỉ chừa ≈ 1,3 px ⇒ khe NHÌN THẤY chữ – mũi tên ≈ 4 px, ngang khe chữ – icon đầu); `vertical-align: middle`.

| Nút (1366 × 768) | TRƯỚC: hộp mũi tên | SAU: hộp mũi tên | cy mũi tên − cy nút | Khe chữ → mũi tên (hộp) | Khe icon đầu → chữ |
|---|---|---|---|---|---|
| «Thu chi khác ▾» (`sm`) | 24 × 24, font 18, line-height 18 | **16 × 16**, font 16, line-height 16 | **0,0** (312 − 312) | 0 (nhìn thấy ≈ 4 px) | 4 |
| «Ghi khác ▾» (`sm`) | 24 × 24 | **16 × 16** | **0,0** | 0 | 4 |
| «Khác (5) ▾» (`sm`, `?types=many`) | 24 × 24 | **16 × 16** | **0,0** (274 − 274) | 0 | 4 |
| «Thêm dịch vụ ▾» (`md`, `?state=empty`) | 24 × 24 | **18 × 18** (= icon đầu) | **0,0** (511 − 511) | 0 | 8 |

Số đo hộp không đủ (lần trước hộp «đúng tâm» mà glyph vẫn lệch) nên đã chụp phóng ×4 và XEM ảnh: `.local/ui-ops/folio-icon-lech/zoom-hai-nut-x4-truoc.png` (trước, hộp 24), `zoom-hai-nut-x4-sau2.png` (hai nút sau sửa), `zoom-khac-n-x4-sau2.png` («Khác (5)»), `zoom-khac-n-x4-empty.png` (nút `md`). Kết quả nhìn: **glyph ngang tâm chữ — có** (dấu v nằm giữa chiều cao chữ ở cả bốn nút; khe chữ – mũi tên ≈ khe chữ – icon đầu).

**Quét toàn FE:** mẫu `<g-button …>nhãn<mat-icon` và `icon-sm g-ml-1` chỉ có ở Folio: 2 chỗ màn thật (`folio-main.component.html` dòng 190 morePay, 213 moreWrite) + 4 chỗ bản mẫu. Không module nào khác đặt `mat-icon` cuối trong `g-button`; không có biến thể khác để liệt kê (`icon-sm` ở module khác chỉ có `e-invoice-lines-table` bản mẫu — icon trong ô bảng, không trong nút).

##### v2.8.8-E Thiết kế SRS ↔ Bản mẫu ↔ Màn thật (phần ĐỔI ở vòng 3)

| Phần tử | SRS (nguồn) | Bản mẫu vòng 3 | Màn thật hiện tại | Kết luận |
|---|---|---|---|---|
| Chia cột các ô nhập của hộp Thêm dịch vụ | SRS-im-lặng (F-08-02 UI-08-02-1 chỉ nói số cột của hộp, không nói chia ô trong khối nhập) | MỌI hàng `g-form-row--4` (+ `g-col-2`, ô tìm `.fpc__span-3` tạm): 2+2 · 2+2 · 3+1 · 1+1+2; một đường chia chung | `post-service/folio-post-body.component.html` 110 (`g-form-row--2`) và 116 (`--3`): hai kiểu chia trong cùng khối | LỆCH (dev dòng 45); bản mẫu đúng ý dev, màn thật chờ áp (v2.8.6) |
| Hộp «Huỷ và ghi lại» (ba cột) | F-08-02 (huỷ + ghi lại) | khối nhập dùng cùng lưới 4 phần | `replace/…` 50 – 107: 3 đều rồi 2 đều | LỆCH — thuộc D14 |
| Dải tab Trang: chiều cao | F-08-01 R-08-01-8 (thẻ Trang, trang 100 «HỦY»); SRS không nói chiều cao | cao 38 px cả khi có / không tab «Đã huỷ» (đo 4 ca); hộp icon trong tab 16 × 16; hàng `stretch` | cùng luật CSS nhưng icon `icon-sm` hộp 24 ⇒ 42 px khi có tab huỷ, 38 khi không (lỗi hôm nay) | LỆCH — sửa được độc lập (v2.8.6) |
| Tab «Đã huỷ» | F-08-01 R-08-01-8 («trang 100 ghi "HỦY" và tự bằng 0») | `.fo-t2tab--cancelled`: chữ + icon `block` 16 px nhạt (`--g-color-outline`), chọn rồi thì primary | icon `block` hộp 24, chữ cùng màu các tab Trang | LỆCH (dev dòng 46) |
| Mũi tên cuối nút menu | SRS-im-lặng (UI-08-01-5 chỉ nói nút) | `.fo-menuic` theo `--_icon` của nút; hộp 16 / 18 = cỡ glyph | `folio-main.component.html` 190 · 213: `icon-sm g-ml-1` (hộp 24) | LỆCH (dev dòng 47); chờ áp |

##### v2.8.8-F CẦN CONTROL MỚI / phiếu lõi (đề xuất, nhẹ — điều phối quyết có ghi `_pending` hay không)

| Tên đề xuất | Dùng cho | Phương án vòng đang dùng |
|---|---|---|
| Lớp `.g-col-3` (span 3 của `g-form-row--4`; ≤ 960 px cả hàng, như `g-col-2`) | Hàng «ô tìm món (3) + Đã chọn n (1)» của khối nhập | `.fpc__span-3 { grid-column: span 3 }` + `@media (max-width: 960px)` trong `folio-post-body.component.scss` (có ghi chú «TẠM, CHỜ LÕI»); khi lõi có lớp thì đổi tên lớp trong HTML và xoá luật tạm |
| `g-button` thêm đầu vào icon CUỐI (`iconEnd`) hoặc `menu` (mũi tên menu sau nhãn, tự theo `--_icon`, khe bằng khe icon đầu) | Mọi nút mở menu («Thu chi khác ▾») | `.fo-menuic` cục bộ ở bản mẫu; màn khỏi tự đặt `mat-icon` cuối, hết lệch tâm |
| Sửa `.icon-sm` của lõi cho thắng `.mat-icon` của Material (viết như `.g-icon-md.g-icon-md.mat-icon`, ngoài `@layer base`) hoặc thêm `g-icon-sm` | Mọi `mat-icon.icon-sm` trong ứng dụng (hộp 24 × 24 thay vì 18 × 18) | `.fo-t2ic` / `.fo-menuic` cục bộ cho hai chỗ đã gặp; nguyên nhân nêu ở v2.8.8-C là **giả thuyết** (đã đo hộp 24 × 24, đọc thứ tự layer ở `styles.scss`, CHƯA thử dời luật để xác nhận) |

##### v2.8.8-G Kiểm vòng 3

`ngc --noEmit` — 0 lỗi ngoài `features/sample/e-invoice-*` (thư mục mẫu của lượt việc song song, không thuộc phạm vi này); `fe-layout-lint` trên `features/sample/folio-adjust-preview` — PASS (35 tệp); `node scripts/i18n-build.mjs` rồi `check:i18n` mã 0 (không thêm khoá mới ở vòng 3: tab huỷ dùng `folio.pageTab.cancelled` có sẵn); `check:ui-rules` mã 0; `check:module-parity` mã 0; `folio-wiring` 35/35, `folio-dot2` 35/35, `folio-dot2-wiring` 18/18, `folio-dot3` 15/15, `folio-dot3-wiring` 8/8, `folio-util` 54/54, `folio-amount` 14/14, `folio-money-path` 13/13. Tự kiểm dòng 1 – 47 ở bảng v2.8.4 (dòng 45 – 47 THOẢ). Việc áp màn thật: các dòng «(vòng 3)» ở v2.8.6.

### Vòng duyệt màn thật — v2.8: tab giả «+», nút theo loại, hộp Thêm dịch vụ hai cột / một cột (2026-12-10, «áp vào thật đi»)

Áp bằng `/vibe`: sửa TẠI CHỖ màn thật (hai bên cùng kiến trúc nên không `git mv` thư mục `parts/`); bản mẫu giữ nguyên tới khi dev «chốt UI». Mặc định ở v2.8.5 được áp như đã vẽ; D15 (phiếu lõi) còn chờ dev. Không đổi BE, SQL, hợp đồng API; loại dịch vụ lấy từ `GetPostContext` mục đích dịch vụ mà màn đã nạp.

| Điểm | Ở màn thật | Khác bản mẫu và lý do |
|---|---|---|
| «Trang mới» | tab mờ chỉ có «+» cuối dải, ngoài `tablist`, nhãn + chú giải «Trang mới», bấm như cũ | giữ `data-fo="bill-new"` |
| Nút theo loại | hàng 1 mỗi loại một nút tonal (không nhãn đứng trước, dòng 48), hơn 5 loại thì 4 + «Khác (n)»; thiếu `PostService` thì ẩn; bill không ghi được thì khoá + lý do; bill rỗng một nút menu | — |
| Hộp theo loại | tiêu đề «Thêm dịch vụ · Loại»; hai cột `dialog-xl`; loại một dịch vụ thì tự chọn, một cột `dialog-lg`; ô tìm ẩn khi không quá 6 dịch vụ | bề rộng cột dịch vụ viết thẳng `20rem` |
| Lưới 4 phần | Thêm dịch vụ, Chiết khấu toàn đơn, Thanh toán thay khách, Huỷ và ghi lại; `.fo-pc__span-3` TẠM, CHỜ LÕI | «Huỷ và ghi lại» ở màn thật là hộp MỘT cột riêng, không phải ba cột như bản mẫu: giữ cấu trúc, chỉ đổi lưới; dịch vụ không doanh thu có hàng Folio 2 + Trang 2 |
| Tab «Đã huỷ» | icon `block` 16 px, mờ khi chưa chọn, dải tab cao đều | bộ chọn `.fo-t2tab > .fo-t2ic` (test kiểu của Folio cấm `.mat-icon`) |
| Mũi tên nút menu | `.fo-menuic` (16 px) và `.fo-menuic--md` (18 px) | dùng `--g-text-lg` / `--g-text-xl` thay `var(--_icon)` (test kiểu cấm biến ngoài `--g-`) |

Kiểm bằng lệnh (kiểu, lint, test nối dây). Chưa xem trên trình duyệt ở lượt áp này: ảnh và bấm thử màn thật do điều phối làm sau. Dữ liệu dev: dịch vụ Minibar chưa gắn sản phẩm nên hộp một cột hiện ghi chú «chưa gắn sản phẩm» — cấu hình dữ liệu, không phải lỗi mã.

## Vòng 6 — Khuôn hộp ghi đợt 1 (2026-12-10, dòng 52 – 54; ĐÃ ÁP màn thật 2026-12-11, decisions #66 — «oke sửa vào module thật chưa»)

**Cách xem:** `/manage/QUAN_TRI-2038/sample/folio-adjust-preview?view=<hộp>&state=<ca>`, hoặc mở từ nút và menu của «Màn Folio» trong bản mẫu (đúng điều kiện thật, không có thanh dev trong hộp). Ảnh mọi ca ở 1366 × 768: `.local/ui-ops/folio-khung-dot1/` (`<hộp>-<ca>.jpg`; mở từ Màn Folio: `main-*.jpg`; bấm thử: `try-*.jpg`, `misc-*.jpg`); bản 1920 × 1080 của 39 ca ở thư mục con `1920/` (không cuộn, trừ danh sách 24 món).

| Hộp | `?view=` | Các ca `?state=` | Cỡ | Nút chính |
|---|---|---|---|---|
| Thanh toán · Đặt cọc · Hoàn tiền · Công nợ | `pay` | owe, typed, credit, deposit, one-method, receivable, receivable-blocked, error | `dialog-lg` | «Lưu và thêm mới» + «Ghi thanh toán / đặt cọc / hoàn tiền / công nợ» |
| Ghi đền bù cho khách | `compensation` | default, typed, auto-bill, blocked, error | `dialog-lg` | «Ghi đền bù» |
| Giảm giá | `discount` | default, typed, many-services, blocked | `dialog-lg` | «Ghi giảm giá» |
| Thanh toán thay khách bỏ đi | `onbehalf` | default, typed, auto-bill, blocked | `dialog-lg` | «Ghi thanh toán thay» |
| Huỷ và ghi lại | `replace` | default, typed, products, payment, blocked | `dialog-xl` | «Huỷ và ghi lại» |
| Thêm dịch vụ (thêm 2b) | `post` | room, minibar, one-product, one-simple, typed, many-services, no-product, main-one, main-many, whole, long-type, error, loading | `dialog-xl` | «Lưu và thêm mới» + «Ghi dịch vụ» |

### 6.1 Khuôn chung (một part `parts/folio-write-shell.component.*` + lớp gốc `parts/folio-write-box.base.ts`)

```
┌ [icon] Tên hộp   Đơn BK-… · Ghi vào P.103 › Folio 10 › Trang 1                       × ┐
│ [dải «Chỗ đang xem không còn nợ…»  Đổi bill ▾]     chỉ Đền bù, Thu thay khi tự chọn    │
│ [cảnh báo của riêng hộp]                           chỉ Thu thay                         │
│ ô hay nhập (lưới 4 phần: 2 + 2)                                                         │
│ Lý do / Ghi chú                                                                         │
│ ▸ Tuỳ chọn khác (ô hiếm gõ)                                                             │
│ [ Trước thuế · Phí phục vụ · Thuế                       (Giao dịch cũ)  Tổng  X ]       │
│ [ Số dư bill: Còn nợ A · Sau khi ghi: Còn nợ B              (Tính số dư về 0) ]         │
├ × Đóng                                              [Lưu và thêm mới] [✓ tên việc] ─────┘
```

| Phần | Luật của khuôn | Nguồn |
|---|---|---|
| Đầu hộp | `g-dialog-header` + ô `title-suffix`: mã đơn và nơi ghi, tên Folio đúng như màn chính («Sổ quỹ chung»); huy hiệu tự chuyển ghi kèm giải thích. Thân KHÔNG còn dòng «Đơn», dải xanh «Ghi vào», tiêu đề nhóm trùng | dòng 31, 52, 54 (1a); `dialog-parts/dialog-parts-title-suffix` |
| Bị chặn | MỘT câu (`g-note g-note--warn`) + «Đóng»; không hiện ô | dòng 54; `cards/cards-note` |
| Đang nạp · lỗi tải | `g-skeleton`; `g-error-state` + «Thử lại»; chân chỉ «Đóng» | `states/states-lifecycle` |
| Thứ tự ô (= Tab) | ô hay nhập, rồi lý do / ghi chú, rồi «Tuỳ chọn khác» (accordion lõi) | `ct-field/ct-field-layout-row`, `expansion/expansion-size-sm` |
| Khối tiền | thay bảng 9 cột bằng một khối thấp; giảm giá nói trước khi có; Huỷ và ghi lại đặt «Giao dịch cũ» cạnh «Tổng mới» | `cards/cards-flat`, `ct-money/ct-money-form-mode` |
| Dải số dư | MỘT dải cho mọi hộp: «Số dư bill · Sau khi ghi»; nút «Tính số dư về 0» nằm trong dải; sau «Lưu và thêm mới» câu «Đã ghi …» đứng thay trong chính dải (không thêm hàng nên hộp không cuộn), gõ tiếp thì dải trở lại số dư | UI-08-02-10 |
| Chân hộp | Đóng · [Lưu và thêm mới] · nút gọi đúng tên việc (có icon) | dòng 26; `dialog-parts/dialog-parts-create` |
| Xác nhận | một mẫu: tiêu đề «‹việc›?», câu «việc · (phòng) · số tiền · ghi vào Folio, Trang», nút «Quay lại» + tên việc | R-08-02 (xác nhận trước khi ghi) |
| Đóng khi đã gõ | «×» và «Đóng» đều hỏi «Bỏ giao dịch đang nhập?»; chưa gõ thì đóng thẳng. Esc không đóng hộp (như màn thật, hộp ghi `disableClose`) | đã bấm thử |
| Lỗi nhập | trên chính ô (chế độ mặc định của lõi), bấm nút chính khi thiếu thì nhảy tới ô sai đầu tiên | `form/form-standard-validation`, kinds/form-dialog.md |

### 6.2 Ô của từng hộp (thứ tự Tab)

| Hộp | Hàng ô | Ghi chú |
|---|---|---|
| Thanh toán / Đặt cọc / Hoàn tiền / Công nợ | Phương thức (2) · Số tiền (2) → Tuỳ chọn khác: Mã tham chiếu, Ghi chú | Số tiền điền sẵn = số dư đúng bill (dòng 16). Chỉ một phương thức thì hiện chữ, không bắt chọn. Công nợ mà đơn chỉ có «Khách lẻ»: một câu + «Đóng» |
| Ghi đền bù | Số tiền đền bù (2) · Phòng phát sinh (2) → Lý do | Số tiền không vượt số khách nợ của bill |
| Giảm giá | Số tiền hoặc % (2) · công tắc «Giảm theo phần trăm» (2) → Dịch vụ (2) · Phòng phát sinh (2) → Lý do → cảnh báo mềm khi giảm vượt nợ | Đơn có một dịch vụ giảm thì chọn sẵn. `[AI-PROPOSED]` đổi tên «Giảm giá toàn đơn» → «Giảm giá» vì ghi vào bill đang đứng — CHỜ DEV |
| Thanh toán thay khách bỏ đi | cảnh báo → Phương thức (2) · Số tiền (2) → Lý do → Tuỳ chọn khác: Mã tham chiếu | `[AI-PROPOSED]` số tiền điền sẵn = số còn nợ của bill |
| Huỷ và ghi lại | Trái: Dịch vụ · Phòng / Giá · Số lượng (cùng thứ tự hộp Thêm dịch vụ; hoặc danh sách món «− n +») / CK % · CK tiền / Ghi chú; phiếu thu: Phương thức · Số tiền / Mã tham chiếu / Ghi chú. Phải: Lý do (luôn hiện) → «Thay đổi» (chỉ khi có, mỗi dòng có nút hoàn lại) → khối tiền cũ và mới | Không đổi Folio / Trang trong hộp này (1a); đổi nơi dùng «Chuyển trang», «Chuyển Folio» |
| Thêm dịch vụ | như v2.8 (dòng 45, 49 – 51) + đầu hộp chung + dải số dư; «Phòng phát sinh» có dấu * khi bắt buộc; bỏ dòng «gồm thuế phí» lặp dưới tên dịch vụ ở phần nhập | R-08-02-5 |

**Đền bù và Thu thay tự chọn bill (1a):** chỗ đang đứng còn nợ thì ghi vào đó; không còn mà bill khác còn thì chọn bill còn nợ, đầu hộp đổi theo, dải xanh có «Đổi bill» (chỉ khi có hơn một bill nợ); cả đơn không bill nào nợ thì một câu + «Đóng».

### 6.3 «Ghi ở chỗ khác» của loại «Phụ phí và đền bù» (2b, dòng 50 và 54)

Dưới các dịch vụ ghi được, cùng danh sách, chữ mờ (`lists/lists-action`):

| Dịch vụ | Dòng phụ | Bấm |
|---|---|---|
| Đền bù cho khách | «Mở hộp Ghi đền bù» | đã gõ thì hỏi «Bỏ giao dịch đang nhập?», rồi mở hộp Ghi đền bù |
| Phụ phí nhận phòng sớm · trả phòng muộn | «Ghi ở Tiền phòng hệ thống» | mở hộp tiền phòng. Bản mẫu CHƯA vẽ hộp này, chỉ báo «chưa vẽ» |
| Phí huỷ phòng | «Ghi khi Huỷ đơn / NoShow» | không bấm được (không bịa chức năng) |

### 6.4 Đo cuộn ở 1366 × 768

- Mở từ nút, menu của Màn Folio (đúng như dùng thật): KHÔNG hộp nào phải cuộn; riêng danh sách 24 món của dịch vụ theo sản phẩm cuộn trong khung của nó.
- Mở bằng đường dẫn `?view=` (hộp cõng thêm thanh dev 49 px): mọi ca không cuộn, trừ `post:minibar` / `one-product` (danh sách món), `post:many-services` (danh sách dịch vụ dài) và `post:long-type` (tên loại quá dài làm đầu hộp xuống 2 dòng, thân lố 4 px).

### 6.5 Khác đặc tả và màn thật (đặc tả đã cập nhật 2026-12-11; hai điểm W5 áp theo bản vẽ)

| Mã | Nguồn | Khác | Mặc định đã vẽ |
|---|---|---|---|
| W1 | R-08-02-9; UI-08 Đền bù, Giảm giá, Thu thay | đặc tả cho đổi Folio / Trang trong hộp | bỏ hai ô (dev «1a») |
| W2 | UI-08-04-3 | Huỷ và ghi lại là `dialog-2xl` hai cột | `dialog-xl` hai cột, vừa 768 px |
| W3 | UI-08-04-4 | tô màu từng ô đã đổi + «Đã đổi» + «Cũ: …» | một khối «Thay đổi» liệt kê «cũ sang mới», nút hoàn lại từng dòng |
| W4 | hộp thật | bảng tiền 9 cột | khối tiền gọn |
| W5 | hộp thật | «Giảm giá toàn đơn»; Thanh toán không chọn sẵn phương thức | «Giảm giá»; chọn sẵn tiền mặt — **hai điểm CHỜ DEV** |
| W6 | R-08-02-5; máy chủ `FolioService.Read` | máy chủ lọc bỏ dịch vụ đặc biệt khỏi danh sách | **cần sửa BE khi áp thật:** trả cả dịch vụ không ghi tay kèm mã nơi ghi |

**Đã áp màn thật 2026-12-11:** (1) – (4) xong, khung chung ở `features/main/folio/write-frame/`. **Khác bản mẫu / khác màn cũ (cố ý):** bỏ dòng thuế · phí của dịch vụ ở hộp «Giảm giá»; «Huỷ và ghi lại» bỏ dòng tóm tắt đầu hộp và nhãn «Đã đổi / Cũ» từng ô (thay bằng khối «Thay đổi»); giữ ô giá sửa được trong bảng sản phẩm (bản mẫu không vẽ).

**Đề xuất cho lõi (không chặn):** thân accordion chứa ô nhập cần đệm trên chuẩn để nhãn nổi không dính đầu khối (nay dùng `g-pt-2`, lint báo cảnh báo UL21 ở 2 tệp mẫu, giống hộp thanh toán thật).

### 6.6 Soát yêu cầu tích luỹ

| Dòng | Kết quả ở đợt này |
|---|---|
| 1, 5 – 13, 19 – 24, 33, 35, 37, 39 – 44, 46 – 48 | không chạm (Màn Folio, danh sách, hộp chi tiết giữ nguyên) |
| 2, 3, 14 | đạt: không có hộp, ô hay dòng «điều chỉnh»; sai thì «Huỷ và ghi lại» |
| 4, 52, 54 (1a) | đạt: mọi hộp ghi chỉ hiện «Ghi vào …», không còn ô chọn Folio / Trang |
| 15, 32, 34, 36, 38 | đạt: hộp Thêm dịch vụ giữ cách ghi theo cấu hình, tồn, ô tìm món, `ct-stepper` |
| 16, 17, 18 | đạt: số tiền điền sẵn đúng bill; huy hiệu tự chuyển ghi ở đầu hộp |
| 25, 26 | đạt: không ô «lý do sửa giá»; nút có icon |
| 27 – 31, 45, 49, 51 | đạt: bố cục hộp Thêm dịch vụ giữ nguyên, lưới 4 phần, ô tìm luôn có |
| 50, 54 (2b) | đạt ở bản mẫu (6.3); thật cần BE (W6) |
| 53 | đã xử lý ở các hộp của đợt này (một đầu hộp, khối tiền gọn, tên «Phương thức» và «Sổ quỹ chung», dấu *, hỏi khi đóng dở, Công nợ một câu); CHƯA làm: Huỷ giao dịch, Chi tiết, Thanh toán các bill, Ghi theo số phòng, Tiền phòng, Điều chỉnh sau Check-out, Chuyển trang / Folio, Phiếu thanh toán |

## Vòng 7 — Sửa theo review trải nghiệm người dùng (dev 2026-12-24 «chốt review UX», decisions #87 – #90; chỉ FE, KHÔNG đổi BE)

Chạy bởi `pt-dev` cụm C (Folio + PartnerReceipt) trong đợt `ux-fix-2026-12-24`. Nguồn: danh sách review độc lập (nhóm S = trái điều dev đã chốt; nhóm D = đề xuất dev nhận theo mặc định). Không thêm màn, không đổi nghiệp vụ; «Điều chỉnh một phần» KHÔNG thêm lại (sai ⇒ huỷ rồi ghi mới).

| Mục | Màn | Đã sửa | Tệp chính |
|---|---|---|---|
| D1a | M10 · M11 hộp ghi tiền | Hộp xác nhận hiện SỐ NGƯỜI GÕ (dương) + động từ theo loại: «Thu 500.000 · Tiền mặt · ghi vào P.103 › Folio 10, Trang 2» / «Đặt cọc» / «Hoàn» / «Ghi công nợ» / «Thanh toán thay»; dấu của sổ không hiện ở câu hỏi (chỉ nằm ở sổ). Đợt sau review độc lập (Q1, decisions #91): hộp Đền bù và Giảm giá xác nhận cùng khuôn — «Đền bù 50.000 · P.103 · ghi vào …», «Giảm giá 50.000 · Minibar · ghi vào …» (giảm theo % hiện «10%», kèm số tiền máy chủ tính nếu có) | `folio.write-base.ts` (`confirmPayment`), `folio.util.ts` (`typedAmountText`, `paymentVerbKey`), `payment/`, `on-behalf/` |
| D1b | M15 · M16 | Hộp xác nhận Chuyển có dòng «Từ P.103 · Folio 10 · Trang 2 → P.105 · Folio 12 · Trang 1» (Trang chưa biết thì bỏ đoạn Trang) | `folio.dot2.util.ts` (`moveRouteParts`), `move/folio-move-form.component.ts` |
| D1c | M20 | «In phiếu» mở sẵn Folio + Trang đang xem (trang không có / trang HUỶ ⇒ «Tất cả trang»), nạp xem trước ngay, đổi tay không bị đè | `folio.dot2.util.ts` (`receiptInitialChoice`), `receipt/folio-receipt-dialog.component.ts`, `main/folio-main.component.ts` |
| S1a | M7 · M17 | Kết quả lô: cột «Phòng» (số phòng) thay Id phòng-đơn; cột «Folio» = «P.103 · Folio 10» / «Sổ quỹ chung»; bỏ khoá `roomOrder` | `folio.dot3.util.ts`, `room-charge/`, `service-by-room/` |
| S1b | M1 · M21 | «MAIN» → «Sổ quỹ chung»; dòng gốc «Minibar · 12/12/2026 · 50.000»; nhãn Folio «P.103 · Folio 10» | `main/`, `adjust-after/`, `folio.util.ts` (`txLabel`, `folioTargetName`) |
| S1c | M13 · M15 · M16 | Bảng bỏ cột Mã; câu vướng nêu TÊN dòng; `RECEIVABLE_ALLOCATED` (và `ADJUSTMENT_PAIR`) có câu riêng (vi + en) CHỈ khi mọi khối cùng loại; `DEBT_NEGATIVE_AFTER_CANCEL` dùng câu máy chủ có SỐ TIỀN từng dòng; lẫn loại ⇒ mỗi dòng giữ câu máy chủ của mình (decisions #91, R3a / R3b); «Giao dịch {id}:» của máy chủ được FE đổi thành tên dòng | `folio.write-base.ts`, `folio.util.ts` (`blockedNote`, `humanizeTxRefs`, `blockedRowsText`), `cancel/`, `move/` |
| R4 | M20 | Ô Folio, đầu phiếu và tiêu đề «Thông tin khách» của hộp «In phiếu» dùng TÊN do FE dựng («P.103 · Folio 10» / «Sổ quỹ chung») từ thẻ Folio của màn Folio, không nhãn «FOLIO 10 - 103» / «FOLIO MAIN - MAIN» của máy chủ (bản in PDF còn nhãn máy chủ — để sau, dev Q2) | `folio.dot2.util.ts` (`receiptFolioName`, `receiptFolioOptions`, `receiptFolioCode`), `receipt/`, `main/folio-main.component.ts` (`receiptCards`) |
| R12-C | M12 · PartnerReceipt | Hộp «Thanh toán các bill» không còn «Tiền mặt (Tiền mặt)» (`methodLabel`); dòng ĐẢO phiếu thu gọi «Đảo phiếu thu ngày …», không trùng tên phiếu gốc (PartnerReceipt #35) | `pay-all/`, `partner-receipt.util.ts` (`receiptName`) |
| S1d | M2 | Tiêu đề «Giao dịch · <dịch vụ>», «Quay lại <dịch vụ>», nút «Mở dòng đảo / giao dịch gốc / dòng điều chỉnh: <dịch vụ>»; «Loại liên kết» bằng chữ; bỏ dòng «Ca» (DTO chỉ có Id ca — cần BE `ShiftName`, backlog) | `detail/`, `folio.util.ts` (`referentTypeKey`, `relatedOpenKey`) |
| S1e | M7 · M17 | Cột «Mã và thông điệp» → «Ghi chú» | `i18n/vi.json` `batch.col.message` |
| S1f | PartnerReceipt | «Phiếu thu ngày … (500.000)», «Đã bị đảo ngày … (500.000)», «Đảo phiếu thu ngày … (500.000)»; nhãn nút, tiêu đề nhật ký đều theo tên | `partner-receipt.util.ts` (`receiptNameParams`), `parts/`, `debt/` |
| S2 | M17 · M7 | Thuế suất / phí phục vụ qua `folioRate()` («8,5%»); bỏ «đồng» sau số ở câu chọn / xác nhận | `room-charge/`, `service-by-room/`, `i18n/` |
| S3 | M1 · danh sách · phiếu | «Tiền DV» · «Tiền thanh toán» · «Còn nợ» · «Giảm giá» (không «CK», «Đã thanh toán», «Đã thu», «Dư nợ của đơn») | `i18n/vi.json` (`band`, `orderList`, `receipt`, `col.totalDiscount`) |
| S4 | M7 · M13 · M15 · M16 · M17 · M21 · Chia | `[trackBy]` khoá thật: uid sinh lúc thêm (dòng nhập tay), Id giao dịch, phòng-đơn, (Folio · trang · phòng tính); xoá / xem trước dòng theo chính dòng | `folio.row-uid.util.ts`, `folio.table.util.ts`, `folio.split.util.ts`, các `*.html` |
| S7 | Cột lọc Đối tác | KHÔNG đổi: chưa có API trả TOÀN BỘ danh sách đối tác (chỉ `SearchPartners` ≤ 20) ⇒ giữ `findSelectApi`; ghi `backlog.md` / báo `framework` | — |
| S11 | Nhiều | Xoá khoá chữ còn sót của «Điều chỉnh một phần» và nhánh mã `AMOUNT_ZERO`; «Tiền mặt (Tiền mặt)» ⇒ «Tiền mặt» (`methodLabel`); chính tả Huỷ / Xoá | `folio.model.ts`, `folio.util.ts`, `i18n/` |

Giữ nguyên có chủ ý (dev 2026-12-24): D16 — Id giao dịch / phiếu chỉ còn làm SỐ CHỨNG TỪ ở báo cáo giao dịch (không làm chữ chính trên màn); D17 — GIỮ «Điều chỉnh sau Check-out» (M21). Tên menu / nút «Tiền phòng (hệ thống)» là tên chức năng, không phải cột tiền, nên giữ.
Test: `FE/scripts/tests/folio-ux-20261224.test.mjs` (27 ca) và `partner-receipt-ux-20261224.test.mjs` (5 ca); đợt sau review độc lập (decisions #91): `folio-review-20261224-r2.test.mjs` (22 ca, câu máy chủ lấy từ mã nguồn BE) và `partner-receipt-review-20261224-r2.test.mjs` (5 ca), 20 đột biến thử trên bản sao đều làm test đỏ; đột biến thử trên bản sao đều làm test đỏ.

## Vòng 8 — Nhãn «Hôm nay: n việc» ở Màn Folio (dev 2026-12-29 «làm nhãn «Hôm nay» cho màn Folio luôn đi», decisions #107; thêm việc hoàn tiền: dev «thêm việc «còn dư tiền khách, cần hoàn» luôn đi», #108; thêm phòng lệch tiền: dev «nêu thêm phòng còn lệch tiền vào nhãn «Hôm nay» luôn đi», #110)

Dùng lại nguyên khối nhãn + bảng nổi dev đã chốt ở hộp chi tiết đơn (`Reservation/ui-design.md` mục v5), nên không dựng bản mẫu riêng. Khác hộp đơn ở các điểm sau.

| Phần | Màn Folio |
|---|---|
| Chỗ đặt | cuối hàng nhãn sau tiêu đề, sau «Ngày HT» và «Tự chuyển ghi sang sổ quỹ chung»; nhãn về sau đơn nên đứng cuối thì không đẩy nhãn khác |
| Việc nêu | chỉ việc về tiền: chưa ghi tiền đêm · quá hạn / đến hạn trả mà còn nợ · quá hạn / đến hạn trả, hết nợ mà còn dư tiền khách (#108) · phòng phải trả, bill đã cân mà tiền tính cho phòng còn lệch (#110) · đã trả hoặc huỷ phòng mà sổ chưa về 0. Tiêu đề bảng nổi «Việc về tiền hôm nay · T3 29/12» |
| Phòng nêu tên | chỉ Folio CÒN NỢ (việc hoàn: chỉ Folio còn dư); sổ quỹ chung gọi tên khi trả xong là hết đơn (Check-out đòi mọi bill về 0) |
| Nút | «Ghi tiền phòng» · «Thanh toán» (tới đúng Folio, đúng trang còn nợ rồi mở hộp) · «Thanh toán cả đơn» (từ hai Folio nợ và trả xong là hết đơn) · «Hoàn tiền» (tới đúng Folio, đúng trang còn dư rồi mở hộp Hoàn tiền) · «Hoàn tác» · «Xem Folio» |
| Nhiều phòng nợ mà đơn còn phòng ở lại | thu lần lượt, ghi «thu lần lượt, bắt đầu từ P.101»; không dùng hộp cả đơn vì hộp đó thu luôn phòng chưa đến hạn |
| Đơn đang giữ tiền của khách ở bill khác (cọc ở sổ quỹ chung, thu nhầm trang) | «P.101 · còn nợ 1.500.000 · đơn đang giữ 2.000.000 của khách · chuyển sang nơi còn nợ trước khi thu thêm», nút «Xem Folio» tới nơi đang giữ; không mời thu vì bấm theo là thu hai lần |
| Hết nợ mà còn dư tiền khách | «Đến hạn trả hôm nay, khách còn thừa tiền» · «P.101 · khách thừa 100.000 · hoàn xong mới trả phòng được»; đơn còn phòng ở lại thì «hoàn hoặc chuyển sang phòng khác xong mới trả phòng được»; từ hai nơi thì «hoàn lần lượt, bắt đầu từ …». Còn phòng nợ thì nêu việc thu trước. Phòng chưa ghi đủ tiền phòng (thuê giờ chưa tính tiền giờ) thì chưa mời hoàn. Phòng quá hạn trả: nút «Xem Folio», «gia hạn phòng trước, tiền dư có thể trả cho đêm ở thêm». Phần dư là công nợ đối tác hoặc tiền phải chuyển / chia lại cho phòng: nút «Xem Folio», «chưa hoàn thẳng được, xem lại các khoản đã thu» |
| Bill đã cân mà tiền tính cho phòng còn lệch (#110) | dòng riêng «Phòng phải trả, tiền thu chưa khớp» · «P.101 thừa 100.000, P.102 còn nợ 500.000», mỗi phòng một số, không cộng chung. Nút «Xem Folio» tới nơi chứa phần lệch (thường là sổ quỹ chung), không mở hộp. Nhắc cách gỡ: thiếu «chia khoản đã thu cho phòng, chưa đủ thì thu thêm» · thừa «chia sang phòng khác hoặc hoàn cho khách» · cả hai «chia lại khoản đã thu giữa các phòng»; trả xong là hết đơn thì không nhắc thu / hoàn vì mọi bill đã về 0 |
| Hết việc | KHÔNG hiện nhãn (không ghi «đã xong» vì đơn có thể còn việc khác) |
| Lần đầu đang đọc | chưa hiện gì, không khung chờ; lỗi thì «Hôm nay: chưa tải được», bấm để tải lại |

Mã: `main/folio-today-work.ts` (nối), `main/folio-today-work.util.ts` (lọc việc, chọn nút, chọn trang).

## Vòng 9 — Rà soát màn nghiệp vụ cơ bản (dev 2026-12-31 «ok sửa đợt 1 và đợt 2 luôn đi», A-258, decisions #112 – #114)

| Chỗ | Làm |
|---|---|
| Mở màn | chọn sẵn Folio đầu tiên còn nợ (không có thì Folio khách thừa, rồi Folio đầu) và trang còn nợ của nó — trước luôn là «Sổ quỹ chung» |
| Bảng giao dịch | xếp theo ngày hệ thống rồi thứ tự ghi — trước xếp theo tên loại dịch vụ nên ngày nhảy lộn |
| Ô số dư ở dải đầu | nhãn «Còn nợ» / «Khách thừa», số luôn dương, dòng phụ «Cần thu thêm» / «Trả trước hoặc cần hoàn» / «Đã cân» |
| Ô số dư trong bảng (điều kiện trả phòng, thanh toán cả đơn, điều chỉnh sau) | tiêu đề «Còn nợ», khách thừa thì «Thừa 200.000» |
| Câu báo ghi xong | «Số dư bill: Còn nợ 500.000» / «Thừa …» / «Đã cân» |
| Hộp Thông tin khách | tiêu đề «Thông tin khách · Sổ quỹ chung · Trang 1» (Folio phòng: «Folio 10»), không còn «MAIN» |
| Danh sách | Người đặt rộng 224px, tên đoàn viết ngay sau; cột «Tên đặt phòng» ẩn sẵn |
