---
part_of: MOD-16
file: 06_tich-hop.md
kind: integration
read_first: 00_index.md
---
## 6. Tích hợp

| Module khác | Chiều | Dữ liệu | Quy tắc liên quan |
|---|---|---|---|
| MOD-01 | MOD-16 đọc | VW-10: nguồn đặt phòng (`BookingStatus`) và hình thức thanh toán (`Payment`), chỉ bản ghi đang Sử dụng, để chọn mặc định của đơn kênh và ánh xạ nguồn; cùng `Nationality.Currency` và `Nationality.Exchange` để quy đổi giá ngoại tệ của đơn kênh sang VND | BR-M16-030, BR-M16-045, BR-M16-096, BR-M16-135, BR-M16-136 |
| MOD-02 | MOD-16 đọc và nhận | Đọc VW-07: loại phòng, phòng, khoá phòng, tham số CF-10, cờ CF-33 (`Hotel.ChannelSyncEnabled`) và `Hotel.ChannelSyncChangedAt`, dịch vụ `ROOM_DAY` đã gán (`HotelServiceBinding`) cùng `TaxRate`, `ServiceCharge`, `IsNET` của `Service` để tính giá đẩy đã gồm thuế phí (BR-M16-016). Nhận không đồng bộ EV-21 (khoá phòng đặt, đóng hoặc gia hạn) và EV-31 (phòng hoặc loại phòng đổi, kể cả xoá thật phòng đang Sử dụng với loại `XOA_PHONG`, do MOD-02 phát). Cờ CF-33 đổi ở màn tham số vận hành của MOD-02, không đổi ở MOD-16 | BR-M16-002, BR-M16-044, BR-M16-061, BR-M16-062, BR-M16-096 |
| MOD-03 | MOD-16 đọc | VW-09 kèm `HotelId` của kết nối kênh, chỉ trả hồ sơ của khách sạn đó (D75): nhóm nguồn khách dùng tra giá, đối tác mặc định và đối tác của ánh xạ nguồn; MOD-16 không đọc VW-18, không tạo hay sửa hồ sơ khách và không gọi CMD-04 (tạo hoặc tìm khách do MOD-06 làm khi áp đơn bằng CMD-08) | BR-M16-021, BR-M16-030, BR-M16-045, BR-M16-096 |
| MOD-04 | MOD-16 đọc và nhận | VW-08 dạng khoảng ngày (`RentalType` ngày, `RatePlanId` trống) kèm `IsNET` của từng ô để tra giá cả cửa sổ; nhận không đồng bộ EV-22 chỉ với `PriceSet` Day | BR-M16-016, BR-M16-040, BR-M16-062 |
| MOD-06 | MOD-06 phát; MOD-16 nhận, đọc và gọi lệnh | Nhận không đồng bộ EV-01, EV-04, EV-08, EV-09, EV-20, EV-27, EV-28. Đọc VW-02 (khả dụng phòng dạng theo khách sạn và khoảng ngày), VW-03 (phòng-đơn theo mã đơn hoặc mã phòng-đơn) và VW-04 (đơn lọc theo `OnlineCode`, `BookingReference`). Gọi CMD-08 để tạo, sửa, huỷ đơn từ kênh; MOD-06 không biết MOD-16 và không gọi ngược | BR-M16-004, BR-M16-059, BR-M16-061, BR-M16-097, BR-M16-098, BR-M16-099 |
| MOD-11 | MOD-11 cung cấp | VW-01: ngày hệ thống để tính cửa sổ đồng bộ và so sánh ngày nhận của đơn kênh; MOD-16 đăng ký kiểm NA-36 vào GATE-05 (EP-12, mức Cảnh báo, không bắt buộc, BR-M16-127), điểm mở OQ-M16-023 đã trả lời | BR-M16-009, BR-M16-015 |
| MOD-14 | MOD-16 phát; MOD-14 nhận EV-32 | EV-32 (đơn kênh vào danh sách Cần xử lý, mang mã lý do và với `HET_PHONG` thêm loại phòng, ngày, số phòng thiếu): MOD-14 báo quản lý qua kênh Internal khi mã lý do là `HET_PHONG` (không đồng bộ, đề xuất, [CẦN XÁC NHẬN: OQ-M16-036]); EV-33 (đồng bộ lỗi kéo dài) chưa có bên nhận (EP-04). Đề xuất MOD-14 không gửi thông báo cho đơn có `OnlineCode` khác trống vì kênh đã thông báo cho khách (OQ-M16-022) | BR-M16-072, BR-M16-102 |
| MOD-15 | MOD-15 có thể đọc về sau | VW-04 (`OnlineCode`, nguồn đặt phòng) cho báo cáo theo kênh bán; MOD-16 không công bố khung nhìn riêng ở giai đoạn này [CẦN XÁC NHẬN: OQ-M16-024] | EP-06 |
| Hotel Link (hệ thống ngoài) | MOD-16 gọi qua bộ chuyển đổi | Các thao tác nghiệp vụ ở bảng Bộ chuyển đổi dưới đây, theo bảng khả năng của Hotel Link; thời hạn mỗi lần gọi `ProviderTimeoutSeconds`; khoá xác thực lưu nguyên văn; token giữ đệm theo kết nối | BR-M16-008, BR-M16-010, BR-M16-011, BR-M16-138, BR-M16-143, BR-M16-144 |
| Nền tảng ứng dụng | MOD-16 dùng | `EventInbox` (chống lặp sự kiện theo `EventId`, CR-12); bộ lập lịch chạy job theo từng khách sạn (OQ-M16-025); hàm đếm tham chiếu (DC-12) khi MOD-02 hay MOD-06 hỏi loại phòng, đối tác còn được `Channel*` tham chiếu | BR-M16-060, BR-M16-065 |
| Core | MOD-16 dùng | Đăng nhập và mã người dùng (DC-07); mã hành động ở mục 2 để cấu hình quyền về sau; nhật ký thao tác trước và sau (gồm khoá xác thực như mọi cột, D90), không chép dữ liệu cá nhân của người đặt; tập khách sạn người dùng được gán | BR-M16-007, BR-M16-024 |

