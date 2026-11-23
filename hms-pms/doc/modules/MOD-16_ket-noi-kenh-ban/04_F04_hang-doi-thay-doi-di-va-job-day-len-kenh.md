---
part_of: MOD-16
file: 04_F04_hang-doi-thay-doi-di-va-job-day-len-kenh.md
kind: function
function: M16-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M16-F04 Hàng đợi thay đổi đi và job đẩy lên kênh

#### Mục đích
Ghi nhận mọi thay đổi làm đổi số phòng trống, giá hoặc khoá phòng vào bảng thay đổi riêng, và chạy một job riêng gộp các thay đổi, tính lại bằng khung nhìn đọc, đẩy lên Hotel Link theo phần thay đổi, thử lại khi lỗi và chống đẩy trùng, để luồng đặt phòng không bao giờ gọi kênh. Cho nhân viên xem hàng đợi và xử lý dòng lỗi.

#### Tác nhân và tiền điều kiện
Hệ thống (nhận sự kiện, chạy job); Quản lý khách sạn (xem hàng đợi, Đẩy ngay, Thử lại, Bỏ qua). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện của các hành động tự động: CF-33 bật và kết nối sẵn sàng (BR-M16-013); nhận sự kiện chỉ cần CF-33 bật. Màn hình hàng đợi chỉ hiện khi CF-33 bật.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M16-F04-VIEW | Màn Hàng đợi đẩy; bộ lọc Trạng thái, Loại phòng, Nguồn, Từ ngày tạo, Đến ngày tạo; thẻ đếm; phân trang | Xem các dòng thay đổi đi, số lần thử, lần thử kế, mã lỗi gần nhất (BR-M16-056) | Hiện khi CF-33 bật |
| M16-F04-RUN_NOW | Nút Đẩy ngay | Chạy ngay một lượt job đẩy (BR-M16-057) | Khoá khi chưa đồng bộ đầy đủ, khi kết nối chưa sẵn sàng hoặc trong 10 giây sau lần bấm trước |
| M16-F04-RETRY | Nút Thử lại trên dòng hoặc trên các dòng chọn | Đưa dòng Failed về Pending (BR-M16-058) | Hiện khi dòng ở trạng thái Failed |
| M16-F04-SKIP | Nút Bỏ qua trên dòng hoặc trên các dòng chọn | Chuyển dòng Pending hoặc Failed sang Skipped kèm lý do (BR-M16-058) | Hiện khi dòng ở trạng thái Pending hoặc Failed |
| - | Nút Xoá bộ lọc | Đặt lại mọi bộ lọc về mặc định | Luôn hiện |

#### Trường dữ liệu

