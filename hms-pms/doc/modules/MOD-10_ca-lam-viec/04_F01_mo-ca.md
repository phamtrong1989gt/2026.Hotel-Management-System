---
part_of: MOD-10
file: 04_F01_mo-ca.md
kind: function
function: M10-F01
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F01.md]
---

> **Điều chỉnh sau SRS — decisions Shift #49 (2026-12-12).** Công tắc CF-44 «Dùng một két chung» (`ShiftSetting.SharedCashDrawer`) MẶC ĐỊNH BẬT khi khách sạn chưa lưu «Tham số ca» (trước đó Tắt): cả khách sạn chỉ một ca mở tại một thời điểm, người khác không mở được ca nên không ghi được tiền mặt; số bàn giao theo ca Closed gần nhất của khách sạn. Dòng `ShiftSetting` đã lưu giữ đúng giá trị đã chọn; khách sạn cần hai ca chồng giờ thì tắt CF-44. Mọi dòng bên dưới ghi «CF-44 mặc định Tắt» hoặc «chưa có dòng thì Tắt» hiểu theo điều chỉnh này; quy tắc hiện hành ở `_contracts/_architecture/features/F-10-06` (R-10-06-8) và F-10-01 (R-10-01-9).

## 4. Đặc tả chức năng

### M10-F01 Mở ca

#### Mục đích
Cho lễ tân hoặc thu ngân mở ca với số tiền mặt đầu ca để mọi giao dịch tiền mặt của người đó trong ca được gắn vào ca và đối soát lúc đóng ca. Cho phép sửa tiền đầu ca khi ca còn mở. Hộp thoại Mở ca có ô chọn ca định nghĩa (tuỳ chọn, gợi ý theo giờ hiện tại, không ràng buộc giờ) lấy từ Danh mục ca (M10-F09).