Bộ chuyển đổi (adapter) của Hotel Link: danh sách thao tác theo nghĩa nghiệp vụ mà module cần. Từ bản 0.11 đã đối chiếu với mã tích hợp Hotel Link do người dùng tự làm (`HOTELLINK_ma-nguon-nguoi-dung.md`, D82): sáu thao tác đã chạy thật. Định dạng truyền tin và tên điểm gọi vẫn do bên viết bộ chuyển đổi quyết định sau khi có tài liệu API chính thức; tài liệu kỹ thuật công khai của Hotel Link chưa đọc được bằng công cụ tự động (OQ-M16-044) và bảng mã lỗi chính thức chưa có (HL-1, OQ-M16-001).

| Thao tác của bộ chuyển đổi | Đầu vào nghiệp vụ | Đầu ra nghiệp vụ | Lớp lỗi có thể trả |
|---|---|---|---|
| Kiểm tra kết nối | Property ID, khoá xác thực, cờ thử | Hợp lệ hoặc sai xác thực; với Hotel Link làm bằng lấy token mới (BR-M16-146) | `XAC_THUC`, `TAM_THOI` |
| Lấy mã loại phòng và mã gói giá | Property ID, khoá xác thực | Danh sách (mã, tên) loại phòng; danh sách (mã, tên) gói giá chỉ khi khả năng lấy danh sách gói giá Có (BR-M16-147) | `XAC_THUC`, `TAM_THOI` |
| Đẩy một lô ô | Danh sách ô gồm mã loại phòng kênh, mã gói giá kênh (nếu có), ngày, số phòng trống; giá (trống được) chỉ khi khả năng đẩy giá Có; Stop Sell chỉ khi khả năng đẩy đóng bán và hạn chế Có (BR-M16-139); cờ thử | Kết quả từng ô hoặc của cả lô: đã nhận, bị từ chối kèm mã lỗi (Hotel Link trả theo loại phòng, OQ-M16-008) | `TAM_THOI`, `VINH_VIEN`, `XAC_THUC`, `KHONG_RO` |
| Lấy số phòng trống hiện có | Mã loại phòng kênh (trống là mọi loại phòng), khoảng ngày không quá `MaxDaysPerCall` ngày (BR-M16-141) | Số phòng trống kênh đang giữ theo loại phòng và ngày; ngày kênh không báo khác với bằng 0 (BR-M16-149) | `TAM_THOI`, `VINH_VIEN`, `XAC_THUC`, `KHONG_RO` |
| Kéo đơn | Mốc kéo (trống là lần đầu) hoặc cửa sổ ngày cùng loại bộ lọc ngày, số đơn tối đa, cờ thử | Danh sách đơn đã chuẩn hoá theo BR-M16-085 kèm loại thông báo và trạng thái của kênh, và mốc mới (BR-M16-151) | `TAM_THOI`, `XAC_THUC` |
| Xác nhận đã nhận đơn | Một mã đơn kênh cho mỗi lệnh (kèm phiên bản nếu kênh có) | Đã xác nhận (chỉ khi kênh yêu cầu, BR-M16-154) | `TAM_THOI`, `VINH_VIEN` |
| Khai bảng khả năng | Không | 13 mục khả năng và kiểu xác thực (BR-M16-138), gồm số ô tối đa một lần đẩy, số ngày tối đa mỗi lần gọi và giới hạn tần suất | Không |