Cột của `ChannelChange` và bộ lọc của màn hình.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Loại phòng (`RoomTypeId`) | int | có | loại phòng có ánh xạ hoạt động | trống | BR-M16-063 |
| Từ ngày (`DateFrom`) và đến ngày (`DateTo`) | date | có | trong cửa sổ đồng bộ | trống | BR-M16-063; BR-M16-064 |
| Loại thay đổi (`ChangeKind`) | tinyint | có | 0 Phòng trống và Stop Sell, 1 Giá, 2 Cả hai; loại 1 chỉ ghi khi khả năng đẩy giá Có, loại 2 thành loại 0 khi khả năng đó Không | 0 | BR-M16-061; BR-M16-062; BR-M16-139 |
| Nguồn (`SourceEventCode`) | nvarchar | có | mã sự kiện `EV-nn`, hoặc `MANUAL`, `FULL`, `WINDOW`, `RECON` | trống | BR-M16-059; BR-M16-070; BR-M16-071 |
| Mã sự kiện nguồn (`SourceEventId`) | nvarchar | không | tối đa 50 ký tự; trống với dòng không sinh từ sự kiện | trống | BR-M16-060 |
| Đẩy cả ô giống (`ForceAll`) | bit | có | chỉ đặt bởi M16-F05-PUSH_ALL và M16-F05-FULL_SYNC | false | BR-M16-017 |
| Trạng thái (`Status`) | tinyint | có | 0 Pending, 1 InProgress, 2 Done, 3 Failed, 4 Skipped (SM-11) | 0 | BR-M16-065 |
| Số lần thử (`Attempts`) và lần thử kế (`NextAttemptAt`) | int; datetime | có | `Attempts` 0 đến `MaxAttempts` | 0 và bây giờ | BR-M16-012 |
| Hết hạn thuê (`LeaseUntil`) | datetime | không | chỉ có khi InProgress | trống | BR-M16-073 |
| Mã lỗi gần nhất và thông điệp (`LastErrorCode`, `LastErrorMessage`) | nvarchar | không | mã tối đa 40, thông điệp tối đa 200 ký tự đã lược dữ liệu cá nhân | trống | BR-M16-011; BR-M16-022 |
| Tạo lúc (`CreatedDate`) và xử lý lúc (`ProcessedDate`) | datetime | có | giờ UTC+7; xử lý lúc trống khi chưa xong | bây giờ | BR-M16-009 |
| Lý do bỏ qua | nvarchar | có | 1 đến 200 ký tự | trống | BR-M16-058 |
| Bộ lọc Trạng thái | danh sách chọn | không | Chưa xong (Pending, InProgress, Failed); Tất cả; từng trạng thái | Chưa xong | BR-M16-056 |
| Bốn thẻ đếm | tính ra | không | Pending; InProgress; Failed; tuổi dòng chưa xong cũ nhất tính bằng phút | tính ra | BR-M16-056 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M16-001, BR-M16-002, BR-M16-003, BR-M16-004, BR-M16-005, BR-M16-006, BR-M16-007, BR-M16-008, BR-M16-009, BR-M16-010, BR-M16-011, BR-M16-012, BR-M16-013, BR-M16-014, BR-M16-015, BR-M16-016, BR-M16-017, BR-M16-018, BR-M16-019, BR-M16-020, BR-M16-021, BR-M16-022, BR-M16-023, BR-M16-024, BR-M16-137, BR-M16-138, BR-M16-139, BR-M16-140, BR-M16-141, BR-M16-142, BR-M16-143, BR-M16-144, BR-M16-145.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M16-056 | PHẢI | Màn hình hàng đợi hiện các dòng `ChannelChange` của khách sạn, lọc mặc định Chưa xong (Pending, InProgress, Failed), lọc được theo trạng thái, loại phòng, nguồn và khoảng ngày tạo, sắp xếp mặc định theo `CreatedDate` giảm dần. Bốn thẻ đếm tính khi mở và mỗi lần tải lại, không phụ thuộc bộ lọc. Dòng chưa xong có tuổi quá `PushStaleAlertMinutes` được tô đỏ. | SM-11; CF-34 |
| BR-M16-057 | PHẢI | `M16-F04-RUN_NOW` chạy ngay một lượt job đẩy (LF-M16-03) nếu lấy được thuê hạn Push; kiểm điều kiện BR-M16-013 như lượt tự động và không chạy khi chưa có `BaselineAt` (thông điệp "Cần đồng bộ đầy đủ trước" kèm lối tới M16-F05); trả "Đang có lượt chạy khác" khi bận. Tối thiểu 10 giây giữa hai lần bấm của một khách sạn. | XF-34 bước 2 |
| BR-M16-058 | PHẢI | `M16-F04-RETRY` đưa dòng Failed về Pending với `Attempts` 0 và `NextAttemptAt` là bây giờ. `M16-F04-SKIP` đưa dòng Pending hoặc Failed sang Skipped, lý do bắt buộc 1 đến 200 ký tự; Bỏ qua không làm kênh lệch lâu dài vì đối soát định kỳ tính lại các ô lệch (BR-M16-071). Chọn nhiều dòng một lần tối đa 100; so sánh-rồi-ghi theo `Status`, dòng đã đổi trạng thái giữa chừng trả `ERR-STATE` riêng cho dòng đó. | SM-11; BR-M16-006 |
| BR-M16-059 | PHẢI | MOD-16 là bên nhận đăng ký thêm (EP-04) của EV-01, EV-04, EV-08, EV-09, EV-20, EV-21, EV-22 (chỉ khi `PriceSet` là Day), EV-27, EV-28 và EV-31, không đồng bộ. EV-02, EV-03 và EV-25 không đăng ký vì không làm đổi số phòng trống theo loại phòng: phòng-đơn Booked và Checkin cùng giữ chỗ, Check-in chỉ xảy ra đúng ngày nhận và phòng gán phải cùng loại. Thêm bên nhận không đòi bên phát đổi gì (CR-05). | EP-04; CR-05; XF-34 bước 1 |
| BR-M16-060 | PHẢI | Bộ xử lý sự kiện chạy sau commit của bên phát và khoá chống lặp theo `EventId` (`EventInbox`): sự kiện đã xử lý thì bỏ qua. CF-33 tắt thì bỏ sự kiện, không ghi gì (INV-31). `IsPaused` true vẫn ghi dòng thay đổi để bù khi tiếp tục. Lỗi của bộ xử lý không làm bên phát thất bại; sự kiện được giao lại cho tới khi xử lý xong (CR-12). Mỗi sự kiện ghi trong một giao dịch TX-22. Phong bì sự kiện thiếu mã đối tượng hoặc thời điểm phát (DC-10, hợp đồng 0.4.44) thì bộ xử lý không ghi dòng thay đổi nào, ghi một dòng lỗi vào nhật ký vận hành của nền tảng kèm `EventId` và báo đã xử lý xong để sự kiện không giao lại mãi; số phòng trống của loại phòng liên quan được bù ở lượt đối soát định kỳ (BR-M16-071) vì giá trị đẩy luôn tính lại từ khung nhìn (BR-M16-016). Phong bì thiếu người thực hiện hoặc ngày thì vẫn xử lý bình thường vì MOD-16 không dùng hai giá trị này để tính phạm vi ảnh hưởng. | CR-12; INV-31; TX-22; DC-10 |
| BR-M16-061 | PHẢI | Phạm vi ảnh hưởng của sự kiện về phòng-đơn, đọc bằng VW-03 theo mã đơn hoặc mã phòng-đơn: EV-01, EV-09 và EV-28: loại phòng và khoảng [ngày nhận, ngày trả) của từng phòng-đơn (EV-09 vẫn mang khoảng ngày của phòng-đơn bị huỷ); EV-20: loại phòng hiện tại và hợp của khoảng ngày cũ và mới trong sự kiện, riêng loại sửa `DOI_LOAI_PHONG` (sự kiện không mang loại phòng cũ) thì mọi loại phòng đã ánh xạ trong khoảng đó; EV-04: loại phòng của phòng cũ và phòng mới (đọc VW-07) từ ngày hệ thống tới ngày trả của phòng-đơn; EV-08 và EV-27: loại phòng của phòng-đơn từ ngày hệ thống tới hết cửa sổ (sự kiện không mang ngày trả trước khi rời sớm). Loại thay đổi là Phòng trống và Stop Sell. | XF-34 bước 1; EV-20 |
| BR-M16-062 | PHẢI | Phạm vi ảnh hưởng của sự kiện về cấu hình và giá: EV-21: loại phòng của phòng bị khoá (VW-07) và khoảng ngày của khoá, khoá không có ngày kết thúc thì tới hết cửa sổ, loại Phòng trống và Stop Sell; EV-31: loại phòng cũ và mới của phòng, cả cửa sổ, loại Phòng trống và Stop Sell; loại thay đổi `XOA_PHONG` (xoá thật phòng đang Sử dụng, sự kiện mang `RoomId`, `RoomTypeId` và mã phòng cũ vì bản ghi phòng không còn để đọc) xử lý như `NGUNG_SU_DUNG`: tính lại loại phòng của sự kiện từ ngày hệ thống tới hết cửa sổ, loại Phòng trống và Stop Sell; EV-22 với `PriceSet` Day: loại phòng và khoảng ngày của phạm vi giá đổi, chỉ khi phạm vi gồm nhóm nguồn khách tra giá của kết nối hoặc mọi nhóm, loại Giá. EV-22 với `PriceSet` Hour hoặc EAL bị bỏ qua; EV-22 cũng bị bỏ qua khi bộ chuyển đổi khai đẩy giá Không (BR-M16-139). | EV-21; EV-22; EV-31 |
| BR-M16-063 | PHẢI | Khoảng ngày của dòng bị cắt theo cửa sổ (BR-M16-015); giao rỗng thì không ghi dòng. Loại phòng chưa có ánh xạ hoạt động bị bỏ qua. Hai kết quả này không ghi nhật ký riêng để nhật ký không tràn. | BR-M16-015; BR-M16-044 |
| BR-M16-064 | PHẢI | Gộp: dòng Pending cùng loại phòng và cùng loại thay đổi có khoảng ngày giao nhau hoặc liền nhau được gộp thành một dòng có khoảng ngày hợp; dòng Pending cùng loại phòng khác loại thay đổi gộp thành loại Cả hai. Không gộp vào dòng InProgress hoặc Failed. Dòng sinh từ sự kiện duy nhất theo (`HotelId`, `SourceEventId`, `RoomTypeId`) trước khi gộp. | SM-11 |
| BR-M16-065 | PHẢI | Lượt job đẩy chạy theo `PushIntervalMinutes`: lấy thuê hạn Push của khách sạn (thời hạn thuê 10 phút, tự nhả khi hết hạn), kiểm điều kiện BR-M16-013, lấy tối đa 500 dòng Pending đến hạn (`NextAttemptAt` không sau bây giờ) theo thứ tự BR-M16-074, đặt InProgress kèm `LeaseUntil`. Có lượt khác đang giữ thuê thì bỏ lượt. Job không giữ giao dịch hay khoá cơ sở dữ liệu khi gọi bộ chuyển đổi (BR-M16-003). | XF-34 bước 2; TX-23 |
| BR-M16-066 | PHẢI | Với mỗi dòng, tính lại từng ô (loại phòng, ngày) tại lúc đẩy theo BR-M16-016. Ô thiếu giá (kể cả khi không tính được giá gồm thuế phí vì khách sạn chưa gán dịch vụ `ROOM_DAY`, BR-M16-016) khi `CloseWhenNoPrice` bật: Stop Sell và không đẩy giá; khi tắt: vẫn đẩy số phòng trống, không đẩy giá và ghi cảnh báo `THIEU_GIA` ở cột `WarnCode` của nhật ký. Khi khả năng đẩy giá hoặc đẩy đóng bán là Không thì áp BR-M16-139: không tính giá, hoặc không đóng bán mà chỉ ghi cảnh báo. Chỉ ô lệch so với `ChannelAriState` hoặc chưa từng đẩy được giữ lại (BR-M16-017). | XF-34 bước 3, 4; DC-20 |
| BR-M16-067 | PHẢI | Ô cần đẩy gộp theo loại phòng và ngày liền nhau rồi chia lô theo hai giới hạn: số ngày tối đa mỗi lần gọi (`MaxDaysPerCall`, BR-M16-141) và kích thước một lần gọi mà bộ chuyển đổi khai; cho tới khi biết giới hạn thật thì giả định 100 ô cho một lần gọi [CẦN XÁC NHẬN: OQ-M16-007]. Mỗi lần gọi một dòng nhật ký; các lô gọi tuần tự, không song song, để không vượt giới hạn tần suất của kênh. | HL-3; BR-M16-022 |
| BR-M16-068 | PHẢI | Kết quả theo lô: ô được kênh xác nhận ghi `ChannelAriState` (giá trị và `PushedAt`) trong một giao dịch của MOD-16; ô bị kênh từ chối (`VINH_VIEN`) làm dòng thay đổi chứa nó sang Failed kèm mã lỗi; ô còn lại khi gặp lỗi tạm thời về Pending theo BR-M16-012. Kết quả của lần gọi ghi là Thành công, Một phần hoặc Lỗi. Kênh chỉ xác nhận cả lô mà không nêu từng ô thì coi cả lô cùng kết quả [CẦN XÁC NHẬN: OQ-M16-008]. | INV-32; XF-34 bước 6 |
| BR-M16-069 | PHẢI | Dòng mà mọi ô đã khớp `ChannelAriState` (không còn ô lệch) sang Done mà không gọi kênh. Dòng của loại phòng mất ánh xạ hoạt động giữa chừng, hoặc có mã `IsPresent` false, sang Skipped kèm lý do `MAT_ANH_XA`; ánh xạ lại sau đó sẽ được đối soát bù. | XF-34 bước 4; BR-M16-043 |
| BR-M16-070 | PHẢI | Mở rộng cửa sổ: mỗi lượt job đẩy so `ChannelAriState` với cửa sổ hiện tại (BR-M16-015); ngày trong cửa sổ mà một loại phòng đã ánh xạ chưa có giá trị đã đẩy được ghi thành dòng thay đổi nguồn `WINDOW` loại Cả hai; dòng `ChannelAriState` có ngày nhỏ hơn ngày hệ thống bị xoá. | XF-34 bước 7; DC-20 |
| BR-M16-071 | PHẢI | Đối soát định kỳ: mỗi `ReconcileIntervalHours` giờ (0 là tắt) và ở lượt đầu tiên sau khi tiếp tục từ tạm dừng, job tính lại toàn cửa sổ cho mọi loại phòng đã ánh xạ bằng VW-02 dạng theo khách sạn, VW-08 dạng khoảng ngày và VW-07 cho thuế suất và phí của dịch vụ `ROOM_DAY`; việc đổi thuế suất hoặc phí của dịch vụ đó làm giá gồm thuế phí đổi mà không có sự kiện nên đối soát này là chỗ bắt kịp (BR-M16-016); ô lệch so với `ChannelAriState` ghi thành dòng thay đổi nguồn `RECON`. Ghi `LastReconcileAt` và số ô lệch vào nhật ký; số ô lệch lớn hơn 0 là dấu hiệu có sự kiện bị sót, hiện ở M16-F08. Đối soát này dùng khung nhìn, không gọi kênh để đọc lại. | XF-34 bước 7; CF-34 |
| BR-M16-072 | PHẢI | Cảnh báo kéo dài: khi có dòng chưa xong có tuổi (tính từ `CreatedDate`) lớn hơn `PushStaleAlertMinutes` phút, job phát EV-33 (số dòng chưa xong, tuổi dòng cũ nhất, mã lỗi gần nhất), tối đa một lần cho mỗi `PushStaleAlertMinutes` phút, và màn hình hiện nền đỏ. EV-33 chưa có bên nhận ở giai đoạn này (EP-04). | EV-33; CF-34 |
| BR-M16-073 | PHẢI | Dòng InProgress mà `LeaseUntil` đã qua (máy chủ dừng giữa chừng) tự về Pending ở lượt kế tiếp và không tăng `Attempts`; vì đẩy là đặt giá trị tuyệt đối nên đẩy lại không sai. Giá trị đã đẩy không đổi cho tới khi kênh xác nhận (INV-32). | INV-32; SM-11 |
| BR-M16-074 | PHẢI | Thứ tự xử lý trong một lượt: dòng nguồn `MANUAL` và `FULL` trước, rồi các dòng còn lại theo `CreatedDate` tăng dần; trong một dòng, loại phòng theo mã tăng dần và ngày tăng dần. Dòng đã bị thay bởi Đồng bộ đầy đủ (BR-M16-080) không còn được lấy. | XF-34 bước 2 |
| BR-M16-149 | PHẢI | Khi khả năng lấy số phòng trống hiện có là Có và dòng thay đổi không phải `ForceAll`, trước khi gửi số phòng trống của một khoảng ngày, bộ chuyển đổi đọc số phòng trống hiện có trên kênh của khoảng ngày đó, chia đoạn tối đa `MaxDaysPerCall` ngày (BR-M16-141), một lệnh cho mọi loại phòng trong đoạn. Ô có số trên kênh bằng số tính lại thì bỏ khỏi lô; ở chế độ Chạy thật hệ thống ghi `PushedAvailable` của `ChannelAriState` bằng số đọc được vì đó là giá trị kênh đang giữ. Ô có số khác, hoặc ngày kênh không báo (không báo khác với bằng 0), thì vào lô đẩy. Đọc lỗi thì đoạn ngày đó chưa đẩy: dòng thay đổi chứa đoạn về Pending theo BR-M16-012 và KHÔNG đẩy dựa trên `ChannelAriState` khi chưa đọc được kênh; lệnh đọc không gọi lại trong cùng lượt (BR-M16-142). Dòng nhật ký của lần đẩy ghi số ô đã bỏ vì khớp kênh. Khi khả năng là Không thì chỉ so với `ChannelAriState` (BR-M16-017). Chế độ chạy khô chỉ đọc và KHÔNG ghi `ChannelAriState` (BR-M16-140). | D82; HL-3; INV-32 |
| BR-M16-150 | PHẢI | Số phòng trống đẩy lên là giá trị tuyệt đối đặt lại cho loại phòng và ngày, nên một lần đẩy ghi đè số mà nhân viên đã tự hạ hoặc đóng bán trực tiếp trên trang quản lý của kênh; phần mềm không đọc được lệnh đóng bán đó. Khi một ô đẩy có số phòng trống bằng đúng tổng phòng bán được của loại phòng ngày đó (`TotalRooms` trừ `ReserveRooms`, tổng này lớn hơn 0, nghĩa là `HeldRooms` bằng 0) thì lần gọi chứa ô đó ghi cảnh báo `DAY_KHO` ở `WarnCode` của `ChannelSyncLog`, `Message` nêu số ô, loại phòng và ngày của tối đa 5 ô đầu; cảnh báo không chặn việc đẩy. M16-F03, M16-F05 và M16-F08 hiện khung hướng dẫn: "Số phòng trống được đẩy là số tuyệt đối. Đóng bán trực tiếp trên trang của kênh sẽ bị lần đẩy kế ghi đè. Muốn không bán một loại phòng hay một ngày trên kênh: hạ số đẩy trong SRS bằng số phòng giữ lại ở M16-F02 hoặc khoá phòng ở MOD-02, hoặc đóng bán bằng M16-F03 khi nhà cung cấp có khả năng đẩy đóng bán." Khi khách báo phòng bị mở nhầm, cảnh báo `DAY_KHO` ở nhật ký là dòng cần xem đầu tiên (lọc theo mã cảnh báo ở M16-F08). | D82; DC-20; INV-32 |

