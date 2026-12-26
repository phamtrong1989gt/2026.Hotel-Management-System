# Chạy thử PMS (Linked) — module Hotel #7 và hạ tầng H1

> Soạn 2026-11-22 cho lần chạy thật đầu tiên của PMS sau `/gen-module 07`. Việc ghi CSDL và đăng nhập là của bạn (coder); AI chỉ build, đọc nhật ký và sửa mã khi bạn dán lỗi. Mọi dịch vụ dev dùng **https** (`localhost` luôn https — D-CORE-96). Cổng theo [bang-cong-dev.md](bang-cong-dev.md).

## 0. Điều kiện đã có (kiểm bằng lệnh, 2026-11-22)

| Thành phần | Địa chỉ | Trạng thái lúc soạn |
|---|---|---|
| SSO API / qua gateway | `https://localhost:5101` · `https://sso.dev.localhost:5201` | đang chạy |
| Gateway | `https://*.dev.localhost:5201` | đang chạy |
| File API | `https://localhost:5601` | đang chạy |
| **API PMS** | `https://localhost:5701` (qua gateway `https://pms.dev.localhost:5201`) | **bản MỚI đang chạy** (2026-11-22 ~08:55): dừng bản cũ (PID 53108 + 44680), build Debug 0 lỗi / 0 cảnh báo, bật lại bằng `dotnet run --no-build --no-launch-profile`; có Hotel + H1 + H1b; trả 401 khi chưa đăng nhập; chỉ nghe 5701 (`.env` đặt `ASPNETCORE_URLS`) |
| **FE PMS** | `https://pms-fe.dev.localhost:4900` | **đang chạy** (`npm run start:gateway`, biên dịch 19,7 giây, 0 lỗi / 0 cảnh báo, HTTP 200) |
| `.env` của `BE/App.Api.PMS` | chế độ Linked, AppId 12, client SSO đã khai | đủ; chỉ trống khoá captcha + mật khẩu SMTP (không ảnh hưởng Hotel) |
| **Múi giờ máy chủ chạy API PMS** | UTC+7 (giờ Việt Nam) — BẮT BUỘC ở mọi môi trường, kể cả máy chủ thật / container | PMS chỉ có MỘT đồng hồ là `AppClock.Now` của lõi (`Clock.Kind` Local = giờ máy chủ; A-233, R-11-01-14). Máy đặt múi giờ khác (vd container mặc định UTC) thì giờ nhận / trả thực tế, Đóng ngày, ca, tiền giờ lệch theo số giờ chênh. API in «[CẢNH BÁO CẤU HÌNH] Múi giờ máy chủ…» lúc khởi động khi lệch. Container: đặt `TZ=Asia/Ho_Chi_Minh` (hoặc tương đương của hệ điều hành) |

## 1. Bật lại cho đúng (thứ tự)

1. **Dừng API PMS cũ** (cửa sổ đang chạy `dotnet run --no-build --no-launch-profile`, PID 44680): Ctrl+C. Báo cho AI «đã dừng».
2. **Build Debug** (AI làm qua `tab-lock`, hoặc bạn tự làm): `dotnet build BE/App.Api.PMS -c Debug` — kỳ vọng 0 lỗi / 0 cảnh báo. KHÔNG `npm run build` / `ng build`.
3. **Bật API PMS** như cách bạn vẫn bật (hoặc `dotnet run --project BE/App.Api.PMS --launch-profile App.Api.PMS`). Kiểm: `https://localhost:5701/` trả **401** (sống, đòi xác thực).
4. **Bật FE PMS** ở `hms-pms\FE`: `npm run start:gateway` (cổng 4900, chứng chỉ ở `0.Core\src\.local\certs`). Lần đầu biên dịch mất vài phút.
5. **Đã chạy SQL?** (bạn báo đã chạy) — ghi lại script nào: `schema.current.sql` · `2026-11-20_adm-tables-for-app-db.sql` · `sso-058 … sso-064` (không có `sso-061`). Thiếu `sso-064` ⇒ menu «Khách sạn» không hiện cho vai trò nào.