#### Tác nhân và tiền điều kiện
Lễ tân; Thu ngân. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện chung: đã đăng nhập qua core và khách sạn thuộc tập khách sạn được gán (INV-05). Mở ca: người dùng chưa có ca chưa đóng ở khách sạn này. Sửa tiền đầu ca: người dùng có ca Open (không phải PendingClose) ở khách sạn này.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M10-F01-VIEW | Ô Trạng thái ca của tôi; ô Giờ mở; ô Thời gian đã mở; ô Tiền mặt đầu ca; ô Ca (tên ca định nghĩa đã chọn, trống thì hiện "Không chọn ca"); dòng cảnh báo ca mở quá 24 giờ; nút Làm mới | Xem ca chưa đóng của người dùng ở khách sạn đang chọn; chưa có ca thì hiện "Bạn chưa mở ca"; không hiện tiền mặt kỳ vọng (BR-M10-065) | Luôn hiện, chỉ đọc |
| M10-F01-OPEN | Nút Mở ca; hộp thoại gồm ô Tiền mặt đầu ca, ô Lý do khác số bàn giao, ô Ca (tuỳ chọn, BR-M10-113), ô Ghi chú, nút Xác nhận mở ca | Mở ca mới cho người dùng đang đăng nhập | Nút Mở ca khoá khi người dùng đã có ca chưa đóng ở khách sạn này, hoặc khi CF-44 bật và khách sạn còn ca chưa đóng của người khác (BR-M10-092); ô Lý do khác số bàn giao chỉ hiện khi số nhập khác `SuggestedOpeningCash`; nút Xác nhận mở ca khoá khi form chưa hợp lệ hoặc đang xử lý |
| M10-F01-EDIT_OPENING | Nút Sửa tiền đầu ca; hộp thoại gồm ô Tiền mặt đầu ca, ô Lý do, nút Xác nhận sửa | Sửa tiền mặt đầu ca của ca đang mở | Chỉ hiện khi người dùng có ca Open; nút Xác nhận sửa khoá khi form chưa hợp lệ hoặc đang xử lý |
| - | Nút Dùng số bàn giao | Điền ô Tiền mặt đầu ca bằng `SuggestedOpeningCash` | Chỉ hiện trong hộp thoại Mở ca và khi có số bàn giao |
| - | Nút Hủy | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | tham chiếu `Hotel.Id`; bất biến | khách sạn đang chọn | BR-M10-001 |
| `UserId` | int, mã người dùng của core | có | chủ ca; bất biến | người đang đăng nhập | BR-M10-004, BR-M10-019 |
| `Status` | tinyint | có | 0 Open, 1 Closed, 2 PendingClose | 0 | BR-M10-003 |
| `OpenedAt` | datetime2 | có | giờ Việt Nam UTC+7 | giờ máy chủ lúc xác nhận | BR-M10-006, BR-M10-019 |
| `OpeningCash` | decimal(15,2) | có | số nguyên từ 0, tối đa 13 chữ số | `SuggestedOpeningCash` nếu có, nếu không trống | BR-M10-007, BR-M10-020, BR-M10-022 |
| `OpeningReason` | nvarchar(500) | có khi `OpeningCash` khác `SuggestedOpeningCash` | từ 1 đến 500 ký tự | trống | BR-M10-022 |
| `OpenNote` | nvarchar(500) | không | tối đa 500 ký tự, quá thì chặn "Ghi chú tối đa 500 ký tự." | trống | BR-M10-019 |
| `ShiftDefinitionId` | int | không | tham chiếu `ShiftDefinition.Id` của cùng `HotelId`, `IsActive` true lúc Mở ca; bất biến sau Mở ca; không so với `OpenedAt` | ca gợi ý theo giờ hiện tại (BR-M10-113), trống nếu không ca nào chứa giờ hiện tại | BR-M10-113 |
| `SuggestedOpeningCash` | decimal(15,2), tính ra khi mở hộp thoại; lưu vào `Shift.SuggestedOpeningCash` lúc Mở ca thành công | không | `CountedCash` của ca Closed gần nhất của chính người mở ca ở khách sạn đang chọn; khi CF-44 bật thì của ca Closed gần nhất của khách sạn (BR-M10-092) | trống nếu chưa có ca Closed theo phạm vi của CF-44 (chính người mở ca khi Tắt, cả khách sạn khi bật) | BR-M10-004, BR-M10-022, BR-M10-092, BR-M10-104 |
| `OpenDuration` | giờ và phút, tính ra, không lưu | không | từ `OpenedAt` đến giờ hiện tại | - | BR-M10-025, BR-M10-064 |
| `EditReason` | nvarchar(500) | có khi sửa tiền đầu ca | từ 1 đến 500 ký tự; lưu ở `ShiftOpeningEdit.EditReason` và ghi vào nhật ký thao tác của core | trống | BR-M10-024 |
| `ShiftOpeningEdit.OldOpeningCash` | decimal(15,2) | có | `OpeningCash` ngay trước lần sửa; chỉ ghi thêm | `OpeningCash` hiện tại | BR-M10-024 |
| `ShiftOpeningEdit.NewOpeningCash` | decimal(15,2) | có | số nguyên từ 0, tối đa 13 chữ số, phải khác số hiện tại, bằng thì chặn "Số mới phải khác số hiện tại." | số người dùng nhập | BR-M10-020, BR-M10-024 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại, giữ nguyên khi bấm lại hoặc gửi lại | BR-M10-014 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M10-006 |
| `CreatedUser` | int, mã người dùng của core | có | bằng `UserId` lúc mở ca | người đang đăng nhập | BR-M10-019 |
| `UpdatedDate` | datetime2 | không | - | trống cho tới lần sửa hoặc đóng đầu tiên | BR-M10-024 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống cho tới lần sửa hoặc đóng đầu tiên | BR-M10-024 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-004, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-008, BR-M10-009, BR-M10-010, BR-M10-011, BR-M10-012, BR-M10-013, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-064, BR-M10-065, BR-M10-072, BR-M10-091, BR-M10-103.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M10-019 | PHẢI | Mở ca tạo đúng một dòng `Shift` với `HotelId` của khách sạn đang chọn, `UserId` là người dùng đang đăng nhập (không chọn được người khác), `Status` 0, `OpenedAt` là giờ máy chủ lúc xác nhận, `OpeningCash`, `OpeningReason` (khi cần), `OpenNote` và `ShiftDefinitionId` (tuỳ chọn, BR-M10-113) do người dùng nhập hoặc chọn. Mở ca KHÔNG yêu cầu ngày hệ thống. | XF-12 bước 1; QĐ #2; M14 mục 1 điểm 1 |
| BR-M10-020 | PHẢI | `OpeningCash` bắt buộc, số nguyên đồng từ 0 trở lên, tối đa 13 chữ số; bằng 0 hợp lệ. Sai thì khoá nút Xác nhận mở ca và hiện "Tiền mặt đầu ca phải là số nguyên từ 0 trở lên." | QĐ #2 (tiền mặt đầu ca); DC-11 |
| BR-M10-021 | PHẢI | Người dùng đã có ca chưa đóng (Open hoặc PendingClose) ở khách sạn đang chọn thì Mở ca bị chặn: "Bạn đang có ca chưa đóng từ [giờ mở]. Hãy đóng ca đó trước khi mở ca mới." Nút Mở ca khoá. | XF-12 bước 1 (nhánh lỗi); INV-18 |
| BR-M10-022 | PHẢI | Ô Tiền mặt đầu ca mặc định bằng `SuggestedOpeningCash`: `CountedCash` của ca Closed có `ClosedAt` lớn nhất của chính người mở ca ở khách sạn đang chọn (cùng `HotelId` và `UserId`; mọi ca Closed đều có `CountedCash`, kể cả đóng cưỡng bức, BR-M10-040); người đó chưa có ca Closed ở khách sạn này thì để trống, kể cả khi người khác đã có ca Closed. Người dùng sửa được. Khi có số bàn giao và số nhập khác số đó thì `OpeningReason` bắt buộc từ 1 đến 500 ký tự, thiếu thì khoá nút và hiện "Tiền đầu ca khác số bàn giao [số], vui lòng nhập lý do." Chưa có số bàn giao thì không cần lý do; số bàn giao được lưu lúc Mở ca (BR-M10-104). OQ-M10-007 đã đóng. Khi CF-44 bật, `SuggestedOpeningCash` lấy theo ca Closed gần nhất của khách sạn (BR-M10-092); mọi quy tắc còn lại của điều này (lý do khi nhập khác số bàn giao, thông điệp) giữ nguyên. | điều phối viên chốt 2026-11-14; M14 mục 1 điểm 1 (bàn giao ca); XF-12 bước 1; SM-05; M2-18 |
| BR-M10-092 | PHẢI | Dùng két chung (CF-44, cột `ShiftSetting.SharedCashDrawer`, mặc định Tắt; D89, OQ-M10-032 đã đóng). (a) Tắt hoặc chưa có dòng `ShiftSetting`: giữ BR-M10-022 (số bàn giao chỉ của chính người mở ca; khách sạn mỗi người một két). (b) Bật: `SuggestedOpeningCash` là `CountedCash` của ca Closed có `ClosedAt` lớn nhất của khách sạn đang chọn, của bất kỳ người nào kể cả ca đóng cưỡng bức (mọi ca Closed đều có `CountedCash`, BR-M10-040); hai ca có `ClosedAt` bằng nhau thì lấy ca có `Id` lớn nhất; hộp thoại Mở ca hiện dòng chỉ đọc "Số đếm của ca Closed gần nhất: [số tiền], ca của [người], đóng lúc [giờ]"; khách sạn chưa có ca Closed nào thì để trống và không cần lý do. (c) Người dùng nhập khác `SuggestedOpeningCash` thì `OpeningReason` bắt buộc từ 1 đến 500 ký tự theo khuôn BR-M10-022, thiếu thì khoá nút và hiện "Tiền đầu ca khác số bàn giao [số], vui lòng nhập lý do."; lý do lưu ở `Shift.OpeningReason` và hiện ở khối 2 của báo cáo bàn giao ca (BR-M10-045), nhờ đó chênh lệch giao nhận quầy không còn lặng lẽ. (d) Công tắc đặt ở M10-F06 (BR-M10-097); đổi công tắc chỉ áp cho lần Mở ca kế tiếp. (e) Hệ thống không ghi người nhận ca: ô chữ ký "Người nhận ca" của báo cáo để ký tay. (f) Khi bật, Mở ca bị chặn nếu khách sạn còn ca chưa đóng (Open hoặc PendingClose) của người khác: "Còn ca chưa đóng của [người dùng] từ [giờ mở]. Khách sạn dùng một két chung, hãy đóng ca đó trước khi mở ca mới." và nút Mở ca khoá; nhờ vậy không còn hai ca chạy chồng giờ trên cùng một két và số đếm của ca Closed gần nhất là số bàn giao hợp lệ (OQ-M10-040 đã đóng, mặc định theo D91). Lệnh Mở ca khi CF-44 bật lấy khoá độc quyền theo phạm vi các dòng `Shift` của khách sạn trước khi kiểm, để hai lệnh Mở ca cùng lúc chỉ một lệnh qua (TX-14 của hợp đồng 0.4.44 ghi cùng khoá; OQ-M10-038 đã đóng). Ca đã mở trước khi bật CF-44 giữ nguyên, không bị đóng hay đổi; khách sạn cần hai ca chồng giờ để CF-44 Tắt. | XF-12 bước 1; SM-05; CF-44; D89; D91 |
| BR-M10-023 | PHẢI | Mở ca chạy trong TX-14: lấy khoá chia sẻ dòng `TimeSystem` của khách sạn (nếu có) trước khi kiểm BR-M10-021 và ghi `Shift`, giữ tới hết giao dịch mở ca, để Mở ca và Đóng ngày (TX-08) không xen vào nhau: ca mở đồng thời với Đóng ngày thuộc đúng một phía của thời điểm Close. | TX-14; mục 7 hợp đồng; GAP-28; XF-13 bước 4 |
| BR-M10-024 | PHẢI | Sửa tiền đầu ca chỉ cho chủ ca, khi `Status` 0 (ca PendingClose không sửa được). `EditReason` bắt buộc từ 1 đến 500 ký tự: thiếu thì khoá nút Xác nhận sửa và hiện "Vui lòng nhập lý do sửa tiền đầu ca." Lệnh chạy trong TX-14 (khoá độc quyền dòng `Shift`); ca đã Closed hoặc PendingClose thì `ERR-STATE`. Hệ thống ghi `OpeningCash` mới, `UpdatedDate`, `UpdatedUser` và thêm đúng một dòng `ShiftOpeningEdit` (số cũ, số mới, `EditReason`, thời điểm, người sửa; chỉ ghi thêm) để báo cáo bàn giao ca in riêng các lần sửa tiền đầu ca (BR-M10-045); nhật ký của core giữ giá trị trước, giá trị sau và lý do; `ExpectedCash` đổi theo (BR-M10-010). OQ-M10-008 đã đóng. Từ hợp đồng 0.4.40 (D89, OQ-M10-031 đã đóng): chủ ca vẫn Sửa tiền đầu ca được sau lần Xem chênh lệch đầu (đếm mù chỉ cản việc xem số, không cản sửa) nhưng lần sửa ghi sau `Shift.FirstCountedAt` được đánh dấu "Ghi sau lần đếm đầu" ở khối 5c của báo cáo bàn giao ca và tính vào NA-13 (c) (BR-M10-094, BR-M10-095). Số mới bằng số hiện tại bị chặn "Số mới phải khác số hiện tại." và không ghi dòng `ShiftOpeningEdit`. | điều phối viên chốt 2026-11-14; D14; M2-09 |
| BR-M10-025 | PHẢI | Màn hình hiện ca chưa đóng của người dùng ở khách sạn đang chọn: giờ mở, thời gian đã mở, `OpeningCash`, cảnh báo quá 24 giờ (BR-M10-064); ca PendingClose thì thêm dòng "Ca đang chờ duyệt đóng". Chưa có ca thì hiện "Bạn chưa mở ca". MOD-10 KHÔNG giới hạn thời gian tối đa của một ca (OQ-M10-014 đã đóng) và KHÔNG hiện tiền mặt kỳ vọng ở màn này (BR-M10-065). | XF-12; GAP-28 |
| BR-M10-104 | PHẢI | Lưu số bàn giao lúc Mở ca và in số lệch (hợp đồng 0.4.43, D91; OQ-M10-039 đã đóng, mặc định theo D91). Khi có số bàn giao (BR-M10-022, BR-M10-092), lệnh Mở ca lưu `Shift.SuggestedOpeningCash` bằng số máy chủ tính lúc ghi (không lấy từ form) cùng `OpeningReason`; chưa có số bàn giao thì cột trống. Báo cáo bàn giao ca in ở khối 2 tiền đầu ca lúc mở (số cũ của lần Sửa tiền đầu ca đầu tiên nếu có sửa, nếu không là `OpeningCash`), số bàn giao `SuggestedOpeningCash` và số lệch bằng tiền đầu ca lúc mở trừ số bàn giao (âm là thiếu so với bàn giao) kèm `OpeningReason` (BR-M10-045), nên chênh lệch giao nhận không bị xoá khỏi sổ chỉ bằng một dòng lý do; các lần Sửa tiền đầu ca sau đó in riêng ở khối 5c. Giai đoạn 1 chỉ bắt lý do: không ngưỡng, không người thứ hai xác nhận và không sự kiện cho MOD-14; quản lý đối chiếu số lệch ở báo cáo. | XF-12 bước 1; SM-05; D91 |
| BR-M10-113 | PHẢI | Mở ca chọn ca định nghĩa (hợp đồng 0.4.46, D93). Hộp thoại Mở ca có ô Ca, không bắt buộc, liệt kê mọi ca định nghĩa Đang dùng của khách sạn theo thứ tự của BR-M10-110 cộng lựa chọn "Không chọn ca". Gợi ý: lúc mở hộp thoại, máy chủ lấy giờ H (giờ và phút theo giờ máy chủ UTC+7) và chọn sẵn ca Đang dùng có khoảng giờ chứa H; ca thường (`StartTime` nhỏ hơn `EndTime`) chứa H khi `StartTime` không lớn hơn H và H nhỏ hơn `EndTime`; ca qua nửa đêm chứa H khi H không nhỏ hơn `StartTime` hoặc H nhỏ hơn `EndTime` (BR-M10-109); nhiều ca cùng chứa H thì chọn ca đứng đầu theo thứ tự của BR-M10-110; không ca nào chứa H thì chọn "Không chọn ca". Người dùng đổi hoặc bỏ chọn được. Khách sạn chưa có ca Đang dùng: ô Ca hiện "Chưa có danh mục ca" và Mở ca không bị ảnh hưởng. Lệnh Mở ca mang `ShiftDefinitionId` tuỳ chọn; khi có, máy chủ kiểm mã thuộc `HotelId` của lệnh (sai khách sạn thì từ chối theo BR-M10-001) và `IsActive` true, nếu không thì chặn "Ca đã chọn không còn dùng. Hãy chọn ca khác." và không mở ca; hợp lệ thì ghi vào `Shift.ShiftDefinitionId`, bất biến sau Mở ca (không có lệnh sửa, OQ-M10-045). KHÔNG so giờ mở ca (`OpenedAt`) hay giờ đóng ca với khoảng giờ của ca đã chọn: chọn ca Đêm lúc 10:00 vẫn mở được. Ngừng dùng hay sửa ca định nghĩa sau đó không đổi ca đã mở (BR-M10-111, BR-M10-112). | XF-12 bước 1; mục 2.3 hợp đồng (`ShiftDefinition`, `Shift.ShiftDefinitionId`); D93 |