Bảng khả năng của bộ chuyển đổi Hotel Link v2 theo DC-21 (D82). Cột Căn cứ: "Mã đã chạy" là điều thấy ở mã tích hợp do người dùng tự làm đã chạy thật; "Suy ra" là điều suy từ mã hoặc nhật ký; "Chưa xác nhận" là khả năng khai là Không cho tới khi Hotel Link xác nhận (HL-1, HL-2, HL-3, HL-5, HL-7, HL-8, OQ-M16-044).

| Khả năng (DC-21) | Hotel Link khai | Căn cứ | Tính năng của module phụ thuộc |
|---|---|---|---|
| Kiểu xác thực | Có: lấy token bằng thông tin xác thực kiểu Basic; các lệnh sau dùng token kiểu Bearer; mọi lệnh mang khối thông tin khách sạn trên Hotel Link gồm mã khách sạn và khoá xác thực kênh; token sống khoảng 3,600 giây | Mã đã chạy; thời hạn token suy từ nhật ký (OQ-M16-043) | M16-F01; BR-M16-143 |
| Lấy danh sách loại phòng | Có | Mã đã chạy: thao tác lấy danh sách chỉ trả loại phòng | M16-F02; BR-M16-037 |
| Lấy danh sách gói giá | Không | Chưa xác nhận: thao tác lấy danh sách không trả gói giá | M16-F02; BR-M16-147 |
| Đẩy số phòng trống | Có: giá trị tuyệt đối theo loại phòng và khoảng ngày | Mã đã chạy | M16-F04; M16-F05; BR-M16-150 |
| Lấy số phòng trống hiện có | Có: theo loại phòng và khoảng ngày; ngày kênh không báo khác với bằng 0 | Mã đã chạy | M16-F04; BR-M16-149 |
| Đẩy giá | Không | Chưa xác nhận: mã người dùng không có thao tác này | BR-M16-016; BR-M16-139 |
| Đẩy đóng bán và hạn chế | Không | Chưa xác nhận: mã người dùng không có thao tác này | M16-F03; BR-M16-139; BR-M16-148 |
| Kéo đơn | Có: một lệnh theo khoảng ngày và loại bộ lọc ngày (ngày sửa lần cuối, ngày đặt, ngày đến, ngày đi); không có con trỏ; cửa sổ mặc định lùi 3 ngày | Mã đã chạy | M16-F06; BR-M16-151 |
| Xác nhận đã nhận đơn | Có: một đơn mỗi lệnh | Mã đã chạy | M16-F06; BR-M16-154 |
| Lấy danh sách nguồn | Không | Chưa xác nhận: mỗi đơn mang nguồn nhưng không có thao tác lấy danh sách | M16-F02; BR-M16-147 |
| Lấy danh sách dịch vụ thêm | Không | Chưa xác nhận: đơn mang mã và tên dịch vụ thêm nhưng không có thao tác lấy danh sách | HL-5; BR-M16-147 |
| Môi trường thử riêng | Không | Chưa xác nhận: mã chỉ có chế độ giả lập nội bộ | M16-F01; BR-M16-140 |
| Số ngày tối đa mỗi lần gọi | Chưa rõ; mặc định 10 ngày (`MaxDaysPerCall`) | Suy ra: lấy 31 ngày bị từ chối không thông điệp, lấy 5 ngày thành công, đẩy 10 ngày một lệnh đã chạy (OQ-M16-041) | BR-M16-141 |
| Giới hạn tần suất | Chưa có số chính thức; nghỉ 3 giây giữa hai lệnh, mã 429 thì chờ 15 giây | Mã đã chạy (thực hành, không phải giới hạn chính thức, OQ-M16-007) | BR-M16-142 |