## 2a. TRẠNG THÁI SSO / PMS SAU KHI NẠP DỮ LIỆU (2026-11-22 09:26) — ĐÃ LÀM, không cần làm lại

- **SSO (`HMS.SSO`, app `hms` = AppId 12):** đã chạy `sso-058…064` (6 controller, 29 hành động) + `sso-065` (đơn vị riêng + vai trò + gán tài khoản). Sao lưu trước: `…\MSSQL\Backup\HMS.SSO_truoc-dang-ky-hms_2026-11-22.bak`.
- **Đơn vị RIÊNG của hms** (SSO coi mỗi phần mềm một bộ đơn vị — `Department.AppId`): gốc `Hệ thống` (mã rỗng) · **`HO` Văn phòng công ty** · **`KS01` Khách sạn mẫu 1** · **`KS02` Khách sạn mẫu 2** (đổi tên ở màn Đơn vị của SSO).
- **Vai trò `QUAN_TRI` «Quản trị viên»:** 29/29 hành động (gồm `Hotel/ChannelSync`); tài khoản **`admin`** được gán ở `HO`, `KS01`, `KS02`. Mã vai trò gửi lên API = `QUAN_TRI-HO` / `QUAN_TRI-KS01` / `QUAN_TRI-KS02`.
- **PMS (`HMS.OPER`):** đồng bộ Users OK (09:21:54), Permissions OK (09:25:56). Dữ liệu quyền BPHCM đã gỡ HẾT khỏi PMS: 221 dòng cấp quyền (do đồng bộ) + 219 dòng vai trò / nhóm / controller / hành động (do script `pms-don-du-lieu-quyen-bphcm.sql`); PMS chỉ còn của hms (1 vai trò, 2 nhóm, 6 controller, 29 hành động). 4 đơn vị BPHCM giữ dạng ngừng dùng (Status = 0). Sao lưu HMS.OPER: `…\Backup\HMS.OPER_sau-nap-danh-muc-va-dong-bo_2026-11-22_0929.bak`.
- **Đã kiểm trên SQL Server thật:** DC-12 (70 bảng có `HotelId`, câu `UNION ALL` chạy được ≈ 1,2 s) · cột EF khớp DB (Hotel 39/39, TaxAndServiceCharge 9/9, Warehouse 9/9).
- **Danh mục nạp 60 dòng** (`scripts/sql/2026-11-22_seed-danh-muc-khach-san.sql`): Hạng khách 8 · Đơn vị tính 19 · Nguồn đặt phòng 14 · Hình thức thanh toán 8 · Loại khiếu nại 12 · Ghi chú nâng cao 15.
- **Đăng nhập:** tài khoản `admin`, chọn vai trò/đơn vị `QUAN_TRI-HO` (cấp công ty, chưa gắn khách sạn) để thử Hotel; sau khi thêm khách sạn gắn `KS01` thì đổi sang `QUAN_TRI-KS01` để thử module có phạm vi khách sạn.
- **Lưu ý đã biết:** CSDL PMS dùng collation `SQL_Latin1_General_CP1_CI_AS` (A-60 khuyến nghị `Vietnamese_100_CI_AS` — chưa đổi).

## 2. Trước khi thử: ở SSO (bản gốc — đã được 2a làm sẵn)

- Tạo (hoặc dùng) một **đơn vị** có mã khác rỗng; chờ đồng bộ về `adm.Department` của PMS (tối đa 5 phút). Thêm khách sạn đầu tiên cần đơn vị này.
- Ở màn **Vai trò** của SSO, chọn phần mềm `hms`, cấp cho vai trò của bạn quyền `Hotel/Index · Detail · Edit · Export · Create` (và `ChannelSync` nếu muốn thử công tắc kênh bán). Đăng xuất / đăng nhập lại để lấy quyền mới.

## 3. Mười kịch bản thử Hotel (làm tuần tự; dán kết quả khi KHÁC kỳ vọng)

