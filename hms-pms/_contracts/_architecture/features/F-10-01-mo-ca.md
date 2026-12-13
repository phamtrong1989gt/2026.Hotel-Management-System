---
id: F-10-01
name: Mở ca
module: ShiftCash
module_no: 10
actor: THU_NGAN — Thu ngân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.3 §3 K26, doc/modules/MOD-10_ca-lam-viec/04_F01_mo-ca.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/06_tich-hop.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F01.md, A-09, A-10, A-28, A-29, A-30, A-59, A-60, A-62, A-67, A-72, Q-62, Q-66, Q-67, DC-08, TX-14, INV-18, XF-12, SM-05, CF-31, CF-44, CF-45, OQ-M10-045]
tables:
  - sql-table/Shift.sql | doc-ghi
  - sql-table/ShiftOpeningEdit.sql | ghi
  - sql-table/ShiftSetting.sql | chi-doc
  - sql-table/ShiftDefinition.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EShiftStatus, EProcessLogAction]
open: []
---

# F-10-01 — Mở ca

## Mục tiêu
Cho thu ngân (hoặc lễ tân, luồng phẳng) mở ca làm việc với số tiền mặt đầu ca, để mọi giao dịch tiền mặt của người đó trong ca được gắn vào ca và đối soát lúc đóng ca. Hộp Mở ca gợi ý tiền đầu ca theo số bàn giao của ca đã đóng gần nhất, có ô chọn ca định nghĩa (tuỳ chọn, gợi ý theo giờ hiện tại, không ràng buộc giờ); khi ca còn mở, chủ ca sửa được tiền đầu ca kèm lý do. Màn hình cũng cho người dùng xem ca chưa đóng của mình.

Chức năng này là chức năng của MỘT key ở luồng 3 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.3 và §3), tác nhân Thu ngân (`THU_NGAN`, A-28):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K26** | Mở ca | `OpenShift` | — → `CA.Mo` (`Shift.Status` 0, `Open`) | `Shift/Open` |

Hai việc phụ của chức năng KHÔNG là key (A-30): xem ca của tôi (`M10-F01-VIEW`, chỉ xem) và Sửa tiền đầu ca (`M10-F01-EDIT_OPENING`, đổi dữ liệu của ca `CA.Mo`, giữ nguyên trạng thái, không có giá trị riêng ở `EProcessLogAction`). Việc ghi khoản nộp két / chi tiền mặt thuộc F-10-08; đóng ca thuộc F-10-02; danh mục ca định nghĩa thuộc F-10-09; ngưỡng và tham số CF-44, CF-45 thuộc F-10-06.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; quyền theo `Controller/Action` ở SSO (A-09; luồng phẳng D12). SRS ghi tác nhân Lễ tân và Thu ngân, tệp luồng chốt Thu ngân (A-28): chưa lệch hành vi vì luồng phẳng.
- Khách sạn đang mở đã chọn (A-10); chọn rồi không đổi trong lúc làm việc.
- Mở ca: người dùng chưa có ca chưa đóng (`Status` 0 hoặc 2) ở khách sạn này; khi CF-44 bật, khách sạn còn không có ca chưa đóng của người khác. Mở ca KHÔNG cần ngày hệ thống của khách sạn.
- Sửa tiền đầu ca: người dùng có ca `Status` 0 (`CA.Mo`) ở khách sạn này.
- Tên người dùng để hiển thị (chủ ca của thông điệp chặn CF-44) lấy từ lõi theo `UserId`.

## Luồng chính
**Xem ca của tôi** (M10-F01-VIEW)
1. Người dùng mở màn Mở ca: hệ thống đọc ca chưa đóng của người dùng ở khách sạn đang mở (thao tác chỉ xem).
2. Chưa có ca: hiện "Bạn chưa mở ca" và nút Mở ca. Đã có ca: hiện trạng thái, giờ mở, thời gian đã mở, tiền mặt đầu ca, tên ca định nghĩa (trống thì "Không chọn ca"); ca PendingClose thêm dòng "Ca đang chờ duyệt đóng"; ca mở quá `MaxShiftHours` giờ thêm cảnh báo. Màn KHÔNG hiện tiền mặt kỳ vọng (đếm mù).

**Mở ca — key K26 `OpenShift` (— → `CA.Mo`)** (M10-F01-OPEN)
1. Người dùng bấm Mở ca: hộp thoại mở với ô Tiền mặt đầu ca điền sẵn số bàn giao `SuggestedOpeningCash` (nếu có), ô Ca chọn sẵn ca chứa giờ hiện tại (nếu có); giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Người dùng nhập hoặc sửa Tiền mặt đầu ca; khi số khác số bàn giao thì nhập Lý do khác số bàn giao; chọn hoặc bỏ chọn ca; ghi chú tuỳ chọn; bấm Xác nhận mở ca (khoá khi form chưa hợp lệ hoặc đang xử lý).
3. Máy chủ kiểm đầu vào (R-10-01-22), tra `RequestId` ở `CommandRequest` (đã Thành công thì trả kết quả cũ, không ghi lần hai), mở TX-14 và lấy khoá chia sẻ `TimeSystem` (chờ quá CF-31 cộng 5 giây thì `ERR-BUSY`: giữ hộp, không ghi).
4. Trong TX-14: kiểm người dùng chưa có ca chưa đóng ở khách sạn; khi CF-44 bật, lấy khoá độc quyền theo phạm vi các dòng `Shift` của khách sạn rồi kiểm thêm khách sạn không còn ca chưa đóng của người khác; kiểm ca định nghĩa (cùng khách sạn, đang dùng).
5. Hợp lệ: ghi `Shift` ở `Status` 0 kèm `SuggestedOpeningCash` do máy chủ tính lúc ghi; lõi ghi nhật ký với hành động `OpenShift`; commit; lưu kết quả Thành công theo `RequestId`.
6. Hộp thoại đóng, màn hình hiện ca vừa mở. Từ lúc này giao dịch tiền mặt của người dùng được gắn vào ca (MOD-08 gắn `ShiftId` sau khi kiểm tra của F-10-07 trả mã ca).
7. Bị chặn hoặc lỗi: giữ hộp và mọi giá trị đã nhập, hiện thông điệp ở đầu thân hộp, không ghi gì; hai lệnh cùng lúc của một người chỉ MỘT lệnh tạo ca.