#### Luồng
Không áp dụng luồng chuẩn LF-M10-01 và LF-M10-02: Mở ca không tính số liệu thu chi. Luồng mở ca:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Mở ca với khách sạn đã chọn | Hệ thống đọc ca chưa đóng của người dùng; chưa có ca: hiện "Bạn chưa mở ca" và nút Mở ca; đã có ca: hiện thông tin ca (BR-M10-025) |
| 2 | Người dùng | Bấm Mở ca | Hộp thoại hiện ô Tiền mặt đầu ca có sẵn `SuggestedOpeningCash` nếu có (BR-M10-022) và ô Ca với ca gợi ý theo giờ hiện tại (BR-M10-113); người dùng đã có ca chưa đóng thì nút Mở ca khoá (BR-M10-021) |
| 3 | Người dùng | Nhập `OpeningCash`; khi khác số bàn giao thì nhập `OpeningReason`; chọn hoặc bỏ chọn ca (tuỳ chọn); ghi chú tuỳ chọn; bấm Xác nhận mở ca | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại; số tiền sai hoặc thiếu lý do: nút khoá và hiện thông điệp (BR-M10-020, BR-M10-022) |
| 4 | Hệ thống | Mở TX-14; lấy khoá chia sẻ `TimeSystem` nếu khách sạn có dòng này | Đóng ngày đang giữ khoá độc quyền thì chờ (BR-M10-023) |
| 5 | Hệ thống | Kiểm người dùng chưa có ca chưa đóng ở khách sạn; khi CF-44 bật, lấy khoá độc quyền theo phạm vi các dòng `Shift` của khách sạn rồi kiểm thêm khách sạn không còn ca chưa đóng của người khác | Người dùng đã có ca: chặn "Bạn đang có ca chưa đóng từ [giờ mở]. Hãy đóng ca đó trước khi mở ca mới."; CF-44 bật và còn ca chưa đóng của người khác: chặn "Còn ca chưa đóng của [người dùng] từ [giờ mở]. Khách sạn dùng một két chung, hãy đóng ca đó trước khi mở ca mới."; không ghi gì (BR-M10-021, BR-M10-092) |
| 6 | Hệ thống | Ghi dòng `Shift` (BR-M10-019) kèm `SuggestedOpeningCash` do máy chủ tính (BR-M10-104) và `ShiftDefinitionId` đã kiểm (BR-M10-113); core ghi nhật ký (BR-M10-016) | Lỗi ghi: không ghi gì (BR-M10-015) |
| 7 | Hệ thống | Commit | Hộp thoại đóng, màn hình hiện ca vừa mở; từ lúc này giao dịch tiền mặt của người dùng được gắn vào ca (M10-F07) |

