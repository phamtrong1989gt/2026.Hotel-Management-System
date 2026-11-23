---
part_of: MOD-16
file: 04_F01_cau-hinh-ket-noi-kenh.md
kind: function
function: M16-F01
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F01.md]
---
## 4. Đặc tả chức năng

### M16-F01 Cấu hình kết nối kênh

#### Mục đích
Một màn hình cho quản trị viên nhập khoá xác thực của Hotel Link, kiểm tra kết nối, đặt các tham số vận hành của kết nối và đưa kết nối từ chế độ thử sang chạy thật. Đây là màn vào của module; cờ bật hoặc tắt kết nối đặt ở MOD-02, không đặt ở đây.

#### Tác nhân và tiền điều kiện
Quản trị viên (Quản lý khách sạn chỉ xem). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core, khách sạn thuộc tập khách sạn được gán (INV-05) và CF-33 đang bật; CF-33 tắt thì màn hình và mọi nút bị ẩn (BR-M16-002). Chức năng không ghi dữ liệu của module khác.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M16-F01-VIEW | Màn Kết nối kênh bán | Xem trạng thái kết nối, cấu hình, các điều kiện chạy thật còn thiếu và thời điểm các lần chạy gần nhất (BR-M16-036), kèm bảng khả năng của nhà cung cấp (BR-M16-146) | Hiện khi CF-33 bật |
| M16-F01-EDIT | Nút Lưu | Lưu cấu hình thường, không gồm khoá xác thực, cách kéo và cách áp: nhóm nguồn khách tra giá, đối tác, nguồn đặt phòng và hình thức thanh toán mặc định, đóng bán khi thiếu giá, tham số job, cửa sổ đồng bộ, hạn lưu (BR-M16-028, BR-M16-030) | Khoá khi chưa đổi giá trị nào hoặc có giá trị ngoài khoảng cho phép |
| M16-F01-SET_MODES | Nút Đổi cách kéo và cách áp | Chọn cách kéo đơn (Tự động hoặc Chỉ thủ công) và cách áp đơn (Tự động hoặc Duyệt tay) kèm lý do (BR-M16-118) | Hiện khi CF-33 bật |
| M16-F01-SET_CREDENTIAL | Nút Nhập hoặc đổi khoá xác thực | Mở hộp thoại nhập Property ID và Authentication Key kèm lý do; hộp thoại mở sẵn hai giá trị đang lưu (BR-M16-026, BR-M16-008, BR-M16-158) | Hiện khi CF-33 bật; đổi Property ID bị chặn khi còn ánh xạ loại phòng hoạt động |
| M16-F01-CLEAR_CREDENTIAL | Nút Xoá khoá xác thực | Xoá khoá và Property ID, đưa kết nối về chưa cấu hình (BR-M16-032) | Hiện khi `IsPaused` true; khoá khi còn dòng đang đẩy hoặc đơn đang áp |
| M16-F01-TEST_CONNECTION | Nút Kiểm tra kết nối | Gọi bộ chuyển đổi kiểm tra khoá có hợp lệ không và ghi kết quả (BR-M16-027); với Hotel Link làm bằng lấy token mới (BR-M16-146) | Khoá khi chưa nhập khoá xác thực; tối đa một lần mỗi 10 giây |
| M16-F01-PAUSE | Nút Tạm dừng | Dừng mọi job của khách sạn, kèm lý do (BR-M16-031) | Hiện khi `IsPaused` false |
| M16-F01-RESUME | Nút Tiếp tục | Cho job chạy lại (BR-M16-031) | Hiện khi `IsPaused` true; khoá khi `LastAuthResult` chưa hợp lệ |
| M16-F01-GO_LIVE | Nút Chuyển sang chạy thật | Đưa kết nối sang chế độ Chạy thật (BR-M16-033, BR-M16-034) | Hiện khi chế độ là Thử; khoá tới khi mọi điều kiện đạt |
| M16-F01-BACK_TO_TEST | Nút Quay về chế độ thử | Đưa kết nối về chế độ Thử (BR-M16-035) | Hiện khi chế độ là Chạy thật |
| - | Nút Đóng | Đóng hộp thoại, không ghi gì | Luôn hiện |

