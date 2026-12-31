# Hotel Link giả lập

Máy chủ nhỏ chạy trên máy dev, trả lời đúng sáu lệnh Hotel Link mà PMS gọi (A-255). Dùng để thử trọn luồng mà không đụng tới Hotel Link thật. Dữ liệu nằm trong bộ nhớ, tắt là mất.

## Chạy

```
node scripts/hotellink-sim/server.mjs            # cổng 5790, giãn cách 3 giây như thật
node scripts/hotellink-sim/server.mjs --gap 0    # bỏ giãn cách
node --test scripts/hotellink-sim/server.test.mjs
```

Khai ở `BE/App.Api.PMS/.env` của máy dev rồi khởi động lại API (tài khoản giả, không phải tài khoản thật):

```
Pms__HotelLink__BaseUrl=http://127.0.0.1:5790/v2/external/
Pms__HotelLink__UserName=sim
Pms__HotelLink__Password=sim
```

Màn «Cấu hình Hotel Link»: mã khách sạn `SIM-HOTEL`, khoá `SIM-KEY`. Loại phòng có sẵn: `SIM-STD`, `SIM-SUP`, `SIM-DLX`, `SIM-FAM`.

## Tạo tình huống

Mọi lệnh là `POST http://127.0.0.1:5790/sim/<lệnh>` với thân JSON; `GET /sim/state` xem đơn, số phòng, đơn đã báo nhận và 200 lần gọi gần nhất.

| Lệnh | Thân | Việc |
|---|---|---|
| `order` | `{ "id": "A1", "checkIn": "2027-01-05", "checkOut": "2027-01-07", "rooms": [{ "roomId": "SIM-STD", "quantity": 1, "rate": 900000, "adults": 2 }], "guest": "Nguyễn Văn A", "source": "Agoda" }` | Khách đặt mới. Tuỳ chọn: `currency`, `deposit`, `taxFee`, `discount`, `payAtHotel`, `extras`, `note`, `phone`, `email`, `country`, `otaRef`, `notificationType` |
| `modify` | `{ "id": "A1", …ô cần đổi }` | Khách sửa đơn |
| `cancel` | `{ "id": "A1" }` | Khách huỷ đơn |
| `stock` | `{ "roomId": "SIM-STD", "from": "…", "to": "…", "quantity": 5 }` | Đặt sẵn số phòng; `quantity: null` là xoá, tức ngày chưa có số |
| `fault` | `{ "kind": 503, "path": "getBookings", "count": 2 }` | Lỗi giả cho các lần gọi kế tiếp; `kind`: mã HTTP, `timeout`, `broken` (thân hỏng), `result-false` (kèm `message`) |
| `expire-tokens` | `{}` | Huỷ mọi mã thông báo, để thử xin lại |
| `rooms` | `{ "rooms": [{ "RoomId": "…", "RoomCode": "…", "Name": "…" }] }` | Thay danh sách loại phòng |
| `webhook` | `{ "url": "<địa chỉ webhook ở màn Cấu hình>" }` | Gọi webhook về PMS trên chính máy này |
| `reset` | `{}` | Xoá sạch |

Thiếu giá một đêm: thêm `"missingNights": ["2027-01-06"]` vào dòng phòng.

## Khác Hotel Link thật

Bản này dựng theo mã nguồn phần mềm cũ, không phải tài liệu chính thức. `getBookings` luôn trả mọi đơn trong khoảng, kể cả đơn đã báo nhận. Khoá sai được trả là `result: false`; hệ thống thật có thể trả 401.
