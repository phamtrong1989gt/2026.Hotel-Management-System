---
id: F-11-04
name: Nhật ký đóng ngày
module: NightAudit
module_no: 11
actor: KE_TOAN — Kế toán
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.4 §4, doc/modules/MOD-11_dong-ngay/04_F04_nhat-ky-dong-ngay.md, doc/modules/MOD-11_dong-ngay/01_quy-tac-chung.md, doc/modules/MOD-11_dong-ngay/05_du-lieu.md, doc/modules/MOD-11_dong-ngay/07_nghiem-thu_F04.md, doc/modules/MOD-11_dong-ngay/08_diem-mo.md, A-09, A-10, A-59, A-60, A-67, A-68, Q-60, Q-61, OQ-M11-002, OQ-M11-006, OQ-M11-007, OQ-M11-018, BR-M11-001, BR-M11-005, BR-M11-006, BR-M11-050, BR-M11-051, BR-M11-052, BR-M11-053, BR-M11-054, BR-M11-085, BR-M11-086, BR-M11-090, VW-14, DC-14, INV-01]
tables:
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
enums: [ENightAuditAction]
open: []
---

# F-11-04 — Nhật ký đóng ngày

## Mục tiêu
Cho Kế toán (và Quản lý) xem lịch sử mọi lần **Đóng ngày, Mở lại ngày và Sửa ngày hệ thống** của khách sạn đang chọn: ngày, loại, người thực hiện, thời gian, ghi chú, ngày trước khi sửa, và với mỗi lần Đóng ngày: kết quả bộ kiểm toàn vẹn dữ liệu cùng bốn số niêm phong. **Chỉ đọc**, không thay đổi trạng thái nào; làm nguồn truy vết cho báo cáo Night Audit của MOD-15 (qua VW-14).

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md`, mục 2.4 và §4), KHÔNG phải key quy trình: tác nhân Kế toán (`KE_TOAN`), loại "Đọc (`Index`, `Detail`)". Dòng nhật ký do ba key khác ghi: K23 Đóng ngày (F-11-02), K24 Mở lại ngày (F-11-03), K25 Sửa ngày hệ thống (F-11-05); chức năng này chỉ đọc kết quả của chúng.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đã chọn thuộc tập khách sạn được gán (INV-05) và chọn rồi không đổi (D13); giai đoạn 1 luồng phẳng (A-09, A-10, D12).
- Khách sạn có thể chưa có dòng nhật ký nào: màn vẫn mở được và hiện câu trạng thái rỗng.
- Bảng đã có: `NightAuditLog`, `NightAuditAvailability` (A-68). Không cần chọn ngày hay có `TimeSystem` để xem.

## Luồng chính
**Xem danh sách nhật ký** (M11-F04-VIEW)
1. Người dùng mở chức năng với khách sạn đã chọn: hệ thống hiện trang đầu (50 dòng) của nhật ký, sắp theo `Id` giảm dần (dòng mới nhất ở trên).
2. Người dùng chọn Từ ngày và Đến ngày (một hoặc cả hai đầu), chọn Loại (Tất cả, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống), đổi trang hoặc số dòng (tối đa 100), hoặc bấm tiêu đề cột để đổi thứ tự: máy chủ trả trang mới kèm tổng số dòng.
3. Bộ lọc sai (Từ ngày lớn hơn Đến ngày, ngày sai định dạng, Loại ngoài bốn giá trị): chặn, hiện thông điệp, không đọc dữ liệu.
4. Khách sạn chưa có dòng nào, hoặc bộ lọc không khớp dòng nào: hiện "Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào."

**Xem một dòng nhật ký** (xem chi tiết, `NightAudit/Detail`)
1. Người dùng bấm đúp hoặc bấm nút Xem trên một dòng: hệ thống nạp lại dòng theo `Id` và `HotelId` rồi mở hộp xem (không còn thì báo "Dữ liệu không tồn tại").
2. Dòng Đóng ngày có kết quả kiểm: hộp hiện Số kiểm, Số cảnh báo ghi nhận, Số cảnh báo cao, Thời gian kiểm, Tóm tắt kiểm tách từng dòng và bốn số niêm phong. Dòng Đóng ngày cũ (chưa có dữ liệu kiểm) hiện "Chưa có dữ liệu kiểm". Dòng Mở lại ngày và Sửa ngày hệ thống không hiện nhóm kết quả kiểm.

**Công bố cho báo cáo** (VW-14; không có người thao tác)
1. MOD-15 đọc VW-14: mọi cột của `NightAuditLog` và của `NightAuditAvailability` theo khách sạn được hỏi. MOD-11 không có màn hình hay file báo cáo Night Audit.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-11-04-1 | Chức năng chỉ ĐỌC, KHÔNG thuộc key nào (§4 tệp luồng: "Đọc (`Index`, `Detail`)"): không có nút Thêm, Sửa, Xoá; gọi API sửa hoặc xoá một dòng bị từ chối và dòng giữ nguyên. Mọi dòng do TX-08 (Đóng ngày, Mở lại ngày) và TX-18 (Sửa ngày hệ thống) ghi. | 16_NEW_BusinessFlow §4, BR-M11-050, AC-M11-063 |
| R-11-04-2 | `NightAuditLog` chỉ ghi thêm: ứng dụng KHÔNG sửa hoặc xoá dòng nào, kể cả người có quyền cao nhất; chỉ cho phép phân vùng hoặc lưu trữ theo năm tài chính khi truy vết giữ nguyên. | BR-M11-005, INV-01, AC-M11-006 |
| R-11-04-3 | Phạm vi theo khách sạn: mọi truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của truy vấn, của khách sạn đã chọn và của tập khách sạn được gán, từ chối khi sai (kể cả gọi thẳng API); không đọc dòng của khách sạn khác. | BR-M11-001, A-10, INV-05, AC-M11-001 |
| R-11-04-4 | Mỗi dòng hiện: Ngày (`Date`), Loại (`Action`), Người thực hiện (`UserId`, hiện tên người dùng của lõi), Thời gian (`CreatedDate`), Ghi chú (`Note`) và Ngày trước khi sửa (`PreviousDate`, chỉ dòng Sửa ngày hệ thống có giá trị). | BR-M11-051, AC-M11-064, AC-M11-104 |
| R-11-04-5 | Loại hiển thị theo `Action`: 0 "Đóng ngày", 1 "Mở lại ngày", 2 "Sửa ngày hệ thống" (`ENightAuditAction`; ràng buộc `CK_NightAuditLog_Action` chỉ nhận 0, 1, 2). Giá trị mới chỉ thêm ở cuối, không đổi số, phải khai nhóm. | BR-M11-051, 05_du-lieu, CR-02, CR-11 |
| R-11-04-6 | Người thực hiện là cột `UserId` (mã người dùng của lõi, DC-07), KHÔNG phải `CreatedUser`; màn hiện tên theo lõi (`adm.User`), không tìm thấy thì hiện mã [AI đề xuất]. Cột này lệch quy ước AUD4 của A-59 (bảng nhật ký dùng biến thể AUD2: chỉ `CreatedDate` và `UserId`). | BR-M11-051, OQ-M11-006 (mở), Q-60, A-59 |
| R-11-04-7 | `Date` là ngày thuần (giờ 00:00:00, hiển thị chỉ ngày) và không đổi sau khi ghi; `CreatedDate` là thời điểm ghi theo giờ Việt Nam UTC+7 (hiển thị cả giờ); bảng không có cột múi giờ. | BR-M11-003, BR-M11-006, D28, AC-M11-007 |
| R-11-04-8 | Ý nghĩa `Date` theo loại: Đóng ngày là ngày vừa đóng; Mở lại ngày là ngày được mở lại (bằng `Date` của dòng Đóng ngày mà nó hoàn tác); Sửa ngày hệ thống là ngày mới N. | NightAuditLog.sql, OQ-M11-002 (mở), BR-M11-053 |
| R-11-04-9 | `Note` tối đa 500 ký tự: Đóng ngày tuỳ chọn; Mở lại ngày và Sửa ngày hệ thống là lý do bắt buộc (không rỗng, ràng buộc `CK_NightAuditLog_Note`) nên mọi dòng hai loại này đều hiện lý do. | BR-M11-028, BR-M11-035, BR-M11-069, BR-M11-051, NightAuditLog.sql |
| R-11-04-10 | `PreviousDate` (ngày hệ thống trước khi sửa) chỉ có giá trị ở dòng Sửa ngày hệ thống; trống ở dòng Đóng ngày và Mở lại ngày (ràng buộc `CK_NightAuditLog_PreviousDate`). | BR-M11-051, BR-M11-071, NightAuditLog.sql |
| R-11-04-11 | Dòng Đóng ngày hiện thêm kết quả kiểm: Số kiểm (`CheckCount`), Số cảnh báo ghi nhận (`WarningCount`), Số cảnh báo cao (`HighWarningCount`), Thời gian kiểm (`CheckDurationMs`, mili giây), Tóm tắt kiểm (`CheckSummary` tách từng dòng) và bốn số niêm phong. Chỉ đọc. | BR-M11-090, AC-M11-137 |
| R-11-04-12 | Dòng Đóng ngày cũ chưa có các cột kết quả kiểm (trống) hiện "Chưa có dữ liệu kiểm"; dòng Mở lại ngày và Sửa ngày hệ thống không hiện các cột này (ràng buộc `CK_NightAuditLog_CloseOnlyColumns` giữ chúng trống). | BR-M11-090, AC-M11-137, NightAuditLog.sql |
| R-11-04-13 | Ý nghĩa các số của dòng Đóng ngày: `CheckCount` là số dòng kết quả kiểm đã chạy theo cặp (mã kiểm, module), kể cả kiểm đạt; `WarningCount` là tổng số vướng mức Cảnh báo cần lý do, Cảnh báo và Cảnh báo cao của lần chạy có hiệu lực trong TX-08 (có thể lớn hơn số người đóng ngày đã thấy lúc xem trước nếu dữ liệu đổi); `CheckDurationMs` là thời gian chạy mọi kiểm trong TX-08. Mức Chặn không có ở đây vì Đóng ngày chỉ thành công khi hết vướng Chặn. | BR-M11-085, BR-M11-077 |
| R-11-04-14 | `HighWarningCount` KHÔNG phải cột của `NightAuditLog`: tính ra bằng tổng số vướng của các phần mức `H` của `CheckSummary`, bằng 0 khi không có phần `H`; cùng giá trị mà EV-10 mang. | BR-M11-085, BR-M11-087, BR-M11-090, OQ-M11-018 (mở) |
| R-11-04-15 | Tóm tắt kiểm tách thành từng dòng: các phần của `CheckSummary` ngăn bằng `;`, mỗi phần có năm trường `mã kiểm:mức:số vướng:số vướng theo người:lý do` tách tại bốn dấu `:` đầu tiên (lý do chứa `:` vẫn đọc đúng). Mức `R` hiện "Cảnh báo cần lý do", `W` "Cảnh báo", `H` "Cảnh báo cao". Số vướng theo người viết `u<mã người dùng>=số` ngăn bằng dấu phẩy (tối đa 5 người, phần còn lại `khac=số`), hiện theo tên người dùng; lý do chỉ có ở mức `R`. Chỉ có kiểm CÓ vướng, không có kiểm đạt. Phần không đọc được hiện nguyên văn [AI đề xuất]. | BR-M11-085, BR-M11-090, AC-M11-137 |
| R-11-04-16 | Lý do trong Tóm tắt kiểm là bản rút gọn (`;` đổi thành `,`, xuống dòng đổi thành dấu cách); bản đầy đủ nằm ở nhật ký thao tác của lõi và KHÔNG hiện ở màn này. | BR-M11-085 |
| R-11-04-17 | Bốn số niêm phong (`SealTransactionCount`, `SealRevenue`, `SealPayment`, `SealCash`) do MOD-08 tính và MOD-11 ghi đúng dấu lưu của `Total` (DC-09): `SealPayment` và `SealCash` thường âm, `SealCash` là số ròng gồm cả Refund tiền mặt, `SealTransactionCount` không âm (ràng buộc `CK_NightAuditLog_SealTransactionCount`). Màn hiện đúng dấu lưu, không đổi sang giá trị tuyệt đối. | BR-M11-086, 05_du-lieu, NightAuditLog.sql; cách hiện [AI đề xuất] |
| R-11-04-18 | Danh sách mặc định sắp theo `Id` giảm dần (dòng mới nhất ở trên); bấm tiêu đề cột đổi thứ tự; phân trang và đếm tổng ở máy chủ theo DC-14 (mặc định 50 dòng mỗi trang, tối đa 100). "Dòng mới nhất" của một khách sạn là dòng có `Id` lớn nhất của `HotelId` đó. | BR-M11-054, DC-14, OQ-M11-007 (mở) |
| R-11-04-19 | Bộ lọc: khoảng ngày theo `Date` (Từ ngày, Đến ngày) và Loại (Tất cả, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống); chỉ nhập một đầu của khoảng ngày thì đầu kia không giới hạn; đổi bộ lọc thì về trang 1. | BR-M11-054, OQ-M11-007 (mở), AC-M11-067, AC-M11-194 |
| R-11-04-20 | Kiểm đầu vào ở máy chủ, kể cả gọi thẳng API: Từ ngày lớn hơn Đến ngày thì chặn "Từ ngày không được lớn hơn Đến ngày." và không đọc; ngày sai định dạng hoặc `ActionFilter` ngoài Tất cả, 0, 1, 2 thì từ chối "Bộ lọc không hợp lệ." và không đọc; số trang vượt tổng số trang thì trả danh sách rỗng kèm tổng số dòng, không báo lỗi. | BR-M11-054, AC-M11-173, AC-M11-194 |
| R-11-04-21 | Khách sạn chưa có dòng nào, hoặc bộ lọc không khớp dòng nào: hiện "Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào." (cùng một câu cho cả hai trường hợp). | 04_F04 (Luồng bước 5) |
| R-11-04-22 | Nhật ký và ngày hệ thống luôn khớp (khẳng định kiểm được, không do màn này ghi): dòng mới nhất là Đóng ngày thì `TimeSystem.Date` bằng `Date` của dòng đó cộng một ngày; dòng mới nhất là Mở lại ngày hoặc Sửa ngày hệ thống thì `TimeSystem.Date` bằng `Date` của dòng đó. Ba chức năng ghi (F-11-02, F-11-03, F-11-05) giữ tính khớp này trong cùng giao dịch. | BR-M11-053, AC-M11-066, AC-M11-103, SM-03 |
| R-11-04-23 | VW-14 công bố cho MOD-15 mọi cột của `NightAuditLog` (kể cả `PreviousDate` và tám cột kết quả kiểm và niêm phong) và mọi cột của `NightAuditAvailability` (`NightAuditLogId`, `RoomTypeId`, `AvailableRooms`) của khách sạn được hỏi; không trả dữ liệu khách sạn khác. Dòng Đóng ngày trước bản 0.4.0 không có dòng `NightAuditAvailability`: VW-14 không trả dòng và MOD-15 tính trực tiếp. | BR-M11-052, VW-14, AC-M11-065, AC-M11-015 |
| R-11-04-24 | `NightAuditAvailability` KHÔNG có `HotelId` (lệch A-10): VW-14 suy khách sạn từ dòng Đóng ngày mang `NightAuditLogId` rồi lọc theo `HotelId` của dòng đó; chức năng này không hiện dữ liệu của bảng này ở màn. | NightAuditAvailability.sql, Q-60 (11); cách lọc [AI đề xuất] |
| R-11-04-25 | Báo cáo Night Audit sau mỗi lần đóng ngày thuộc MOD-15 và KHÔNG làm ở MOD-11: chức năng này không có báo cáo, không xuất file, không in. | BR-M11-052, 00_index (Không làm) |
| R-11-04-26 | Xem chỉ đọc: không có giao dịch ghi, không khoá `TimeSystem` (nên không làm giao dịch khác chờ và không bị chờ), không phát sự kiện, không ghi nhật ký của lõi cho thao tác xem. | 04_F04 (Hậu điều kiện), 16_NEW_BusinessFlow §4; không ghi nhật ký lõi [AI đề xuất] |
| R-11-04-27 | Không nhạy cảm, không cần lý do. Quyền theo `Controller/Action` ở SSO (A-09): `NightAudit/Index` (danh sách) và `NightAudit/Detail` (mở một dòng) [AI đề xuất tên]; mã truy vết SRS `M11-F04-VIEW` (không dùng làm tên quyền). Giai đoạn 1 luồng phẳng (D12). | A-09, 16_NEW_BusinessFlow §4, M11-F04-VIEW |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS khi SRS có nêu.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Từ ngày lớn hơn Đến ngày | RANGE_INVALID | "Từ ngày không được lớn hơn Đến ngày."; chặn, không đọc |
| Ngày sai định dạng, hoặc `ActionFilter` ngoài Tất cả, 0, 1, 2 | FILTER_INVALID | "Bộ lọc không hợp lệ."; từ chối, không đọc |
| Số trang vượt tổng số trang | (không lỗi) | Trả danh sách rỗng kèm tổng số dòng |
| Khách sạn chưa có dòng nào, hoặc bộ lọc không khớp | (không lỗi) | "Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào." |
| Gọi API thêm, sửa hoặc xoá dòng nhật ký | NOT_SUPPORTED | Không có chức năng đó; từ chối, dòng giữ nguyên |
| Truy vấn mang `HotelId` của khách sạn khác, hoặc khách sạn ngoài tập được gán | HOTEL_MISMATCH | Từ chối, không đọc dữ liệu khách sạn kia [AI đề xuất tên mã] |
| Mở một dòng không còn hoặc thuộc khách sạn khác | NOT_FOUND | "Dữ liệu không tồn tại" |
| Dòng Đóng ngày cũ không có dữ liệu kiểm | (không lỗi) | Hiện "Chưa có dữ liệu kiểm" thay các cột kiểm và niêm phong |
| `CheckSummary` có phần không đọc được | (không lỗi) | Hiện nguyên văn phần đó [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Kế toán thấy toàn bộ dòng nhật ký của khách sạn đang mở; không thấy khách sạn khác (A-10). SRS còn cho Quản lý xem; tệp luồng gán `KE_TOAN` nên Quản lý dùng được theo luồng phẳng (D12) hoặc khi cấp quyền sau.
- Quyền theo `Controller/Action` ở SSO (A-09): `NightAudit/Index`, `NightAudit/Detail` [AI đề xuất]; không có quyền ghi vì chức năng không ghi. Mã truy vết SRS: `M11-F04-VIEW`.
- MOD-15 đọc `NightAuditLog` và `NightAuditAvailability` qua VW-14, không qua màn này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NightAuditLog` | SELECT | `Id`, `Date`, `Action`, `UserId`, `CreatedDate`, `Note`, `PreviousDate`, `CheckCount`, `WarningCount`, `CheckSummary`, `CheckDurationMs`, `SealTransactionCount`, `SealRevenue`, `SealPayment`, `SealCash` (lọc `HotelId`; sắp `Id` giảm dần; lọc `Date`, `Action`; phân trang); `HighWarningCount` tính ra từ `CheckSummary`, không lưu |
| `NightAuditAvailability` | SELECT | `NightAuditLogId`, `RoomTypeId`, `AvailableRooms` — chỉ công bố qua VW-14 cho MOD-15, không hiện ở màn; khách sạn suy ra từ dòng `NightAuditLog` mang `NightAuditLogId` |
| `adm.User` (lõi) | SELECT | `Id`, `DisplayName` (dự phòng `UserName`) — hiện tên Người thực hiện và tên trong số vướng theo người. Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |
| Mọi bảng | INSERT / UPDATE / DELETE | Không có; chức năng chỉ đọc, không DELETE (INV-01) |

