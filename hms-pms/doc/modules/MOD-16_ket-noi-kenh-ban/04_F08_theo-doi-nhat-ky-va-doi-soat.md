---
part_of: MOD-16
file: 04_F08_theo-doi-nhat-ky-va-doi-soat.md
kind: function
function: M16-F08
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F08.md]
---
### M16-F08 Theo dõi, nhật ký và đối soát

#### Mục đích
Cho quản lý theo dõi kết nối trong một màn hình: tình trạng, hàng đợi, đơn kênh, nhật ký đồng bộ lên và về kèm lỗi, đối soát số phòng trống, giá và Stop Sell của SRS với giá trị đã đẩy, và xuất kết quả. Đây là chỗ nhân viên tìm ra kênh đang lệch hay kẹt ở đâu.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn; Quản trị viên. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: CF-33 bật. Chức năng chỉ đọc, trừ việc ghi nhật ký xuất file; tác vụ dọn dẹp nền (BR-M16-117) là việc của hệ thống.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M16-F08-VIEW | Màn Tổng quan kết nối: các thẻ số liệu và lý do job đang bỏ lượt | Xem tình trạng kết nối, hàng đợi, đơn kênh và lần đối soát gần nhất (BR-M16-110) | Hiện khi CF-33 bật |
| M16-F08-VIEW_LOG | Màn Nhật ký đồng bộ; bộ lọc Hướng, Thao tác, Kết quả, Lớp lỗi, Từ thời điểm, Đến thời điểm, Loại phòng, Mã đơn kênh, Người kích hoạt, Chế độ thử; phân trang; chi tiết | Xem nhật ký đồng bộ lên và về, lỗi và thử lại (BR-M16-111) | Hiện khi CF-33 bật |
| M16-F08-RECONCILE | Màn Đối soát phòng trống; ô chọn Loại phòng, Từ ngày, Đến ngày; bộ lọc Chỉ ô lệch; nút Mở Đồng bộ thủ công với phạm vi này | So số của SRS với số đã đẩy theo ô (BR-M16-112, BR-M16-113) | Hiện khi CF-33 bật; khoá khi phạm vi ngoài cửa sổ |
| M16-F08-EXPORT | Nút Xuất file | Xuất bảng đang hiển thị (nhật ký hoặc đối soát) (BR-M16-114) | Hiện khi bảng có dòng |
| - | Nút Xoá bộ lọc | Đặt lại mọi bộ lọc về mặc định | Luôn hiện |

#### Trường dữ liệu