| # | Làm gì | Kỳ vọng |
|---|---|---|
| 1 | Mở màn **Khách sạn** | Hiện danh sách rỗng «Chưa có khách sạn» + nút «Thêm mới»; không lỗi, không bị đá ra trang lỗi |
| 2 | **Thêm khách sạn đầu tiên**: chọn Đơn vị / Mã (Tên tự điền), Mã số thuế, giờ nhận / trả, ngày bắt đầu (hôm nay) → «Thêm khách sạn» | Thành công; hộp chuyển sang chế độ sửa; CSDL có 1 `Hotel` + 3 `TaxAndServiceCharge` (Tax 8 · Tax 10 · ServiceCharge 5) + 1 `Warehouse` mã `KHO_CHINH` + dòng nhật ký `CreateHotel` |
| 3 | Thêm lần hai với **cùng đơn vị** hoặc **cùng Mã / Tên** | Lỗi hiện dưới đúng ô, không tạo thêm bản ghi |
| 4 | Sửa: gõ **Mã số thuế 9 số**, email thiếu `@` → Lưu | Hộp cảnh báo (M4) liệt kê từng cảnh báo; «Quay lại sửa» không ghi; «Vẫn lưu» mới ghi |
| 5 | Sửa **Điều khoản** (BookingTerms): chỉ đổi một ký tự ở vị trí ~150 → Lưu → tải lại | Giá trị mới CÒN (đây là lỗi chặn F1 đã sửa — phải kiểm tận mắt) |
| 6 | Đặt «Thời hạn cả lần chạy» **nhỏ hơn** «Thời hạn mỗi kiểm tra» → Lưu; rồi sửa ô «mỗi kiểm tra» cho hợp lệ → Lưu | Lỗi dưới ô; sau khi sửa ô kia, Lưu được ngay (không phải gõ lại ô cũ) |
| 7 | Hai ô **mức thuế / phí mặc định** | Thấy 5% và 10% từ danh sách mức của khách sạn; vai trò thuộc đơn vị CHƯA gán khách sạn thấy câu «gán đơn vị…», không bị đá ra trang lỗi (G10) |
| 8 | Gạt công tắc **Kết nối kênh bán** | Hộp lý do (M6): lý do trống thì «Xác nhận» khoá; xác nhận ⇒ lưu, 2 dòng nhật ký; sau đó thử Ngừng sử dụng ⇒ bị chặn «Hãy tắt kết nối kênh bán…» |
| 9 | Tắt **Trạng thái** (Ngừng sử dụng) khi chưa có dữ liệu liên quan | Ghi luôn nếu 0 tham chiếu; nếu hiện «Không đếm được…» ⇒ CSDL thiếu một bảng trong danh sách 70 bảng DC-12 — dán thông báo |
| 10 | Danh sách: tìm ở tiêu đề cột, chip trạng thái, **Xuất Excel**, chọn dòng → «Xuất đã chọn» | Lọc / xuất đúng; không có nút Nhập, Xoá, bật/tắt hàng loạt |

## 4. Khi có lỗi, dán cho AI (ẩn mật khẩu / token / khoá riêng)

1. **Trình duyệt (F12):** dòng lỗi ở tab *Console*; ở tab *Network* — URL, mã trạng thái, **header `X-Error-Code`** và nội dung trả về của request lỗi.
2. **Cửa sổ API PMS:** khoảng 30 dòng nhật ký quanh thời điểm lỗi.
3. **Ảnh chụp** màn hình nếu là lỗi hiển thị (bố cục, chữ, nút).
4. Kịch bản số mấy, đã làm đến bước nào.

## 5. Đã biết trước (không phải lỗi mới)

- Bố cục hộp: sáu nhóm xếp dọc (chưa có 3 cột / accordion); nhãn 13 tham số vận hành do AI đặt — đối chiếu SRS.
- Thông báo thành công là câu chung của BE; tab 2–7, «Kiểm tra sẵn sàng», «Sao chép danh mục» chưa dựng (hoãn).
- 403 mã `HOTEL_ACCESS_DENIED` vẫn bị lõi đá sang trang lỗi (nợ `_pending`); với Hotel khó gặp.
- Mọi test tự động chạy trên SQLite trong bộ nhớ; SQL Server thật, pipeline MVC thật, trình duyệt thật chưa từng được kiểm — lần chạy này là lần đầu.
