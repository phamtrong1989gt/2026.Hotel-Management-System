---
id: F-10-09
name: Danh mục ca
module: ShiftCash
module_no: 10
actor: QUAN_LY — Quản lý
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §2.3 §2.15 §4, doc/modules/MOD-10_ca-lam-viec/04_F09_danh-muc-ca.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F09.md, doc/modules/MOD-10_ca-lam-viec/08_diem-mo.md, A-09, A-10, A-18, A-59, A-60, A-67, A-72, Q-56, Q-66, BR-M10-001, BR-M10-005, BR-M10-006, BR-M10-014, BR-M10-016, BR-M10-072, BR-M10-103, BR-M10-107, BR-M10-108, BR-M10-109, BR-M10-110, BR-M10-111, BR-M10-112, BR-M10-113, BR-M10-114, BR-M10-115, OQ-M10-044, OQ-M10-045, DC-08, INV-19, CR-04, CR-13, D93]
tables:
  - sql-table/ShiftDefinition.sql | doc-ghi
  - sql-table/Shift.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: []
open: []
---

# F-10-09 — Danh mục ca

## Mục tiêu
Cho Quản lý (và Quản trị viên) khai danh mục ca của khách sạn (ví dụ ca sáng, chiều, đêm; mỗi ca có tên, giờ bắt đầu, giờ kết thúc, thứ tự) để lễ tân và thu ngân chọn khi Mở ca (F-10-01). Danh mục **chỉ là nhãn và gợi ý theo giờ**: ca làm việc (`Shift`) vẫn mở và đóng vào bất kỳ lúc nào, không ràng buộc giờ mở hay giờ đóng với giờ của ca định nghĩa; lịch phân ca (ai làm ca nào ngày nào) chưa làm (OQ-M10-044).

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md` mục 2.3 và §4), tác nhân Quản lý (`QUAN_LY`), **KHÔNG phải key quy trình**: "danh mục có cờ Sử dụng, không phải trạng thái của hồ sơ quy trình". Cờ Sử dụng là cột `IsActive` (Đang dùng hoặc Ngừng dùng); thêm, sửa, ngừng dùng và dùng lại không đổi trạng thái `CA.*` của ca nào và không có mã hành động nhật ký của key. Điểm nối: ô chọn ca của F-10-01 đọc danh mục này; VW-11 (F-10-07) công bố mã ca của mỗi ca làm việc.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, vai trò Quản lý hoặc Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đã chọn (A-10, D13); mỗi khách sạn một danh mục riêng, không có danh mục dùng chung.
- Không cần ngày hệ thống, không cần mở ca; không có dữ liệu khởi tạo (khách sạn mới chưa có ca nào).
- Thêm, sửa, ngừng dùng, dùng lại KHÔNG lấy khoá `TimeSystem` và khoá `Shift`: danh mục không đổi số liệu tiền hay trạng thái của ca (R-10-09-20).

## Luồng chính
**Xem danh mục** (M10-F09-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) của khách sạn đang chọn theo Thứ tự, rồi Giờ bắt đầu, rồi mã tăng dần; chip Trạng thái mặc định Tất cả.
2. Người dùng lọc Trạng thái (Tất cả, Đang dùng, Ngừng dùng), đổi trang hoặc bấm Làm mới: máy chủ trả trang mới kèm tổng số dòng. Chưa có ca nào thì hiện "Khách sạn chưa có ca nào. Bấm Thêm ca để tạo ca đầu tiên."

**Thêm ca** (M10-F09-ADD)
1. Người dùng bấm Thêm ca: hộp thoại mở với Thứ tự điền sẵn (số lớn nhất hiện có của khách sạn cộng 1, khách sạn chưa có ca thì 1); giao diện sinh MỘT `RequestId` cho ý định này.
2. Nhập Tên, Giờ bắt đầu, Giờ kết thúc (và đổi Thứ tự nếu cần); biểu tượng hợp lệ báo đủ hoặc thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm đầu vào (R-10-09-4…9), tra `RequestId`, kiểm `HotelId`; hợp lệ thì ghi dòng mới ở trạng thái Đang dùng (`UpdatedDate` bằng `CreatedDate`), lõi ghi nhật ký cùng giao dịch; đóng hộp thoại và nạp lại danh sách.

**Sửa ca** (M10-F09-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất (không còn thì "Dữ liệu không tồn tại") rồi mở hộp thoại; giao diện nhớ `UpdatedDate` lúc mở làm `ExpectedUpdatedDate` và sinh `RequestId`.
2. Đổi trường rồi bấm Lưu (khoá khi chưa đổi gì); nếu Tên, Giờ bắt đầu hoặc Giờ kết thúc đổi và ca đã được chọn ở ít nhất một ca làm việc: hiện xác nhận "Ca này đã được chọn ở [n] ca làm việc. Đổi tên hoặc giờ sẽ đổi nhãn hiển thị của các ca đó. Bạn có chắc muốn lưu?"; Xác nhận thì gửi `ConfirmUsed` bằng true, Từ chối thì không ghi, giữ hộp sửa.
3. Máy chủ kiểm đầu vào, `HotelId`, `ExpectedUpdatedDate` và `ConfirmUsed`; hợp lệ thì cập nhật, đặt `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký trước và sau; đóng hộp thoại và nạp lại danh sách.

