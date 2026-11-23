---
part_of: MOD-10
file: 04_F09_danh-muc-ca.md
kind: function
function: M10-F09
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F09.md]
---
### M10-F09 Danh mục ca

#### Mục đích
Cho quản lý hoặc quản trị viên khai danh mục ca của khách sạn (ví dụ ca sáng, ca chiều, ca đêm; mỗi ca có tên, giờ bắt đầu và giờ kết thúc) để lễ tân và thu ngân chọn ca khi Mở ca (M10-F01). Danh mục chỉ là nhãn và gợi ý theo giờ: ca làm việc (`Shift`) vẫn mở và đóng vào bất kỳ lúc nào, không ràng buộc giờ mở hay giờ đóng với giờ của ca định nghĩa. Lịch phân ca (ai làm ca nào ngày nào) chưa làm (OQ-M10-044). Thêm ở hợp đồng luồng 0.4.46 (D93).

#### Tác nhân và tiền điều kiện
Quản lý; Quản trị viên. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13); mỗi khách sạn một danh mục riêng. Tiền điều kiện: đã đăng nhập qua core.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M10-F09-VIEW | Bảng danh mục ca (cột Tên, Giờ bắt đầu, Giờ kết thúc, Qua nửa đêm, Thứ tự, Trạng thái, Số ca làm việc đã chọn); ô lọc Trạng thái (Tất cả, Đang dùng, Ngừng dùng); nút Làm mới | Xem danh mục ca của khách sạn đang chọn, mặc định lọc Tất cả, sắp theo Thứ tự rồi Giờ bắt đầu rồi mã (BR-M10-110), phân trang theo BR-M10-072; chưa có ca thì hiện "Khách sạn chưa có ca nào. Bấm Thêm ca để tạo ca đầu tiên." | Luôn hiện, chỉ đọc |
| M10-F09-ADD | Nút Thêm ca; hộp thoại gồm ô Tên, ô Giờ bắt đầu, ô Giờ kết thúc, ô Thứ tự, nút Lưu | Tạo ca định nghĩa mới ở trạng thái Đang dùng | Nút Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M10-F09-EDIT | Nút Sửa trên từng dòng; hộp thoại gồm ô Tên, ô Giờ bắt đầu, ô Giờ kết thúc, ô Thứ tự, nút Lưu | Sửa tên, giờ và thứ tự của ca; ca đã được chọn ở ca làm việc thì đổi tên hoặc giờ phải xác nhận (BR-M10-112) | Nút Lưu khoá khi form chưa hợp lệ, chưa đổi gì hoặc đang xử lý |
| M10-F09-DEACTIVATE | Nút Ngừng dùng trên dòng đang dùng | Ca không còn hiện ở ô chọn ca của Mở ca; ca làm việc đã chọn ca này giữ nguyên (BR-M10-111) | Chỉ hiện trên dòng Đang dùng |
| M10-F09-REACTIVATE | Nút Dùng lại trên dòng ngừng dùng | Đưa ca về trạng thái Đang dùng | Chỉ hiện trên dòng Ngừng dùng |
| - | Nút Hủy | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ShiftDefinition.Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `ShiftDefinition.HotelId` | int | có | tham chiếu `Hotel.Id`; bất biến | khách sạn đang chọn | BR-M10-001, BR-M10-107 |
| `Name` | nvarchar(100) | có | từ 1 đến 100 ký tự sau khi bỏ khoảng trắng đầu và cuối; duy nhất trong khách sạn, không phân biệt hoa thường, kể cả với ca Ngừng dùng | trống | BR-M10-108 |
| `StartTime` | time, giờ và phút (giây luôn 0) | có | từ 00:00 đến 23:59, giờ Việt Nam UTC+7 | trống | BR-M10-109 |
| `EndTime` | time, giờ và phút (giây luôn 0) | có | từ 00:00 đến 23:59 và khác `StartTime`; nhỏ hơn `StartTime` là ca qua nửa đêm | trống | BR-M10-109 |
| `IsActive` | bit | có | true là Đang dùng, false là Ngừng dùng | true | BR-M10-111 |
| `Order` | int | có | số nguyên từ 0 đến 9999; cho phép trùng giữa các ca | số lớn nhất hiện có của khách sạn cộng 1, khách sạn chưa có ca thì 1 | BR-M10-110 |
| `IsOvernight` | cờ tính ra, không lưu | không | true khi `EndTime` nhỏ hơn `StartTime`; hiện ở cột Qua nửa đêm | - | BR-M10-109 |
| `UsedCount` | int, tính ra, không lưu | không | số dòng `Shift` của khách sạn có `ShiftDefinitionId` bằng mã ca; hiện ở cột Số ca làm việc đã chọn | - | BR-M10-112 |
| `ConfirmUsed` | bit, tham số của lệnh Sửa, không lưu | có khi sửa | true khi người dùng đã bấm xác nhận ở hộp thoại cảnh báo ca đã dùng; chỉ cần khi đổi `Name`, `StartTime` hoặc `EndTime` của ca có `UsedCount` lớn hơn 0 | false | BR-M10-112 |
| `ExpectedUpdatedDate` | datetime2 | có khi sửa, ngừng dùng, dùng lại | `UpdatedDate` của dòng lúc người dùng mở màn; lệch lúc lưu thì `ERR-STATE` | `UpdatedDate` lúc mở | BR-M10-115 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại, giữ nguyên khi bấm lại hoặc gửi lại | BR-M10-014 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo dòng | BR-M10-006 |
| `CreatedUser` | int, mã người dùng của core | có | - | người đang đăng nhập | BR-M10-016 |
| `UpdatedDate` | datetime2 | có | - | bằng `CreatedDate` khi tạo dòng, đổi ở mỗi lần sửa, ngừng dùng hoặc dùng lại | BR-M10-006, BR-M10-115 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống cho tới lần sửa đầu tiên | BR-M10-016 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-004, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-008, BR-M10-009, BR-M10-010, BR-M10-011, BR-M10-012, BR-M10-013, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-064, BR-M10-065, BR-M10-072, BR-M10-091, BR-M10-103.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M10-107 | PHẢI | Danh mục ca là bảng `ShiftDefinition` do MOD-10 làm chủ (hợp đồng 0.4.46, D93): một dòng là một ca định nghĩa của một khách sạn, `HotelId` bắt buộc và bất biến. Mọi lệnh và truy vấn của M10-F09 mang `HotelId`; máy chủ đối chiếu `HotelId` của dòng với `HotelId` của lệnh và từ chối khi sai, kể cả khi gọi thẳng API không qua giao diện (BR-M10-001). Danh mục KHÔNG ĐƯỢC xoá dòng: chỉ Ngừng dùng và Dùng lại (BR-M10-111) để ca làm việc đã chọn giữ được nhãn. Danh mục KHÔNG ràng buộc ca làm việc: không đòi giờ mở hay giờ đóng ca nằm trong khoảng giờ của ca định nghĩa, không kiểm trùng khoảng giờ giữa các ca định nghĩa và không tạo lịch phân ca. | XF-12 bước 1; mục 2.1 và 2.3 hợp đồng (`ShiftDefinition`); D93 |
| BR-M10-108 | PHẢI | `Name` bắt buộc, từ 1 đến 100 ký tự sau khi bỏ khoảng trắng đầu và cuối (khoảng trắng đầu và cuối bị cắt khi lưu). Duy nhất trong khách sạn: so sánh không phân biệt hoa thường, trên chuỗi đã cắt khoảng trắng đầu và cuối, và tính cả ca Ngừng dùng. Trống hoặc dài quá 100 ký tự thì khoá nút Lưu và hiện "Tên ca từ 1 đến 100 ký tự."; trùng thì chặn "Đã có ca tên [tên] ở khách sạn này." (muốn dùng lại tên của ca Ngừng dùng thì bấm Dùng lại ca đó). Máy chủ kiểm lại khi gọi thẳng API. | D93; BR-M10-115 |
| BR-M10-109 | PHẢI | `StartTime` và `EndTime` bắt buộc, theo giờ Việt Nam UTC+7, dạng giờ và phút từ 00:00 đến 23:59 (giây luôn 0); sai định dạng hoặc ngoài khoảng thì khoá nút Lưu và hiện "Giờ phải từ 00:00 đến 23:59." `EndTime` bằng `StartTime` thì chặn "Giờ kết thúc phải khác giờ bắt đầu." `EndTime` nhỏ hơn `StartTime` nghĩa là ca qua nửa đêm: ví dụ từ 22:00 đến 06:00 là từ 22:00 tới 06:00 sáng hôm sau, cột Qua nửa đêm hiện Có. Khoảng giờ của ca là từ `StartTime` đến trước `EndTime` (có tính giờ bắt đầu, không tính giờ kết thúc), dùng cho gợi ý ở Mở ca (BR-M10-113). | D93; DC-01 |
| BR-M10-110 | PHẢI | `Order` là số nguyên từ 0 đến 9999, mặc định bằng `Order` lớn nhất hiện có của khách sạn cộng 1 (khách sạn chưa có ca thì 1); sai thì khoá nút Lưu và hiện "Thứ tự phải là số nguyên từ 0 đến 9999." Hai ca được trùng `Order`; thứ tự sắp xếp dùng chung cho danh sách, ô chọn ca của Mở ca và việc chọn ca gợi ý khi nhiều ca cùng chứa một giờ (BR-M10-113) là `Order` tăng dần, rồi `StartTime` tăng dần, rồi mã tăng dần. | D93 |
| BR-M10-111 | PHẢI | Ngừng dùng đặt `IsActive` false và Dùng lại đặt true. Ca Ngừng dùng không hiện ở ô chọn ca của Mở ca và Mở ca không nhận mã của ca Ngừng dùng (BR-M10-113), nhưng KHÔNG đổi ca làm việc đã chọn ca đó: `Shift.ShiftDefinitionId` giữ nguyên, kể cả ca đang mở, và VW-11 vẫn trả mã đó. Danh mục KHÔNG có nút Xoá. Khách sạn không bắt buộc phải có ca nào đang dùng. | D93; BR-M10-005 |
| BR-M10-112 | PHẢI | Sửa ca đã được chọn ở ca làm việc: khi lệnh Sửa đổi `Name`, `StartTime` hoặc `EndTime` của ca có `UsedCount` lớn hơn 0 (đã có ít nhất một dòng `Shift` mang mã ca này, kể cả ca đã đóng), hộp thoại hiện xác nhận "Ca này đã được chọn ở [n] ca làm việc. Đổi tên hoặc giờ sẽ đổi nhãn hiển thị của các ca đó. Bạn có chắc muốn lưu?" và lệnh chỉ chạy khi mang `ConfirmUsed` true. Lệnh gọi thẳng API thiếu `ConfirmUsed` trong trường hợp này bị từ chối với "Ca đã được dùng, hãy xác nhận lại." và không ghi gì. Chỉ đổi `Order` thì không cần xác nhận. Các ca làm việc đã chọn ca vẫn mang đúng mã (`Shift.ShiftDefinitionId` bất biến, BR-M10-005); chỉ nhãn tra theo mã đổi. | D93; BR-M10-005 |
| BR-M10-114 | PHẢI | Năm mã hành động mới của M10-F09 (hợp đồng 0.4.46, CR-04, CR-13): `M10-F09-VIEW` khai `inherit_from` `M10-F06-VIEW`; `M10-F09-ADD`, `M10-F09-EDIT`, `M10-F09-DEACTIVATE` và `M10-F09-REACTIVATE` khai `inherit_from` `M10-F06-EDIT` (cùng vai trò quản lý và quản trị viên đặt cấu hình ca). Không mã nào khai `default: deny` vì M10-F09 không có hành động nhạy cảm (không thuộc năm mã của BR-M10-018). Giai đoạn 1 luồng phẳng, chưa phân quyền (D12). | mục 12 hợp đồng; CR-04; CR-13; D12 |
| BR-M10-115 | PHẢI | Mọi lệnh ghi của M10-F09 (Thêm, Sửa, Ngừng dùng, Dùng lại) mang `RequestId` theo BR-M10-014; máy chủ kiểm đầu vào độc lập với giao diện (tên, giờ, thứ tự, `HotelId`) trước khi ghi. Sửa, Ngừng dùng và Dùng lại mang `ExpectedUpdatedDate` là `UpdatedDate` của dòng lúc người dùng mở màn; `UpdatedDate` được đặt bằng `CreatedDate` khi tạo dòng; lệch lúc lưu thì `ERR-STATE` "Ca đã được người khác đổi, vui lòng tải lại rồi làm lại." và không ghi gì. Mỗi lệnh ghi là một giao dịch nguyên tử riêng, không lấy khoá `TimeSystem` và không lấy khoá dòng `Shift`, vì danh mục không đổi số liệu tiền hay trạng thái của ca. Core ghi nhật ký thao tác kèm `HotelId`, người thực hiện, giá trị trước và giá trị sau (BR-M10-016). | DC-08; INV-19; D93 |