Bộ lọc, thẻ và cột của các màn hình; dữ liệu nguồn là `ChannelSyncLog`, `ChannelChange`, `ChannelInbox`, `ChannelAriState` cùng các khung nhìn đọc.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Các thẻ tổng quan | tính ra | không | chế độ, tạm dừng, xác thực; `LastPushAt`, `LastPullAt`, `LastReconcileAt`, `BaselineAt`; số dòng Pending, InProgress, Failed và tuổi dòng cũ nhất; số đơn kênh New, Applying, NeedAction và quá hạn; số ô lệch lần đối soát gần nhất | tính ra | BR-M16-110 |
| Hướng (`Direction`) | tinyint | không | 0 Đi (đẩy lên kênh), 1 Về (kéo đơn, áp đơn) | Tất cả | BR-M16-111 |
| Thao tác (`Operation`) | nvarchar | không | `PUSH_ARI`; `FULL_SYNC`; `PULL_ORDERS`; `ACK_ORDER`; `APPLY_ORDER`; `FETCH_CATALOG`; `TEST_CONNECTION`; `RECONCILE`; `SKIP_RUN` | Tất cả | BR-M16-111; BR-M16-022 |
| Kết quả (`Result`) | tinyint | không | 0 Thành công, 1 Một phần, 2 Lỗi | Tất cả | BR-M16-111 |
| Lớp lỗi (`ErrorClass`) và mã lỗi (`ErrorCode`) | nvarchar | không | `TAM_THOI`; `VINH_VIEN`; `XAC_THUC`; `KHONG_RO`; mã tối đa 40 ký tự | trống | BR-M16-011; BR-M16-111 |
| Mã cảnh báo (`WarnCode`) | nvarchar | không | `THIEU_GIA`; `DAY_KHO`; `LOAI_THONG_BAO_LA`; mã tối đa 40 ký tự | Tất cả | BR-M16-111; BR-M16-150; BR-M16-152 |
| Thông điệp (`Message`) | nvarchar | không | tối đa 500 ký tự, đã lược dữ liệu cá nhân | trống | BR-M16-022; BR-M16-021 |
| Phạm vi, số ô hoặc số đơn, thời gian chạy (`DurationMs`), số lần thử, thử (`IsTest`), người kích hoạt, thời điểm | nvarchar; int; int; int; bit; nvarchar; datetime | không | giờ UTC+7; người kích hoạt là mã người dùng hoặc "Hệ thống" | tính ra | BR-M16-111 |
| Từ thời điểm và đến thời điểm | datetime | không | đến thời điểm không nhỏ hơn từ thời điểm | 7 ngày gần nhất | BR-M16-111 |
| Đối soát: loại phòng, từ ngày, đến ngày | danh sách chọn; date; date | có | trong cửa sổ đồng bộ | Tất cả loại; ngày hệ thống; ngày hệ thống cộng 30 | BR-M16-112 |
| Đối soát: số phòng trống, giá, Stop Sell theo SRS và đã đẩy, chênh, thời điểm đẩy cuối | int; decimal; bit; datetime | không | tính tại lúc bấm; chỉ đọc | tính ra | BR-M16-112 |
| Đối soát: nguyên nhân gợi ý | tính ra | không | Chưa đẩy; Có dòng đang chờ; Dòng lỗi; Chưa ánh xạ hoặc mã không còn; Kết nối tạm dừng hoặc chưa sẵn sàng; Lệch chưa rõ nguyên nhân | tính ra | BR-M16-113 |
| Bộ lọc Chỉ ô lệch | bit | không | bật thì ẩn ô Giống | bật | BR-M16-112 |
| Định dạng xuất | danh sách chọn | có | CSV hoặc Excel | CSV | BR-M16-114 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M16-001, BR-M16-002, BR-M16-003, BR-M16-004, BR-M16-005, BR-M16-006, BR-M16-007, BR-M16-008, BR-M16-009, BR-M16-010, BR-M16-011, BR-M16-012, BR-M16-013, BR-M16-014, BR-M16-015, BR-M16-016, BR-M16-017, BR-M16-018, BR-M16-019, BR-M16-020, BR-M16-021, BR-M16-022, BR-M16-023, BR-M16-024, BR-M16-137, BR-M16-138, BR-M16-139, BR-M16-140, BR-M16-141, BR-M16-142, BR-M16-143, BR-M16-144, BR-M16-145.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M16-110 | PHẢI | Màn Tổng quan hiện: chế độ kết nối, trạng thái tạm dừng và kết quả xác thực; `LastPushAt`, `LastPullAt`, `LastReconcileAt`, `BaselineAt`; số dòng Pending, InProgress, Failed của hàng đợi và tuổi dòng chưa xong cũ nhất; số đơn kênh New, Applying, NeedAction (kèm số quá hạn và số đơn theo từng mã lý do, nhất là `DUYET_TAY` và `HET_PHONG`); số ô lệch của lần đối soát gần nhất; và lý do cụ thể khi job đang bỏ lượt (BR-M16-013). Màn hiện thêm số dòng cảnh báo `LOAI_THONG_BAO_LA` trong 24 giờ gần nhất (BR-M16-152) và khung hướng dẫn số phòng trống tuyệt đối (BR-M16-150). Các số tính khi mở và mỗi lần tải lại, chỉ đọc. | XF-34; XF-35; BR-M16-013 |
| BR-M16-111 | PHẢI | Màn Nhật ký lọc theo hướng, thao tác, kết quả, lớp lỗi, mã cảnh báo, khoảng thời gian (mặc định 7 ngày gần nhất), loại phòng, mã đơn kênh, người kích hoạt và chế độ thử; sắp xếp mặc định mới nhất trước. Cột: thời điểm, hướng, thao tác, phạm vi, số ô hoặc số đơn, kết quả, lớp lỗi, mã lỗi, mã cảnh báo, thông điệp đã lược, thời gian chạy tính bằng mili giây, số lần thử, người kích hoạt, thử. Chi tiết dòng hiện thông điệp đầy đủ đã lược dữ liệu cá nhân (BR-M16-021). Phân trang theo BR-M16-023. | BR-M16-022; DC-14 |
| BR-M16-112 | PHẢI | Màn Đối soát chỉ đọc: chọn loại phòng và khoảng ngày trong cửa sổ, tính tại lúc bấm bằng VW-02, VW-07, VW-08 và `ChannelAriState`. Mỗi ô hiện ngày, loại phòng, số phòng trống theo SRS và số đã đẩy kèm chênh, giá theo SRS và giá đã đẩy (cả hai đã gồm thuế phí), Stop Sell theo SRS và đã đẩy, thời điểm đẩy cuối, nguyên nhân gợi ý; mặc định chỉ hiện ô lệch, tắt bộ lọc để hiện cả ô giống. Nút "Mở Đồng bộ thủ công với phạm vi này" chuyển sang M16-F05 và không ghi gì. Đối soát so với giá trị đã được kênh xác nhận, không gọi kênh đọc lại số đang có ở kênh [CẦN XÁC NHẬN: OQ-M16-026]. | D50 điểm 5; INV-32; DC-20 |
| BR-M16-113 | PHẢI | Nguyên nhân gợi ý của ô lệch, mỗi ô đúng một nguyên nhân theo thứ tự ưu tiên: "Chưa đẩy" (chưa có dòng `ChannelAriState`); "Có dòng đang chờ" (có dòng thay đổi Pending hoặc InProgress phủ ô); "Dòng lỗi" (có dòng Failed phủ ô, kèm mã lỗi); "Chưa ánh xạ hoặc mã không còn" (BR-M16-043, BR-M16-044); "Kết nối tạm dừng hoặc chưa sẵn sàng" (BR-M16-013); còn lại "Lệch chưa rõ nguyên nhân" (có thể do sự kiện bị sót, đối soát định kỳ sẽ bù). | XF-34 bước 7 |
| BR-M16-114 | PHẢI | `M16-F08-EXPORT` xuất đúng bảng đang hiển thị (nhật ký hoặc đối soát, theo bộ lọc hiện tại) ra tệp CSV hoặc Excel, tối đa 50,000 dòng; vượt thì nêu "Hãy thu hẹp bộ lọc". Tệp KHÔNG chứa dữ liệu cá nhân của người đặt [CẦN XÁC NHẬN: OQ-M16-058]. Ghi nhật ký người xuất, bảng và bộ lọc. | BR-M16-021; D90 |
| BR-M16-115 | PHẢI | Ở điểm vào menu và đầu mọi màn hình của module hiện huy hiệu số đơn đang chờ xử lý (đơn Cần xử lý ở mọi mã lý do, kể cả `DUYET_TAY` và `HET_PHONG`, kèm số quá hạn), số dòng Failed, "Cần đồng bộ đầy đủ" khi chưa có `BaselineAt` hoặc nhỏ hơn `Hotel.ChannelSyncChangedAt`, "Kết nối đang tạm dừng" và "Sai thông tin xác thực". Khi CF-33 tắt không hiện gì và mục menu của module bị ẩn (BR-M16-002). | INV-31; BR-M16-102 |
| BR-M16-116 | PHẢI | Tổng quan và đối soát cho 720 ngày với 30 loại phòng (21,600 ô) PHẢI trả trong 10 giây; dữ liệu lấy bằng một truy vấn khung nhìn theo khoảng ngày cho mọi loại phòng (VW-02 dạng theo khách sạn, VW-08 dạng khoảng ngày), không gọi từng ngày hay từng loại phòng. | DC-14; VW-02; VW-08 |
| BR-M16-117 | PHẢI | Tác vụ dọn dẹp chạy hằng ngày lúc 03:00 giờ Việt Nam cho khách sạn bật CF-33: xoá `ChannelSyncLog`, dòng `ChannelChange` nhóm Cuối và quy tắc đóng bán đã hết hạn hoặc đã mở bán lại quá `SyncLogDays` ngày; xoá `ChannelAriState` có ngày nhỏ hơn ngày hệ thống; che dữ liệu cá nhân theo BR-M16-095; KHÔNG xoá hộp thư đến (chỉ che) và KHÔNG xoá ánh xạ. Mỗi lần dọn ghi một dòng nhật ký tổng. | CF-37; BR-M16-095 |
| BR-M16-127 | PHẢI | MOD-16 đăng ký kiểm Đóng ngày NA-36 vào GATE-05 (EP-12) khi CF-33 bật: mức Cảnh báo, mã vướng `DON_KENH_CHO_XU_LY`, không thuộc danh sách kiểm bắt buộc (thiếu dòng kết quả của NA-36 không là `KIEM_TRA_KHONG_DANG_KY`). Vướng khi còn đơn kênh ở NeedAction (kể cả `DUYET_TAY`) đã ở trạng thái đó quá `ManualHandlingWarnHours` giờ (CF-41, mặc định 12) tính tới thời điểm chạy; mỗi vướng nêu mã đơn kênh, mã lý do và ngày nhận. `ActorUser` là `LastActionBy` (người bấm xử lý lần cuối, trống khi chưa ai xử lý thì bảng kết quả hiện "Không xác định"), `ActedAt` là `LastActionAt` hoặc thời điểm vào NeedAction, `FixLink` mở danh sách Cần xử lý đã lọc theo đơn. Khi CF-33 tắt kiểm trả Đạt và không đọc dữ liệu. Kiểm chỉ đọc; Rà soát dữ liệu (XF-33) chạy ở dạng Hiện tại. Điểm mở OQ-M16-023 đã trả lời. | NA-36; EP-12; GAP-52; D53 |