**Ngừng dùng và Dùng lại** (M10-F09-DEACTIVATE, M10-F09-REACTIVATE)
1. Người dùng bấm Ngừng dùng trên dòng Đang dùng, hoặc Dùng lại trên dòng Ngừng dùng: lệnh mang `RequestId` và `ExpectedUpdatedDate`; KHÔNG có hộp xác nhận.
2. Máy chủ kiểm `HotelId` và `ExpectedUpdatedDate`; đổi `IsActive`, đặt `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký trước và sau.
3. Ca Ngừng dùng không còn ở ô chọn ca của Mở ca; mọi ca làm việc đã chọn ca đó giữ nguyên `ShiftDefinitionId` (kể cả ca đang mở).

## Quy tắc nghiệp vụ
> **Giai đoạn bộ sinh #25 (dev chốt 2026-11-23 — `_session/decisions.md` A-94):** lớp dùng chung `CommandRequestGuard` mới; `ExpectedUpdatedDate` + `ConfirmUsed`; CÓ Xuất + Nhập Excel, KHÔNG chọn dòng / hàng loạt / xoá. Quy tắc dưới đây GIỮ NGUYÊN làm nguồn chân lý.

| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-09-1 | Chức năng KHÔNG thuộc key nào: nằm ở §4 của tệp luồng (tác nhân `QUAN_LY`, "danh mục có cờ Sử dụng"). Thêm, sửa, ngừng dùng, dùng lại không đổi trạng thái hồ sơ quy trình và không có hành động nhật ký của key (`EProcessLogAction`). | 16_NEW_BusinessFlow §4, A-18 |
| R-10-09-2 | Danh mục ca là bảng `ShiftDefinition` do MOD-10 làm chủ: một dòng là một ca của MỘT khách sạn; `HotelId` bắt buộc và bất biến. Mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của dòng với `HotelId` của lệnh và với khách sạn đã chọn, từ chối khi sai kể cả gọi thẳng API. Mỗi khách sạn một danh mục riêng. | BR-M10-107, BR-M10-001, A-10, D93 |
| R-10-09-3 | Danh mục KHÔNG ĐƯỢC xoá dòng: chỉ Ngừng dùng và Dùng lại; màn hình KHÔNG có nút Xoá (gọi thẳng API xoá bị từ chối). Danh mục KHÔNG ràng buộc ca làm việc: không đòi giờ mở hay giờ đóng ca nằm trong khoảng giờ của ca định nghĩa, không kiểm trùng khoảng giờ giữa các ca định nghĩa, không tạo lịch phân ca; khách sạn không bắt buộc phải có ca nào đang dùng. | BR-M10-107, BR-M10-111, OQ-M10-044 |
| R-10-09-4 | `Name` bắt buộc, từ 1 đến 100 ký tự sau khi bỏ khoảng trắng đầu và cuối (khoảng trắng đầu và cuối bị cắt khi lưu); trống hoặc dài quá 100 ký tự thì khoá nút Lưu và hiện "Tên ca từ 1 đến 100 ký tự." Máy chủ kiểm lại khi gọi thẳng API. Ràng buộc `CK_ShiftDefinition_Name` là lưới an toàn. | BR-M10-108, BR-M10-103, ShiftDefinition.sql |
| R-10-09-5 | `Name` duy nhất trong khách sạn: so sánh không phân biệt hoa thường, trên chuỗi đã cắt khoảng trắng đầu và cuối, và tính cả ca Ngừng dùng; trùng thì chặn "Đã có ca tên [tên] ở khách sạn này." (muốn dùng lại tên của ca Ngừng dùng thì bấm Dùng lại ca đó). Khi sửa, kiểm trùng loại trừ chính dòng đang sửa. Chỉ mục duy nhất `UX_ShiftDefinition_HotelId_Name` (thường, không lọc, so sánh nhờ collation của CSDL, A-60) là chốt cuối. | BR-M10-108, A-60, ShiftDefinition.sql |
| R-10-09-6 | `StartTime` và `EndTime` bắt buộc, theo giờ Việt Nam UTC+7, dạng giờ và phút từ 00:00 đến 23:59 (giây luôn 0); sai định dạng hoặc ngoài khoảng thì khoá nút Lưu và hiện "Giờ phải từ 00:00 đến 23:59." | BR-M10-109, DC-01, BR-M10-006 |
| R-10-09-7 | `EndTime` bằng `StartTime` thì chặn "Giờ kết thúc phải khác giờ bắt đầu." (ràng buộc `CK_ShiftDefinition_Time` là lưới an toàn). `EndTime` nhỏ hơn `StartTime` nghĩa là ca qua nửa đêm (ví dụ 22:00 đến 06:00 là từ 22:00 tới 06:00 sáng hôm sau): cột Qua nửa đêm hiện Có. Cờ `IsOvernight` TÍNH RA khi đọc, không lưu. | BR-M10-109, ShiftDefinition.sql |
| R-10-09-8 | Khoảng giờ của ca là từ `StartTime` đến trước `EndTime` (có tính giờ bắt đầu, không tính giờ kết thúc), dùng cho gợi ý chọn sẵn ca ở Mở ca (F-10-01); ca thường chứa giờ H khi `StartTime` không lớn hơn H và H nhỏ hơn `EndTime`, ca qua nửa đêm chứa H khi H không nhỏ hơn `StartTime` hoặc H nhỏ hơn `EndTime`. | BR-M10-109, BR-M10-113 |
| R-10-09-9 | `Order` là số nguyên từ 0 đến 9999, cho phép trùng giữa các ca, mặc định bằng `Order` lớn nhất hiện có của khách sạn cộng 1 (khách sạn chưa có ca thì 1); sai thì khoá nút Lưu và hiện "Thứ tự phải là số nguyên từ 0 đến 9999." Thứ tự sắp xếp dùng chung cho danh sách, ô chọn ca của Mở ca và việc chọn ca gợi ý khi nhiều ca cùng chứa một giờ là `Order` tăng dần, rồi `StartTime` tăng dần, rồi mã tăng dần. | BR-M10-110, ShiftDefinition.sql |
| R-10-09-10 | Trạng thái là `IsActive` (bit): mặc định true (Đang dùng) khi thêm. Ngừng dùng đặt false và Dùng lại đặt true; hai lệnh chỉ đổi cột này cùng `UpdatedDate`, `UpdatedUser`. Ngừng dùng ca còn ca làm việc chưa đóng thì phải xác nhận (R-10-09-24). | BR-M10-111 |
| R-10-09-11 | Ca Ngừng dùng KHÔNG hiện ở ô chọn ca của Mở ca và Mở ca không nhận mã của ca Ngừng dùng ("Ca đã chọn không còn dùng. Hãy chọn ca khác.", việc của F-10-01), nhưng KHÔNG đổi ca làm việc đã chọn ca đó: `Shift.ShiftDefinitionId` giữ nguyên, kể cả ca đang mở, và VW-11 vẫn trả mã đó. | BR-M10-111, BR-M10-113, BR-M10-005, AC-M10-154 |
| R-10-09-12 | `UsedCount` TÍNH RA, không lưu: số dòng `Shift` của khách sạn có `ShiftDefinitionId` bằng mã ca (kể cả ca đã đóng); hiện ở cột Số ca làm việc đã chọn và dùng để quyết định hộp xác nhận ở R-10-09-13. | BR-M10-112, Shift.sql |
| R-10-09-13 | Sửa ca đã được chọn: khi lệnh Sửa đổi `Name`, `StartTime` hoặc `EndTime` của ca có `UsedCount` lớn hơn 0, giao diện hiện xác nhận "Ca này đã được chọn ở [n] ca làm việc. Đổi tên hoặc giờ sẽ đổi nhãn hiển thị của các ca đó. Bạn có chắc muốn lưu?" và lệnh chỉ chạy khi mang `ConfirmUsed` true. Lệnh gọi thẳng API thiếu `ConfirmUsed` trong trường hợp này bị từ chối "Ca đã được dùng, hãy xác nhận lại." và không ghi gì. Chỉ đổi `Order` thì không cần xác nhận. `ConfirmUsed` là tham số của lệnh, không lưu. | BR-M10-112, AC-M10-155 |
| R-10-09-14 | Các ca làm việc đã chọn ca vẫn mang đúng mã (`Shift.ShiftDefinitionId` bất biến, BR-M10-005); chỉ nhãn tra theo mã đổi khi sửa tên hoặc giờ. Ca làm việc đã đóng không đổi gì; chức năng KHÔNG ghi cột nào của `Shift`. | BR-M10-112, BR-M10-005, BR-M10-107 |
| R-10-09-15 | Mọi lệnh ghi (Thêm, Sửa, Ngừng dùng, Dùng lại) mang `RequestId` (DC-08): giao diện sinh MỘT lần cho mỗi ý định thao tác (mở hộp thoại hoặc bấm nút), giữ khi bấm lại, gửi lại hoặc tải lại. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedUpdatedDate`: gửi lại cùng `RequestId` sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`), không ghi lần hai. Chỉ kết quả Thành công và `ERR-STATE` được lưu theo (`HotelId`, `RequestId`) ở `CommandRequest`; mọi từ chối khác (tên trùng, đầu vào sai, thiếu xác nhận) KHÔNG lưu nên gửi lại sau khi sửa vẫn chạy; sau `ERR-STATE` giao diện sinh `RequestId` mới. | BR-M10-014, BR-M10-115, DC-08, INV-19 |
| R-10-09-16 | Sửa, Ngừng dùng và Dùng lại mang `ExpectedUpdatedDate` là `UpdatedDate` của dòng lúc người dùng mở màn; `UpdatedDate` được đặt bằng `CreatedDate` khi tạo dòng và đổi ở mỗi lần sửa, ngừng dùng hoặc dùng lại; lệch lúc lưu thì `ERR-STATE` "Ca đã được người khác đổi, vui lòng tải lại rồi làm lại." và không ghi gì. Lệnh Thêm không có `ExpectedUpdatedDate`. | BR-M10-115, DC-08 |
| R-10-09-17 | Máy chủ kiểm đầu vào của mọi lệnh ghi độc lập với giao diện (tên, giờ, thứ tự, `HotelId`), TRƯỚC khi ghi; lệnh sai bị từ chối cả lệnh, không ghi gì và không sinh nhật ký. | BR-M10-115, BR-M10-103 |
| R-10-09-18 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate` KHÔNG trống (bằng `CreatedDate` khi tạo dòng, đổi ở mỗi lần sửa, ngừng dùng hoặc dùng lại), `UpdatedUser` trống cho tới lần sửa đầu tiên rồi tự điền; người dùng không nhập. Mọi thời điểm theo giờ Việt Nam UTC+7. Không có dữ liệu khởi tạo. | BR-M10-115, BR-M10-006, BR-M10-016, A-59, Q-66 |
| R-10-09-19 | Nhật ký thao tác và nhật ký đổi giá trị ghi vào `adm.Log` của lõi (A-67), cùng giao dịch với bản ghi, kèm `HotelId`, người thực hiện và thời điểm: Thêm ghi MỘT dòng thao tác; Sửa ghi MỘT dòng mỗi trường đổi (`Name`, `StartTime`, `EndTime`, `Order`), `Action` = "trường: cũ → mới"; Ngừng dùng và Dùng lại ghi một dòng `IsActive`: cũ → mới; `ObjectType` / `ObjectId` là chức năng / ca, `DepartmentId` là khách sạn. Lõi từ chối ghi thì rollback; không có bảng `AuditLog`. Các cột không chứa dữ liệu cá nhân của khách (không áp Q-62). | BR-M10-016, BR-M10-115, A-67, Q-58 |
| R-10-09-20 | Mỗi lệnh ghi là MỘT giao dịch nguyên tử riêng, KHÔNG lấy khoá `TimeSystem` và KHÔNG lấy khoá dòng `Shift` vì danh mục không đổi số liệu tiền hay trạng thái của ca; do đó chức năng không phát sinh `ERR-BUSY` hay `ERR-DAY`. Lỗi ghi thì không đổi gì. | BR-M10-115, BR-M10-015 |
| R-10-09-21 | Danh sách phân trang, lọc Trạng thái (Tất cả, Đang dùng, Ngừng dùng; mặc định Tất cả), sắp xếp và đếm tổng ở máy chủ (DC-14): mặc định 50 dòng, tối đa 100 dòng mỗi trang; thứ tự mặc định `Order` tăng dần, rồi `StartTime`, rồi mã. Cột: Tên, Giờ bắt đầu, Giờ kết thúc, Qua nửa đêm, Thứ tự, Trạng thái, Số ca làm việc đã chọn. Ô chọn ca của Mở ca chỉ lấy ca Đang dùng cùng thứ tự đó. | BR-M10-110, BR-M10-072, BR-M10-113, DC-14 |
| R-10-09-22 | Quyền: năm mã SRS `M10-F09-VIEW`, `-ADD`, `-EDIT`, `-DEACTIVATE`, `-REACTIVATE` khai `inherit_from` theo `M10-F06-VIEW` (xem) và `M10-F06-EDIT` (bốn lệnh ghi), tức cùng vai trò đặt cấu hình ca (Quản lý, Quản trị viên); không mã nào là hành động nhạy cảm và không có `default: deny`. Ở PMS quyền đăng ký theo `Controller/Action` ở SSO (A-09); giai đoạn 1 luồng phẳng (D12). | BR-M10-114, CR-04, CR-13, A-09, D12 |
| R-10-09-23 | Lịch phân ca (ai làm ca nào ngày nào) và việc đổi ca đã chọn sau Mở ca chưa làm ở giai đoạn 1: danh mục chỉ gắn nhãn và gợi ý khi Mở ca; `Shift.ShiftDefinitionId` bất biến sau Mở ca và danh sách ca (F-10-05) chưa hiện hay lọc theo ca định nghĩa. VW-11 chỉ công bố mã ca, không công bố tên hay giờ. | BR-M10-107, BR-M10-113, BR-M10-062, OQ-M10-044, OQ-M10-045 |
| R-10-09-24 | Ngừng dùng ca đang có ca làm việc CHƯA ĐÓNG (Đang mở hoặc Chờ đóng, trong khách sạn) chọn nó VẪN được nhưng phải xác nhận: máy chủ trả `USED_CONFIRM_REQUIRED` "Ca này đang được N ca làm việc chưa đóng dùng, hãy xác nhận lại." kèm `OpenShiftCount`, không ghi và không lưu theo `RequestId`; giao diện hỏi, đồng ý thì gửi lại CÙNG `RequestId` kèm `ConfirmUsed` = true. Các ca làm việc đó giữ nguyên; mở ca mới không chọn được ca này. Dùng lại thì không hỏi. | dev 2026-12-28 «ok … làm mục 23 theo đề xuất» (A-241) |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] trừ `ERR-STATE`, `ERR-DUP` (mã của hợp đồng). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Name` rỗng (kể cả toàn khoảng trắng) hoặc dài quá 100 ký tự | NAME_LENGTH | "Tên ca từ 1 đến 100 ký tự.", khoá nút Lưu, không ghi |
| Trùng `Name` trong khách sạn (kể cả ca Ngừng dùng) | NAME_DUPLICATE | "Đã có ca tên [tên] ở khách sạn này."; không ghi; không lưu theo `RequestId` |
| Giờ sai định dạng hoặc ngoài 00:00…23:59 | TIME_INVALID | "Giờ phải từ 00:00 đến 23:59.", khoá nút Lưu, không ghi |
| Giờ kết thúc bằng giờ bắt đầu | TIME_EQUAL | "Giờ kết thúc phải khác giờ bắt đầu.", không ghi |
| `Order` không phải số nguyên từ 0 đến 9999 | ORDER_INVALID | "Thứ tự phải là số nguyên từ 0 đến 9999.", khoá nút Lưu, không ghi |
| Sửa tên hoặc giờ của ca đã được chọn mà thiếu `ConfirmUsed` (gọi thẳng API, hoặc `UsedCount` đổi giữa lúc mở và lúc lưu) | USED_CONFIRM_REQUIRED | "Ca đã được dùng, hãy xác nhận lại."; không ghi; giao diện hiện xác nhận rồi gửi lại với `ConfirmUsed` true |
| `UpdatedDate` của dòng khác `ExpectedUpdatedDate` (người khác đã đổi) | ERR-STATE | "Ca đã được người khác đổi, vui lòng tải lại rồi làm lại."; không ghi; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Ngừng dùng ca đã Ngừng dùng, hoặc Dùng lại ca đang Đang dùng (gọi thẳng API) | ERR-STATE | Từ chối, không ghi [AI đề xuất] |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả lần đầu, không ghi lần hai |
| Ca hoặc `HotelId` thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối cả lệnh, không ghi [AI đề xuất tên mã] |
| Sửa hoặc ngừng dùng ca không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá ca | NOT_SUPPORTED | Không có thao tác xoá; từ chối nếu gọi thẳng API [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Quản lý và Quản trị viên (SRS) thấy và sửa mọi ca định nghĩa của khách sạn đang mở; không thấy ca của khách sạn khác (A-10). Lễ tân và Thu ngân chỉ đọc danh mục qua ô chọn ca ở Mở ca (F-10-01), không vào màn này (giai đoạn 1 luồng phẳng nên chưa hạn chế).
- Quyền theo `Controller/Action` ở SSO (A-09). Tệp luồng §4 không khai tên quyền cho chức năng không đổi trạng thái: tên [AI đề xuất] `ShiftDefinition/Index`, `ShiftDefinition/Create`, `ShiftDefinition/Edit`, `ShiftDefinition/Deactivate`, `ShiftDefinition/Reactivate`, chốt ở GĐ 6. Mã truy vết SRS (không dùng làm tên quyền): M10-F09-VIEW, -ADD, -EDIT, -DEACTIVATE, -REACTIVATE.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ShiftDefinition` | SELECT | `Id`, `Name`, `StartTime`, `EndTime`, `IsActive`, `Order`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`, `IsActive`); `IsOvernight` tính ra khi đọc, không lưu |
| `ShiftDefinition` | INSERT | `HotelId`, `Name`, `StartTime`, `EndTime`, `IsActive` (true), `Order`, `CreatedDate`, `CreatedUser`, `UpdatedDate` (bằng `CreatedDate`) |
| `ShiftDefinition` | UPDATE | Sửa: `Name`, `StartTime`, `EndTime`, `Order`, `UpdatedDate`, `UpdatedUser`; Ngừng dùng và Dùng lại: `IsActive`, `UpdatedDate`, `UpdatedUser`; không DELETE |
| `Shift` | SELECT COUNT | `ShiftDefinitionId` theo `HotelId` — tính `UsedCount` (cột Số ca làm việc đã chọn, hộp xác nhận); KHÔNG ghi cột nào của `Shift` |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng giao dịch; lỗi ghi thì rollback |

Chức năng KHÔNG phát hay nhận sự kiện và không đụng `TimeSystem`, `Transaction`. Hoá đơn (MOD-09, bảng đã có ở `sql-table/`, A-74) và báo cáo (MOD-15, không có bảng riêng) không liên quan.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột, ô, nút và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F09_danh-muc-ca`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục là thiết kế mới của AI (D10). Áp điểm chung C1–C5 của danh mục (Q-56, đã duyệt): chip trạng thái và hàng tìm ở tiêu đề cột, nút `Lịch sử`, không Xuất / Nhập Excel, một `form-dialog` dùng chung thêm và sửa (`md` khi ≤ 5 ô), không màn xem riêng (D11); điểm khác: danh mục này KHÔNG có xoá nên không có hộp xác nhận xoá (R-10-09-3).