## Giao diện

**[dev 2026-12-12 — «các chức năng phụ mở popup là tốt nhất»]** M1 là danh sách TRONG HỘP `dialog-2xl`, mở từ trang «Ngày hệ thống» và từ màn Đóng ngày (khuôn `list-in-dialog`); không còn trang / route riêng. Đầu hộp: tiêu đề · trợ giúp; chân hộp: `Đóng`. Không đọc / ghi URL. Chỗ nào bên dưới còn ghi «trang» / «nút trang» thì đọc là hộp.
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list` với tuỳ chọn `logScreen`, `detail-dialog`, `readonly-table` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `detail-dialog.md`); cột, bộ lọc và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F04_nhat-ky-dong-ngay`) và AC-M11-064, 104, 137, 173, 194. **SRS chỉ mô tả bằng chữ (bảng nhật ký, hai ô ngày, bộ lọc Loại, phân trang), không có mockup**, nên bố cục là thiết kế mới của AI (D10). **Màn xem (D11):** SRS không nêu màn xem một dòng, nhưng tệp luồng §4 ghi `Detail` và bản ghi đạt hai tiêu chí của `detail-dialog.md` — (a) 15 trường hiển thị, nhiều hơn 8 cột của lưới; (b) người dùng chủ yếu đọc và đối chiếu (nhất là `CheckSummary` tách từng dòng không vừa một ô lưới) — nên đề xuất M2.