#### Luồng
Không áp dụng luồng chuẩn LF-M10-01 và LF-M10-02: danh mục ca không tính số liệu thu chi. Luồng thêm hoặc sửa ca định nghĩa:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Danh mục ca với khách sạn đã chọn | Hiện danh mục của khách sạn theo BR-M10-110; chưa có ca thì hiện thông báo chưa có ca (BR-M10-107) |
| 2 | Người dùng | Bấm Thêm ca, hoặc bấm Sửa trên một dòng; nhập tên, giờ bắt đầu, giờ kết thúc, thứ tự; bấm Lưu | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại (BR-M10-014) và, khi sửa, `ExpectedUpdatedDate`; form sai: khoá nút Lưu và hiện thông điệp (BR-M10-108, BR-M10-109, BR-M10-110) |
| 3 | Hệ thống | Kiểm đầu vào ở máy chủ, `HotelId`, `ExpectedUpdatedDate` (BR-M10-115); khi sửa đổi tên hoặc giờ của ca có `UsedCount` lớn hơn 0 thì đòi `ConfirmUsed` (BR-M10-112) | Sai: từ chối, không ghi gì; lệch `ExpectedUpdatedDate`: `ERR-STATE`; thiếu xác nhận: giao diện hiện hộp thoại xác nhận rồi gửi lại với `ConfirmUsed` true |
| 4 | Hệ thống | Ghi dòng mới (Đang dùng) hoặc cập nhật dòng, đặt `UpdatedDate`, `UpdatedUser`; core ghi nhật ký trước và sau | Lỗi ghi: không đổi gì |
| 5 | Hệ thống | Commit | Danh mục hiện dòng mới hoặc đã sửa; lần mở hộp thoại Mở ca kế tiếp thấy thay đổi (BR-M10-113) |