**Màn và luồng.** M1 Danh sách ca (`list`) → bấm **Thêm ca**, hoặc bấm đúp / nút `Sửa` trên dòng → M2 Hộp thêm / sửa ca (`form-dialog`, `dialog-md`, dùng chung) → Lưu khi sửa ca đã được chọn và đổi tên hoặc giờ → M3 Xác nhận đổi nhãn ca đã dùng (`confirm`, `dialog-md`, nút Lưu / Hủy). `Ngừng dùng` và `Dùng lại` là nút trên dòng, làm ngay, không hộp xác nhận. Nút **Lịch sử** ở đầu trang mở nhật ký thao tác (popup lịch sử của lõi).

**M1 — Danh sách ca.** Đầu trang: tiêu đề "Danh mục ca", nút `Thêm ca` (chính), `Làm mới`, `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Đang dùng · Ngừng dùng* (kèm số đếm; mặc định Tất cả). Lưới (8 cột hiện mặc định): STT · Tên · Giờ bắt đầu (HH:mm) · Giờ kết thúc (HH:mm) · Qua nửa đêm (Có / Không) · Thứ tự · Trạng thái (pill có viền: "Đang dùng" xanh, "Ngừng dùng" xám) · Số ca làm việc đã chọn (số, 0 khi chưa có ca nào chọn). Hàng tìm ở tiêu đề cột: Tên (chữ), Trạng thái (chọn, đồng bộ với chip); sắp mặc định Thứ tự, Giờ bắt đầu, mã tăng dần; phân trang 50 dòng (tối đa 100). Cột tác vụ: `Sửa` (nút biểu tượng), `Ngừng dùng` (chỉ dòng Đang dùng), `Dùng lại` (chỉ dòng Ngừng dùng); không chọn nhiều dòng, không xoá. Rỗng chưa có dữ liệu: `g-empty-state` "Khách sạn chưa có ca nào. Bấm Thêm ca để tạo ca đầu tiên." + nút "Thêm ca"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Thành công của Ngừng dùng hoặc Dùng lại: toast "Đã ngừng dùng ca [Tên]" hoặc "Đã dùng lại ca [Tên]" rồi nạp lại; `ERR-STATE`: toast lỗi nêu thông điệp của SRS và nạp lại danh sách.

**M2 — Hộp thêm / sửa ca (`dialog-md`).** Ô (một lưới hai cột, 4 ô nên không chia nhóm): **Tên*** (chữ, ≤ 100, hàng đầy), **Giờ bắt đầu*** (ô giờ và phút HH:mm, 24 giờ), **Giờ kết thúc*** (ô giờ và phút HH:mm), **Thứ tự*** (số nguyên 0 đến 9999, điền sẵn số lớn nhất cộng 1). Dưới hai ô giờ: dòng chỉ đọc tính ra "Ca qua nửa đêm: từ [giờ bắt đầu] tới [giờ kết thúc] sáng hôm sau" khi giờ kết thúc nhỏ hơn giờ bắt đầu, nếu không thì "Ca trong ngày". Khi sửa ca đã được chọn: `g-note` thông tin "Ca này đã được chọn ở [n] ca làm việc." Lỗi hiện dưới đúng ô; lỗi `ERR-STATE` và "Ca đã được dùng, hãy xác nhận lại." hiện `g-note` tông lỗi ở đầu thân, giữ giá trị. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ, khi sửa mà chưa đổi gì, hoặc đang xử lý), `Hủy` (luôn hiện), biểu tượng hợp lệ; KHÔNG có `Xoá`, KHÔNG có công tắc Trạng thái (đổi bằng nút ở dòng), KHÔNG có "Lưu và thêm mới".

**M3 — Xác nhận đổi nhãn ca đã dùng (`dialog-md`).** Tiêu đề "Lưu thay đổi của ca [Tên]?"; nội dung "Ca này đã được chọn ở [n] ca làm việc. Đổi tên hoặc giờ sẽ đổi nhãn hiển thị của các ca đó. Bạn có chắc muốn lưu?"; nút `Lưu` (chính, không phải nút nguy hiểm) và `Hủy`; từ chối thì giữ hộp sửa, không ghi.

**Hình phác (M1 / M2).**
```
 M1  Danh mục ca                                       [Thêm ca] [Làm mới] [Lịch sử]
 Tất cả (3) | Đang dùng (3) | Ngừng dùng (0)
 STT Tên    Bắt đầu Kết thúc Qua nửa đêm Thứ tự Trạng thái  Số ca đã chọn
  1  Sáng   06:00   14:00    Không       1      Đang dùng   12      [Sửa][Ngừng dùng]
  2  Chiều  14:00   22:00    Không       2      Đang dùng   11      [Sửa][Ngừng dùng]
  3  Đêm    22:00   06:00    Có          3      Đang dùng    9      [Sửa][Ngừng dùng]

 M2 (md)  Thêm ca
  Tên*       [ Đêm                 ]
  Giờ bắt đầu* [ 22:00 ]   Giờ kết thúc* [ 06:00 ]   Thứ tự* [ 3 ]
  Ca qua nửa đêm: từ 22:00 tới 06:00 sáng hôm sau
                                                [Hủy] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-09-1 | Nhãn trạng thái đúng chữ SRS của chức năng này: chip, pill và nút dùng "Đang dùng", "Ngừng dùng", "Dùng lại" (SRS M10-F09 không dùng "Sử dụng") | Đổi sang nhãn chuẩn của danh mục (C1) "Sử dụng / Ngừng sử dụng": nhất quán với MOD-01 và MOD-02 nhưng lệch chữ SRS và AC-M10-154 |