**Màn và luồng.** M1 Danh sách nhật ký đóng ngày (`list`, chỉ đọc) → bấm đúp hoặc nút `Xem` trên dòng → M2 Hộp xem một dòng (`detail-dialog`, `dialog-xl`, có footer chỉ nút `Đóng`). Không có màn thêm, sửa, xoá, không có hộp xác nhận.

**M1 — Danh sách nhật ký đóng ngày.** Đầu trang: tiêu đề, nút trợ giúp; KHÔNG có `Thêm mới`, `Xuất Excel`, `Lịch sử` (UI-11-04-4, UI-11-04-5). Hàng chip: *Tất cả · Đóng ngày · Mở lại ngày · Sửa ngày hệ thống* (kèm số đếm; mặc định "Tất cả"). Lưới (8 cột hiện mặc định): STT · Ngày · Loại (pill xám có biểu tượng: "Đóng ngày", "Mở lại ngày", "Sửa ngày hệ thống") · Người thực hiện · Thời gian (dd/MM/yyyy HH:mm) · Ghi chú (xuống dòng, có `title`) · Số cảnh báo · Số cảnh báo cao. Cột ẩn mặc định (bật trong cấu hình cột): Ngày trước khi sửa · Số kiểm · Thời gian kiểm (ms) · Số giao dịch · Doanh thu · Thanh toán · Tiền mặt. Dòng Đóng ngày cũ chưa có dữ liệu kiểm, dòng Mở lại ngày và dòng Sửa ngày hệ thống: hai cột số cảnh báo hiện "—" (câu "Chưa có dữ liệu kiểm" nằm ở M2). Hàng tìm ở tiêu đề cột: **Ngày** (khoảng từ–đến, cho phép một đầu), **Loại** (chọn một; đồng bộ với chip); sắp xếp mặc định `Id` giảm dần (dòng mới nhất ở trên); phân trang 50 dòng (tối đa 100). Lỗi "Từ ngày không được lớn hơn Đến ngày." hiện ngay dưới ô lọc ngày và chặn gọi. Rỗng: câu của SRS "Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào." (khi đang lọc kèm nút "Xóa bộ lọc"); lỗi tải: "Thử lại".

