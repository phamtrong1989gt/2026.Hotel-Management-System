# In thẳng ra máy in mặc định ở quầy lễ tân (`--kiosk-printing`)

> Soạn 2026-12-21. Dev chốt: quầy lễ tân dùng MỘT máy in mặc định, «bấm In là in luôn». Nếu sau này mỗi loại phiếu cần một máy in riêng thì phải có tác nhân in cục bộ (vd QZ Tray) — việc riêng, chưa làm.

## Cách hoạt động

- Bấm **«In»** ở 6 màn: Báo cáo khách · Báo cáo vận hành · Báo cáo doanh thu · Phiếu thanh toán Folio · Báo cáo ca · Danh sách khách lưu trú. PMS dựng PDF rồi nạp vào MỘT khung ẩn của trang và gọi lệnh in của khung đó (mã: `FE/src/app/features/shared/report-pdf.util.ts`, hàm `printReportPdf`).
- Trình duyệt mở bằng cờ **`--kiosk-printing`** ⇒ lệnh in đi thẳng ra **máy in mặc định của Windows**, không hộp thoại.
- Trình duyệt thường (không cờ) ⇒ hiện hộp thoại in của trình duyệt (xem trước, chọn máy in) — vẫn là «In», không còn tải tệp về.
- Khung không nạp trong 15 giây hoặc trình duyệt chặn lệnh in ⇒ rơi về **tải PDF về máy** như trước (không mất bản in).

## Cài ở máy lễ tân (một lần)

1. **Đặt máy in mặc định:** Windows ▸ Settings ▸ Bluetooth & devices ▸ Printers & scanners ▸ chọn máy in quầy ▸ *Set as default*. Tắt «Let Windows manage my default printer». Nạp giấy **A4** (mọi mẫu in hiện là A4).
2. **Tạo lối tắt trình duyệt riêng cho PMS** (chuột phải màn hình nền ▸ New ▸ Shortcut), ô *Target* dán MỘT trong hai dòng (thay địa chỉ PMS thật):
   - Chrome: `"C:\Program Files\Google\Chrome\Application\chrome.exe" --kiosk-printing --user-data-dir="C:\HMS\TrinhDuyetLeTan" https://<địa-chỉ-PMS>`
   - Edge: `"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --kiosk-printing --user-data-dir="C:\HMS\TrinhDuyetLeTan" https://<địa-chỉ-PMS>`
3. Luôn mở PMS bằng lối tắt này. `--user-data-dir` tạo hồ sơ riêng nên cờ có hiệu lực dù Chrome / Edge thường đang mở (không có nó, cờ bị bỏ qua nếu đã có cửa sổ cũ); đăng nhập lại PMS một lần trong hồ sơ này.
4. **Kiểm:** đăng nhập ▸ mở một báo cáo ▸ «Xem» ▸ «In» ▸ tờ giấy ra máy in, không có hộp thoại nào.

## Lưu ý

- Trong cửa sổ bật cờ này **mọi lệnh in của trang đều in thẳng, không hỏi** (kể cả Ctrl+P). Chỉ dùng hồ sơ này cho quầy. Cần xem trước / chọn máy in khác ⇒ mở Chrome thường, không cờ.
- Giữ **trình xem PDF của trình duyệt BẬT** (không đặt «tải PDF về thay vì mở»; Edge không đặt chính sách mở PDF bằng phần mềm ngoài). Nếu tắt, «In» chỉ tải tệp về.
- «Xem bản in» (hộp xem DevExpress) có nút In riêng của thư viện: chưa có kết quả cùng cờ này trên máy thật (lần thử ở quầy 2026-12-22 chưa báo mục này) — thử một lần ở quầy và báo lại.
- Lệnh in chỉ được giao cho máy in (hàng đợi in của Windows). Máy in hết giấy / ngoại tuyến thì xem hàng đợi in của Windows, PMS không biết.

## Đã kiểm ở máy dev (2026-12-21)

- Trên API + giao diện thật (CSP nghiêm của PMS: `frame-src blob:`, `object-src 'none'`): bấm «In» ở Báo cáo vận hành (Daily flash) và Báo cáo doanh thu (Night Audit) ⇒ khung ẩn 1×1 ngoài màn nạp PDF dạng blob, trình xem PDF của Chrome mở trong khung, lệnh in gọi sau khi nạp + 0,4 giây, không vi phạm CSP, không tải tệp nào.
- Máy dev không có máy in quầy nên chưa ra giấy thật ở đây; phần ra giấy đã kiểm ở máy lễ tân (mục dưới).
- Lệnh in gọi sau khi khung nạp xong + 0,4 giây (con số kinh nghiệm, không có tín hiệu «PDF đã dựng xong»). Ở máy dev mới đo PDF ngắn; bản dài đã thử ở máy lễ tân, đủ nội dung (mục dưới).
- Sau khi in, tiêu điểm bàn phím được trả về chỗ cũ (Esc / Enter vẫn dùng được ở hộp In). Tệp PDF rỗng / hỏng ⇒ PMS hiện «in không được» như trước.

## Đã kiểm ở máy lễ tân (2026-12-22)

Ghi theo lời dev sau khi thử ở quầy bằng lối tắt `--kiosk-printing`:

| Điểm kiểm | Kết quả |
|---|---|
| Bản in ngắn: bấm «In» | **Đạt** — tờ giấy ra thẳng máy in mặc định, không hộp thoại nào |
| Bản in dài: bấm «In» | **Đạt** — in đủ nội dung (độ chờ 0,4 giây sau khi nạp là đủ; chưa phải tăng) |

Dev chưa báo các mục sau, nên **chưa có kết quả** (không coi là đạt): trình duyệt + bản + tên máy in dùng thử · bản in nào là «ngắn», «dài» · từng nút trong 6 nút (Báo cáo khách, vận hành, doanh thu, Phiếu Folio, Báo cáo ca, Danh sách khách lưu trú) · nút In riêng trong hộp «Xem bản in» · lề / khổ giấy / logo trên giấy · Esc / Enter sau khi in. Có thêm kết quả thì ghi nối vào bảng trên, đừng sửa dòng đã ghi.