#### Trường dữ liệu

Cột của `ChannelConnection`, `ChannelConnectionState`, `ChannelCredential` và điều khiển của màn hình.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Nhà cung cấp (`ProviderCode`) | nvarchar | có | chỉ đọc; giá trị `HOTELLINK` | `HOTELLINK` | BR-M16-025; EP-21 |
| Cờ bật kết nối (CF-33) | bit | có | chỉ đọc ở màn này, đổi ở MOD-02 | tắt | BR-M16-002 |
| Property ID (`ProviderAccountId`, ở `ChannelCredential`) | nvarchar | có khi chạy | 1 đến 50 ký tự; lưu nguyên văn, hiện đầy đủ sau khi lưu | trống | BR-M16-026; BR-M16-129; BR-M16-158 |
| Authentication Key (`AuthKey`, ở `ChannelCredential`) | nvarchar | có khi chạy | 1 đến 200 ký tự; lưu nguyên văn, hiện đầy đủ sau khi lưu; ô trống bị từ chối (BR-M16-159) | trống | BR-M16-008; BR-M16-129; BR-M16-158; BR-M16-159 |
| Phiên bản khoá (`KeyVersion`) | int | không | chỉ đọc; tăng 1 mỗi lần nhập, đổi hoặc xoá khoá | 0 | BR-M16-129 |
| Lý do khi nhập hoặc xoá khoá | nvarchar | có | 1 đến 200 ký tự | trống | BR-M16-024 |
| Chế độ kết nối (`ConnectionMode`) | tinyint | có | chỉ đọc; 0 Thử, 1 Chạy thật | 0 | BR-M16-014; CF-36 |
| Tạm dừng (`IsPaused`) và lý do (`PauseReason`), ở `ChannelConnectionState` | bit; nvarchar | có | lý do 1 đến 200 ký tự khi tạm dừng | false | BR-M16-031; BR-M16-128 |
| Kết quả kiểm tra xác thực (`LastAuthResult`) và thời điểm (`LastAuthCheckAt`), ở `ChannelConnectionState` | tinyint; datetime | có | chỉ đọc; 0 chưa kiểm tra, 1 hợp lệ, 2 sai xác thực | 0 | BR-M16-027; BR-M16-128 |
| Mốc đồng bộ đầy đủ (`BaselineAt`), lần đẩy gần nhất (`LastPushAt`) và lần kéo gần nhất (`LastPullAt`), ở `ChannelConnectionState` | datetime | không | chỉ đọc | trống | BR-M16-036; BR-M16-128 |
| Nhóm nguồn khách tra giá (`PriceGroupId`) | int | có khi chạy | tham chiếu VW-09 kèm `HotelId` của khách sạn, đang Sử dụng, cùng khách sạn (INV-37) | trống | BR-M16-030; CF-38 |
| Đối tác mặc định (`DefaultPartnerId`) | int | có khi chạy thật | tham chiếu VW-09 kèm `HotelId` của khách sạn, đang Sử dụng, cùng khách sạn (INV-37) | trống | BR-M16-030; CF-38 |
| Nguồn đặt phòng mặc định (`DefaultBookingStatusId`) | int | có khi chạy thật | tham chiếu VW-10, đang Sử dụng | trống | BR-M16-030; CF-38 |
| Hình thức thanh toán mặc định (`DefaultPaymentId`) | int | có khi chạy thật | tham chiếu VW-10, đang Sử dụng | trống | BR-M16-030; CF-38 |
| Cách kéo đơn (`PullMode`) | tinyint | có | 0 Tự động, 1 Chỉ thủ công; đổi bằng M16-F01-SET_MODES | 0 | BR-M16-118; CF-39 |
| Cách áp đơn (`ApplyMode`) | tinyint | có | 0 Tự động, 1 Duyệt tay; đổi bằng M16-F01-SET_MODES | 0 | BR-M16-118; CF-40 |
| Lý do khi đổi cách kéo hoặc cách áp | nvarchar | có | 1 đến 200 ký tự | trống | BR-M16-118; BR-M16-024 |
| Hạn chờ xử lý của kiểm Đóng ngày (`ManualHandlingWarnHours`) | int | có | 1 đến 168 giờ | 12 | BR-M16-127; CF-41 |
| Đóng bán khi thiếu giá (`CloseWhenNoPrice`) | bit | có | bật hoặc tắt | bật | BR-M16-016; CF-38 |
| Chu kỳ đẩy (`PushIntervalMinutes`) và chu kỳ kéo (`PullIntervalMinutes`) | int | có | mỗi giá trị 1 đến 60 phút | 5 và 5 | BR-M16-028; CF-34 |
| Số lần thử lại (`MaxAttempts`) và giãn cách (`RetryBackoffMinutes`) | int | có | 1 đến 10 lần; 1 đến 120 phút | 5 và 5 | BR-M16-012; CF-34 |
| Thời hạn mỗi lần gọi kênh (`ProviderTimeoutSeconds`) | int | có | 5 đến 120 giây | 30 | BR-M16-010; CF-34 |
| Số ngày tối đa mỗi lần gọi kênh (`MaxDaysPerCall`) | int | có | 1 đến 31; không lớn hơn số ngày tối đa mà bộ chuyển đổi khai (nếu khai) | 10 | BR-M16-141; BR-M16-146 |
| Chu kỳ đối soát (`ReconcileIntervalHours`) | int | có | 0 đến 168 giờ, 0 là tắt | 6 | BR-M16-071; CF-34 |
| Số lần áp đơn (`ApplyMaxAttempts`) | int | có | 1 đến 10 lần | 3 | BR-M16-100; CF-34 |
| Nhắc Cần xử lý (`NeedActionWarnMinutes`) | int | có | 0 đến 1440 phút, 0 là không nhắc | 60 | BR-M16-103; CF-34 |
| Cảnh báo đồng bộ lỗi kéo dài (`PushStaleAlertMinutes`) | int | có | 5 đến 1440 phút | 30 | BR-M16-072; CF-34 |
| Cửa sổ đồng bộ (`SyncWindowDays`) | int | có | 30 đến 720 ngày | 365 | BR-M16-015; CF-35 |
| Hạn lưu dữ liệu cá nhân của đơn kênh (`InboxPersonalDataDays`) | int | có | 1 đến 3650 ngày | 30 | BR-M16-095; CF-37 |
| Hạn lưu nhật ký đồng bộ (`SyncLogDays`) | int | có | 30 đến 3650 ngày | 180 | BR-M16-117; CF-37 |
| Ghi chú xác nhận hai bên (khi chuyển chạy thật) | nvarchar | có | 10 đến 200 ký tự | trống | BR-M16-033 |
| Lý do khi chuyển chế độ | nvarchar | có | 1 đến 200 ký tự | trống | BR-M16-033; BR-M16-035 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M16-001, BR-M16-002, BR-M16-003, BR-M16-004, BR-M16-005, BR-M16-006, BR-M16-007, BR-M16-008, BR-M16-009, BR-M16-010, BR-M16-011, BR-M16-012, BR-M16-013, BR-M16-014, BR-M16-015, BR-M16-016, BR-M16-017, BR-M16-018, BR-M16-019, BR-M16-020, BR-M16-021, BR-M16-022, BR-M16-023, BR-M16-024, BR-M16-137, BR-M16-138, BR-M16-139, BR-M16-140, BR-M16-141, BR-M16-142, BR-M16-143, BR-M16-144, BR-M16-145.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M16-025 | PHẢI | Mỗi khách sạn có đúng một dòng `ChannelConnection` (duy nhất theo `HotelId`) và một dòng `ChannelConnectionState` (BR-M16-128), tạo tự động trong cùng một giao dịch ở lần đầu mở màn hình khi CF-33 bật: `ChannelConnection` với `ProviderCode` `HOTELLINK` (chỉ đọc ở bản đầu, EP-21), chế độ Thử, kèm tham số theo mặc định của CF-34, CF-35, CF-37, CF-38, CF-39, CF-40, CF-41; `ChannelConnectionState` với `IsPaused` false và `LastAuthResult` 0. Dòng `ChannelCredential` (BR-M16-129) chỉ tạo ở lần đầu nhập khoá. Tắt CF-33 không xoá các dòng này. | CF-33; EP-21; CR-07 |
| BR-M16-026 | PHẢI | Nhập Property ID (1 đến 50 ký tự) và Authentication Key (1 đến 200 ký tự) bằng hành động `M16-F01-SET_CREDENTIAL`, lý do bắt buộc. Đổi riêng Authentication Key được phép bất cứ lúc nào. Đổi Property ID bị chặn khi còn ánh xạ loại phòng hoạt động hoặc còn dòng `ChannelAriState`: phải xoá khoá xác thực (BR-M16-032) trước vì mã của kênh thuộc về khách sạn cũ. Hai ô đều bắt buộc, ô trống bị từ chối (BR-M16-159). Sau khi lưu, `LastAuthResult` về 0 và phải kiểm tra lại kết nối. | D51 điểm 6; D90 |
| BR-M16-027 | PHẢI | `M16-F01-TEST_CONNECTION` gọi thao tác kiểm tra kết nối của bộ chuyển đổi (không làm đổi dữ liệu ở kênh). `LastAuthResult` thành 1 khi hợp lệ và 2 khi kênh trả `XAC_THUC`; lỗi `TAM_THOI` chỉ báo thông điệp và giữ `LastAuthResult` cũ. Ghi `LastAuthCheckAt` và một dòng nhật ký đồng bộ. Tối đa một lần mỗi 10 giây cho mỗi khách sạn. Không phải hành động nhạy cảm. | BR-M16-010; BR-M16-011 |
| BR-M16-028 | PHẢI | `M16-F01-EDIT` sửa cấu hình thường: nhóm nguồn khách tra giá, đối tác, nguồn đặt phòng và hình thức thanh toán mặc định, `CloseWhenNoPrice`, tham số job (CF-34), `MaxDaysPerCall` (BR-M16-141), `SyncWindowDays` (CF-35), hạn lưu (CF-37) và hạn chờ xử lý của kiểm Đóng ngày (CF-41); cách kéo và cách áp đổi bằng hành động riêng M16-F01-SET_MODES (BR-M16-118). Giá trị ngoài khoảng ở mục 11 của hợp đồng bị từ chối kèm nêu khoảng; ghi theo so sánh-rồi-ghi với `UpdatedDate`. Thu hẹp `SyncWindowDays` không xoá giá trị đã đẩy ở kênh; mở rộng thì ngày mới vào cửa sổ được đẩy ở lượt job kế (BR-M16-015). | CF-34; CF-35; CF-37; CF-38; BR-M16-006 |
| BR-M16-029 | PHẢI | Khi kiểm tra kết nối trả sai xác thực (`LastAuthResult` 2): lấy danh sách mã, đẩy, kéo và áp bị chặn cho tới khi kiểm tra lại cho kết quả hợp lệ; màn hình hiện "Sai thông tin xác thực, kiểm tra Property ID và Authentication Key hoặc liên hệ đối tác địa phương của Hotel Link". Việc kích hoạt khách sạn ở phía kênh do đối tác địa phương và Global Support của Hotel Link làm, ngoài phần mềm (HL-4). | D51; HL-4 |
| BR-M16-030 | PHẢI | Nhóm nguồn khách tra giá và đối tác chọn từ VW-09, nguồn đặt phòng và hình thức thanh toán chọn từ VW-10; chỉ nhận bản ghi đang Sử dụng và cùng khách sạn (INV-16); riêng nhóm nguồn khách và đối tác đọc VW-09 kèm `HotelId` của kết nối và PHẢI cùng `HotelId` với kết nối (INV-37, D75), máy chủ từ chối lưu mã của khách sạn khác, kể cả khi gọi thẳng API. Bản ghi sau đó Ngừng sử dụng thì đơn kênh kế tiếp vào Cần xử lý với mã `THIEU_CAU_HINH` (BR-M16-096). Đổi nhóm nguồn khách tra giá khi `BaselineAt` đã có thì ghi dòng thay đổi loại Giá cho mọi loại phòng đã ánh xạ, cả cửa sổ, trong cùng giao dịch lưu; nhóm nguồn khách tra giá chỉ quyết định giá đẩy lên kênh; giá phòng của đơn kênh luôn lấy theo giá của kênh và không có ô chọn nguồn giá (D57, BR-M16-133). | CF-38; VW-09; VW-10; INV-16; INV-37 |
| BR-M16-031 | PHẢI | `M16-F01-PAUSE` đặt `IsPaused` true, lý do bắt buộc 1 đến 200 ký tự; khi tạm dừng mọi job (đẩy, kéo, áp, đối soát) bỏ lượt nhưng sự kiện vẫn được nhận và ghi dòng thay đổi để kênh được bù khi tiếp tục. `M16-F01-RESUME` đặt `IsPaused` false, chỉ khi `LastAuthResult` là hợp lệ; lượt job đẩy đầu tiên sau khi tiếp tục tính lại cả cửa sổ (đối soát). Màn hình nhắc rằng trong lúc tạm dừng kênh vẫn bán theo số cũ (GAP-48). | GAP-48; XF-34 bước 7 |
| BR-M16-032 | PHẢI | `M16-F01-CLEAR_CREDENTIAL` chỉ khi `IsPaused` true và không có dòng `ChannelChange` InProgress hay thông điệp Applying; lý do bắt buộc. Xoá khoá và Property ID (đặt `ProviderAccountId` và `AuthKey` của `ChannelCredential` trống, `KeyVersion` tăng 1, BR-M16-129), đặt `LastAuthResult` 0, chế độ Thử, xoá `BaselineAt`, `PullCursor` và mọi dòng `ChannelAriState`; giữ ánh xạ, quy tắc đóng bán, hộp thư đến và nhật ký. Đây là cách duy nhất để xoá khoá (BR-M16-159). Hành động nhạy cảm (mục 12). | D90; mục 12 hợp đồng |
| BR-M16-033 | PHẢI | `M16-F01-GO_LIVE` chỉ khi đồng thời: (a) CF-33 bật và chế độ đang là Thử; (b) `LastAuthResult` hợp lệ và `LastAuthCheckAt` trong 24 giờ gần nhất; (c) có ít nhất một ánh xạ loại phòng hoạt động và mọi ánh xạ hoạt động có mã còn ở kênh; (d) đã chọn đủ nhóm nguồn khách tra giá, đối tác, nguồn đặt phòng và hình thức thanh toán mặc định; (e) nhật ký có ít nhất một lần Đồng bộ đầy đủ ở chế độ thử với kết quả thành công; (f) người dùng nhập ghi chú xác nhận hai bên đã đối chiếu dữ liệu thử (10 đến 200 ký tự) và lý do (1 đến 200 ký tự); (g) khách sạn đã gán dịch vụ `ROOM_DAY` đang Sử dụng (`HotelServiceBinding` ở MOD-02) vì cấu hình dịch vụ này (`TaxRate`, `ServiceCharge`, `IsNET`) quyết định cách tách thuế phí của đơn kênh khi ghi tiền phòng và cách tính giá đã gồm thuế phí đẩy lên kênh (BR-M16-016, D60, D61); màn hình hiện ba giá trị đó và một ví dụ (giá 1,000,000 trên bảng giá thành số đẩy lên kênh) để quản trị viên đối chiếu, không chặn theo giá trị cụ thể vì thuế hoặc phí bằng 0 là hợp lệ (D64). Điều kiện chưa đạt hiện thành danh sách kèm nút khoá. Chưa có đơn thử nào ở TestOnly được kiểm hợp lệ chỉ là cảnh báo, không chặn [CẦN XÁC NHẬN: OQ-M16-009]. | XF-37 bước 5; CF-36; HL-4 |
| BR-M16-034 | PHẢI | Khi chuyển sang Chạy thật, trong một giao dịch: đặt chế độ Chạy thật ở `ChannelConnection`; xoá `BaselineAt`, `PullCursor` ở `ChannelConnectionState` và mọi dòng `ChannelAriState` (giá trị đã đẩy ở chế độ thử không phản ánh kênh thật); dòng `ChannelChange` chưa xong chuyển Skipped; đơn TestOnly giữ làm lịch sử và không áp. Màn hình hiện việc kế tiếp theo thứ tự: Kéo ngay (M16-F06), xử lý hết Cần xử lý (M16-F07), rồi Đồng bộ đầy đủ (M16-F05). Từ lúc này job kéo và job áp chạy, job đẩy chờ `BaselineAt` (BR-M16-002). Hành động nhạy cảm. | XF-37 bước 5; mục 12 hợp đồng |
| BR-M16-035 | PHẢI | `M16-F01-BACK_TO_TEST` đặt chế độ Thử, lý do bắt buộc, xoá `BaselineAt`; từ lúc này đơn kéo về chỉ ghi TestOnly và không áp. Dữ liệu đã đẩy lên kênh và đơn đã áp KHÔNG bị thu hồi; hộp thoại xác nhận nêu rõ điều đó. Hành động nhạy cảm. | CF-36; mục 12 hợp đồng |
| BR-M16-036 | PHẢI | Màn hình luôn hiện: cờ CF-33 chỉ đọc kèm chỗ đổi ở MOD-02, chế độ, trạng thái tạm dừng và lý do, kết quả và thời điểm kiểm tra xác thực, `BaselineAt`, `LastPushAt`, `LastPullAt`, số ánh xạ hoạt động, danh sách điều kiện chạy thật chưa đạt (BR-M16-033) và liên kết tới M16-F02, M16-F05, M16-F08. Mốc, kết quả kiểm tra xác thực và trạng thái tạm dừng đọc từ `ChannelConnectionState`; khoá xác thực hiện đầy đủ Property ID, Authentication Key và `KeyVersion` (BR-M16-158). Màn hình không có thao tác ghi dữ liệu của module khác. | BR-M16-004 |
| BR-M16-118 | PHẢI | `M16-F01-SET_MODES` đổi cách kéo (`PullMode`: Tự động hoặc Chỉ thủ công, CF-39) và cách áp (`ApplyMode`: Tự động hoặc Duyệt tay, CF-40) của khách sạn; mặc định Tự động cho cả hai; lý do bắt buộc 1 đến 200 ký tự; so sánh-rồi-ghi theo `UpdatedDate`; hành động nhạy cảm (mục 12). Chỉ thủ công: job kéo không chạy, Kéo ngay vẫn dùng được (BR-M16-091) và màn hình hiện số giờ kể từ `LastPullAt`. Đổi cách áp không đổi thông điệp đã có (BR-M16-121). Hai cấu hình không ảnh hưởng chế độ Thử (BR-M16-014). | CF-39; CF-40; D53; mục 12 hợp đồng |
| BR-M16-128 | PHẢI | Dữ liệu của kết nối tách theo người ghi. `ChannelConnection` (cấu hình) chỉ do người dùng ghi bằng `M16-F01-EDIT`, `M16-F01-SET_MODES`, `M16-F01-GO_LIVE`, `M16-F01-BACK_TO_TEST` và `M16-F01-CLEAR_CREDENTIAL`; job nền, `M16-F01-TEST_CONNECTION`, `M16-F01-PAUSE` và `M16-F01-RESUME` KHÔNG ghi bảng này, nên `UpdatedDate` của nó chỉ đổi khi người dùng lưu và lệnh Lưu của quản trị viên chỉ gặp `ERR-STATE` khi có người dùng khác đã lưu trước. `ChannelConnectionState` (mỗi khách sạn một dòng, tạo cùng `ChannelConnection` ở BR-M16-025) giữ `IsPaused`, `PauseReason`, `LastAuthResult`, `LastAuthCheckAt`, `PullCursor`, `BaselineAt`, `LastPushAt`, `LastPullAt`, `LastReconcileAt`, `LastStaleAlertAt` và `UpdatedAt`; job nền, kiểm tra kết nối, Tạm dừng, Tiếp tục, Chuyển sang chạy thật, Quay về chế độ thử, Xoá khoá xác thực và đồng bộ thủ công ghi bảng này, còn `M16-F01-EDIT` và `M16-F01-SET_MODES` KHÔNG ghi. `M16-F01-PAUSE` và `M16-F01-RESUME` so sánh-rồi-ghi theo giá trị `IsPaused` đã thấy (BR-M16-006). Tên cột trạng thái không đổi, chỉ nơi lưu đổi. | D55; BR-M16-006; BR-M16-025 |
| BR-M16-129 | PHẢI | Khoá xác thực lưu ở bảng riêng `ChannelCredential` (mỗi khách sạn một dòng): `ProviderAccountId`, `AuthKey` (nguyên văn, không mã hoá, D90), `KeyVersion`, `RotatedAt`, `RotatedBy`. `M16-F01-SET_CREDENTIAL` ghi `ProviderAccountId` và `AuthKey`, tăng `KeyVersion` 1 và ghi `RotatedAt`, `RotatedBy`; `M16-F01-CLEAR_CREDENTIAL` đặt `ProviderAccountId` và `AuthKey` trống, tăng `KeyVersion` 1 và ghi `RotatedAt`, `RotatedBy`. Bộ chuyển đổi đọc `AuthKey` để gọi kênh; màn hình M16-F01 đọc `ProviderAccountId`, `AuthKey` và `KeyVersion` để hiện đầy đủ (BR-M16-158). Nhật ký của core ghi mã hành động, người thực hiện, lý do, giá trị trước và sau của `ProviderAccountId` và `AuthKey` cùng `KeyVersion` mới như mọi cột (BR-M16-007). | D90; BR-M16-008; D55 |
| BR-M16-146 | PHẢI | `M16-F01-VIEW` hiện thêm bảng Khả năng của nhà cung cấp, chỉ đọc, lấy từ bảng khả năng của bộ chuyển đổi (BR-M16-138): mỗi dòng nêu tên khả năng, giá trị Có hoặc Không (hoặc số cho hai khả năng số) và với dòng Không nêu tính năng bị tắt cùng lý do; dòng chế độ Thử nêu "chạy khô" khi môi trường thử riêng là Không (BR-M16-140). `MaxDaysPerCall` (số ngày tối đa mỗi lần gọi kênh, từ 1 đến 31, mặc định 10) sửa bằng `M16-F01-EDIT`; giá trị lớn hơn số ngày tối đa mà bộ chuyển đổi khai (nếu khai) bị từ chối kèm nêu số đó; đổi giá trị này chỉ ảnh hưởng các lần gọi sau và không đổi dữ liệu đã đẩy. `M16-F01-TEST_CONNECTION` với Hotel Link thực hiện bằng lấy token mới (bỏ bộ đệm), không làm đổi dữ liệu ở kênh (BR-M16-143). | D82; DC-21; BR-M16-141 |
| BR-M16-158 | PHẢI | Property ID và Authentication Key lưu nguyên văn ở `ChannelCredential` (không mã hoá, không cột dẫn xuất) và hiện đầy đủ ở màn M16-F01 cho người core cho vào màn đó: ở khối Khoá xác thực của màn hình (cùng `KeyVersion`, `RotatedAt`, `RotatedBy`) và trong hộp thoại `M16-F01-SET_CREDENTIAL`, hộp thoại mở sẵn hai giá trị đang lưu như một ô nhập thường để sửa. Không có nút Hiện hay Ẩn riêng, không có hành động xem khoá và không có mã hành động nhạy cảm chỉ để xem; việc ai mở được màn do core phân quyền (D7, D12). | D90; BR-M16-008; BR-M16-129 |
| BR-M16-159 | PHẢI | `M16-F01-SET_CREDENTIAL` đòi cả hai ô khác trống: Property ID 1 đến 50 ký tự và Authentication Key 1 đến 200 ký tự, ô chỉ gồm khoảng trắng coi là trống. Ô trống bị từ chối với thông điệp "Property ID không được để trống" hoặc "Authentication Key không được để trống; muốn xoá khoá hãy dùng Xoá khoá xác thực" và không ghi gì (không xoá ngầm, `KeyVersion` không tăng, không có dòng nhật ký của core). Xoá khoá chỉ bằng `M16-F01-CLEAR_CREDENTIAL` có điều kiện chặn của BR-M16-032 [CẦN XÁC NHẬN: OQ-M16-056]. | D90; BR-M16-026; BR-M16-032 |