**M2 — Hộp xem một dòng (`dialog-xl`, chỉ đọc, footer `Đóng`).** Đầu hộp: tiêu đề "[Loại] · [Ngày dd/MM/yyyy]" kèm pill Loại; không có nút `Sửa`, `Lịch sử`. Thân: `ct-info layout="table" bordered` hai cột theo nhóm (nhãn dài nhất đo bằng Chrome để đặt `labelWidth`; ô rỗng "—"):

| Nhóm | Ô | Điều kiện hiện |
|---|---|---|
| Thông tin chung | Ngày · Loại · Người thực hiện · Thời gian · Ngày trước khi sửa · Ghi chú (cả hàng, nhiều dòng) | luôn có; "Ngày trước khi sửa" chỉ dòng Sửa ngày hệ thống |
| Kết quả kiểm | Số kiểm · Số cảnh báo ghi nhận · Số cảnh báo cao · Thời gian kiểm | chỉ dòng Đóng ngày có dữ liệu kiểm |
| Niêm phong | Số giao dịch · Tổng doanh thu · Tổng thanh toán · Tổng tiền mặt | chỉ dòng Đóng ngày có dữ liệu kiểm; tiền hiện đúng dấu lưu, chú thích "Thanh toán và tiền mặt lưu số âm" |
| Tóm tắt kiểm | bảng nhỏ (khối chỉ xem `readonly-table`): Mã kiểm · Mức (pill) · Số vướng · Số vướng theo người · Lý do | chỉ khi có phần vướng; không có phần nào thì câu "Không có vướng cần ghi nhận" |