#### Luồng
Áp dụng LF-M16-02 (nhận sự kiện và ghi dòng thay đổi đi) và LF-M16-03 (một lượt job đẩy); danh sách theo LF-M16-08. Không có bước khác biệt.

#### Hậu điều kiện
Mỗi thay đổi nghiệp vụ làm đổi số phòng trống, giá hoặc khoá phòng của loại phòng đã ánh xạ đều dẫn tới một dòng thay đổi đi; khi kết nối sẵn sàng, sau tối đa một chu kỳ job cộng thời gian thử lại, số phòng trống, giá và Stop Sell trên kênh khớp SRS và `ChannelAriState` ghi đúng giá trị kênh đã nhận. Luồng nghiệp vụ không bao giờ chờ kênh.

#### Nghiệm thu
AC-M16-004, AC-M16-010, AC-M16-013, AC-M16-014, AC-M16-015, AC-M16-020, AC-M16-050, AC-M16-051, AC-M16-052, AC-M16-053, AC-M16-054, AC-M16-055, AC-M16-056, AC-M16-057, AC-M16-058, AC-M16-059, AC-M16-060, AC-M16-061, AC-M16-062, AC-M16-063, AC-M16-106, AC-M16-122, AC-M16-134, AC-M16-135, AC-M16-136, AC-M16-143, AC-M16-145, AC-M16-146, AC-M16-147, AC-M16-148, AC-M16-154, AC-M16-155, AC-M16-166, AC-M16-167.

#### Nguồn
`HOTELLINK_tai-lieu-cong-khai.md` (PMS đẩy phòng trống, giá và hạn chế bán, cửa sổ đồng bộ thường tới 720 ngày; chưa rõ gửi toàn bộ hay phần thay đổi và giới hạn tần suất); D50 (hàng đợi riêng, job tách, thử lại, chống trùng), D51 điểm 4 và 7; hợp đồng bản 0.4.15: XF-34, SM-11, TX-22, TX-23, EV-31, EV-33, DC-20, INV-32. D82 (mã Hotel Link tự làm: đẩy số phòng trống tuyệt đối, lấy số phòng trống hiện có, chia ngày, nghỉ giữa hai lệnh, mã 429, cảnh báo đầy kho) và hợp đồng bản 0.4.36: DC-21, EP-21, HL-3. Nguồn cũ không có chức năng này: toàn bộ là thiết kế mới của người viết.