Luồng sửa tiền đầu ca:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sửa tiền đầu ca | Hộp thoại hiện `OpeningCash` hiện tại; nút ẩn khi ca PendingClose (BR-M10-024) |
| 2 | Người dùng | Nhập `OpeningCash` mới và `EditReason`, bấm Xác nhận sửa | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại; thiếu lý do hoặc số sai: khoá nút (BR-M10-020, BR-M10-024) |
| 3 | Hệ thống | Mở TX-14; lấy khoá độc quyền dòng `Shift`; kiểm `Status` 0 | Ca đã Closed hoặc PendingClose: `ERR-STATE` |
| 4 | Hệ thống | Ghi `OpeningCash`, `UpdatedDate`, `UpdatedUser` và thêm một dòng `ShiftOpeningEdit`; core ghi nhật ký trước, sau và lý do | Lỗi ghi: không đổi gì |
| 5 | Hệ thống | Commit | Màn hình hiện `OpeningCash` mới |

#### Hậu điều kiện
Sau Mở ca thành công: có thêm một dòng `Shift` `Status` 0 của người dùng ở khách sạn (kèm `SuggestedOpeningCash` khi có số bàn giao và `ShiftDefinitionId` khi có chọn ca); GATE-09 và GATE-07 cho người dùng ghi và huỷ giao dịch tiền mặt và gắn `ShiftId` của ca; VW-11 trả ca này là ca đang mở; core có nhật ký. Sau Sửa tiền đầu ca thành công: `OpeningCash` đổi, `ExpectedCash` đổi theo, có thêm một dòng `ShiftOpeningEdit`, core giữ giá trị trước, sau và lý do. Sau khi bị chặn hoặc lỗi: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M10-001, AC-M10-002, AC-M10-003, AC-M10-004, AC-M10-005, AC-M10-006, AC-M10-007, AC-M10-008, AC-M10-064, AC-M10-065, AC-M10-066, AC-M10-100, AC-M10-101, AC-M10-102, AC-M10-114, AC-M10-118, AC-M10-127, AC-M10-128, AC-M10-126, AC-M10-156, AC-M10-157.

