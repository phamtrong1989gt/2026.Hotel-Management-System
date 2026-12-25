# UI — Buồng phòng (Housekeeping)

## Yêu cầu UI của dev (tích luỹ)

Mọi điều dev đã nói qua các vòng. Mỗi ý một dòng, không xoá dòng cũ.

| Vòng | Ngày | Yêu cầu (lời dev) | Hiệu lực |
|---|---|---|---|
| 1 | 2026-12-11 | «có mỗi 1 chức năng thì show ra luôn ko cần dạng ...» | xong |
| 1 | 2026-12-11 | «bỏ chế độ thu gọn» | xong |
| 1 | 2026-12-11 | «Đặt trạng thái cho 20 phòng form quá dài ko cần thiết ko đẹp, cho gọn lại, vì nó khá ít trạng thái nên ui ux loại input khác thay cho select» | xong |
| 1 | 2026-12-11 | «Thiếu tìm kiếm nâng cao» | xong — đã chạy thật 2026-12-11 |
| 1 | 2026-12-11 | «các cột chưa đủ search ở cột» | xong |
| 1 | 2026-12-11 | «chưa có cột tên khách sạn» | bỏ — dev rút 2026-12-11 «không cần cột hotel name ở list nữa» |
| 2 | 2026-12-11 | «bỏ button này thêm tìm kiếm nâng cao» (nút «Đặt trạng thái cho mọi phòng theo bộ lọc») | xong — nút đã bỏ; «Bộ lọc nâng cao» đã chạy thật |
| 3 | 2026-12-11 | «Bộ lọc nâng cao làm đi» | xong — lọc Loại phòng trên màn thật; ba ô Khu vực / Tầng / Loại phòng nạp sẵn danh sách, chữ chỉ là tên (decisions #25) |
| 4 | 2026-12-24 | Review UX độc lập, dev chốt: hộp «Đặt trạng thái cho N phòng» bước Kết quả bỏ tiền tố mã / cột «Lô» / «(mã …)», mã lạ ⇒ câu chung, câu lô kẹt gọn («Kết quả chưa về sau vài phút. Bấm «Thử lại phòng chưa xong» để chạy tiếp.»); bảng kết quả dense + trackBy | xong (FE + test `housekeeping-review-ux`) |
| 4 | 2026-12-24 | Hộp «Cập nhật buồng phòng» không nháy: dòng Phòng · Loại · Khu · Tầng và «Cập nhật lần cuối» vẽ sẵn từ dòng lưới, đổ dto một lần; nhãn ghi chú nâng cao là g-status | xong |
