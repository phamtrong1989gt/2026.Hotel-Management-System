---
id: F-08-10
name: Số trang Folio tối đa
module: FolioLedger
module_no: 8
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.2 §4, doc/modules/MOD-08_giao-dich-folio/04_F10_so-trang-folio-toi-da.md, doc/modules/MOD-08_giao-dich-folio/01_quy-tac-chung.md, doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md, doc/modules/MOD-08_giao-dich-folio/07_nghiem-thu_F10.md, doc/modules/MOD-08_giao-dich-folio/08_diem-mo.md, A-09, A-10, A-22, A-59, A-60, A-67, A-70, Q-63, OQ-M08-074, DC-08, CF-08, CF-43, CF-46, CR-07, D36, D89, D91]
tables:
  - sql-table/FolioSetting.sql | doc-ghi
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: []
open: []
---

# F-08-10 — Số trang Folio tối đa

## Mục tiêu
Cho khách sạn đặt số trang Folio tối đa (CF-08): số bill (trang) mà người dùng chọn được khi ghi giao dịch hoặc chuyển trang, cận trên 99, mặc định 6; dùng bao nhiêu trang do người ghi chọn, hệ thống không tự sinh trang theo số khách (D36). Cùng một cấu hình còn đặt số lượng tối đa của một dòng giao dịch (CF-43, `MaxQuantity`, mặc định 100) và công tắc cho nhập tay tiền giờ khi thiếu mốc giờ ở Check-out (CF-46, `AllowManualHourPrice`, mặc định tắt). Tên chức năng giữ nguyên "Số trang Folio tối đa" để không đổi mã dù có thêm hai giá trị.