Dòng Đóng ngày cũ: thay ba nhóm cuối bằng `g-note` "Chưa có dữ liệu kiểm". Dòng Mở lại ngày và Sửa ngày hệ thống: chỉ nhóm Thông tin chung. Nạp: `g-skeleton`; không còn dòng: `g-empty-state` "Dữ liệu không tồn tại"; lỗi nạp: `g-error-state` + "Thử lại".

**Hình phác (M1 / M2).**
```
 M1  Nhật ký đóng ngày                                         [?]
 Tất cả (12) | Đóng ngày (9) | Mở lại ngày (2) | Sửa ngày hệ thống (1)
 STT Ngày        Loại            Người thực hiện Thời gian        Ghi chú      Số CB Số CB cao
  1  14/11/2026  Đóng ngày       Nguyễn Văn A    15/11/2026 00:30 Ca đêm         5     0
  2  13/11/2026  Mở lại ngày     Trần Thị B      14/11/2026 08:10 Đóng nhầm      —     —
  3  01/11/2026  Sửa ngày HT     Lê Văn C        02/11/2026 09:00 Nhập sai ngày  —     —

 M2 (xl)  Đóng ngày · 14/11/2026                                      [x]
  Thông tin chung  Ngày 14/11/2026 | Loại Đóng ngày | Người Nguyễn Văn A | Thời gian 15/11/2026 00:30
  Kết quả kiểm     Số kiểm 36 | Cảnh báo 5 | Cảnh báo cao 0 | Thời gian 1840 ms
  Niêm phong       Giao dịch 214 | Doanh thu 48.500.000 | Thanh toán -46.200.000 | Tiền mặt -9.100.000
  Tóm tắt kiểm     Mã kiểm  Mức      Số vướng Theo người      Lý do
                   NA-04    Cảnh báo 5        Lê Văn C: 3 ...
                   NA-12    Cần lý do 2       —               Ca đêm quên đóng
                                                                           [Đóng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-11-04-1 | Có màn xem một dòng M2 (đạt hai tiêu chí D11; tệp luồng ghi `Detail`), mở bằng bấm đúp | Chỉ lưới và cấu hình cột: `CheckSummary` phải hiện thành chuỗi nhiều dòng trong một ô, khó đọc; bỏ `NightAudit/Detail` |
| UI-11-04-2 | Hàng chip theo Loại cùng ô lọc Loại ở tiêu đề cột; chip cần thêm endpoint `Count` (khung đòi, gate C38) — ngoài SRS | Chỉ ô lọc Loại ở tiêu đề cột, không chip, không `Count`: gọn hơn nhưng lệch điểm chung C1 của danh mục |
| UI-11-04-3 | 8 cột hiện mặc định (STT, Ngày, Loại, Người thực hiện, Thời gian, Ghi chú, Số cảnh báo, Số cảnh báo cao); "Ngày trước khi sửa" và các cột kiểm, niêm phong ẩn mặc định | Hiện "Ngày trước khi sửa" mặc định (đúng danh sách cột SRS) và ẩn "Số cảnh báo cao": vượt luật ≤ 8 hoặc đổi cột |
| UI-11-04-4 | KHÔNG có `Xuất Excel` (SRS: không xuất file và không in ngoài Rà soát; điểm chung C3; báo cáo thuộc MOD-15) | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` và mã hành động, ngoài SRS |
| UI-11-04-5 | KHÔNG có nút `Lịch sử` của lõi (màn chỉ đọc và bản thân bảng là nhật ký); lý do đầy đủ của mã kiểm mức Cảnh báo cần lý do chỉ có ở nhật ký lõi (R-11-04-16) | Thêm nút `Lịch sử` mở nhật ký lõi lọc theo `ObjectType` Đóng ngày: cần F-11-02 thống nhất `ObjectType` và có quyền xem nhật ký lõi |
| UI-11-04-6 | Không lọc theo Người thực hiện (SRS chỉ có khoảng ngày và Loại) | Thêm ô lọc ở cột Người thực hiện (`select-api`): cần tham số lọc `UserId` ở máy chủ, ngoài SRS |
| UI-11-04-7 | Mặc định không giới hạn thời gian (đúng SRS: mọi dòng, mới nhất trên); không dùng `defaultTimeWindow` | Mặc định cửa sổ 31 ngày gần nhất cho màn log: nhanh với khách sạn lâu năm nhưng "Xóa bộ lọc" về cửa sổ chứ không về tất cả, lệch OQ-M11-007 |
| UI-11-04-8 | Tiền niêm phong hiện kiểu `price` (không tô đỏ số âm) kèm chú thích "lưu số âm", đúng dấu lưu | Hiện giá trị tuyệt đối: dễ đọc nhưng lệch BR-M11-086 và NA-34; hoặc `cellMoney` tô đỏ: số âm là bình thường nên dễ gây hiểu lầm |
| UI-11-04-9 | Dòng Đóng ngày cũ: ô số cảnh báo "—" ở lưới, câu "Chưa có dữ liệu kiểm" ở M2 | Điền câu vào cột Số cảnh báo của lưới: đúng chữ SRS nhưng kéo dài cột |
| UI-11-04-10 | Rỗng và lọc-rỗng dùng cùng câu SRS; khi đang lọc thêm nút "Xóa bộ lọc" | Hai câu riêng (khung `list` đề xuất): lệch chữ SRS |