| UI-10-09-2 | Nút `Thêm ca` và `Hủy` đúng chữ SRS (thay "Thêm mới" và "Đóng" của các danh mục khác) | Dùng `Thêm mới` và `Đóng` cho đồng bộ với danh mục khác: lệch chữ SRS |
| UI-10-09-3 | `Ngừng dùng` và `Dùng lại` làm NGAY, không hộp xác nhận (đảo ngược được, ca đã chọn giữ nguyên, SRS không nêu xác nhận); RIÊNG `Ngừng dùng` khi còn ca làm việc chưa đóng thì hỏi (R-10-09-24, dev 2026-12-28) | Thêm xác nhận cho `Ngừng dùng` nêu số ca làm việc đã chọn: an toàn hơn nhưng thêm một bước cho thao tác đảo ngược được (luật khung: không xác nhận thao tác vô hại) |
| UI-10-09-4 | Hộp xác nhận đổi nhãn ca đã dùng (M3) hiện SAU khi bấm Lưu và chỉ khi tên hoặc giờ đổi mà `UsedCount` lớn hơn 0; `UsedCount` lấy từ cột Số ca làm việc đã chọn lúc mở hộp (máy chủ vẫn đòi `ConfirmUsed`) | Chỉ `g-note` thường trực khi mở hộp sửa và bỏ hộp xác nhận: lệch BR-M10-112 (bắt buộc xác nhận) |
| UI-10-09-5 | Ô giờ là ô giờ và phút 24 giờ (`ct-time`), không giây; chưa kiểm `ct-time` có giới hạn 00:00 đến 23:59 và bỏ giây không | Hai ô số (giờ, phút) rời nhau: chắc chắn đúng miền nhưng khó nhập hơn |
| UI-10-09-6 | Sắp mặc định Thứ tự, rồi Giờ bắt đầu, rồi mã tăng dần (BR-M10-110) thay `Id` giảm dần của các danh mục khác; cột Thứ tự bấm đổi được | `Id` giảm dần (mới nhất trước): lệch thứ tự dùng ở ô chọn ca của Mở ca |
| UI-10-09-7 | Có `Lịch sử` (C2); KHÔNG có `Xuất Excel`, `Nhập Excel` (C3, SRS MOD-10: không xuất file), không `Xoá`, không chọn nhiều dòng | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export`, ngoài SRS |
| UI-10-09-8 | Hàng tìm ở tiêu đề cột chỉ có Tên và Trạng thái (danh mục thường dưới 10 dòng); không có ô lọc Qua nửa đêm | Bỏ hàng tìm cho gọn (`FIND-NA`, bảng ngắn cố định ≤ 10 dòng): mất chip lọc ở cột; hoặc thêm ô lọc Qua nửa đêm: cần tham số lọc ở máy chủ, ngoài SRS |
| UI-10-09-9 | Hộp M2 hiện dòng chỉ đọc "Ca qua nửa đêm…" và (khi sửa) dải "Ca này đã được chọn ở [n] ca làm việc" để người dùng thấy trước ảnh hưởng | Không hiện hai dòng này (hộp gọn hơn): người dùng chỉ biết ca qua nửa đêm khi xem cột ở danh sách và chỉ biết ca đã dùng khi gặp hộp xác nhận |

## Còn mở
- Giao diện: đề xuất M1, M2, M3 và chín điểm UI-10-09-1…9 ở trên, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- **OQ-M10-044 (mở).** Lịch phân ca (ai làm ca nào ngày nào) chưa làm ở giai đoạn 1: danh mục chỉ gắn nhãn và gợi ý khi Mở ca; cần lịch phân ca, và báo cáo lệch giữa ca được phân với ca thực tế, ở giai đoạn sau không? Mặc định đang dùng (hoãn theo D93, người dùng xem): không làm ở giai đoạn 1 (R-10-09-3, R-10-09-23).
- **OQ-M10-045 (mở).** `Shift.ShiftDefinitionId` bất biến sau Mở ca và danh sách ca cùng báo cáo bàn giao ca (F-10-05) chưa hiện hay lọc theo ca định nghĩa; có cần sửa ca đã chọn nhầm và hiện cột Ca ở danh sách và báo cáo không? Mặc định đang dùng: chưa làm, mã ca bất biến sau Mở ca; nếu cần thì thêm lệnh sửa ca của ca đang mở cho chủ ca hoặc quản lý và thêm cột ở F-10-05 (R-10-09-14, R-10-09-23).
- Ghi nhận lệch để dev biết (không có mã câu hỏi, chức năng theo SRS và tệp luồng): (a) điểm chung C4 của danh mục nói "xoá qua `confirm`", còn danh mục ca KHÔNG có xoá (BR-M10-107) nên không có hộp xoá; (b) nhãn trạng thái của SRS này là "Đang dùng / Ngừng dùng", khác nhãn chuẩn "Sử dụng / Ngừng sử dụng" của C1 (UI-10-09-1); (c) `UpdatedDate` của `ShiftDefinition` là NOT NULL, bằng `CreatedDate` khi tạo dòng, lệch AUD4 của A-59 (A-81 điểm 3, dev duyệt sau); (d) tên cột `Order` là từ khoá T-SQL nên viết `[Order]` ở bảng; (e) SRS khai quyền bằng `inherit_from` của lõi SRS, ở PMS quyền là `Controller/Action` ở SSO (A-09) nên cách kế thừa do SSO cấu hình, luồng phẳng cấp tất cả (R-10-09-22); (f) `UsedCount` tính bằng chỉ mục `IX_Shift_HotelId_ShiftDefinitionId` của `Shift` (đã có).