#### Luồng
Áp dụng LF-M16-01. Hành động nhập khoá, kiểm tra kết nối, tạm dừng, chuyển chế độ đều là lệnh một bước theo BR-M16-005 và BR-M16-006; không có bước khác biệt.

#### Hậu điều kiện
Cấu hình của khách sạn đã lưu và có nhật ký của core (giá trị trước và sau, kể cả khoá). Khi chuyển Chạy thật: `ConnectionMode` là Chạy thật, `BaselineAt` và `PullCursor` trống, `ChannelAriState` trống, job đẩy chưa tự chạy cho tới khi đồng bộ đầy đủ xong. Không có dữ liệu của module khác thay đổi.

#### Nghiệm thu
AC-M16-001, AC-M16-002, AC-M16-003, AC-M16-005, AC-M16-006, AC-M16-007, AC-M16-008, AC-M16-009, AC-M16-011, AC-M16-012, AC-M16-021, AC-M16-022, AC-M16-023, AC-M16-024, AC-M16-025, AC-M16-026, AC-M16-027, AC-M16-028, AC-M16-029, AC-M16-030, AC-M16-031, AC-M16-032, AC-M16-109, AC-M16-124, AC-M16-125, AC-M16-131, AC-M16-137, AC-M16-139, AC-M16-142, AC-M16-144, AC-M16-145, AC-M16-147, AC-M16-150, AC-M16-163, AC-M16-164.

#### Nguồn
`HOTELLINK_tai-lieu-cong-khai.md` (cấp quyền qua đối tác địa phương và Global Support, Property ID và Authentication Key, giai đoạn chạy giao dịch thử); D50, D51 (người dùng xác nhận 2026-11-18); hợp đồng bản 0.4.15: XF-37, CF-33, CF-34, CF-35, CF-36, CF-37, CF-38, CF-39, CF-40, CF-41, INV-31; D53; D90 (khoá xác thực lưu nguyên văn và hiện đầy đủ, bỏ INV-33); D55 (tách mốc, trạng thái chạy và khoá xác thực khỏi cấu hình); D57 (đơn kênh luôn lấy giá của kênh, bỏ ô nguồn giá). D82 (bảng khả năng, token đệm, số ngày mỗi lần gọi) và hợp đồng bản 0.4.36: DC-21, EP-21. Nguồn cũ không có màn hình này: toàn bộ là thiết kế mới của người viết.

