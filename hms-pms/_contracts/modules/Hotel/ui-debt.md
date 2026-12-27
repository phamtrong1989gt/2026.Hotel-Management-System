---
module: Hotel
trang_thai: da-tra          # no | dang-lam | da-tra
ghi_ngay: 2026-11-22
tra_ngay: 2026-12-28       # điền khi da-tra
---
# Nợ UI/UX — Hotel

> `/gen-module` Bước 1b mặc định HOÃN thiết kế UI/UX (dev 2026-11-21: «chạy cơ bản hết đã, khi đó nó sẽ là việc tồn đọng»). Module đã sinh bản CƠ BẢN theo `ux/kinds` (modal toàn màn, không trang mới). Giao diện đã có thiết kế [dev duyệt 2026-11-21] ở mục «Giao diện» của F-02-01 (M1–M6, UI-02-01-1…13); phần còn nợ là TRÌNH BÀY (bố cục, nhóm, chữ gợi ý, trạng thái), không đổi route / API / tên trường / quyền / cấu trúc modal.

> **Đã trả 2026-12-28:** dev «chốt UI» 2026-12-27 trên `/sample/hotel`, màn thật đã nối (`ui-design.md` §11, decisions #34). Bảng dưới giữ làm lịch sử.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| M2 — Hộp thêm khách sạn (K77) | form-dialog (`dialog-fullscreen`, không footer) | 30 ô nhập + công tắc kênh bán ngoài form · 6 nhóm · 2 phụ thuộc (Đơn vị → Tên điền sẵn; hai ô mức mặc định theo khách sạn đang mở) · 0 lưới con · 1 tab | > 12 ô · ≥ 3 nhóm · có ô phụ thuộc | `FE/src/app/features/main/hotel/edit/hotel-edit.component.{ts,html}` |
| M3 — Hộp khách sạn (tab 1) | multi-tab-dialog (`dialog-fullscreen`, không footer) | cùng thân với M2 · hiện CHỈ 1 tab (chuẩn 7 tab; tab 2–7 do module sau thêm) | > 12 ô · ≥ 3 nhóm · phụ thuộc · chuẩn ≥ 2 tab | cùng `HotelEditComponent` |

## Gợi ý sớm (điều đã thấy khi review, chưa đủ để làm ngay)
- **UL14 (WARN, `fe-layout-lint`) — nợ có chủ đích (decisions #14, #25; A-143):** `HotelEditComponent` 31 ô nhập (≥ 25) mà mở cỡ `dialog-2xl` có footer (dev chốt 2026-12-27: tab dọc, mỗi lần một nhóm) — chuẩn EDIT FULL MODAL đòi `dialog-fullscreen`, không footer, nút ở đầu hộp. Dev 2026-11-22 đã chọn xl (fullscreen bị chê); trả khi làm `/ui-design Hotel --tra-no`.
- UL27 (2026-12-03): cột `status` của lưới đã bỏ `width: 150px` (lõi tự tính) — đóng.
- Bố cục wide ≥ 1600px 3 cột (Thông tin + Công ty | Giờ chuẩn + Kênh bán + Thuế phí | 13 tham số) và accordion < 600px — lõi chưa có control lưới, luật cấm CSS riêng (`_pending/…fe-form-lon-thieu-control-va-hook`).
- ≈ 30 ghi chú ngắn dùng `.g-field__note` làm form dài thêm ~30 dòng ⇒ chuyển `.g-field__note--float` (rv FE #13, cần xem bằng mắt).
- Pill trạng thái cạnh tiêu đề (dialog-header chưa có slot); nhãn / chú thích 13 tham số do AI đặt cần đối chiếu SRS (decisions.md #10).
- Nên trả nợ THEO LÔ cùng kiểu màn với các danh mục cấp khách sạn (Zone, RoomType, Room…) để thiết kế nhất quán.

## Trả nợ
1. `/ui-design Hotel --tra-no` → viết `ui-design.md` (có mục 8 «VIỆC ÁP DỤNG»); `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe` (`spec-update` nếu đổi `screens.yaml`, `dev-frontend`, `fe-review`, `gate-code-reviewer` đối chiếu `ui-design.md`). GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`, thêm dòng `D-xx` ở `MODULES.md`.