Tham gia luồng (hợp đồng luồng ở `03_luong-xuyen-module.md`):

| Mã luồng hoặc bất biến | Vai trò | Bước hoặc sự kiện | Chức năng thực hiện |
|---|---|---|---|
| XF-34 | Chủ luồng | Đẩy phòng trống, giá và Stop Sell lên kênh: bước 1 nhận sự kiện và ghi dòng thay đổi; bước 2 đến 7 job đẩy, tính lại, so sánh, gọi bộ chuyển đổi, ghi trạng thái đã đẩy, mở rộng cửa sổ, đối soát và cảnh báo | M16-F03, M16-F04, M16-F05, M16-F08 |
| XF-35 | Chủ luồng (phía kéo và áp); MOD-06 chạy CMD-08 ở bước 5 | Kéo đơn từ kênh bằng job tự gọi API (cách kéo Tự động, lượt đầu sau khởi động lại bắt kịp từ `PullCursor`) hoặc Kéo ngay; ghi hộp thư đến (cách áp Duyệt tay: NeedAction `DUYET_TAY`); chọn phiên bản; kiểm, gồm kiểm còn phòng; gọi CMD-08; ghi kết quả; bước 7 sự kiện của đơn vừa áp quay lại XF-34 | M16-F06, M16-F07 |
| TX-24 | Thực hiện | Áp một đơn kênh (XF-35 bước 3 đến 6): MOD-16 đặt Applying kèm `LeaseUntil` trong một giao dịch riêng, gọi CMD-08 (MOD-06 chạy TX-01 hoặc TX-06), rồi ghi kết quả trong giao dịch riêng của MOD-16; mỗi mã đơn kênh một tiến trình; mã xung đột của MOD-06 là `ERR-STATE`, `ERR-DAY`, `ERR-ROOM`, `ERR-LIMIT`, `ERR-DUP`, cộng `ERR-BUSY` theo mục 7 hợp đồng 0.4.43 (mọi giao dịch có khoá chia sẻ `TimeSystem`; hợp đồng 0.4.44 ghi `ERR-BUSY` ở cột Xung đột của TX-24 và ở XF-35 bước 6): MOD-16 coi `ERR-BUSY` là lỗi tạm thời, thử lại không tính lượt, không chuyển Cần xử lý (BR-M16-099, BR-M16-100, BR-M16-160) | M16-F07 |
| DC-10 | Áp dụng | Phong bì của các sự kiện MOD-16 nhận (EV-01, EV-04, EV-08, EV-09, EV-20, EV-21, EV-22, EV-27, EV-28, EV-31): thiếu mã đối tượng hoặc thời điểm phát thì không xử lý, ghi nhật ký vận hành và báo đã xử lý xong; thiếu người thực hiện hoặc ngày thì vẫn xử lý (từ bản 0.4.44, BR-M16-060) | M16-F04 |
| XF-36 | Chủ luồng | Danh sách xử lý thủ công duy nhất: đưa đơn vào Cần xử lý (kể cả `DUYET_TAY`) và phát EV-32; Duyệt, Duyệt nhiều, Từ chối, Thử áp lại, Áp dù hết phòng, Đã xử lý tay, Bỏ qua | M16-F07 |
| XF-37 | Chủ luồng (MOD-02 chủ cờ CF-33 ở bước 1 và bước 6) | Bật kết nối, nhập khoá, lấy mã và ánh xạ, chế độ thử, chuyển chạy thật, tắt và bật lại | M16-F01, M16-F02, M16-F05, M16-F06 |
| EV-01 | Nhận | Đơn được tạo (MOD-06 phát, không đồng bộ): ghi dòng thay đổi cho loại phòng và khoảng ngày của đơn; từ hợp đồng 0.4.47 EV-01 mang thêm `IsHold`: đơn tạm giữ vẫn phát EV-01 lúc tạo nên số phòng trống trên kênh giảm ngay (MOD-16 không lọc theo `IsHold`), và Xác nhận đặt phòng phát lại EV-01 một lần với `IsHold` false và `EventId` mới, bên nhận coi là sự kiện mới và đẩy lại cùng số phòng trống (kết quả không đổi) | M16-F04 |
| EV-04 | Nhận | Phòng được đổi (MOD-06 phát; MOD-16 nhận không đồng bộ): ghi dòng thay đổi cho loại phòng cũ và mới | M16-F04 |
| EV-08 | Nhận | Phòng Check-out (MOD-06 phát, không đồng bộ): ghi dòng thay đổi từ ngày hệ thống tới hết cửa sổ vì có thể rời sớm | M16-F04 |
| EV-09 | Nhận | Phòng-đơn bị huỷ hoặc NoShow (MOD-06 phát, không đồng bộ): ghi dòng thay đổi trả phòng về tồn | M16-F04 |
| EV-20 | Nhận | Đơn được sửa (MOD-06 phát, không đồng bộ): ghi dòng thay đổi cho khoảng ngày cũ và mới, kể cả đơn do CMD-08 sửa | M16-F04 |
| EV-21 | Nhận | Khoá phòng được đặt hoặc đóng (MOD-02 phát, không đồng bộ): ghi dòng thay đổi cho loại phòng của phòng bị khoá | M16-F04 |
| EV-22 | Nhận | Bảng giá đổi (MOD-04 phát, không đồng bộ): chỉ `PriceSet` Day, ghi dòng thay đổi loại Giá | M16-F04 |
| EV-27 | Nhận | Check-out được hoàn tác (MOD-06 phát, không đồng bộ): ghi dòng thay đổi từ ngày hệ thống tới hết cửa sổ | M16-F04 |
| EV-28 | Nhận | Huỷ hoặc NoShow được hoàn tác (MOD-06 phát, không đồng bộ): ghi dòng thay đổi lấy phòng khỏi tồn | M16-F04 |
| EV-31 | Nhận | Phòng hoặc loại phòng đổi (MOD-02 phát, không đồng bộ), kể cả xoá thật phòng (loại `XOA_PHONG`, xử lý như ngừng sử dụng): ghi dòng thay đổi cả cửa sổ cho loại phòng cũ và mới | M16-F04 |
| EV-32 | Phát | Đơn kênh vào danh sách Cần xử lý (mọi mã lý do, kể cả `DUYET_TAY`); MOD-14 nhận và báo quản lý khi mã lý do là `HET_PHONG` | M16-F07 |
| EV-33 | Phát | Đồng bộ lên kênh lỗi kéo dài; chưa có bên nhận ở giai đoạn này | M16-F04 |
| INV-30 | Bảo đảm cùng MOD-06 | Mỗi phiên bản đơn kênh áp đúng một lần, mỗi mã đơn kênh tối đa một đơn đặt phòng: hộp thư đến duy nhất theo bộ ba, một tiến trình mỗi mã, `RequestId` của CMD-08 xác định; chốt cuối do MOD-06 | M16-F06, M16-F07 |
| INV-31 | Bảo đảm | CF-33 tắt: không ghi dòng thay đổi, không chạy job, không gọi kênh, ẩn màn hình; bật lại thì phải đồng bộ đầy đủ trước khi job đẩy tự chạy | M16-F01, M16-F04, M16-F05, M16-F06, M16-F07, M16-F08 |
| INV-32 | Bảo đảm | `ChannelAriState` chỉ ghi sau khi kênh xác nhận; giá trị đẩy tính lại từ khung nhìn lúc đẩy, không âm | M16-F04, M16-F05, M16-F08 |
| INV-34 | Bảo đảm | Cách áp Duyệt tay: không gọi CMD-08 cho đơn mã `DUYET_TAY` cho tới khi có người Duyệt; đơn chờ duyệt chưa chiếm phòng | M16-F06, M16-F07 |
| INV-35 | Bảo đảm | Chỉ gọi CMD-08 sau khi kiểm còn phòng đạt, ở cả cách áp Tự động và lúc bấm Duyệt; không đủ phòng thì vào Cần xử lý mã `HET_PHONG`; ngoại lệ có tên là Áp dù hết phòng | M16-F07 |
| INV-01 | Bảo đảm một phần | `ChannelSyncLog` chỉ ghi thêm qua ứng dụng; xoá chỉ bằng tác vụ dọn dẹp sau hạn lưu (CF-37) | M16-F08 |
| INV-05 | Tuân thủ | `HotelId` của mọi bảng `Channel*` bất biến; chức năng chỉ xử lý khách sạn đã chọn | M16-F01, M16-F02, M16-F03, M16-F04, M16-F05, M16-F06, M16-F07, M16-F08 |
| INV-16 | Tuân thủ | Ánh xạ, quy tắc đóng bán, hộp thư đến và đơn đặt phòng liên quan cùng `HotelId` | M16-F02, M16-F03, M16-F07 |
| INV-37 | Tuân thủ | Nhóm nguồn khách tra giá và đối tác mặc định của `ChannelConnection`, đối tác của `ChannelSourceMap` trỏ tới bản ghi MOD-03 cùng `HotelId`; chọn và lưu chỉ qua VW-09 kèm `HotelId` của kết nối, máy chủ từ chối mã của khách sạn khác (BR-M16-030, BR-M16-045); trước khi gọi CMD-08 đối tác của đơn được kiểm lại, khác khách sạn thì đơn vào Cần xử lý `THIEU_CAU_HINH` (BR-M16-096) | M16-F01, M16-F02, M16-F07 |
| GAP-51 | Tuân thủ | MOD-16 không lưu số giấy tờ và số thẻ, không đọc VW-18 (BR-M16-021) | M16-F06 |
| GATE-05 | Đăng ký kiểm | NA-36 (mức Cảnh báo, mã vướng `DON_KENH_CHO_XU_LY`, không bắt buộc): đơn kênh chờ xử lý quá `ManualHandlingWarnHours` giờ | M16-F08 |
| VW-01 | Đọc | Ngày hệ thống: cửa sổ đồng bộ, ngày nhận của đơn kênh | M16-F03, M16-F04, M16-F05, M16-F07 |
| VW-02 | Đọc | Khả dụng phòng dạng theo khách sạn và khoảng ngày: `TotalRooms`, `HeldRooms` theo ngày và loại phòng; cột `FreeRooms` (hợp đồng 0.4.43) bằng số lớn hơn trong hai số 0 và `TotalRooms` trừ `HeldRooms`, nên cách tính ở DC-20 và BR-M16-016 cho cùng giá trị với `FreeRooms` trừ `ReserveRooms` | M16-F04, M16-F05, M16-F08 |
| VW-03 | Đọc | Phòng-đơn theo mã đơn hoặc mã phòng-đơn: loại phòng, ngày nhận, ngày trả | M16-F04 |
| VW-04 | Đọc | Đơn lọc theo `OnlineCode` và `BookingReference` | M16-F06, M16-F07 |
| VW-07 | Đọc | Loại phòng, phòng, khoá phòng, CF-10, cờ CF-33, `Hotel.ChannelSyncChangedAt`, dịch vụ `ROOM_DAY` đã gán với thuế suất và phí | M16-F01, M16-F02, M16-F04, M16-F07 |
| VW-08 | Đọc | Giá kèm `IsNET` dạng khoảng ngày, `RatePlanId` trống | M16-F04, M16-F05, M16-F08 |
| VW-09 | Đọc | Nhóm nguồn khách và đối tác; truy vấn kèm `HotelId` và chỉ trả bản ghi của khách sạn đó (D75) | M16-F01, M16-F02, M16-F07 |
| VW-10 | Đọc | Nguồn đặt phòng, hình thức thanh toán, tiền tệ và tỷ giá của quốc tịch | M16-F01, M16-F02, M16-F06, M16-F07 |
| CMD-08 | Gọi | Áp đơn từ kênh bán (Create, Modify, Cancel); mã kết quả có `CAN_XEP_LAI` (Modify xong, có phòng-đơn phải xếp lại phòng); Modify và Cancel chỉ khi mọi phòng-đơn còn hiệu lực đều Booked; `PriceSource` luôn là `Channel` kèm giá từng đêm của kênh (BR-M16-133); mã `ERR-BUSY` (Đóng ngày đang chạy) là lỗi tạm thời, thử lại không tính lượt (BR-M16-160) | M16-F07 |
| DC-21 | Tuân thủ | Bảng khả năng của bộ chuyển đổi kênh bán: module điều khiển giao diện, kiểm trước khi ghi và ghi nhật ký theo bảng; kết quả mọi lệnh chuẩn hoá về ba loại; token giữ đệm theo kết nối, không dùng biến toàn cục | M16-F01, M16-F02, M16-F03, M16-F04, M16-F05, M16-F06, M16-F07, M16-F08 |
| EP-21 | Dùng | Điểm mở rộng nhà cung cấp kênh bán: thêm bộ chuyển đổi cùng khuôn; đẩy giá và đẩy Stop Sell chỉ chạy khi bộ chuyển đổi khai khả năng đó (D82) | M16-F01, M16-F03, M16-F04, M16-F05 |

