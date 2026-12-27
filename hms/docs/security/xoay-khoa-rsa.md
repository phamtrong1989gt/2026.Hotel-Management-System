# Sinh và xoay khoá RSA giữa giao diện và API

Giao diện mã hoá dữ liệu nhạy cảm (mật khẩu, mã OTP…) bằng khoá công khai nhúng trong bản dựng; API giải mã bằng khoá riêng ở `Crypto__Admin__PrivateKey`. Hai khoá phải cùng một cặp, lệch cặp thì API trả lỗi 400 cho mọi yêu cầu.

Khoá có sẵn trong kho mã chỉ dùng cho máy dev. Mỗi nơi cài thật phải có cặp riêng.

## Sinh cặp khoá lần đầu

Các lệnh `openssl` và cách nạp vào giao diện nằm ở [len-may-that.md](../deploy/len-may-that.md), mục 4. Đặt thêm `Crypto__RepoDefaultKeyPolicy=Strict` để API từ chối khởi động khi còn dùng khoá của kho mã.

## Xoay khoá

Dùng khi nghi lộ khoá riêng, hoặc theo lịch của đơn vị.

1. Sinh cặp mới bằng đúng các lệnh trên.
2. Ở `.env` của API: chuyển khoá riêng đang dùng sang `Crypto__Admin__PreviousPrivateKey`, đặt khoá riêng mới vào `Crypto__Admin__PrivateKey`. Khởi động lại API. Giao diện cũ vẫn dùng được nhờ khoá cũ.
3. Nạp khoá công khai mới, dựng và đưa giao diện mới lên.
4. Khi mọi người đã tải lại giao diện mới, xoá dòng `Crypto__Admin__PreviousPrivateKey` và khởi động lại API.

Khoá riêng đã lộ thì làm bước 3 và 4 liền nhau, không giữ khoá cũ chờ người dùng.

Khoá này khác với `Crypto__PartnerKeyEncryptionKey` (mã hoá bí mật trong CSDL). Cách đổi khoá đó ở mục 6 của [len-may-that.md](../deploy/len-may-that.md).