Luồng Ngừng dùng và Dùng lại:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Ngừng dùng trên dòng Đang dùng, hoặc Dùng lại trên dòng Ngừng dùng | Lệnh mang `RequestId` và `ExpectedUpdatedDate` (BR-M10-115) |
| 2 | Hệ thống | Kiểm `HotelId` và `ExpectedUpdatedDate`; đổi `IsActive`, đặt `UpdatedDate`, `UpdatedUser`; core ghi nhật ký trước và sau | Lệch `ExpectedUpdatedDate`: `ERR-STATE`, không ghi gì |
| 3 | Hệ thống | Commit | Ca Ngừng dùng không còn ở ô chọn ca của Mở ca; ca làm việc đã chọn ca đó không đổi (BR-M10-111) |

#### Hậu điều kiện
Sau Thêm hoặc Sửa thành công: bảng `ShiftDefinition` của khách sạn có dòng mới hoặc đã đổi (kèm `UpdatedDate`, `UpdatedUser` khi sửa); core có nhật ký trước và sau. Sau Ngừng dùng hoặc Dùng lại: `IsActive` đổi, mọi dòng `Shift` giữ nguyên `ShiftDefinitionId`. Sau khi bị chặn hoặc từ chối: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M10-152, AC-M10-153, AC-M10-154, AC-M10-155, AC-M10-159, AC-M10-161.

#### Nguồn
Hợp đồng luồng 0.4.46: mục 2.1 và 2.3 (bảng `ShiftDefinition`, cột `Shift.ShiftDefinitionId`), XF-12 bước 1, VW-11, CR-13 (D93, trả lời của người dùng ngày 2026-11-20 về bảng ca). Chức năng mới, không có trong nguồn cũ; màn hình, thông điệp và giới hạn tên, giờ, thứ tự là thiết kế mới của người viết. Lịch phân ca và việc đổi ca sau khi Mở ca ghi ở OQ-M10-044 và OQ-M10-045.