**Sửa tiền đầu ca** (M10-F01-EDIT_OPENING; không là key)
1. Chủ ca bấm Sửa tiền đầu ca (nút ẩn khi ca PendingClose): hộp thoại hiện tiền đầu ca hiện tại; giao diện sinh `RequestId` mới.
2. Nhập Tiền mặt đầu ca mới (khác số hiện tại) và Lý do, bấm Xác nhận sửa.
3. Máy chủ tra `RequestId`, mở TX-14, lấy khoá chia sẻ `TimeSystem` rồi khoá độc quyền dòng `Shift`, kiểm ca còn `Status` 0 (Closed hoặc PendingClose thì `ERR-STATE`).
4. Hợp lệ: ghi `OpeningCash` mới, `UpdatedDate`, `UpdatedUser`; thêm đúng một dòng `ShiftOpeningEdit`; lõi ghi nhật ký giá trị trước, sau và lý do; commit. Màn hình hiện tiền đầu ca mới; tiền mặt kỳ vọng của ca đổi theo ở lần tính kế tiếp (F-10-02).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-01-1 | Chức năng thuộc key K26 `OpenShift`, tác nhân `THU_NGAN`, trạng thái — → `CA.Mo`; mỗi lần Mở ca thành công ghi nhật ký với đúng hành động `OpenShift`; quyền `Shift/Open`; `CA.Mo` ứng với `Shift.Status` 0 (`Open`). | 16_NEW_BusinessFlow §3 K26, A-28, A-29, BR-M10-003 |
| R-10-01-2 | Sửa tiền đầu ca và xem ca của tôi KHÔNG là key: Sửa tiền đầu ca đổi dữ liệu của ca `CA.Mo`, giữ trạng thái và không có giá trị riêng ở `EProcessLogAction`; hai thao tác này dùng quyền `Shift/EditOpening` và `Shift/Current` [AI đề xuất tên quyền]. | A-30, BR-M10-024, 16_NEW_BusinessFlow §3 |
| R-10-01-3 | Mọi lệnh chỉ xử lý khách sạn đang mở; `HotelId` của `Shift` ghi lúc mở và bất biến; máy chủ đối chiếu `HotelId` của ca và của ca định nghĩa (`ShiftDefinitionId`) với `HotelId` của lệnh, từ chối khi sai kể cả gọi thẳng API; không có khoá ngoại vật lý nên ràng buộc chéo bảng do máy chủ kiểm. | BR-M10-001, A-10, A-60, A-62 |
| R-10-01-4 | Ca là một phiên của đúng MỘT người dùng (chủ ca) với tiền mặt của mình tại MỘT khách sạn: `UserId` là người đang đăng nhập, không chọn được người khác và bất biến. Ca độc lập với ngày kinh doanh: Mở ca KHÔNG yêu cầu và KHÔNG so ngày hệ thống, nên không có `ERR-DAY`. Từ A-175 (decisions Shift #43) máy chủ CHÉP ngày hệ thống lúc Mở ca vào `Shift.BusinessDate` (và lúc đóng vào `ClosedBusinessDate`) CHỈ để hiển thị «ngày hệ thống + giờ»; không so, không chặn, trống nếu khách sạn chưa có ngày hệ thống. | BR-M10-002, BR-M10-019, BR-M10-015 |
| R-10-01-5 | Mở ca tạo đúng MỘT dòng `Shift` ở `Status` 0 (`CA.Mo`); `OpenedAt` là giờ máy chủ lúc xác nhận theo giờ Việt Nam UTC+7 (không lấy từ máy khách, không có cột múi giờ); các cột đóng ca để trống, `RecountCount` bằng 0, `ThresholdAtCloseSet` bằng 0. | BR-M10-006, BR-M10-019, Shift.sql |
| R-10-01-6 | Tối đa MỘT ca chưa đóng (`Status` 0 hoặc 2) cho mỗi (`HotelId`, `UserId`): người dùng đã có ca chưa đóng ở khách sạn này thì Mở ca bị chặn "Bạn đang có ca chưa đóng từ [giờ mở]. Hãy đóng ca đó trước khi mở ca mới." và nút Mở ca khoá; cùng người có ca chưa đóng ở khách sạn khác vẫn mở được, mỗi khách sạn một ca. | BR-M10-004, BR-M10-021, INV-18, AC-M10-003 |
| R-10-01-7 | Chỉ mục duy nhất lọc `UX_Shift_HotelId_UserId_Open` (`Status` khác 1) là chốt cuối: hai lệnh Mở ca cùng lúc của một người với hai `RequestId` khác nhau chỉ MỘT lệnh tạo ca; lệnh còn lại nhận `ERR-STATE` kèm thông điệp của R-10-01-6 và không tạo ca thứ hai. | BR-M10-004, AC-M10-101, Shift.sql |
| R-10-01-8 | `OpeningCash` bắt buộc, số nguyên đồng từ 0 trở lên, tối đa 13 chữ số, bằng 0 hợp lệ; lưu `decimal(15,2)`. Sai (thiếu, âm, có phần thập phân, không phải số, quá 13 chữ số) thì khoá nút Xác nhận mở ca và hiện "Tiền mặt đầu ca phải là số nguyên từ 0 trở lên."; máy chủ kiểm lại độc lập với giao diện. | BR-M10-007, BR-M10-020, BR-M10-103, AC-M10-002 |
| R-10-01-9 | Khi CF-44 Tắt (dòng `ShiftSetting` đã lưu giá trị Tắt; chưa có dòng thì CF-44 là Bật từ decisions #49): số bàn giao `SuggestedOpeningCash` là `CountedCash` của ca Closed có `ClosedAt` lớn nhất của CHÍNH người mở ca ở khách sạn đang mở (mọi ca Closed đều có `CountedCash`, kể cả đóng cưỡng bức); người đó chưa có ca Closed thì để trống, kể cả khi người khác đã có. | BR-M10-022, BR-M10-092, AC-M10-004, AC-M10-066 |
| R-10-01-10 | Khi CF-44 bật: `SuggestedOpeningCash` là `CountedCash` của ca Closed có `ClosedAt` lớn nhất của KHÁCH SẠN, của bất kỳ người nào kể cả đóng cưỡng bức; hai ca cùng `ClosedAt` thì lấy ca có `Id` lớn nhất; khách sạn chưa có ca Closed thì trống; hộp Mở ca hiện thêm dòng chỉ đọc "Số đếm của ca Closed gần nhất: [số tiền], ca của [người], đóng lúc [giờ]". | BR-M10-092, AC-M10-100, AC-M10-128 |
| R-10-01-11 | Khi CF-44 bật, Mở ca bị chặn nếu khách sạn còn ca chưa đóng (Open hoặc PendingClose) của người khác: "Còn ca chưa đóng của [người dùng] từ [giờ mở]. Khách sạn dùng một két chung, hãy đóng ca đó trước khi mở ca mới." và nút Mở ca khoá; lệnh Mở ca lấy khoá độc quyền theo phạm vi các dòng `Shift` của khách sạn (sau khoá chia sẻ `TimeSystem`) để hai lệnh cùng lúc chỉ một lệnh qua. Ca đã mở trước khi bật CF-44 giữ nguyên; đổi CF-44 chỉ áp cho lần Mở ca kế tiếp. | BR-M10-092, BR-M10-015, OQ-M10-038 (đã đóng), OQ-M10-040 (đã đóng) |
| R-10-01-12 | Ô `OpeningCash` mặc định bằng `SuggestedOpeningCash` khi có (sửa được; nút Dùng số bàn giao điền lại số này). Khi có số bàn giao và số nhập khác số đó thì `OpeningReason` bắt buộc 1 đến 500 ký tự, thiếu thì khoá nút và hiện "Tiền đầu ca khác số bàn giao [số], vui lòng nhập lý do."; chưa có số bàn giao thì không cần lý do và ô lý do không hiện. | BR-M10-022, BR-M10-092, BR-M10-103 |
| R-10-01-13 | Máy chủ tự tính `SuggestedOpeningCash` lúc ghi (KHÔNG lấy từ form) và lưu vào `Shift.SuggestedOpeningCash` cùng `OpeningReason`; chưa có số bàn giao thì cột trống. Giai đoạn 1 chỉ bắt lý do: không ngưỡng, không người thứ hai xác nhận, không sự kiện cho MOD-14; số lệch (tiền đầu ca lúc mở trừ số bàn giao) do báo cáo bàn giao ca in (F-10-05). | BR-M10-104, OQ-M10-039 (đã đóng), AC-M10-127 |
| R-10-01-14 | Ô chọn ca (`ShiftDefinitionId`) là tuỳ chọn: liệt kê mọi ca định nghĩa Đang dùng (`IsActive` true) của khách sạn theo `Order` tăng dần, rồi `StartTime` tăng dần, rồi `Id` tăng dần (danh mục ca ở F-10-09), cộng lựa chọn "Không chọn ca"; khách sạn chưa có ca Đang dùng thì ô hiện "Chưa có danh mục ca" và Mở ca không bị ảnh hưởng. | BR-M10-113, BR-M10-110, AC-M10-157 |
| R-10-01-15 | Ca chọn sẵn theo giờ H (giờ và phút theo giờ máy chủ UTC+7 lúc mở hộp): ca thường (`StartTime` nhỏ hơn `EndTime`) chứa H khi `StartTime` không lớn hơn H và H nhỏ hơn `EndTime`; ca qua nửa đêm chứa H khi H không nhỏ hơn `StartTime` hoặc H nhỏ hơn `EndTime`; nhiều ca cùng chứa H thì chọn ca đứng đầu theo thứ tự của R-10-01-14; không ca nào chứa H thì "Không chọn ca"; người dùng đổi hoặc bỏ chọn được. | BR-M10-113, BR-M10-109, AC-M10-156 |
| R-10-01-16 | Lệnh Mở ca mang `ShiftDefinitionId` tuỳ chọn: máy chủ kiểm mã thuộc `HotelId` của lệnh (sai thì từ chối theo R-10-01-3) và `IsActive` true lúc Mở ca, không thì chặn "Ca đã chọn không còn dùng. Hãy chọn ca khác." và không mở ca; hợp lệ thì ghi vào `Shift.ShiftDefinitionId`, BẤT BIẾN sau Mở ca (không có lệnh sửa). | BR-M10-113, OQ-M10-045, A-62 |
| R-10-01-17 | KHÔNG so giờ mở ca (`OpenedAt`) hay giờ đóng ca với khoảng giờ của ca đã chọn (chọn ca Đêm lúc 10:00 vẫn mở được); sửa hoặc ngừng dùng ca định nghĩa sau đó không đổi ca đã mở. | BR-M10-113, BR-M10-111, BR-M10-112 |
| R-10-01-18 | Mở ca chạy trong TX-14: lấy khoá chia sẻ dòng `TimeSystem` của khách sạn (nếu có) TRƯỚC khi kiểm R-10-01-6 và ghi `Shift`, giữ tới hết giao dịch, nên Mở ca và Đóng ngày không xen vào nhau (ca mở đồng thời với Đóng ngày thuộc đúng một phía của thời điểm Close); hoặc mọi bước thành công hoặc không đổi gì. | BR-M10-015, BR-M10-023, TX-14, AC-M10-005 |
| R-10-01-19 | Lệnh chờ khoá chia sẻ `TimeSystem` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ quá thời hạn (CF-31 giây cộng 5 giây; MOD-10 đọc `Hotel.GateRunTimeoutSeconds`, trống đọc 60) thì nhận `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì, hộp thoại và `RequestId` giữ nguyên. | BR-M10-015, BR-M10-014, CF-31, AC-M10-118 |
| R-10-01-20 | Mọi lệnh ghi của chức năng (Mở ca, Sửa tiền đầu ca) mang `RequestId` do giao diện sinh MỘT lần khi mở hộp thoại và giữ khi bấm lại, gửi lại hoặc tải lại. Máy chủ tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC khi so trạng thái và trước khi lấy khoá độc quyền: gửi lại sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`: "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."), không ghi lần hai. | BR-M10-014, DC-08, INV-19 |
| R-10-01-21 | Chỉ kết quả Thành công và `ERR-STATE` được lưu theo `RequestId`; `ERR-BUSY` và mọi từ chối khác (đã có ca chưa đóng ở bước kiểm, CF-44 chặn, ca định nghĩa không còn dùng, đầu vào sai) KHÔNG lưu nên gửi lại sau khi sửa lỗi hoặc sau khi khoá nhả vẫn chạy được; sau `ERR-STATE` giao diện sinh `RequestId` mới. | BR-M10-014, DC-08 |
| R-10-01-22 | Máy chủ kiểm đầu vào độc lập với giao diện, chạy trước khi lấy khoá của TX-14: `OpeningCash`, `NewOpeningCash` là số nguyên đồng từ 0, tối đa 13 chữ số; `OpeningReason`, `EditReason` bỏ khoảng trắng đầu cuối rồi đếm, từ 1 đến 500 ký tự (chuỗi toàn khoảng trắng coi là trống); `OpenNote` tối đa 500 ký tự, quá thì "Ghi chú tối đa 500 ký tự."; sai thì từ chối kèm thông điệp của chính trường và không ghi gì. | BR-M10-103, DC-11 |
| R-10-01-23 | Mở ca và Sửa tiền đầu ca sinh nhật ký thao tác do lõi ghi cùng giao dịch, kèm `HotelId`, người thực hiện và thời điểm; Mở ca có tiền đầu ca khác số bàn giao kèm lý do; Sửa tiền đầu ca kèm giá trị trước, giá trị sau và lý do. Nhật ký đổi giá trị ghi vào `adm.Log` của lõi, MỘT dòng mỗi trường đổi ("trường: cũ → mới"), `ObjectType` / `ObjectId` là chức năng / bản ghi `Shift`, `DepartmentId` là khách sạn; không có bảng `AuditLog`; lõi từ chối ghi thì giao dịch hoàn tác. | BR-M10-016, A-67, D14 |
| R-10-01-24 | Chức năng KHÔNG chứa cột cá nhân của `Customer` nên nhật ký ghi đầy đủ "cũ → mới" của `OpeningCash`, `OpeningReason`, `OpenNote`; tên chủ ca hiển thị lấy từ lõi theo `UserId`, không chép vào bảng của PMS. | Q-62 (điểm 1 không áp dụng), A-67 [AI đề xuất] |
| R-10-01-25 | Sửa tiền đầu ca chỉ cho chủ ca và chỉ khi `Status` 0: ca PendingClose không sửa được (nút ẩn, gọi thẳng API nhận `ERR-STATE`), ca Closed nhận `ERR-STATE`; lệnh chạy trong TX-14 với khoá độc quyền dòng `Shift`. | BR-M10-024, BR-M10-005, AC-M10-006 |
| R-10-01-26 | `EditReason` bắt buộc từ 1 đến 500 ký tự, thiếu thì khoá nút Xác nhận sửa và hiện "Vui lòng nhập lý do sửa tiền đầu ca."; số mới phải khác số hiện tại, bằng thì chặn "Số mới phải khác số hiện tại." và KHÔNG ghi dòng `ShiftOpeningEdit`. | BR-M10-024, BR-M10-020, AC-M10-102 |
| R-10-01-27 | Sửa hợp lệ thì ghi `Shift.OpeningCash` mới, `UpdatedDate`, `UpdatedUser` và thêm đúng MỘT dòng `ShiftOpeningEdit` (số cũ, số mới, `EditReason`, `CreatedDate`, `CreatedUser` là người sửa); `ShiftOpeningEdit` chỉ ghi thêm, không sửa, không xoá; tiền mặt kỳ vọng của ca đổi theo ở lần tính kế tiếp. | BR-M10-024, BR-M10-010, INV-01, ShiftOpeningEdit.sql |
| R-10-01-28 | Chủ ca vẫn Sửa tiền đầu ca được sau lần Xem chênh lệch đầu (đếm mù chỉ cản việc xem số, không cản sửa); lần sửa có `CreatedDate` sau `Shift.FirstCountedAt` được báo cáo bàn giao ca (F-10-05) đánh dấu "Ghi sau lần đếm đầu" và tính vào kiểm NA-13 (c) của Đóng ngày; dấu này tính ra khi hiển thị, không lưu cột. | BR-M10-024, BR-M10-094, BR-M10-095, OQ-M10-031 (đã đóng) |
| R-10-01-29 | Màn hình hiện ca chưa đóng của người dùng ở khách sạn đang mở: trạng thái, giờ mở, thời gian đã mở, `OpeningCash`, tên ca định nghĩa (trống thì "Không chọn ca"); ca PendingClose thêm dòng "Ca đang chờ duyệt đóng"; chưa có ca thì "Bạn chưa mở ca" kèm nút Mở ca. MOD-10 KHÔNG giới hạn thời gian tối đa của một ca. | BR-M10-025, AC-M10-007, OQ-M10-014 (đã đóng) |
| R-10-01-30 | Ca chưa đóng có `OpenedAt` cách giờ hiện tại hơn `ShiftSetting.MaxShiftHours` giờ (CF-45; trống hoặc chưa có dòng đọc 24) thì màn hiện cảnh báo "Ca đã mở quá [n] giờ, hãy đóng ca."; cảnh báo KHÔNG chặn Mở ca hay thao tác nào. | BR-M10-064, BR-M10-097 |
| R-10-01-31 | Đếm mù: màn Mở ca KHÔNG hiện và máy chủ KHÔNG trả `ExpectedCash`, `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `Difference` của ca chưa đóng cho chủ ca, kể cả sau khi đã Xem chênh lệch; các số này chỉ có ở kết quả lệnh Xem chênh lệch của F-10-02. **Đổi 2026-12-11 (dev chốt, decisions Shift #38):** tiền mặt kỳ vọng của ca đang mở ĐƯỢC trả và hiện cho chủ ca ở «Ca của tôi» (khối đóng ca); các số còn lại giữ như cũ. | BR-M10-065, BR-M10-025 |
| R-10-01-32 | Mở ca KHÔNG ghi `Transaction`, không chuyển tiền giữa các ca và không phát sự kiện. Từ lúc có ca `Status` 0, MOD-08 gắn `ShiftId` của ca vào giao dịch tiền mặt của chủ ca qua kiểm tra GATE-09 và GATE-07 do F-10-07 đăng ký; MOD-10 không ghi, sửa hay gỡ `Transaction.ShiftId`. | BR-M10-017, BR-M10-008, GATE-09, GATE-07 |
| R-10-01-33 | Ca Closed bất biến: không sửa tiền đầu ca, không mở lại; sửa sai bằng giao dịch mới ở ca đang mở. | BR-M10-005, INV-01, INV-18 |
| R-10-01-34 | Bốn cột kiểm toán của `Shift` khi Mở ca: `CreatedDate` (giờ máy chủ UTC+7), `CreatedUser` bằng `UserId` (CHECK `CK_Shift_CreatedUser`), `UpdatedDate` và `UpdatedUser` trống cho tới lần sửa tiền đầu ca hoặc lần đóng đầu tiên. | A-59, BR-M10-019, Shift.sql |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `OpeningCash` thiếu, âm, có phần thập phân, quá 13 chữ số | AMOUNT_INVALID | "Tiền mặt đầu ca phải là số nguyên từ 0 trở lên.", khoá nút, không ghi |
| Tiền đầu ca khác số bàn giao mà thiếu `OpeningReason` | OPENING_REASON_REQUIRED | "Tiền đầu ca khác số bàn giao [số], vui lòng nhập lý do.", khoá nút, không ghi |
| `OpenNote` quá 500 ký tự; lý do quá 500 ký tự | LENGTH | "Ghi chú tối đa 500 ký tự." hoặc câu độ dài dưới ô, không ghi |
| Người dùng đã có ca chưa đóng (phát hiện ở bước kiểm) | ALREADY_OPEN [AI đề xuất tên mã] | "Bạn đang có ca chưa đóng từ [giờ mở]. Hãy đóng ca đó trước khi mở ca mới."; nút Mở ca khoá; KHÔNG lưu theo `RequestId` |
| Hai lệnh Mở ca cùng lúc vi phạm `UX_Shift_HotelId_UserId_Open` | ERR-STATE | Cùng thông điệp trên; lưu theo `RequestId`; giao diện sinh `RequestId` mới; không có ca thứ hai |
| CF-44 bật và còn ca chưa đóng của người khác | SHARED_DRAWER_BUSY [AI đề xuất tên mã] | "Còn ca chưa đóng của [người dùng] từ [giờ mở]. Khách sạn dùng một két chung, hãy đóng ca đó trước khi mở ca mới."; nút Mở ca khoá; không lưu theo `RequestId` |
| Ca định nghĩa đã ngừng dùng | SHIFT_DEFINITION_INACTIVE [AI đề xuất tên mã] | "Ca đã chọn không còn dùng. Hãy chọn ca khác.", không mở ca |
| Ca hoặc ca định nghĩa thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH [AI đề xuất tên mã] | Từ chối ở máy chủ, không ghi |
| Chờ khoá `TimeSystem` quá (CF-31 cộng 5 giây) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp và `RequestId`; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên.", không ghi lần hai |
| Sửa tiền đầu ca: ca đã Closed hoặc PendingClose | ERR-STATE | "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; lưu theo `RequestId`; tải lại màn |
| Sửa tiền đầu ca: thiếu `EditReason` | EDIT_REASON_REQUIRED | "Vui lòng nhập lý do sửa tiền đầu ca.", khoá nút, không ghi |
| Sửa tiền đầu ca: số mới bằng số hiện tại | NEW_EQUALS_OLD [AI đề xuất tên mã] | "Số mới phải khác số hiện tại.", không ghi `ShiftOpeningEdit` |
| Sửa tiền đầu ca khi người dùng không có ca chưa đóng | CA_CHUA_MO [AI đề xuất; đổi từ NO_OPEN_SHIFT theo C2, Q-73] | "Bạn chưa mở ca", không ghi |
| Sửa tiền đầu ca của ca người khác (gọi thẳng API) | NOT_OWNER [AI đề xuất tên mã] | Từ chối ở máy chủ, không ghi |
| Người dùng không có quyền `Shift/Open` hoặc `Shift/EditOpening` | FORBIDDEN [AI đề xuất] | Không dùng được nút; gọi thẳng API bị từ chối |
| Lõi từ chối ghi nhật ký | LOG_FAILED [AI đề xuất tên mã] | Hoàn tác giao dịch; "Mở ca không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." [AI đề xuất câu chữ] |

## Phạm vi dữ liệu & quyền
- Người dùng chỉ thấy và làm việc trên ca CỦA CHÍNH MÌNH ở khách sạn đang mở (`UserId` bằng người đăng nhập); không thấy ca của người khác ở màn này (danh sách ca của mọi người thuộc F-10-05). Ngoại lệ có tên: khi CF-44 bật, thông điệp chặn và dòng số bàn giao nêu tên chủ ca, giờ mở / giờ đóng và số đếm của ca khác.
- Không thấy dữ liệu của khách sạn khác (A-10); máy chủ từ chối khi `HotelId` của lệnh lệch (R-10-01-3).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K26 `Shift/Open`. Thao tác không phải key: xem ca của tôi `Shift/Current` và Sửa tiền đầu ca `Shift/EditOpening` [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M10-F01-VIEW, M10-F01-OPEN, M10-F01-EDIT_OPENING.
- Giai đoạn 1 luồng phẳng (D12): chưa chặn vai nào; SRS cho cả lễ tân dùng chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Shift` | SELECT | `Id`, `HotelId`, `UserId`, `Status`, `OpenedAt`, `OpeningCash`, `ShiftDefinitionId` — ca chưa đóng của người dùng (xem ca, kiểm R-10-01-6); khi CF-44 bật: ca chưa đóng của khách sạn (`UserId`, `OpenedAt`); `ClosedAt`, `CountedCash`, `UserId` của ca Closed gần nhất — tính số bàn giao (chỉ mục `IX_Shift_HotelId_Status_ClosedAt`); khoá độc quyền theo phạm vi các dòng của khách sạn khi CF-44 bật |
| `Shift` | INSERT | `HotelId`, `UserId`, `Status` (0), `OpenedAt`, `OpeningCash`, `OpeningReason`, `OpenNote`, `SuggestedOpeningCash`, `ShiftDefinitionId`, `CreatedDate`, `CreatedUser`; `RecountCount` và `ThresholdAtCloseSet` lấy mặc định; cột đóng ca để trống |
| `Shift` | UPDATE | `OpeningCash`, `UpdatedDate`, `UpdatedUser` — chỉ khi Sửa tiền đầu ca, giữ khoá độc quyền dòng; không đổi `Status` |
| `ShiftOpeningEdit` | INSERT | `HotelId`, `ShiftId`, `OldOpeningCash`, `NewOpeningCash`, `EditReason`, `CreatedDate`, `CreatedUser` — đúng một dòng mỗi lần sửa; chỉ ghi thêm |
| `ShiftSetting` | SELECT | `SharedCashDrawer` (CF-44), `MaxShiftHours` (CF-45); chưa có dòng đọc là Bật (một két chung, từ decisions #49) và 24 (CR-07) |
| `ShiftDefinition` | SELECT | `Id`, `HotelId`, `Name`, `StartTime`, `EndTime`, `IsActive`, `Order` — liệt kê ô Ca, tính ca chọn sẵn, kiểm ca khi mở |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem` |
| `TimeSystem` | SELECT (khoá chia sẻ) | Chỉ lấy khoá chia sẻ dòng của khách sạn trong TX-14, không đọc cột để trả ra, không so ngày hệ thống |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT | Nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng TX-14; lỗi ghi thì hoàn tác |

Mọi bảng chức năng này dùng đã có tệp ở `sql-table/`; chức năng này không đụng hoá đơn (MOD-09), thông báo (MOD-14) hay báo cáo (MOD-15). `Transaction.ShiftId` do MOD-08 ghi, MOD-10 không ghi. Mở ca không phát sự kiện nên không cần outbox của lõi (A-55).

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`detail-dialog` họ TRANG, `form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/detail-dialog.md`, `form-dialog.md`, `confirm.md`); ô, nút và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu và Luồng của SRS (`04_F01_mo-ca`). **SRS chỉ mô tả bằng chữ, không có mockup** (giao diện cũ không có màn ca; SRS ghi mọi màn hình, nút và thông điệp của MOD-10 là thiết kế mới của người viết), nên bố cục chi tiết là thiết kế mới của AI (D10). Khung FE chưa có kiểu "trang xem MỘT bản ghi của chính người dùng kèm nút thao tác": M1 mượn khuôn họ TRANG của `detail-dialog`, chưa kiểm template khớp hoàn toàn (D4); nhãn nút chính của hộp (Xác nhận mở ca) chưa kiểm khả năng tham số hoá của `g-dialog-footer`.

**Màn và luồng.** M1 Màn Mở ca (trang, "Ca của tôi", chỉ đọc kèm nút) → bấm **Mở ca** → M2 Hộp Mở ca (`form-dialog` create-only, `dialog-md`); bấm **Sửa tiền đầu ca** → M3 Hộp sửa tiền đầu ca (`form-dialog` edit-only, `dialog-md`). Thành công thì đóng hộp, toast, M1 tải lại. Lối phụ trên M1: khi ca PendingClose hoặc cần đóng ca, liên kết văn bản sang màn Đóng ca (F-10-02). Không có màn xem riêng: M1 đã là màn xem (D11).

**M1 — Màn Mở ca.** Đầu trang: tiêu đề "Mở ca" kèm tên khách sạn đang mở; bên phải ba nút: `Làm mới` (viền, luôn hiện), `Sửa tiền đầu ca` (viền; hiện khi ca `Status` 0, ẩn khi PendingClose hoặc chưa có ca) và `Mở ca` (chính; luôn hiện; khoá khi đã có ca chưa đóng hoặc khi CF-44 bật còn ca của người khác, kèm chú thích đúng câu chặn của SRS). Một thẻ `g-card--titled` "Ca của tôi" với `ct-info layout="inline"` (≤ 8 dòng): Trạng thái (pill: "Đang mở" xanh, "Chờ duyệt đóng" vàng) · Giờ mở (dd/MM/yyyy HH:mm) · Thời gian đã mở ("2 giờ 30 phút") · Tiền mặt đầu ca · Ca (tên ca định nghĩa, trống hiện "Không chọn ca"). Dưới thẻ: `g-note` cảnh báo "Ca đã mở quá [n] giờ, hãy đóng ca." khi quá `MaxShiftHours`; `g-note` thông tin "Ca đang chờ duyệt đóng" khi PendingClose. KHÔNG có ô nào hiện tiền mặt kỳ vọng hay chênh lệch (đếm mù). Chưa có ca: thẻ thay bằng `g-empty-state` "Bạn chưa mở ca" kèm nút `Mở ca`. Nạp: `g-skeleton`; lỗi tải: `g-error-state` kèm `Thử lại`.

**M2 — Hộp Mở ca (`dialog-md`, `form-dialog` create-only).** Một lưới, không chia nhóm (≤ 5 ô). Khi có số bàn giao: dòng chỉ đọc đầu thân "Số bàn giao: [số]" (CF-44 bật thêm "Số đếm của ca Closed gần nhất: [số tiền], ca của [người], đóng lúc [giờ]"). Ô: Tiền mặt đầu ca* (ô số nguyên không âm, ≤ 13 chữ số, có dấu phân cách hàng nghìn, điền sẵn số bàn giao; cạnh ô là nút chữ `Dùng số bàn giao`, chỉ hiện khi có số bàn giao); Lý do khác số bàn giao* (nhiều dòng, ≤ 500, đếm ký tự; chỉ hiện và bắt buộc khi số nhập khác số bàn giao); Ca (ô chọn: các ca Đang dùng theo thứ tự, cuối là "Không chọn ca", chọn sẵn ca chứa giờ hiện tại; khách sạn chưa có ca thì ô khoá và hiện "Chưa có danh mục ca"); Ghi chú (nhiều dòng, ≤ 500, đếm ký tự). Lỗi chặn (R-10-01-6, R-10-01-11, `ERR-STATE`, `ERR-BUSY`, ca không còn dùng) hiện `g-note` tông lỗi ở đầu thân hộp, giữ mọi giá trị đã nhập, mở lại nút. Nút: `Xác nhận mở ca` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý; quay vòng khi đang gửi), `Hủy` (đóng hộp, không đổi gì); KHÔNG có `Lưu và thêm mới` và `Xoá`.

**M3 — Hộp sửa tiền đầu ca (`dialog-md`, `form-dialog` edit-only).** Đầu thân: dòng chỉ đọc "Tiền mặt đầu ca hiện tại: [số]". Ô: Tiền mặt đầu ca mới* (ô số như M2; phải khác số hiện tại, bằng thì lỗi dưới ô "Số mới phải khác số hiện tại."); Lý do* (nhiều dòng, 1 đến 500, đếm ký tự). Nút: `Xác nhận sửa` (chính; khoá khi chưa hợp lệ hoặc đang xử lý), `Hủy`. Thành công: toast "Đã sửa tiền đầu ca"; `ERR-STATE`: `g-note` lỗi, đóng hộp sau khi người dùng bấm Đóng và M1 tải lại.

**Thông báo.** Toast thành công: "Đã mở ca lúc [giờ]." và "Đã sửa tiền đầu ca." Lỗi `ERR-STATE`: "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại." Lỗi `ERR-BUSY`: "Hệ thống đang đóng ngày, thử lại sau ít phút". Lỗi ghi: "Mở ca không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." [AI đề xuất].

**Hình phác (M1 / M2).**
```
 M1  Mở ca · KS Demo                                    [Làm mới] [Sửa tiền đầu ca] [Mở ca]
 Ca của tôi
  Trạng thái        [Đang mở]
  Giờ mở            21/11/2026 07:00
  Thời gian đã mở   2 giờ 30 phút
  Tiền mặt đầu ca   2,000,000
  Ca                Sáng
 (!) Ca đã mở quá 24 giờ, hãy đóng ca.
 M2 (md)  Mở ca
  Số bàn giao: 3,000,000
  Tiền mặt đầu ca*  [ 2,500,000 ]  [Dùng số bàn giao]
  Lý do khác số bàn giao*  [ Chi trước 500,000                ]  0/500
  Ca                [ Sáng (06:00 - 14:00)  v ]
  Ghi chú           [ ................................... ]  0/500
                                              [Hủy] [Xác nhận mở ca]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-01-1 | M1 là TRANG chỉ đọc kiểu họ TRANG của `detail-dialog` (kế thừa `BaseMainModuleComponent`, tự lấy ca chưa đóng của người dùng, không route `:id`), một thẻ "Ca của tôi" kèm nút ở đầu trang; chưa kiểm template khung khớp hoàn toàn **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** M1 là tab «Ca của tôi» (mặc định) của trang Ca làm việc, mở ca và đóng ca làm tại chỗ. | `analytics-dashboard` với hàng ô số: lệch vì M1 không có số tiền (đếm mù); bỏ trang, chỉ đặt nút Mở ca và Sửa tiền đầu ca ở thanh đầu ứng dụng: mất chỗ xem ca (M10-F01-VIEW) và chỗ hiện cảnh báo quá giờ |
| UI-10-01-2 | Mở ca (M2) và Sửa tiền đầu ca (M3) là HAI hộp `form-dialog` `dialog-md` tách nhau, đúng hai hộp thoại của SRS; nhãn nút chính "Xác nhận mở ca" / "Xác nhận sửa" thay nhãn Lưu mặc định của `g-dialog-footer` (chưa kiểm khả năng đổi nhãn) **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** Mở ca là khối tại chỗ ở tab «Ca của tôi» (không hộp); Sửa tiền đầu ca vẫn là hộp `dialog-md`. | Hộp tự dựng theo `fe-patterns` §B18 để chắc nhãn: tốn công hơn, mất hành vi sẵn có của khung; hoặc giữ nhãn "Lưu": lệch chữ SRS |
| UI-10-01-3 | Ô Ca là ô chọn một (`select`) liệt kê ca Đang dùng cộng "Không chọn ca", chọn sẵn ca chứa giờ máy chủ lúc mở hộp (BR-M10-113) | Nhóm nút phân đoạn `ct-choice-group` khi ≤ 5 ca (luôn hiện hết, nhưng số ca không biết trước); không chọn sẵn gì: đỡ đoán sai nhưng lệch BR-M10-113 |
| UI-10-01-4 | Số bàn giao hiện thành dòng chỉ đọc ở đầu thân hộp kèm nút chữ `Dùng số bàn giao` cạnh ô tiền; CF-44 bật thì thêm dòng nêu ca Closed gần nhất | Chỉ điền sẵn ô tiền, không dòng riêng: gọn hơn nhưng người dùng đã sửa số rồi thì không còn thấy số gợi ý và không biết nó lấy từ đâu |
| UI-10-01-5 | Ô tiền là ô số nguyên không âm, ≤ 13 chữ số, hiển thị dấu phân cách hàng nghìn theo định dạng của nền tảng, KHÔNG có phần thập phân (VND nguyên, BR-M10-007); lỗi hiện dưới ô và khoá nút | Ô chữ có mặt nạ tiền tệ: dễ nhập số lớn hơn nhưng chưa kiểm control nào của khung; cho nhập thập phân rồi làm tròn: lệch BR-M10-007 |
| UI-10-01-6 | Nút `Mở ca` ở M1 luôn hiện nhưng KHOÁ kèm chú thích khi đã có ca chưa đóng hoặc CF-44 bật còn ca của người khác (chú thích dùng đúng câu chặn của SRS) | Ẩn nút khi đã có ca: gọn nhưng người dùng không biết vì sao không mở được, nhất là khi bị CF-44 chặn |
| UI-10-01-7 | "Thời gian đã mở" tính ở giao diện từ `OpenedAt` lúc tải màn, cập nhật khi bấm `Làm mới` (không tự đếm) | Tự cập nhật mỗi phút khi tab đang xem: dễ nhìn hơn nhưng thêm bộ hẹn giờ ở giao diện, ngoài SRS |
| UI-10-01-8 | Nhãn nút phụ "Hủy" theo chữ SRS MOD-10 (hộp lõi cũng viết cứng "Hủy"); các tệp khác của dự án có chỗ ghi "Huỷ" | Thống nhất "Huỷ" toàn dự án: đổi chữ ở SRS khi sinh mã; hộp lõi không tham số hoá nhãn nên không đổi được ở hộp lõi |
| UI-10-01-9 | Không có Xuất / Nhập Excel (điểm chung C3) và không có nút Lịch sử ở M1 (nhật ký của ca xem ở danh sách ca F-10-05 và nhật ký lõi); không có màn xem riêng (M1 đã là màn xem, D11) | Thêm nút `Lịch sử` ở đầu M1 mở nhật ký của lõi cho ca hiện tại: tiện hơn nhưng không có trong SRS và thêm quyền xem nhật ký |

## Còn mở
- Đã sửa theo soát chéo: mã lỗi "chưa mở ca" ở Sửa tiền đầu ca là `CA_CHUA_MO` (C2; trước là `NO_OPEN_SHIFT`), khớp F-10-07 R-10-07-18 và F-10-08.
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M10-045 (SRS) — `Shift.ShiftDefinitionId` bất biến sau Mở ca và danh sách ca / báo cáo bàn giao chưa hiện tên ca: mặc định của SRS là chưa làm (R-10-01-16); nếu dev muốn sửa ca đã chọn nhầm thì thêm lệnh sửa ca của ca đang mở cho chủ ca hoặc quản lý và cột Ca ở F-10-05, đổi tệp này trước khi sinh mã.
- A-81 (bảng đợt 4): `Shift`, `ShiftOpeningEdit`, `ShiftSetting`, `ShiftDefinition` mang nhiều điểm ◐ do AI đặt (mặc định của A-81: chấp nhận như đã viết; dev chưa duyệt); chức năng này chỉ dựa vào các CHECK `CK_Shift_CreatedUser`, `CK_Shift_OpeningReason`, `CK_ShiftOpeningEdit_*` và hai chỉ mục duy nhất đã có ở tệp bảng. `CommandRequest` ở tệp bảng KHÔNG cần cột phụ cho Mở ca (cột phụ `ShiftId`, `CountedCash` chỉ cho lệnh Đóng ca, xem F-10-02).
- Ngoài `open:` nhưng ghi để theo dõi: OQ-M10-044 (lịch phân ca hoãn, thuộc F-10-09; Mở ca chỉ gợi ý và gắn nhãn ca), OQ-M10-034 (huỷ chéo ca và dòng đảo dấu `HasRealCash`, ảnh hưởng tiền kỳ vọng nên liên quan F-10-02 và MOD-08, không đổi hành vi Mở ca).
- SRS ghi tác nhân "Lễ tân; Thu ngân", tệp luồng chốt `THU_NGAN` (A-28); `actor` của tệp này theo tệp luồng. Cảnh báo ca mở quá 24 giờ ở SRS (BR-M10-025) đọc là `MaxShiftHours` giờ theo BR-M10-064 (R-10-01-30).
- Nhãn "Ghi sau lần đếm đầu" của lần sửa tiền đầu ca do F-10-05 in (tính từ `FirstCountedAt`); chức năng này chỉ ghi `ShiftOpeningEdit.CreatedDate`, không thêm cột đánh dấu.