#### Luồng
Áp dụng LF-M16-08. Bước khác biệt của đối soát:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản lý khách sạn | Mở Đối soát, chọn loại phòng và khoảng ngày | Khoảng ngoài cửa sổ: chặn (BR-M16-112) |
| 2 | Hệ thống | Đọc VW-02, VW-07, VW-08 và `ChannelAriState`, tính ô lệch và nguyên nhân gợi ý | Chỉ hiện ô lệch theo mặc định (BR-M16-112, BR-M16-113) |
| 3 | Quản lý khách sạn | Bấm Mở Đồng bộ thủ công với phạm vi này, hoặc Xuất file | Chuyển sang M16-F05 với phạm vi đã chọn, hoặc tải tệp (BR-M16-114) |

#### Hậu điều kiện
Chức năng chỉ đọc: không có dữ liệu nghiệp vụ nào thay đổi; việc xuất file có một dòng nhật ký của core. Tác vụ dọn dẹp chỉ xoá dữ liệu quá hạn lưu và che dữ liệu cá nhân quá hạn.

#### Nghiệm thu
AC-M16-097, AC-M16-098, AC-M16-099, AC-M16-100, AC-M16-101, AC-M16-102, AC-M16-103, AC-M16-120, AC-M16-121, AC-M16-149, AC-M16-155.

#### Nguồn
`HOTELLINK_tai-lieu-cong-khai.md` (khi lỗi gửi nhật ký yêu cầu và phản hồi cho đối tác địa phương hoặc Global Support); D50 điểm 5 (màn hình theo dõi: nhật ký đồng bộ lên và về, lỗi, thử lại, đối soát phòng trống, danh sách Cần xử lý); hợp đồng bản 0.4.16: XF-34, XF-35, INV-31, INV-32, CF-37, CF-41, NA-36 (mục 3.5); D53. D82 (cảnh báo đầy kho và mã cảnh báo ở nhật ký, không ghi thân đơn vào nhật ký) và hợp đồng bản 0.4.36: DC-21. Nguồn cũ không có chức năng này: toàn bộ là thiết kế mới của người viết.