## Còn mở
- Giao diện: M1, M2 và mười điểm UI-11-04-1…10 ở trên, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- **OQ-M11-002** (SRS) — `Date` của dòng Mở lại ngày là ngày được mở lại hay ngày hệ thống ngay trước khi lùi. Đang dùng: ngày được mở lại, bằng `Date` của dòng Đóng ngày mà nó hoàn tác, khớp EV-11 (R-11-04-8, R-11-04-22).
- **OQ-M11-006** (SRS) — `NightAuditLog` dùng `UserId` thay `CreatedUser`. Đang dùng: giữ `UserId` theo từ điển dữ liệu, không thêm `CreatedUser` (R-11-04-6); đã gom ở A-81 điểm 15 (lệch A-59).
- **OQ-M11-007** (SRS) — thứ tự mặc định và bộ lọc của danh sách. Đang dùng: `Id` giảm dần, bộ lọc khoảng ngày `Date` và Loại, phân trang DC-14 (R-11-04-18, R-11-04-19).
- **OQ-M11-018** (SRS) — `HighWarningCount` không có cột ở hợp đồng. Đang dùng: không thêm cột, tính ra từ các phần mức `H` của `CheckSummary` (R-11-04-14).
- Vì còn các câu trên nên `trang_thai: de-xuat`.
- Ghi nhận lệch để dev biết (không có mã câu hỏi): (a) `NightAuditAvailability` không có `HotelId` (lệch A-10, A-81 điểm 11): VW-14 phải lọc khách sạn qua dòng Đóng ngày (R-11-04-24); (b) `NightAuditLog.Date` là `datetime2` (CHECK chỉ có ngày) còn `PreviousDate` là `date`, đúng chữ SRS (A-81 điểm 12); (c) SRS gán chức năng cho Kế toán và Quản lý, tệp luồng chỉ ghi `KE_TOAN` (chưa lệch hành vi vì luồng phẳng); (d) SRS không nêu màn xem một dòng, M2 là đề xuất theo D11 và `Detail` của tệp luồng; (e) SRS nói "hiện tên người dùng theo core": đang đọc `adm.User.DisplayName`, tên cột lõi chưa kiểm ngoài script `adm`; (f) hai bảng `NightAuditLog` và `NightAuditAvailability` đều đã có `sql-table/`, các chức năng ghi (F-11-02, F-11-03, F-11-05) chưa viết nên mã hành động ghi ở §3 (K23 đến K25) chỉ nhắc, không khai ở đây.
