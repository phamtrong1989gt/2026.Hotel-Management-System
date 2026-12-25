# Nợ UI/UX — Folio (#31, đợt 1)

> Ghi theo DEV CHỐT 10 (A-110): màn phức tạp HOÃN UI/UX — dựng bản cơ bản bằng `ux/kinds` + control có sẵn, KHÔNG CSS riêng. Số đo thật ghi ở Bước 5 (sau lượt FE).

| Mã | Màn | Nợ | Ghi chú |
|---|---|---|---|
| UI-08-01-1 | M1 Màn Folio của đơn (fullscreen) | Khung 1·2 (thẻ Folio bên trái, thẻ Trang + bảng giao dịch nhóm theo loại dịch vụ bên phải), sáu ô tổng hợp, dải ngày trễ, tự làm mới 20 / 5 giây | Khung `master-detail-dialog` fullscreen chưa có mẫu biên dịch sống ⇒ dựng bằng `g-form-sections` + bảng (cùng nợ UI-06-01-1 của Reservation) · **`trang_thai: dang-lam`** (2026-12-01, thiết kế ở `ui-design.md` §2.1, chờ dev duyệt Q-64) |
| UI-08-02-1 | M5 Thêm giao dịch dịch vụ (xl) | Danh sách dịch vụ theo nhóm loại, bảng sản phẩm cho dịch vụ `BillType` 1, các ô tổng tính lại tức thời, LƯU & THÊM MỚI | Hộp lớn nhiều khối · **`trang_thai: da-tra`** (2026-12-09, hộp ba cột theo bản mẫu dev chốt — decisions #59) |
| UI-08-03-1 | M10 Hộp thanh toán (lg) | Bốn loại theo nút, nút «Tính số dư về 0», hiện số dư hiện tại và sau khi ghi, cảnh báo mềm trùng mã tham chiếu | Hộp phức tạp · **`trang_thai: dang-lam`** (2026-12-01, `ui-design.md` §2.3, chờ dev duyệt Q-64) |
| UI-08-04-1 | M13 Huỷ giao dịch (lg) | Danh sách giao dịch + tổng giá trị huỷ + ô «Có trả hoặc nhận tiền mặt thật» theo từng giao dịch thuộc ca đã chốt | — |
| UI-08-01-2 | Khoá nút theo trạng thái Folio | Nút ghi khoá khi Folio đóng sổ; ghi chú «làm ở đợt sau» cho M7, M11, M12 | Máy chủ vẫn kiểm lại mọi điều kiện · **`trang_thai: dang-lam`** (2026-12-01, `ui-design.md` §2.1 #16–#19, chờ dev duyệt Q-64) |

## ĐỢT 2 (A-111, DEV CHỐT 10) — HOÃN UI/UX, bản cơ bản bằng `ux/kinds` + control có sẵn, không CSS riêng; luật bố cục lõi 7.2 (UL22 / UL24 / UL10)

| Mã | Màn | Nợ | Ghi chú |
|---|---|---|---|
| UI-08-05-1 | M15 / M16 Chuyển trang · Chuyển Folio (lg) | Nhãn «kèm [k] dòng điều chỉnh» khi chọn gốc, chặn chọn dòng điều chỉnh lẻ, ô Folio đích có tô màu theo trạng thái phòng-đơn | Máy chủ vẫn kiểm lại (ADJUSTMENT_PAIR) |
| UI-08-07-1 | M20 Phiếu thanh toán (xl) | Bố cục, khổ A4, logo của mẫu in (OQ-M08-015); ô Folio có tìm; IN PHIẾU = ghi nhận rồi mở hộp in trình duyệt | In bằng hộp in của trình duyệt (A-111 mục 4) **(2026-12-20: phần in đã thay bằng PDF DevExpress — D-CORE-205; không còn `window.print()`; còn nợ: logo trên mẫu.)** |
| UI-08-09-1 | M24 Điều kiện trả phòng | Khối nằm ngay thẻ Folio của phòng-đơn Booked / Checkin, nút tải lại, gợi ý «ghi thanh toán / hoàn tiền vào đúng bill» | Chỉ tham khảo; không thay hộp Check-out của Đặt phòng |
| UI-08-03-2 | M11 / M12 Thanh toán thay khách bỏ đi · các bill còn số dư | M12: bảng ≤ 200 bill kèm chọn dịch vụ Payment / Refund, «Còn [M] bill chưa hiện»; liên kết từ hộp THANH TOÁN | Hộp phức tạp |

## Vòng sửa sau review đợt 2

| Mã | Màn | Nợ | Ghi chú |
|---|---|---|---|
| UI-08-07-1 (bổ sung) | M20 Phiếu thanh toán | `window.print()` in CẢ khung ứng dụng (menu, thanh trên) — thiếu `@media print` DÙNG CHUNG của lõi để chỉ in thân phiếu; cùng cách Shift đang làm. KHÔNG viết CSS riêng (DEV CHỐT 10) | Backlog: xin lõi kiểu in dùng chung; dev chốt Q3 2026-12-01 **(2026-12-20: phần in đã thay bằng PDF DevExpress — D-CORE-205; không còn `window.print()`; còn nợ: logo trên mẫu.)** |

### ĐỢT 3 (A-136, lượt FE 2026-12-01) — trạng thái trả nợ theo `ui-design.md` §8 và màn mới
| Mã | Màn | Đã làm ở lượt này | Còn nợ |
|---|---|---|---|
| UI-08-02-1 | M5 | **BR-M08-047 sửa**: «Lưu và thêm mới» GIỮ dịch vụ / phòng / Folio / trang, đặt SL 1 · giá niêm yết · CK trống (`resetForNextValues`, chụp giá trị trước khi footer đặt lại; test node + đột biến) · xác nhận tiêu điểm «Tạo» (`focusOk`, UI-08-03-10) | dải `g-card--band`, ba nhóm `g-fg__head`, ghi chú dưới ô, ô «Số dư bill hiện tại», toast Tổng qua `GetTransaction`, `[canClose]` · **`trang_thai: da-tra`** (2026-12-09, thay bằng thiết kế ba cột — decisions #59) |
| UI-08-03-1 | M10 | xác nhận tiêu điểm «Tạo» (`focusOk`) | dải band, nút «Tính số dư về 0», ghi chú phương thức, liên kết M12, biểu tượng theo loại · **`trang_thai: dang-lam`** |
| UI-08-01-1 / 01-2 | M1 | bỏ câu «làm ở đợt sau» (`laterNote`); nút ĐỢT 3 theo quyền (Ghi theo số phòng · «Tiền phòng hệ thống ▾» popover 4 biến thể · Điều chỉnh sau Check-out) | hàng chip dư nợ, thẻ bill `g-status-chips`, «Hành động (n) ▾», «Ghi khác ▾» / «Thu chi khác ▾», hàng số `g-stat-tiles`, Σ popover, tải lại giữ dữ liệu · **`trang_thai: dang-lam`** (giữ `g-table` — UI-08-01-11 mặc định) |
| UI-08-06-1 | M17 / M18 / M19 | MỘT hộp `dialog-2xl` hai trạng thái Xem trước › Kết quả, chip phạm vi + chip trạng thái có đếm, chọn theo trang + «Chọn tất cả N dòng khớp bộ lọc», xác nhận MỘT lần | **ROOM_HOUR / EAL_OUT KHÔNG ghi được từ giao diện**: mở từ Folio luôn không có giờ ra (`CheckoutTime` trống ⇒ dòng «Chỉ xem, ghi khi Check-out»); lối vào có giờ rời thực là hộp Check-out của #28 (R-08-06-9a) — backlog Reservation + drift #1 · lọc Tầng / Loại thuê chưa có ô (máy chủ hỗ trợ); lưới chưa có cấu hình cột (≤ 8 cột cố định); thanh tiến độ lô dài (lô chạy đồng bộ) |
| UI-08-02-M7 | M7 | hộp `xl` ba trạng thái (dải chữ, không mat-stepper), chọn phòng-đơn đang ở của đơn | phạm vi khách sạn (menu POS) chưa có lối vào |
| UI-08-08-1 | M21 / M22 / M23 | màn `fullscreen`: dòng từ giao dịch đã chọn ở M1 + dòng bổ sung, «Tính lại» (máy chủ), bảng bill trước · S · cân · sau, dòng cân gợi ý; M23 qua hộp xác nhận một nút | chọn giao dịch gốc NGAY trong màn (hiện chọn ở bảng M1 trước khi mở); đổi trang từng dòng; dòng sản phẩm (BillType 1) ở dòng bổ sung |

### Thiết kế lại v2 (2026-12-06) — xem `ui-design.md` v2–v2.4, decisions #51–#52
| Mã | Màn | Đã làm ở lượt này | Còn nợ |
|---|---|---|---|
| UI-08-01-1 / 01-2 | M1 | Bố cục v2.3 đủ (dải 7 ô, cột trái thẻ số phòng, bill nút viên, hàng ghi một nút đặc + 2 menu, hàng lọc / dải chọn cùng chỗ cùng cao, bảng dính đầu / chân, nạp không nháy, bill Đã huỷ khoá ghi); ui-snap 1366 + 1920 mã 0 | chờ dev duyệt lệch v2.4; «≥ 6 dòng ở 1366» chưa đo bằng dữ liệu nhiều giao dịch; bấm đúp dòng mở M2 và ô «chọn cả trang» ở tiêu đề chờ lõi (`g-simple-table` chưa có) |
| UI-08-03-2 | M12 pay-all | nhãn tiếng Việt, bảng `g-simple-table` + chân tổng, ô thu / hoàn bắt buộc có dấu *, lỗi nạp dịch vụ hoàn có «Tải lại» | — |

### Review UX 2026-12-24 (dev «chốt review UX», decisions #87 – #90) — nợ đã trả / còn nợ
| Mã | Màn | Đã làm ở lượt này | Còn nợ |
|---|---|---|---|
| UI-08-03-1 | M10 | xác nhận hiện SỐ NGƯỜI GÕ + động từ theo loại, «Tiền mặt» không còn lặp «(Tiền mặt)» | — |
| UI-08-03-2 | M11 | cùng khuôn xác nhận «Thanh toán thay …» | — |
| UI-08-05-1 | M15 / M16 | dòng «Từ nguồn → đích» ở hộp xác nhận; bỏ cột Mã; câu vướng nêu tên dòng | — |
| UI-08-04-1 | M13 | bỏ cột Mã; câu vướng theo mã công nợ có tên dòng (vi + en) | nút dẫn tới màn phiếu thu khi vướng công nợ (chưa yêu cầu) |
| UI-08-07-1 | M20 | mở sẵn Folio + Trang đang xem, xem trước hiện ngay | nhãn Folio do BE dựng (xem backlog) |
| UI-08-06-1 | M7 / M17 / M19 | cột «Phòng» + «Folio» đọc được, «Ghi chú», thuế suất «8,5%», `[trackBy]` | — |
| UI-08-08-1 | M21 | dòng gốc «Minibar · ngày · số tiền», cột bill «Sổ quỹ chung · Trang n», `[trackBy]` | — |
| (M2, chưa có mã nợ) | M2 | tiêu đề / nút theo tên dịch vụ, «Loại liên kết» bằng chữ, bỏ «Ca» | tên ca (cần BE) |