Chức năng KHÔNG thuộc key nào: ở tệp luồng `16_NEW_BusinessFlow.md` nằm ở §4 (luồng 2, "Cấu hình khách sạn, không phải thao tác quy trình"), tác nhân Quản trị viên (`QUAN_TRI`). SRS ghi Quản lý và Quản trị viên; giai đoạn 1 luồng phẳng (D12) nên không chặn ai.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và chọn một khách sạn; client gửi `HotelId` mỗi request (A-10); có vai trò gán đủ quyền (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Cấu hình lưu ở bảng `FolioSetting`, mỗi khách sạn tối đa MỘT dòng; chưa có dòng thì mọi chức năng dùng 6, 100 và tắt, KHÔNG tạo dòng tự động (CR-07).
- Lưu không ghi số liệu theo ngày nên không cần ngày hệ thống và không phụ thuộc MOD-11.

## Luồng chính
**Xem cấu hình** (M08-F10-VIEW)
1. Người dùng mở mục cấu hình Folio của khách sạn đang mở: hệ thống nạp dòng `FolioSetting` của khách sạn và hiện `MaxPage`, `MaxQuantity`, `AllowManualHourPrice` hiện hành; chưa có dòng thì hiện 6, 100, tắt và KHÔNG tạo dòng.
2. Giao diện giữ `UpdatedDate` của dòng lúc mở (trống thì `CreatedDate`; trống hẳn khi chưa có dòng) làm `ExpectedUpdatedDate` và sinh MỘT `RequestId` cho ý định này.

**Sửa và lưu** (M08-F10-EDIT)
1. Người dùng đổi một hoặc nhiều giá trị rồi bấm Lưu (khoá khi một giá trị chưa hợp lệ hoặc đang xử lý).
2. Máy chủ tra `RequestId` (đã có kết quả Thành công hoặc `ERR-STATE` thì trả kết quả cũ, không ghi lần hai), rồi so `ExpectedUpdatedDate` với dòng hiện có: người khác đã sửa, hoặc chưa có dòng lúc mở mà nay đã có, thì `ERR-STATE`, không ghi gì.
3. Máy chủ kiểm `MaxPage` 1 đến 99, `MaxQuantity` 1 đến 9,999.999 (tối đa 3 chữ số thập phân); khi giảm `MaxPage` kiểm thêm trang lớn nhất đang có giao dịch hiệu lực của khách sạn. Sai thì chặn, giữ hộp, không ghi.
4. Hợp lệ: trong MỘT giao dịch, chưa có dòng thì tạo dòng (lưu lần đầu), có dòng thì cập nhật cả ba giá trị cùng một lần; điền cột kiểm toán; lưu kết quả ở `CommandRequest`; lõi ghi nhật ký cùng giao dịch.
5. Đóng hộp. Từ lúc đó các hộp ghi, huỷ, chuyển lấy số trang tối đa mới cho thao tác mới; giao dịch cũ không đổi.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-08-10-1 | Chức năng KHÔNG thuộc key nào (§4 tệp luồng): cấu hình khách sạn, không đổi trạng thái hồ sơ quy trình nào và không có hành động nhật ký quy trình (`EProcessLogAction`). | 16_NEW_BusinessFlow §4, A-22 |
| R-08-10-2 | Mỗi khách sạn có tối đa MỘT dòng `FolioSetting` (duy nhất theo `HotelId`); `HotelId` là khách sạn đang mở, bất biến sau khi tạo; máy chủ từ chối lệnh mang `HotelId` khác khách sạn đang mở, kể cả gọi thẳng API. | BR-M08-111, BR-M08-001, A-10, FolioSetting.sql |
| R-08-10-3 | Chưa có dòng thì mọi chức năng dùng `MaxPage` 6, `MaxQuantity` 100 và `AllowManualHourPrice` tắt; KHÔNG tạo dòng tự động; lưu lần đầu mới tạo dòng. | BR-M08-111, BR-M08-203, CR-07 |
| R-08-10-4 | `MaxPage` (CF-08) là bắt buộc, số nguyên từ 1 đến 99, mặc định 6; giá trị 100 bị loại vì trang 100 dành riêng cho giao dịch đã huỷ; sai thì chặn "Số trang tối đa phải là số nguyên từ 1 đến 99". Ràng buộc `CK_FolioSetting_MaxPage` của CSDL là lưới an toàn. | BR-M08-109, CF-08, Q-63 |
| R-08-10-5 | `MaxPage` là số bill (trang) chọn được của một Folio; dùng bao nhiêu trang do người ghi chọn, hệ thống KHÔNG tự tạo trang theo số khách. Hộp thoại hiện hướng dẫn nguyên văn: "Mỗi trang là một bill của Folio; muốn mỗi người trả riêng một bill thì đặt số trang tối đa không nhỏ hơn số bill cần dùng." | BR-M08-109, D36 |
| R-08-10-6 | Đổi `MaxPage` chỉ áp cho thao tác mới, KHÔNG đổi `Page` của giao dịch cũ. Giảm `MaxPage` xuống thấp hơn trang lớn nhất đang có giao dịch hiệu lực (chưa ở trang 100) của khách sạn thì chặn "Không thể giảm xuống [N]: khách sạn đang có giao dịch ở trang [M]"; giao dịch hiệu lực của đơn đã hoàn tất cũng tính, vì thẻ Trang chỉ liệt kê trang từ 1 đến CF-08 nên giao dịch ở trang lớn hơn sẽ không còn thấy. | BR-M08-110, OQ-M08-074, CF-08, INV-01 |
| R-08-10-7 | `MaxQuantity` (CF-43) là bắt buộc, số từ 1 đến 9,999.999 và tối đa 3 chữ số thập phân, mặc định 100 khi chưa có dòng hoặc cột trống; sai thì chặn "Số lượng tối đa phải từ 1 đến 9,999.999". Giá trị này là giới hạn số lượng một dòng giao dịch ở kiểm GATE-09 của F-08-02 ("Số lượng vượt giới hạn [N]"). | BR-M08-203, BR-M08-195, CF-43, CR-07, AC-M08-287 |
| R-08-10-8 | Hạ `MaxQuantity` KHÔNG bị chặn bởi giao dịch cũ có số lượng lớn hơn; giao dịch cũ không đổi, chỉ áp cho lần ghi sau. | BR-M08-203, AC-M08-287 |
| R-08-10-9 | `AllowManualHourPrice` (CF-46) là bắt buộc, bật hoặc tắt, mặc định tắt; bật thì hộp thoại Check-out cho nhập tiền giờ bằng tay khi thiếu mốc giờ (VW-08 trả `THIEU_MOC_GIO`); MOD-06 đọc cờ này qua VW-06. | BR-M08-203, BR-M08-202, CF-46, F-08-09 |
| R-08-10-10 | Ba giá trị lưu CHUNG một lần, cùng một dòng `FolioSetting`, trong một giao dịch: một giá trị sai thì không ghi gì. Đổi giá trị chỉ áp cho thao tác mới, không đổi giao dịch đã ghi. | BR-M08-203, BR-M08-110 |
| R-08-10-11 | Cột kiểm toán biến thể AUD4: `CreatedDate`, `CreatedUser` tự điền khi tạo dòng (người đang đăng nhập; dữ liệu nạp ghi `CreatedUser` 0); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu rồi tự điền mỗi lần sửa; người dùng không nhập bốn cột này. | BR-M08-111, A-59 |
| R-08-10-12 | Lệnh lưu mang `RequestId` do giao diện sinh MỘT lần khi mở hộp thoại, giữ khi bấm Lưu lại, gửi lại hoặc tải lại, chỉ sinh lại sau lần lưu thành công hoặc `ERR-STATE`; máy chủ tra `RequestId` TRƯỚC khi so `ExpectedUpdatedDate`; bấm Lưu hai lần cùng `RequestId` chỉ ghi một lần và chỉ một bộ dòng nhật ký, lần sau trả kết quả lần đầu (`ERR-DUP`). | BR-M08-212, BR-M08-013, DC-08, CommandRequest.sql |
| R-08-10-13 | Lệnh lưu mang `ExpectedUpdatedDate` (`UpdatedDate` của dòng lúc mở hộp thoại, trống thì `CreatedDate`, trống hẳn khi khách sạn chưa có dòng): dòng đã được người khác sửa, hoặc chưa có dòng lúc mở mà nay đã có, thì `ERR-STATE` "Cấu hình số trang Folio đã được người khác sửa, hãy mở lại hộp thoại" và không ghi gì; nhờ vậy hai người cùng lưu lần đầu không gây lỗi ràng buộc duy nhất `HotelId`. | BR-M08-212, BR-M08-111, AC-M08-328 |
| R-08-10-14 | Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`; mọi từ chối khác (giá trị sai, giảm `MaxPage` bị chặn) KHÔNG lưu để sửa rồi bấm lại vẫn chạy được. | BR-M08-212, DC-08, CommandRequest.sql |
| R-08-10-15 | Lệnh lưu không ghi số liệu theo ngày: KHÔNG lấy khoá chia sẻ `TimeSystem`, KHÔNG mang `ExpectedDate` và không nhận `ERR-DAY`, `ERR-INPUT`, `ERR-BUSY`; so sánh `ExpectedUpdatedDate` rồi ghi trong một giao dịch là đủ chống ghi đè. | BR-M08-212, BR-M08-014, BR-M08-007 |
| R-08-10-16 | Nhật ký ghi vào `adm.Log` của lõi, cùng giao dịch với dữ liệu nghiệp vụ: sửa MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới" (ví dụ "MaxPage: 6 → 8"), `ObjectType` / `ObjectId` = chức năng / `FolioSetting.Id`, `DepartmentId` = khách sạn; lưu lần đầu (tạo dòng) ghi MỘT dòng thao tác tạo cấu hình kèm ba giá trị. Nhật ký của lõi không bị xoá hay che. | BR-M08-203, BR-M08-111, A-67, A-56 [AI đề xuất phần tạo dòng] |
| R-08-10-17 | Ba giá trị là cấu hình khách sạn, không phải dữ liệu cá nhân nên nhật ký ghi "cũ → mới" đầy đủ; quy tắc che dữ liệu cá nhân của Q-62 điểm 1 không áp. | A-67, Q-62 [AI đề xuất] |
| R-08-10-18 | Lưu mà cả ba giá trị y nguyên (không đổi gì) thì máy chủ trả thành công, KHÔNG ghi nhật ký và KHÔNG đổi `UpdatedDate`, `UpdatedUser`; giao diện khoá nút Lưu khi chưa đổi gì. | BR-M08-203, A-67 [AI đề xuất, SRS không nêu] |
| R-08-10-19 | Giá trị mới có hiệu lực ngay cho thao tác mới của mọi người dùng của khách sạn: số trang chọn được ở F-08-01 (thẻ Trang, từ trang 1 đến `MaxPage`), F-08-02, F-08-03, F-08-05; giới hạn số lượng ở F-08-02; cờ nhập tay tiền giờ ở hộp Check-out của MOD-06 (F-06-07). Không cần đăng nhập lại. | BR-M08-110, BR-M08-031, BR-M08-195, BR-M08-202 |
| R-08-10-20 | Quyền theo `Controller/Action` ở SSO (A-09); mã hành động SRS M08-F10-VIEW (luôn hiện), M08-F10-EDIT chỉ là cột truy vết, không dùng làm tên quyền; người không có quyền sửa chỉ xem, không thấy nút Lưu. | A-09, D12, BR-M08-003 |
| R-08-10-21 | Chức năng không phát và không nhận sự kiện, không đọc ngày hệ thống, không có thao tác xoá: không xoá được dòng `FolioSetting` (không có nút Xoá); muốn trở lại mặc định thì lưu lại 6, 100, tắt. | BR-M08-111, FolioSetting.sql [AI đề xuất phần không có xoá] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `MaxPage` ngoài 1 đến 99 hoặc không phải số nguyên | MAX_PAGE_INVALID | "Số trang tối đa phải là số nguyên từ 1 đến 99" dưới ô; Lưu khoá; máy chủ từ chối, không ghi |
| `MaxQuantity` ngoài 1 đến 9,999.999 hoặc quá 3 chữ số thập phân | MAX_QUANTITY_INVALID | "Số lượng tối đa phải từ 1 đến 9,999.999" dưới ô; Lưu khoá; máy chủ từ chối, không ghi |
| Giảm `MaxPage` xuống thấp hơn trang đang có giao dịch hiệu lực | MAX_PAGE_IN_USE | "Không thể giảm xuống [N]: khách sạn đang có giao dịch ở trang [M]"; giữ hộp, không ghi; không lưu theo `RequestId` |
| Dòng đã được người khác sửa, hoặc chưa có dòng lúc mở mà nay đã có | ERR-STATE | "Cấu hình số trang Folio đã được người khác sửa, hãy mở lại hộp thoại"; không ghi; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả lần đầu, không ghi lần hai, không thêm dòng nhật ký |
| `HotelId` của lệnh khác khách sạn đang mở | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Người dùng không có quyền sửa gọi lệnh lưu | FORBIDDEN | Từ chối; giao diện đã ẩn nút Lưu [AI đề xuất tên mã] |
| Hộp thoại nạp lỗi | (lỗi tải) | `g-error-state` kèm nút Thử lại; không tạo dòng cấu hình |

## Phạm vi dữ liệu & quyền
- Quản trị viên xem và sửa cấu hình của khách sạn đang mở; không thấy hay sửa cấu hình của khách sạn khác (A-10). Giai đoạn 1 luồng phẳng (D12): mọi người dùng vào được mọi khách sạn.
- Quyền theo `Controller/Action` ở SSO (A-09): xem `FolioSetting/Index`, lưu `FolioSetting/Edit` [AI đề xuất tên]; mã truy vết SRS (không dùng làm tên quyền): M08-F10-VIEW, M08-F10-EDIT. Chức năng không có hành động nhạy cảm riêng.
- Tác nhân: tệp luồng §4 ghi QUAN_TRI; SRS ghi Quản lý và Quản trị viên — theo tệp luồng, chưa lệch hành vi vì luồng phẳng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `FolioSetting` | SELECT | `Id`, `HotelId`, `MaxPage`, `MaxQuantity`, `AllowManualHourPrice`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`); chưa có dòng thì dùng mặc định, không INSERT khi chỉ xem |
| `FolioSetting` | INSERT | `HotelId`, `MaxPage`, `MaxQuantity`, `AllowManualHourPrice`, `CreatedDate`, `CreatedUser` — chỉ khi lưu lần đầu |
| `FolioSetting` | UPDATE | `MaxPage`, `MaxQuantity`, `AllowManualHourPrice`, `UpdatedDate`, `UpdatedUser` — lần lưu thứ hai trở đi; không DELETE |
| `Transaction` | SELECT | `HotelId`, `Page` — trang lớn nhất đang có giao dịch hiệu lực (chưa ở trang 100) của khách sạn, khi giảm `MaxPage` |
| `Hotel` | SELECT | `Id`, `Code`, `Name` — tên khách sạn ở tiêu đề hộp thoại |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |

Nhật ký thao tác và nhật ký đổi giá trị từng trường ghi vào `adm.Log` của lõi (A-67), không có bảng riêng. Chức năng không phát sự kiện nên không cần outbox [chờ A-55]. Mọi bảng đã có tệp ở `sql-table/`; không có bảng nào còn thiếu tệp.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`, ghi chú ô của `settings-page.md`); tên ô, giới hạn, mặc định và thông điệp lấy từ SRS (`04_F10`, bảng Trường dữ liệu; AC-M08-118, 119, 120, 287, 328, 329). **SRS không có mockup** nhưng nói rõ "hộp thoại", "Lưu khoá khi một giá trị chưa hợp lệ hoặc đang xử lý" và nút Đóng, nên bố cục chi tiết là thiết kế mới của AI (D10). Không phải danh mục nên điểm chung C1–C5 (chip trạng thái, Xuất Excel) không áp; nút Lịch sử theo chuẩn khung. Không có màn xem riêng (D11).

**Màn và luồng.** M1 Hộp Cấu hình Folio (`form-dialog`, `dialog-md`, chế độ chỉ sửa, mở từ mục "Số trang Folio tối đa" trong cấu hình của khách sạn) → bấm **Lưu** → đóng hộp và toast. Không có thêm, không có xoá, không có "Lưu và thêm mới". Lỗi `ERR-STATE` hoặc chặn giảm `MaxPage` hiện trong chính hộp.

**M1 — Hộp Cấu hình Folio.** Đầu hộp `g-dialog-header`: tiêu đề "Cấu hình Folio · [Tên khách sạn]"; nút `Lịch sử` (nhật ký của lõi) ở `[actions]`, khoá kèm tooltip "Chưa có lịch sử" khi khách sạn chưa có dòng. Thân (3 ô, một lưới, không chia nhóm vì dưới 5 ô):
- **Số trang Folio tối đa*** — ô số nguyên (`ct-field type="number"`), từ 1 đến 99, điền sẵn 6 khi chưa có dòng. Ghi chú dưới ô (đúng hướng dẫn SRS): "Mỗi trang là một bill của Folio; muốn mỗi người trả riêng một bill thì đặt số trang tối đa không nhỏ hơn số bill cần dùng." Lỗi dưới ô: "Số trang tối đa phải là số nguyên từ 1 đến 99".
- **Số lượng tối đa của một dòng giao dịch*** — ô số (`ct-field type="number"`), từ 1 đến 9,999.999, tối đa 3 chữ số thập phân, điền sẵn 100. Ghi chú: "Áp khi ghi dịch vụ; dòng vượt giới hạn bị từ chối." Lỗi: "Số lượng tối đa phải từ 1 đến 9,999.999".
- **Cho nhập tay tiền giờ khi thiếu mốc giờ** — công tắc (`ct-field type="toggle"`), tắt mặc định. Ghi chú: "Bật: hộp thoại Check-out cho nhập tiền giờ bằng tay khi bảng giá giờ thiếu mốc giờ."
Dải `g-note` tông info ở đầu thân chỉ khi chưa có dòng: "Khách sạn chưa lưu cấu hình Folio: đang dùng giá trị mặc định (6 trang, số lượng 100, tắt nhập tay tiền giờ)". Dòng gợi ý cuối thân: "Đổi giá trị chỉ áp cho thao tác mới; giao dịch đã ghi không đổi. Có hiệu lực ngay."
Chân hộp `g-dialog-footer`: `Đóng` (phụ) và `Lưu` (chính; khoá khi form chưa hợp lệ, chưa đổi gì hoặc đang xử lý; quay khi lưu). Không `Xoá`, không "Lưu và thêm mới".

**Trạng thái và thông báo.** Nạp: `g-skeleton`; lỗi nạp: `g-error-state` + "Thử lại". Chặn giảm `MaxPage`: lỗi dưới ô Số trang "Không thể giảm xuống [N]: khách sạn đang có giao dịch ở trang [M]", giữ hộp và giá trị. `ERR-STATE`: dải `g-note` tông lỗi ở đầu thân "Cấu hình số trang Folio đã được người khác sửa, hãy mở lại hộp thoại" kèm nút `Tải lại` (nạp giá trị mới, sinh `RequestId` mới). Thành công: toast `success` "Đã lưu cấu hình Folio" và đóng hộp. Chế độ đọc (không có quyền sửa): ba ô `disabled`, ẩn `Lưu`, chỉ còn `Đóng`. Không có hộp xác nhận (lưu có hiệu lực ngay và không phá huỷ).

**Hình phác (M1).**
```
 Cấu hình Folio · Khách sạn Sen                              [Lịch sử]  ×
 ⓘ Khách sạn chưa lưu cấu hình Folio: đang dùng giá trị mặc định.
 Số trang Folio tối đa *            [   6   ]
   Mỗi trang là một bill của Folio; muốn mỗi người trả riêng một bill ...
 Số lượng tối đa của một dòng giao dịch *   [  100  ]
   Áp khi ghi dịch vụ; dòng vượt giới hạn bị từ chối.
 Cho nhập tay tiền giờ khi thiếu mốc giờ    ( ○ Tắt )
 Đổi giá trị chỉ áp cho thao tác mới; có hiệu lực ngay.
                                                        [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-08-10-1 | Mở từ một mục menu trong khu cấu hình khách sạn, hiện hộp `form-dialog` `dialog-md` (đúng chữ SRS "hộp thoại") | Thêm một thẻ vào tab 1 của hộp khách sạn bảy tab (F-02-01 đã duyệt, phải sửa F-02-01), hoặc một trang `settings-page`: luật khung cấm `form-dialog` cho cài đặt nhiều nhóm nhưng ở đây chỉ một nhóm ba ô |
| UI-08-10-2 | Tên mục và tiêu đề hộp "Cấu hình Folio" vì hộp có ba giá trị; tên chức năng giữ "Số trang Folio tối đa" | Giữ "Số trang Folio tối đa" làm tên mục: đúng SRS nhưng người dùng khó đoán hai giá trị còn lại nằm ở đây |
| UI-08-10-3 | Ba giá trị một hộp, MỘT nút `Lưu` (đúng BR-M08-203: lưu chung một lần, một dòng `FolioSetting`) | Ba thẻ lưu riêng như `settings-page`: đổi một giá trị gọn hơn nhưng trái "lưu chung một lần" và cần ba lệnh |
| UI-08-10-4 | Nút `Lưu` khoá khi chưa đổi gì [AI đề xuất] | Luôn bật (máy chủ vẫn trả thành công không ghi gì theo R-08-10-18) |
| UI-08-10-5 | Sau `ERR-STATE` giữ hộp, hiện `g-note` lỗi và nút `Tải lại` (nạp giá trị mới, sinh `RequestId` mới) | Đóng hộp ngay và toast lỗi, người dùng mở lại (đúng chữ SRS "hãy mở lại hộp thoại", mất giá trị đang gõ) |
| UI-08-10-6 | Không hiện "trang lớn nhất đang có giao dịch" cạnh ô Số trang; chỉ báo lỗi khi bấm Lưu (SRS không công bố giá trị này) | Hiện gợi ý "Đang có giao dịch tới trang [M]" để người dùng biết cận dưới: ngoài SRS, cần thêm một truy vấn đọc |
| UI-08-10-7 | Nút `Lịch sử` ở đầu hộp (nhật ký của lõi), không Xuất / Nhập Excel | Bỏ nút Lịch sử (mất tra cứu ai đổi cấu hình khi nào) |

## Còn mở
- Giao diện: đề xuất ở mục Giao diện dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm bảy điểm UI-08-10-1…7; mặc định đang dùng là cột "Đề xuất mặc định". A-81 (điểm AI tự đặt ở bảng MOD-08, trong đó hai CHECK `CK_FolioSetting_MaxPage`, `CK_FolioSetting_MaxQuantity` là lưới an toàn do AI đặt) đang chờ dev xem.
- OQ-M08-074 (SRS còn mở): giảm `MaxPage` bị chặn bởi giao dịch của cả đơn đã hoàn tất từ lâu, khách sạn lâu năm có thể không giảm được; chỉ tính đơn chưa hoàn tất có được không. Mặc định đang dùng: giữ nguyên, tính mọi đơn (R-08-10-6). Muốn đổi phải sửa BR-M08-031 cho thẻ Trang liệt kê cả trang vượt `MaxPage`.
- SRS lệch A-67: BR-M08-203, BR-M08-212 và AC-M08-287, AC-M08-328 nói ghi `AuditLog` giá trị cũ và mới; theo A-67 nhật ký đổi giá trị ghi vào `adm.Log`, một dòng mỗi trường (R-08-10-16). Cách ghi lần lưu đầu (tạo dòng) là [AI đề xuất].
- Tác nhân SRS (Quản lý, Quản trị viên) khác tệp luồng §4 (QUAN_TRI) — theo tệp luồng, chưa lệch hành vi vì luồng phẳng (D12).
- SRS không nói có khoá giữa việc kiểm "trang lớn nhất đang dùng" và ghi giao dịch mới: F-08-02 và F-08-05 kiểm `Page` từ 1 đến CF-08 lúc ghi (BR-M08-022, BR-M08-068) nên ghi mới ở trang vừa bị giảm sẽ bị chặn, nhưng một giao dịch commit đúng lúc quản trị viên đang bấm Lưu giảm `MaxPage` có thể nằm ở trang vừa vượt. Hai lệnh không chung khoá nên khả năng này hiếm; GĐ 6 xác nhận có cần khoá hay không.
- Lưu mà không đổi gì (R-08-10-18) và không có thao tác xoá dòng (R-08-10-21) là [AI đề xuất]: SRS không nêu.
- Tên quyền `FolioSetting/Index`, `FolioSetting/Edit` và tên các mã lỗi kỹ thuật là [AI đề xuất]; chốt ở GĐ 6.