#### Nguồn
`QUYET_DINH_CAN_CHOT.md` QĐ #2; `M14_VanHanhThucChien.md` mục 1 điểm 1 (ca làm việc, tiền mặt đầu ca); hợp đồng luồng XF-12 bước 1, SM-05, TX-14, INV-18, GAP-28; `LO_TRINH_TRIEN_KHAI.md` (lộ trình cũ xếp ca ở Giai đoạn 2, lệch với QĐ #2; đã chốt Giai đoạn 1, OQ-M10-015 đã đóng). Bản cũ không có chức năng này: không có màn hình, mã hay bảng. Nút Sửa tiền đầu ca, số bàn giao, đếm mù và mọi thông điệp là thiết kế mới của người viết, đã được điều phối viên chốt. Bản 0.4.0: gợi ý tiền đầu ca theo chính người mở ca (hợp đồng XF-12 bước 1 và SM-05, phát hiện review M2-18); lần sửa tiền đầu ca lưu ở `ShiftOpeningEdit` để báo cáo in riêng (phát hiện review M2-09, quyết định D34). Bản 0.8 (hợp đồng 0.4.43, D91, đợt sửa R10): lưu số bàn giao lúc Mở ca (BR-M10-104), chặn Mở ca khi CF-44 bật còn ca của người khác (BR-M10-092).

