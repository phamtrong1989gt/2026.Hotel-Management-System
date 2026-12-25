# UI/UX — HotelServiceBinding (Gán dịch vụ cấu hình)

Màn danh mục đơn giản (bảng cố định bảy dòng + hộp một ô): không có bản thiết kế riêng, tệp này chỉ giữ yêu cầu UI của dev.

## Yêu cầu UI của dev (tích luỹ)

| # | Ngày | Yêu cầu | Cách đáp ứng |
|---|---|---|---|
| 1 | 2026-12-13 | «sẽ ko có chọn hotel vì chọn hotel là chọn đơn vị rồi» | Bỏ ô Khách sạn ở đầu màn và trong hộp Gán / Đổi |
| 2 | 2026-12-13 | «ẩn luôn cột mã cấu hình» | Cột «Mã cấu hình» ẩn mặc định (bật lại ở nút bánh răng), «Ý nghĩa» làm cột đầu; hộp và câu báo không nêu mã |
| 3 | 2026-12-13 | «review lại phần đổi dịch vụ chưa được tốt lắm» | Dev chốt «Bảng chọn» (decisions #14): bảng mọi dịch vụ đủ điều kiện (nút radio, dịch vụ đang gán đứng đầu, Giá · Thuế · Phí), chỉ hiện tên, một dòng ghi chú thay khung lớn |
| 4 | 2026-12-14 | «khả năng phải có search dịch vụ theo loại, theo tên dv» | Bảng chọn thêm cột «Loại» + hàng lọc chuẩn lõi: ô gõ tên (không cần dấu) và ô chọn loại, lọc ngay trên danh sách đã nạp; máy chủ trả tối đa 500 (trước 50) |
| 5 | 2026-12-24 | Đợt review UX độc lập (dev chốt): bấm đúp dòng cũng mở hộp; chữ trong màn thống nhất («No-show», «chế độ «Thường»», bản chất «Doanh thu» / «Thanh toán», «Một dòng theo dịch vụ», «Dịch vụ giảm giá toàn đơn») | `(rowDblClick)` mở hộp Gán / Đổi; chữ sửa trong i18n vi/en; không đổi bố cục |

Bố cục được chốt bằng sơ đồ chữ trong chat ngày 2026-12-13 (chỉ gỡ ô và ẩn cột, không vẽ bản mẫu `features/sample`).

Soi màn thật 2026-12-13 (ui-snap `20261213-2319`, 1366 và 1920, danh sách và hộp Đổi dịch vụ): #1 và #2 đạt.

Soi màn thật 2026-12-13, hộp Đổi dịch vụ kiểu bảng (ui-snap `20261213-2342` ở 1366 và 1920; `20261213-2345` bấm chọn ở 1366): #3 đạt. Chưa soi: hộp Gán, ô tìm (dữ liệu dev chỉ có 7 dịch vụ).

Soi màn thật 2026-12-14, hàng lọc của hộp Đổi dịch vụ (ui-snap `20261214-0016` thấy cột Giá · Thuế · Phí bị đẩy khuất ⇒ bảng `fixed`; `0018` đủ cột ở 1366 và 1920; `0024` chọn loại «Ăn uống» còn 2 dòng + «Đang chọn: …»): #4 đạt phần lọc theo loại. Chưa bấm được: ô gõ tên (công cụ chụp không gõ chữ — luật lọc có test đơn vị), hộp Gán.

**Chốt 2026-12-14:** dev xem và duyệt giao diện («giao diện chốt oke rồi») — yêu cầu #1…#4 đóng (decisions #16).
