---
id: PLAN-MOD-01
type: plan
module: MOD-01
title: Kế hoạch code MOD-01 Danh mục dùng chung
version: 0.1
status: draft
srs_version: 0.13.0
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---

# Kế hoạch code MOD-01 Danh mục dùng chung

> Giả định công nghệ (người dùng đồng ý, không phải yêu cầu của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho công ty với nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký (`AuditLog`) do core của người dùng cung cấp qua một giao diện adapter, chưa gắn cách core thực hiện. Mọi tên điểm vào API, tên tham số và tên bảng nền tảng không có trong SRS là đề xuất của bản kế hoạch này và được ghi "đề xuất".

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 1 (Nền); đợt xây dựng 1, làm đầu tiên, trước MOD-02 (`00_danh-sach-module.md` mục 2). |
| Phụ thuộc xuống | Không phụ thuộc module nghiệp vụ nào (`depends_on` rỗng). Cần từ nền tảng ứng dụng (ngoài module, hợp đồng mục 2.2): hàm đếm tham chiếu DC-12, quy ước danh sách lớn DC-14, tập lệnh nạp dữ liệu chạy lặp lại (CR-10); cần từ core qua adapter: đăng nhập, kiểm quyền theo mã hành động, nhật ký thao tác, mã người dùng cho `CreatedUser` và người dùng hệ thống cho tập lệnh nạp (CO-6). |
| Module phụ thuộc vào module này | MOD-02, MOD-03, MOD-05, MOD-06, MOD-07, MOD-09, MOD-12, MOD-13, MOD-15, MOD-16 (mười module, cùng đọc qua VW-10). |
| Số chức năng | 7 (M01-F01 đến M01-F07), 29 mã hành động (`04_phu-luc-ma-hanh-dong.md`). |
| Số BR, AC, OQ | 56 BR, 74 AC (các nhóm khó ở mục 7), 17 OQ trong đó 7 còn mở: OQ-M01-003, OQ-M01-005, OQ-M01-007, OQ-M01-009, OQ-M01-012, OQ-M01-014, OQ-M01-016. |
| Mức rủi ro | Vừa. Nghiệp vụ đơn giản và lặp lại cho bảy bảng, nhưng ba điểm dễ sai: (1) tập lệnh nạp dữ liệu khởi tạo phải chạy lặp lại, không tạo trùng, không hồi sinh bản ghi đã xoá (BR-M01-034, BR-M01-049); (2) luật duy nhất không phân biệt hoa thường của `Code` và `Name` phải đứng đúng ở cả máy chủ lẫn cơ sở dữ liệu; (3) VW-10 do mười module đọc nên đổi hình dạng là phá hợp đồng. Hàm đếm tham chiếu DC-12 thuộc nền tảng và đọc bảng của module làm sau nên cần kiểm thử bằng bảng giả ở đợt 1. |

## 2. Mô hình dữ liệu cần cài

Hợp đồng 0.4.47 không thêm cột nào cho MOD-01. Các cột thêm từ bản hợp đồng trước (CR-01, trống được hoặc có mặc định): `Nationality.IsDomestic`, `Nationality.Currency`, `Nationality.Exchange`, `Nationality.PrefixPhone`, `GuestClass.IsHighlighted`, bảng nội bộ `SeedLedger`. Cả bảy bảng không có `HotelId`, dùng chung toàn hệ thống (BR-M01-015, D13). AUD4 là bốn cột `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (BR-M01-013).

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Nationality` | `Id` int tự tăng; `Code` nvarchar(10) bắt buộc; `Name` nvarchar(200) bắt buộc; `PrefixPhone` nvarchar(10) trống được (dạng dấu cộng rồi 1 đến 4 chữ số); `Currency` nvarchar(20) trống được (3 chữ cái, lưu chữ hoa); `Exchange` decimal(18,4) trống được (0.0001 đến 1,000,000; bắt buộc khi có `Currency`, trống khi không có, bằng 1 khi `Currency` là `VND`); `IsDomestic` bit mặc định 0; `Status` bit mặc định 1; AUD4 | `Code`; `Name`; `Currency` duy nhất có điều kiện (chỉ dòng `Currency` khác trống, tính cả dòng Ngừng sử dụng) | BR-M01-016, BR-M01-032, BR-M01-042 đến BR-M01-045, BR-M01-051 đến BR-M01-055 | Ràng buộc CHECK cho cặp (`Currency`, `Exchange`) và cận 0.0001 làm chốt cuối ở cơ sở dữ liệu, máy chủ kiểm trước. `Exchange` kiểm trên giá trị nhập trước khi làm tròn 4 chữ số (BR-M01-043). Chỉ mục duy nhất của `Currency` chịu ảnh hưởng của OQ-M01-012 (mở). |
| `GuestClass` | `Code` nvarchar(50); `Name` nvarchar(200); `Note` nvarchar(2000) trống được; `IsHighlighted` bit mặc định 0; `Status`; AUD4 | `Code`; `Name` | BR-M01-019, BR-M01-021, BR-M01-046 | Nhãn CRM, không ảnh hưởng giá (BR-M01-020); cờ `IsHighlighted` công bố qua VW-10 cho MOD-06 hiện banner. |
| `Unit` | `Code` nvarchar(50); `Name` nvarchar(100); `Status`; AUD4 | `Code`; `Name` | BR-M01-023, BR-M01-056 | `Name` chỉ tối đa 100 ký tự, khác sáu bảng còn lại (200). Đổi `Name` khi còn tham chiếu phải có tham số `ConfirmUnitRename`. |
| `BookingStatus` | `Code` nvarchar(50); `Name` nvarchar(200); `Status`; AUD4 | `Code`; `Name` | BR-M01-024, BR-M01-025 | Tên bảng là `BookingStatus` nhưng ý nghĩa là Nguồn đặt phòng (M01-F04); nhãn không điều khiển logic. Đặt tên lớp và màn hình theo "nguồn đặt phòng" để khỏi nhầm với trạng thái đơn. |
| `AdvancedNote` | `Code` nvarchar(50); `Name` nvarchar(200); `Type` tinyint trống được (0 GuestFacing, 1 InternalOnly); `Status`; AUD4 | `Code`; `Name` | BR-M01-026, BR-M01-027 | `Type` chỉ lưu và công bố, MOD-01 không ẩn hay hiện nhãn theo `Type` (giai đoạn 1 chưa có màn cho khách). |
| `ComplaintCategory` | `Code` nvarchar(50); `Name` nvarchar(200); `Status`; AUD4 | `Code`; `Name` | BR-M01-028, BR-M01-041 | Không có dữ liệu khởi tạo: MOD-13 chưa ghi được khiếu nại cho tới khi quản trị viên thêm ít nhất một loại Sử dụng. |
| `Payment` | `Code` nvarchar(50); `Name` nvarchar(200); `Status`; AUD4 | `Code`; `Name` | BR-M01-029 đến BR-M01-031 | Nhãn tham khảo trên đơn (D15), không phải phương thức ghi tiền của MOD-02. |
| `SeedLedger` | khoá chính ghép (`CatalogTable` nvarchar(50), `SeedKey` nvarchar(50)); `SeededAt` datetime2; không có AUD4, không có `HotelId` | (`CatalogTable`, `SeedKey`), so sánh `SeedKey` không phân biệt hoa thường | BR-M01-034, BR-M01-035, BR-M01-049 | Bảng nội bộ, không màn hình, không công bố qua khung nhìn nào. `CatalogTable` nhận `Nationality`, `GuestClass`, `Unit`, `BookingStatus`, `Payment`. Ghi cùng giao dịch với bản ghi vừa tạo. |

Quy ước cột cho cả bảy bảng: `Code` và `Name` được bỏ khoảng trắng đầu cuối trước khi kiểm và lưu (BR-M01-047); `Code` chỉ gồm chữ không dấu, chữ số, gạch dưới, gạch nối (BR-M01-048); so sánh trùng không phân biệt hoa thường và là ràng buộc duy nhất loại thông thường, không phải chỉ mục lọc theo `Status` (BR-M01-002, BR-M01-004, INV-10). `CreatedUser` cho phép NULL chỉ ở bản ghi do tập lệnh nạp khi core chưa cấp người dùng hệ thống (BR-M01-036, DC-07, OQ-M01-009).

Khoá ngoại từ bảng của module khác tới bảy bảng này (do module sau khai báo, phải đăng ký vào danh bạ khoá ngoại mà hàm đếm DC-12 đọc):

| Bảng đích | Cột tham chiếu (module chủ) | Bắt buộc ở bảng nguồn | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Nationality` | `Customer.NationalityId` (MOD-03); bảng `StayDeclaration` của MOD-07 | Có ở `Customer` | BR-M01-018, BR-M01-033 | BR-M01-033 nêu `StayDeclaration` trong kết quả đếm khi tắt `IsDomestic`. |
| `GuestClass` | `Customer.GuestClassId` (MOD-03) | Không | BR-M01-022 | - |
| `Unit` | `Service.UnitId`, `Product.UnitId` (MOD-02) | Bắt buộc ở `Product`; `Service` trống được khi loại dịch vụ `Nature` 1 | BR-M01-023 | Tên bảng hiện trong thông báo cảnh báo (BR-M01-039, BR-M01-056) lấy từ danh bạ này. |
| `BookingStatus` | `Reservation.BookingStatusId` (MOD-06) | Không | BR-M01-025 | - |
| `AdvancedNote` | `RoomAdvancedNote.AdvancedNoteId` (MOD-02) | Có (khoá ghép) | BR-M01-027 | Xem mục 8: DC-12 loại trừ bảng nối khỏi số đếm của phòng chủ nhưng BR-M01-027 vẫn chặn xoá nhãn còn dòng nối. |
| `ComplaintCategory` | `Complaint.ComplaintCategoryId` (MOD-13) | Có | BR-M01-028 | - |
| `Payment` | `Reservation.PaymentId` (MOD-06) | Có khi tạo đơn mới (BR-M01-031), trống với dữ liệu nhập từ nguồn khác | BR-M01-030 | - |

Dữ liệu khởi tạo (seed), 47 dòng, nạp bằng tập lệnh (LF-M01-05), `Status` true, `Code` là khoá nạp ổn định không đổi giữa các phiên bản:

| Danh mục (bảng) | Số dòng | `Code` theo thứ tự nạp | Cột đặc biệt | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|---|
| Đơn vị tính (`Unit`) | 6 | `CAI`, `CHAI`, `LON`, `DEM`, `GIO`, `PHAN` | - | BR-M01-034; AC-M01-053 | `Name`: Cái, Chai, Lon, Đêm, Giờ, Phần; `Id` tăng dần theo thứ tự nạp. |
| Hình thức thanh toán (`Payment`) | 3 | `TIEN_MAT`, `CHUYEN_KHOAN`, `THE` | - | BR-M01-034 | `Name`: Tiền mặt, Chuyển khoản, Thẻ. |
| Nguồn đặt phòng (`BookingStatus`) | 4 | `TRUC_TIEP`, `DIEN_THOAI`, `WEBSITE`, `OTA` | - | BR-M01-034 | `Name`: Trực tiếp, Điện thoại, Website, OTA. |
| Hạng khách (`GuestClass`) | 3 | `THUONG`, `VIP`, `VVIP` | `IsHighlighted` false cho `THUONG`, true cho `VIP` và `VVIP` | BR-M01-046 | `Note` trống. |
| Quốc tịch (`Nationality`) | 31 | `VN`, `CN`, `KR`, `JP`, `US`, `GB`, `FR`, `DE`, `RU`, `AU`, `TH`, `SG`, `MY`, `TW`, `IN`, `CA`, `HK`, `ID`, `PH`, `KH`, `LA`, `MM`, `NZ`, `IT`, `ES`, `NL`, `CH`, `SE`, `DK`, `BE`, `PL` | `VN`: `PrefixPhone` +84, `IsDomestic` true, `Currency` `VND`, `Exchange` 1; 30 dòng còn lại `IsDomestic` false, `Currency` và `Exchange` trống, `PrefixPhone` theo mã gọi quốc tế | BR-M01-037, BR-M01-051, BR-M01-055; AC-M01-053, AC-M01-068 | `Name` tiếng Việt và `PrefixPhone` từng dòng ở bảng dòng khởi tạo của `06_tich-hop.md`; danh sách chờ người dùng xem (OQ-M01-007). |
| Ghi chú nâng cao, Loại khiếu nại | 0 | - | - | BR-M01-041 | Không có dữ liệu khởi tạo. |

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Bảy danh mục dùng chung một khuôn điểm vào; `{catalog}` nhận: `nationalities` (M01-F01), `guest-classes` (F02), `units` (F03), `booking-sources` (F04, bảng `BookingStatus`), `advanced-notes` (F05), `complaint-categories` (F06), `payment-forms` (F07, bảng `Payment`). Mã hành động kiểm theo chức năng của danh mục đang gọi (ví dụ `M01-F03-ADD` cho `units`). Giai đoạn này luồng phẳng (D12): core cấu hình quyền sau, nhưng mọi điểm vào vẫn phải kiểm mã hành động qua adapter. Vì mọi danh mục không có `HotelId` nên không có tham số khách sạn và không có tham số `RequestId` (không phải lệnh CMD của hợp đồng).

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET `/api/catalogs/{catalog}` | `M01-Fnn-VIEW`; LF-M01-01 | `q` (tìm trong `Code` hoặc `Name`), `status` (tất cả, sử dụng, không sử dụng), `page`, `pageSize` (mặc định 50, tối đa 100), `sort` | - | Không có TX (đọc) | Trả kèm tổng số dòng khớp; `pageSize` quá 100 bị cắt về 100; không có truy vấn trả toàn bộ (BR-M01-040, DC-14). Thứ tự mặc định `Id` giảm dần (BR-M01-050). |
| GET `/api/catalogs/{catalog}/{id}` | `M01-Fnn-VIEW`; LF-M01-03 bước 1 | `id` | Dữ liệu không tồn tại | Không có TX (đọc) | Nạp bản ghi mới nhất trước khi mở hộp thoại sửa. |
| GET `/api/catalogs/{catalog}/{id}/references` | Hỗ trợ `M01-Fnn-DELETE` và Ngừng sử dụng (DC-12) | `id` | - | Không có TX (đọc) | Trả danh sách (bảng, số lượng) từ hàm đếm DC-12 để giao diện bật hoặc khoá nút Xoá và dựng cảnh báo (BR-M01-011, BR-M01-039). Điểm vào đề xuất, SRS chỉ nêu việc đếm. |
| POST `/api/catalogs/{catalog}` | `M01-Fnn-ADD`; LF-M01-02 | `Code`, `Name` và cột riêng của danh mục: `PrefixPhone`, `Currency`, `Exchange`, `IsDomestic` (quốc tịch); `Note`, `IsHighlighted` (hạng khách); `Type` (ghi chú nâng cao) | Mã không được để trống; Mã tối đa [n] ký tự; Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối; Mã đã tồn tại; Tên không được để trống; Tên tối đa [n] ký tự; Tên đã tồn tại; Đầu số phải có dạng +84; Mã tiền tệ đã tồn tại; Tỷ giá tối thiểu 0.0001; Tỷ giá tối đa 1,000,000 | Một giao dịch một bản ghi | Kiểm ở máy chủ kể cả gọi thẳng API (BR-M01-047, BR-M01-048). `Status` mặc định true (BR-M01-009). Lỗi hiện dưới đúng trường, không ghi. |
| POST `/api/catalogs/advanced-notes` với `Mode` bằng `SaveAndNew` (đề xuất) | `M01-F05-SAVE_AND_NEW` | như POST thêm | như POST thêm | Một giao dịch một bản ghi | Cùng logic với thêm; chỉ khác mã hành động cần kiểm và việc giao diện làm trống `Code`, `Name` rồi giữ hộp thoại mở (LF-M01-02, OQ-M01-005). |
| PUT `/api/catalogs/{catalog}/{id}` | `M01-Fnn-EDIT`; LF-M01-03 | Các cột như thêm cộng `Status`; tham số xác nhận: `ConfirmUnitRename` (đơn vị tính), `ConfirmLargeRateChange` (quốc tịch), và hai tham số đề xuất `ConfirmDeactivate` (ngừng sử dụng) và `ConfirmDomesticChange` (tắt `IsDomestic` hoặc đổi `Code` `VN`) | Đơn vị tính đang được sử dụng, cần xác nhận đổi tên; Tỷ giá đổi quá 20 phần trăm, cần xác nhận; Mã tiền tệ đã tồn tại; trùng như thêm | Một giao dịch một bản ghi | Kiểm trùng loại trừ chính bản ghi (BR-M01-007). Tham số xác nhận chỉ có hiệu lực khi điều kiện cảnh báo xảy ra, bị bỏ qua nếu không. Ba hộp thoại cảnh báo (BR-M01-033, BR-M01-039, BR-M01-052, BR-M01-053, BR-M01-056) do giao diện hiện sau khi máy chủ báo cần xác nhận; SRS chỉ đặt tên hai tham số đầu, tên còn lại là đề xuất. |
| DELETE `/api/catalogs/{catalog}/{id}` | `M01-Fnn-DELETE`; LF-M01-04 | `id` | Không thể xoá vì đã có N bản ghi khác sử dụng; Quốc tịch này đang giữ mã tiền tệ [Currency] dùng để quy đổi giá; Dữ liệu không tồn tại | Một giao dịch một bản ghi | Xoá thật khi đếm bằng 0; mã và tên được dùng lại (BR-M01-005). Hộp thoại xác nhận xoá là việc của giao diện (BR-M01-012). Máy chủ đếm lại trong giao dịch, không tin kết quả đếm cũ. |
| Tập lệnh `seed-catalogs` (dòng lệnh hoặc bước cài đặt, không có điểm vào HTTP) | LF-M01-05; BR-M01-034 | Không có tham số; đọc bảng 47 dòng khởi tạo | Không có lỗi chặn; kết quả từng dòng: đã tạo, đã có, trùng tên, đã nạp trước đó | Một giao dịch cho mỗi dòng, cùng giao dịch với dòng `SeedLedger` (BR-M01-049) | Chạy lặp lại được; không có nút trên giao diện; trả bảng kết quả từng dòng; `CreatedUser` theo BR-M01-036. |

## 4. Khung nhìn, sự kiện, cổng, kiểm Đóng ngày

MOD-01 không phát và không nhận sự kiện EV nào, không làm chủ cổng GATE, không đăng ký kiểm vào cổng nào và không tham gia kiểm Đóng ngày NA.

| Loại và mã | Hướng | Nội dung hoặc payload chính | Bên liên quan | Ghi chú cài đặt |
|---|---|---|---|---|
| VW-10 Danh mục dùng chung | Công bố | Bảy danh mục; cột công bố: `Id`, `Code`, `Name`, `Status` của cả bảy; `Type` của `AdvancedNote`; `IsDomestic`, `PrefixPhone`, `Currency`, `Exchange` của `Nationality`; `IsHighlighted` của `GuestClass`. Hai dạng đọc: danh sách chọn (chỉ bản ghi Sử dụng, theo `Name` tăng dần so sánh tiếng Việt không phân biệt hoa thường, trang mặc định 50 tối đa 100, tham số từ khoá lọc `Code` hoặc `Name`, tham số `Status`) và tra theo `Id` (trả cả bản ghi Ngừng sử dụng, không phân trang) | MOD-02, MOD-03, MOD-05, MOD-06, MOD-07, MOD-09, MOD-12, MOD-13, MOD-15, MOD-16 | Cài thành một giao diện đọc trong tiến trình (ví dụ `ICatalogReadModel`, đề xuất) và chỉ module này viết SQL lên bảy bảng; module khác không đọc bảng trực tiếp (hợp đồng mục 2.1). Thêm cột công bố là thay đổi cộng thêm (CR-01). BR-M01-040, BR-M01-050, BR-M01-054. |
| DC-12 Đếm tham chiếu | Tiêu thụ (nền tảng) | Danh sách (bảng, số lượng) theo khoá ngoại đã khai báo | Nền tảng ứng dụng | Gọi khi Xoá (BR-M01-011), Ngừng sử dụng (BR-M01-039), tắt `IsDomestic` hoặc đổi `Code` `VN` (BR-M01-033), đổi `Name` đơn vị tính (BR-M01-056). |
| DC-14 Danh sách lớn | Áp dụng | Phân trang, lọc, sắp xếp, đếm ở máy chủ | Nền tảng ứng dụng | Trang 50, tối đa 100 (BR-M01-040). |
| CF-04 | Cung cấp cờ | `Nationality.IsDomestic` cho MOD-07 tính hạn khai báo | MOD-07 | MOD-01 chỉ lưu và công bố, không tính hạn. |
| XF-01 bước 1 | Thực hiện | Danh mục có sẵn trước khi cấu hình khách sạn; tập lệnh nạp dữ liệu khởi tạo | MOD-02 (nhắc điều kiện ở bước 12) | Điều kiện của MOD-01 cho khách sạn mới: ít nhất một quốc tịch Sử dụng (BR-M01-038) và ít nhất một loại khiếu nại Sử dụng (BR-M01-041, quản trị viên tự thêm). |
| INV-10, CR-10 | Bảo đảm | `Code` và `Name` duy nhất vĩnh viễn; nạp khởi tạo tìm theo `Code` trước khi tạo | Mọi module | AC-M01-044 (so sánh `a1` với `A1`). |

## 5. Màn hình và thành phần giao diện

Bảy màn dùng chung một cặp thành phần Angular (danh sách và hộp thoại thêm, sửa), tham số hoá theo danh mục. Mọi màn không có bước chọn khách sạn (BR-M01-015, AC-M01-019).

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| Khuôn chung M01-F01 đến M01-F07 | Danh sách và hộp thoại thêm, sửa | Ô tìm nhanh, bộ lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), phân trang, tiêu đề cột bấm để sắp xếp; hộp thoại có biểu tượng hợp lệ, nút Lưu, nút Đóng, công tắc Trạng thái, nút Xoá | Nút Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; nút Xoá chỉ hiện khi sửa và khoá khi đang xử lý; chặn khi có tham chiếu | LF-M01-01 đến LF-M01-04; sau khi lưu đóng hộp thoại và nạp lại danh sách (OQ-M01-005 mở, mặc định như vậy). |
| M01-F01 Quốc tịch | Danh sách và hộp thoại | Cột `Code`, `Name`, `PrefixPhone`, `Currency`, `Exchange`, `IsDomestic`, `Status`, ngày tạo, ngày sửa; ô Đầu số điện thoại, Tiền tệ, Tỷ giá (VND), ô bật tắt Trong nước | Ô Tỷ giá khoá và hiện 1 khi Tiền tệ là VND (BR-M01-044); Xoá chặn khi còn khách hoặc đang giữ mã tiền tệ (BR-M01-052) | Ba hộp thoại cảnh báo có nút Xác nhận và Từ chối: tắt Trong nước hoặc đổi `Code` `VN` (kèm số hồ sơ khai báo lưu trú), tắt Trạng thái khi còn tham chiếu hoặc giữ mã tiền tệ, đổi tỷ giá hơn 20 phần trăm. |
| M01-F02 Hạng khách | Danh sách và hộp thoại | Thêm ô bật tắt Nổi bật và ô `Note` nhiều dòng | Như khuôn chung | Cờ Nổi bật mặc định tắt (BR-M01-021). |
| M01-F03 Đơn vị tính | Danh sách và hộp thoại | Khuôn chung | Như khuôn chung | Một lần Lưu vừa đổi `Name` vừa tắt `Status` thì hộp thoại BR-M01-056 hiện trước hộp thoại BR-M01-039; từ chối ở hộp thoại nào cũng không ghi gì. |
| M01-F04 Nguồn đặt phòng | Danh sách và hộp thoại | Khuôn chung | Như khuôn chung | Nhãn, không điều khiển logic (BR-M01-024). |
| M01-F05 Ghi chú nâng cao | Danh sách và hộp thoại | Thêm cột `Type` (trống hiện "Chưa phân loại"); nút Lưu và tạo mới tiếp | Nút Lưu và tạo mới tiếp chỉ hiện khi thêm (`M01-F05-SAVE_AND_NEW`) | Bộ lọc theo `Type` còn mở (OQ-M01-003, mặc định thêm bộ lọc). |
| M01-F06 Loại khiếu nại | Danh sách và hộp thoại | Khuôn chung | Như khuôn chung | Danh mục rỗng sau khi cài; màn hình cần gợi ý rõ rằng MOD-13 chưa ghi được khiếu nại khi chưa có loại Sử dụng (BR-M01-041). |
| M01-F07 Hình thức thanh toán | Danh sách và hộp thoại | Khuôn chung | Như khuôn chung | Nhãn tham khảo, không đổi giao dịch (BR-M01-029). |

## 6. Danh sách story

Mã `ST-M01-F00-kk` là story của phần chung cả module (`01_quy-tac-chung.md`, `05_du-lieu.md`), không thuộc một chức năng. Không có story cỡ XL: story nào dự kiến vượt vài ngày đã được tách.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M01-F00-01 | Bảy bảng danh mục, cột AUD4 và ràng buộc duy nhất của `Code` và `Name` không phân biệt hoa thường | dữ liệu | Nền tảng cơ sở dữ liệu; adapter core | M | BR-M01-001 đến BR-M01-009, BR-M01-013, BR-M01-015; AC-M01-001 đến AC-M01-006, AC-M01-044 | Chọn collation không phân biệt hoa thường nhưng phân biệt dấu; kiểm bằng AC-M01-004 và AC-M01-005. Ràng buộc là loại thông thường, không lọc theo `Status`. |
| ST-M01-F00-02 | Bộ kiểm `Code` và `Name` ở máy chủ: cắt khoảng trắng, độ dài theo chức năng, tập ký tự, trùng loại trừ chính bản ghi | lệnh | ST-M01-F00-01 | M | BR-M01-001 đến BR-M01-008, BR-M01-047, BR-M01-048; AC-M01-002 đến AC-M01-007, AC-M01-009, AC-M01-010, AC-M01-056, AC-M01-057 | Gọi thẳng API phải cho cùng kết quả như giao diện; độ dài tối đa khác nhau theo bảng (10, 50, 100, 200). |
| ST-M01-F00-03 | Dịch vụ danh sách: phân trang, tìm nhanh, lọc `Status`, sắp xếp, đếm tổng ở máy chủ | khung nhìn | ST-M01-F00-01; DC-14 | M | BR-M01-040, BR-M01-050; LF-M01-01; AC-M01-016, AC-M01-017, AC-M01-047, AC-M01-062 | Hai thứ tự mặc định khác nhau: màn quản trị `Id` giảm dần, danh sách chọn theo `Name` tăng dần. |
| ST-M01-F00-04 | Lệnh Xoá có đếm tham chiếu DC-12 và đếm lại trong giao dịch | lệnh | ST-M01-F00-01; DC-12 | M | BR-M01-005, BR-M01-011, BR-M01-012; LF-M01-04; AC-M01-011, AC-M01-014, AC-M01-015 | Ở đợt 1 các bảng của module sau chưa có: kiểm thử bằng bảng giả đăng ký vào danh bạ khoá ngoại. |
| ST-M01-F00-05 | Lệnh Ngừng sử dụng kèm cảnh báo tham chiếu và tham số xác nhận | lệnh | ST-M01-F00-04 | M | BR-M01-010, BR-M01-039; AC-M01-012, AC-M01-013, AC-M01-045, AC-M01-046 | Cảnh báo không chặn; đếm 0 thì không cảnh báo (trừ quốc tịch giữ mã tiền tệ). Tên tham số `ConfirmDeactivate` là đề xuất. |
| ST-M01-F00-06 | Điền AUD4 và ghi nhật ký thao tác qua adapter core | lệnh | Adapter core | S | BR-M01-013, BR-M01-014; AC-M01-008, AC-M01-018 | `UpdatedDate` và `UpdatedUser` trống cho tới lần sửa đầu. |
| ST-M01-F00-07 | Bảng `SeedLedger` và tập lệnh nạp dữ liệu khởi tạo chạy lặp lại | dữ liệu | ST-M01-F00-01; CO-6 | L | BR-M01-034, BR-M01-035, BR-M01-036, BR-M01-049; LF-M01-05; AC-M01-039, AC-M01-040, AC-M01-053 đến AC-M01-055, AC-M01-058 đến AC-M01-061 | Rủi ro lớn nhất của module: không tạo bản ghi trùng, không hồi sinh bản ghi đã xoá, dòng trùng tên không ghi `SeedLedger`. `CreatedUser` NULL khi core chưa cấp người dùng hệ thống (OQ-M01-009). |
| ST-M01-F00-08 | Khung nhìn VW-10: danh sách chọn và tra theo `Id` | khung nhìn | ST-M01-F00-03 | M | BR-M01-010, BR-M01-040, BR-M01-050, BR-M01-054; AC-M01-013, AC-M01-062, AC-M01-063 | Mười module đọc; cột công bố chỉ thêm, không đổi nghĩa (CR-01, CR-03). Tra theo `Id` trả cả bản ghi Ngừng sử dụng. |
| ST-M01-F00-09 | Đăng ký 29 mã hành động và kiểm quyền theo mã ở mọi điểm vào | lệnh | Adapter core | S | `00_index.md` mục 2; `04_phu-luc-ma-hanh-dong.md` mục MOD-01; AC-M01-018 | Danh sách mã sinh từ phụ lục, không gõ tay. |
| ST-M01-F00-10 | Thành phần giao diện chung: danh sách và hộp thoại danh mục (Angular) | giao diện | ST-M01-F00-03, ST-M01-F00-02 | L | LF-M01-01 đến LF-M01-04; AC-M01-007, AC-M01-016, AC-M01-017, AC-M01-019, AC-M01-023 | Một thành phần tham số hoá cho bảy danh mục; biểu tượng hợp lệ và khoá nút Lưu. |
| ST-M01-F00-11 | Bộ kiểm thử khuôn danh mục chạy tham số hoá cho cả bảy bảng | kiểm thử | ST-M01-F00-02 đến ST-M01-F00-05 | M | AC-M01-001 đến AC-M01-019, AC-M01-044 đến AC-M01-047, AC-M01-056, AC-M01-057 | Một bộ test chạy bảy lần thay vì bảy bộ. |
| ST-M01-F01-01 | Cột `PrefixPhone`, `Currency`, `Exchange`, `IsDomestic` và chỉ mục duy nhất có điều kiện của `Currency` | dữ liệu | ST-M01-F00-01 | S | BR-M01-016, BR-M01-032, BR-M01-042 đến BR-M01-044 | CHECK cho cặp `Currency` và `Exchange`; OQ-M01-012 mở ảnh hưởng chỉ mục. |
| ST-M01-F01-02 | Lệnh thêm và sửa quốc tịch: kiểm đầu số, mã tiền tệ, tỷ giá, khoá `VND` | lệnh | ST-M01-F01-01, ST-M01-F00-02 | L | BR-M01-016, BR-M01-042 đến BR-M01-045; AC-M01-041, AC-M01-049 đến AC-M01-052, AC-M01-065 đến AC-M01-069 | Kiểm `Exchange` trước khi làm tròn; bản ghi mang `VND` luôn có `Exchange` 1 và hai ô bị khoá kể cả gọi thẳng API. |
| ST-M01-F01-03 | Cảnh báo đổi tỷ giá hơn 20 phần trăm và tham số `ConfirmLargeRateChange` | lệnh | ST-M01-F01-02 | M | BR-M01-053; AC-M01-066 | Đúng 20 phần trăm không cảnh báo; không cảnh báo khi thêm mới, khi chưa có `Exchange` hoặc khi `Currency` đổi cùng lúc. |
| ST-M01-F01-04 | Cảnh báo tắt `IsDomestic` hoặc đổi `Code` `VN` (đếm tham chiếu kèm `StayDeclaration`) | lệnh | ST-M01-F00-04, ST-M01-F01-02 | M | BR-M01-032, BR-M01-033 | Đổi cờ có hiệu lực ngay ở lần truy vấn kế của MOD-07; không đổi `IsDomestic` khi chỉ đổi `Code`. |
| ST-M01-F01-05 | Chặn xoá và cảnh báo ngừng sử dụng khi quốc tịch giữ mã tiền tệ | lệnh | ST-M01-F00-04, ST-M01-F00-05 | M | BR-M01-018, BR-M01-044, BR-M01-052; AC của `07_nghiem-thu_F01.md` | Bản ghi giữ `VND` không xoá được và không xoá trống được `Currency`. |
| ST-M01-F01-06 | Dữ liệu khởi tạo 31 quốc tịch | dữ liệu | ST-M01-F00-07 | S | BR-M01-037, BR-M01-051, BR-M01-055; AC-M01-053, AC-M01-068 | Chỉ `VN` có `IsDomestic` true và `Currency` `VND`; không gán `USD` hay `EUR` (OQ-M01-012). |
| ST-M01-F01-07 | Màn Quốc tịch: ô Tiền tệ, Tỷ giá, Trong nước và ba hộp thoại cảnh báo | giao diện | ST-M01-F00-10, ST-M01-F01-02 đến ST-M01-F01-05 | M | BR-M01-033, BR-M01-042 đến BR-M01-044, BR-M01-052, BR-M01-053; `04_F01_quoc-tich.md` mục Luồng | Ô Tỷ giá khoá và hiện 1 khi `VND`. |
| ST-M01-F01-08 | Kiểm thử Quốc tịch: biên tỷ giá, khoá `VND`, trùng `Currency`, xoá khi giữ mã | kiểm thử | ST-M01-F01-02 đến ST-M01-F01-06 | M | AC-M01-020, AC-M01-024, AC-M01-036 đến AC-M01-038, AC-M01-041, AC-M01-042, AC-M01-049 đến AC-M01-052, AC-M01-064 đến AC-M01-071, AC-M01-073, AC-M01-074 | Ví dụ số ở mục 7. |
| ST-M01-F02-01 | Cột `Note`, `IsHighlighted` của `GuestClass` và lệnh thêm, sửa, xoá chặn khi còn `Customer` | lệnh | ST-M01-F00-04 | S | BR-M01-019 đến BR-M01-022; AC-M01-021, AC-M01-025 | Hạng khách không ảnh hưởng giá (BR-M01-020). |
| ST-M01-F02-02 | Dữ liệu khởi tạo ba hạng khách | dữ liệu | ST-M01-F00-07 | S | BR-M01-046; AC-M01-053, AC-M01-054 | Đổi `IsHighlighted` sau khi nạp thì nạp lại không ghi đè. |
| ST-M01-F02-03 | Màn Hạng khách | giao diện | ST-M01-F00-10 | S | `04_F02_hang-khach.md` bảng Hành động | - |
| ST-M01-F02-04 | Kiểm thử Hạng khách | kiểm thử | ST-M01-F02-01, ST-M01-F02-02 | S | AC-M01-021, AC-M01-025, AC-M01-032, AC-M01-033, AC-M01-043 | - |
| ST-M01-F03-01 | Lệnh sửa đơn vị tính: cảnh báo đổi `Name` còn tham chiếu (`ConfirmUnitRename`) và chặn xoá khi còn `Service` hoặc `Product` | lệnh | ST-M01-F00-04, ST-M01-F00-05 | M | BR-M01-023, BR-M01-056; AC-M01-026, AC-M01-072 | Chỉ đổi chữ hoa, chữ thường hay dấu cũng là đổi `Name`; đổi `Code` không cảnh báo. |
| ST-M01-F03-02 | Dữ liệu khởi tạo sáu đơn vị tính | dữ liệu | ST-M01-F00-07 | S | BR-M01-034; AC-M01-053 | - |
| ST-M01-F03-03 | Màn Đơn vị tính với hai cảnh báo nối tiếp (đổi tên rồi ngừng sử dụng) | giao diện | ST-M01-F00-10 | S | BR-M01-056 | - |
| ST-M01-F03-04 | Kiểm thử Đơn vị tính | kiểm thử | ST-M01-F03-01 | S | AC-M01-026, AC-M01-045, AC-M01-072 | AC-M01-045: đơn vị "Chai" đang có 5 `Service` và 2 `Product`, cảnh báo nêu tổng 7. |
| ST-M01-F04-01 | Lệnh Nguồn đặt phòng: chặn xoá khi còn `Reservation` | lệnh | ST-M01-F00-04 | S | BR-M01-024, BR-M01-025; AC-M01-027, AC-M01-034 | Nhãn không điều khiển logic. |
| ST-M01-F04-02 | Dữ liệu khởi tạo bốn nguồn đặt phòng | dữ liệu | ST-M01-F00-07 | S | BR-M01-034; AC-M01-053 | Tên bảng `BookingStatus` dễ nhầm với trạng thái đơn. |
| ST-M01-F04-03 | Màn Nguồn đặt phòng và kiểm thử | giao diện | ST-M01-F00-10 | S | AC-M01-027, AC-M01-034 | Gộp màn và kiểm thử vì chức năng chỉ dùng khuôn chung. |
| ST-M01-F05-01 | Cột `Type` (trống, 0, 1) và chặn xoá khi còn `RoomAdvancedNote` | dữ liệu | ST-M01-F00-01 | S | BR-M01-026, BR-M01-027; AC-M01-022, AC-M01-028 | `Type` chỉ nhận trống, 0 hoặc 1; xem mục 8 về đếm dòng nối. |
| ST-M01-F05-02 | Điểm vào thêm có `Mode` `SaveAndNew` | lệnh | ST-M01-F00-02 | S | `M01-F05-SAVE_AND_NEW`; AC-M01-023 | Cùng logic thêm, khác mã hành động. |
| ST-M01-F05-03 | Màn Ghi chú nâng cao: cột `Type`, nút Lưu và tạo mới tiếp, bộ lọc `Type` | giao diện | ST-M01-F00-10, ST-M01-F05-02 | M | OQ-M01-003, OQ-M01-005 | Hai OQ còn mở nên chọn mặc định đề xuất và ghi rõ trong giao diện. |
| ST-M01-F06-01 | Lệnh Loại khiếu nại: chặn xoá khi còn `Complaint`; không có seed | lệnh | ST-M01-F00-04 | S | BR-M01-028, BR-M01-041; AC-M01-029, AC-M01-048 | Chưa có loại Sử dụng thì MOD-13 chưa ghi được khiếu nại. |
| ST-M01-F06-02 | Màn Loại khiếu nại và kiểm thử | giao diện | ST-M01-F00-10 | S | AC-M01-029, AC-M01-048 | - |
| ST-M01-F07-01 | Lệnh Hình thức thanh toán: chặn xoá khi còn `Reservation.PaymentId`; danh sách chọn chỉ bản ghi Sử dụng | lệnh | ST-M01-F00-04 | S | BR-M01-029 đến BR-M01-031; AC-M01-030, AC-M01-031, AC-M01-035 | Nhãn, không tạo hay đổi giao dịch. |
| ST-M01-F07-02 | Dữ liệu khởi tạo ba hình thức thanh toán | dữ liệu | ST-M01-F00-07 | S | BR-M01-034; AC-M01-053 | - |
| ST-M01-F07-03 | Màn Hình thức thanh toán và kiểm thử | giao diện | ST-M01-F00-10 | S | AC-M01-030, AC-M01-031, AC-M01-035 | - |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống và ví dụ số | Dải AC | Lý do khó |
|---|---|---|---|
| Duy nhất không phân biệt hoa thường và khoảng trắng | Có `Code` "A1": thêm "a1" và " A1 " đều bị từ chối "Mã đã tồn tại"; có `Name` "Tiền mặt": thêm "TIỀN MẶT" và " Tiền mặt " đều bị từ chối "Tên đã tồn tại"; bản ghi Ngừng sử dụng vẫn chiếm mã và tên. Hai quản trị viên thêm cùng `Code` cùng lúc: đúng một bản ghi được tạo, người kia nhận lỗi trùng (chốt cuối là chỉ mục duy nhất, không phải kiểm trước) | AC-M01-002 đến AC-M01-006, AC-M01-044, AC-M01-056, AC-M01-057 | Kiểm ở ba lớp (giao diện, máy chủ, chỉ mục) phải cùng một kết luận; ca đồng thời không có trong AC, cần bổ sung bài thử. |
| Nạp dữ liệu khởi tạo chạy lặp lại | Nạp lần đầu trên cơ sở dữ liệu trắng: 6, 3, 4, 3, 31 bản ghi và `SeedLedger` 47 dòng; chạy lại hai lần: không dòng "đã tạo"; quản trị viên đã xoá `PHAN` và `PL`: hai dòng ghi "đã nạp trước đó", không hồi sinh; đổi `THE` thành `THE_NH` thì không tạo lại `THE`; `Code` "KHAC1" mang `Name` "Cái" thì dòng `CAI` ghi "trùng tên" và không vào `SeedLedger`, sau khi đổi tên "KHAC1" thành "Chiếc" lần chạy sau tạo `CAI` | AC-M01-039, AC-M01-040, AC-M01-053 đến AC-M01-055, AC-M01-058 đến AC-M01-061 | Nhiều nhánh kết quả theo thứ tự tra `SeedLedger`, tìm `Code`, tìm `Name`; có ca `CreatedUser` NULL khi core chưa cấp người dùng hệ thống (AC-M01-061). |
| Tỷ giá và mã tiền tệ | `US` 25,000 đổi sang 30,000 là đúng 20 phần trăm nên không cảnh báo; `JP` 160 đổi sang 193 là 20.625 phần trăm nên cảnh báo; `Exchange` 0.00009 bị từ chối "Tỷ giá tối thiểu 0.0001", 1,000,001 bị từ chối "Tỷ giá tối đa 1,000,000"; nhập `Currency` "usd" lưu "USD"; hai quốc tịch cùng `Currency` bị từ chối "Mã tiền tệ đã tồn tại"; `VND` luôn có `Exchange` 1 kể cả gọi thẳng API | AC-M01-041, AC-M01-049 đến AC-M01-052, AC-M01-064 đến AC-M01-071, AC-M01-073, AC-M01-074 | Làm tròn decimal(18,4), biên 20 phần trăm tính trên giá trị cũ, thứ tự các cảnh báo trong một lần Lưu. |
| Đếm tham chiếu và cảnh báo ngừng sử dụng | Đơn vị "Chai" có 5 `Service` và 2 `Product`: cảnh báo nêu tổng 7 kèm số theo bảng; Xác nhận thì lưu, Từ chối thì không ghi; bản ghi chưa tham chiếu tắt `Status` không cảnh báo; xoá khi còn 3 tham chiếu: "Không thể xoá vì đã có 3 bản ghi khác sử dụng" | AC-M01-011, AC-M01-012, AC-M01-045, AC-M01-046, AC-M01-072 | Phụ thuộc hàm đếm của nền tảng đọc bảng của module sau; kiểm thử đợt 1 cần bảng giả. |
| VW-10 phân trang và thứ tự | 120 quốc tịch Sử dụng: lần mở đầu 50 dòng kèm tổng 120, tải thêm 50 rồi 20 dòng, yêu cầu 500 dòng bị cắt về 100; năm quốc tịch "Úc", "Bỉ", "Ấn Độ", "Anh", "Canada" thêm theo thứ tự đó: danh sách chọn ra "Anh", "Ấn Độ", "Bỉ", "Canada", "Úc", màn quản trị lần mở đầu ra "Canada" trước "Úc" | AC-M01-047, AC-M01-062, AC-M01-063 | So sánh tiếng Việt có dấu; hai thứ tự mặc định khác nhau; tra theo `Id` phải trả bản ghi Ngừng sử dụng. |
| Gọi thẳng API không qua giao diện | Thêm với `Code` rỗng, `Name` toàn khoảng trắng, `Name` 201 ký tự ở Hạng khách, `Code` 11 ký tự ở Quốc tịch, `Code` "A 1", "Thẻ", "A#1", "A.1": bị từ chối đúng câu lỗi, không ghi; `Code` " A1 " và `Name` " Tên 1 " lưu thành "A1" và "Tên 1" | AC-M01-007, AC-M01-056, AC-M01-057 | Hợp đồng không tin giao diện; cần bộ test gọi API trực tiếp. |

## 8. Điểm mở chặn việc cài và giả định tạm

OQ còn mở ảnh hưởng thiết kế (mặc định là đề xuất của chính SRS, đã áp dụng ở bản kế hoạch này):

| Mã | Điều chưa chốt | Mặc định đề xuất dùng khi cài | Ảnh hưởng |
|---|---|---|---|
| OQ-M01-009 | `CreatedUser` của bản ghi nạp khởi tạo khi core chưa cấp người dùng hệ thống | Cột cho phép NULL riêng cho bản ghi nạp (DC-07, CO-6); chạy với người dùng hệ thống nếu core cấp | Lược đồ cột `CreatedUser` nullable ở bảy bảng; chặn nếu chọn NOT NULL. |
| OQ-M01-012 | Nhiều quốc tịch dùng chung một tiền tệ nhưng `Currency` duy nhất | Một bản ghi đại diện giữ mã (ví dụ `US` giữ `USD`), các bản ghi còn lại để trống; chỉ mục duy nhất có điều kiện | Chỉ mục duy nhất của `Currency`; không nạp `USD` hay `EUR` ở dữ liệu khởi tạo. |
| OQ-M01-014 | Dòng nạp "trùng tên" có ghi vào `SeedLedger` không | Không ghi; lần chạy sau thử lại; không có công cụ xoá `SeedLedger` | Thuật toán tập lệnh (BR-M01-035); AC-M01-060. |
| OQ-M01-007 | Danh sách 31 quốc tịch khởi tạo | Dùng 31 dòng đã chốt theo đề xuất; người dùng xem và bổ sung | Nội dung seed; thêm dòng chỉ là thêm vào bảng khởi tạo. |
| OQ-M01-016 | Có nạp đủ 249 mã ISO 3166-1 hoặc nhập tệp không | Không nạp và không nhập tệp ở giai đoạn 1; quản trị viên thêm từng quốc tịch | Không có story nhập tệp. |
| OQ-M01-003 | Cách lọc danh sách Ghi chú nâng cao | Dùng khuôn chung và thêm bộ lọc theo `Type` | Chỉ giao diện F05. |
| OQ-M01-005 | Sau khi lưu đóng hộp thoại hay giữ mở | Đóng và nạp lại danh sách, trừ `M01-F05-SAVE_AND_NEW` | Chỉ giao diện. |

Giả định tạm của kế hoạch (SRS chưa nói, không phải OQ):

| Giả định | Nội dung | Cách xử lý |
|---|---|---|
| Dấu trong so sánh duy nhất | SRS chỉ nói không phân biệt hoa thường và bỏ khoảng trắng đầu cuối; chưa nói về dấu tiếng Việt | Cài phân biệt dấu ("Thẻ" khác "The"); nếu người dùng muốn không phân biệt dấu thì đổi collation, không đổi mã khác. |
| Tên tham số xác nhận | SRS đặt tên `ConfirmUnitRename`, `ConfirmLargeRateChange`; chưa đặt tên cho xác nhận ngừng sử dụng và tắt `IsDomestic` | Dùng `ConfirmDeactivate` và `ConfirmDomesticChange` (đề xuất). |
| Điểm vào đếm tham chiếu | SRS chỉ yêu cầu đếm trước khi cho nút Xoá hoạt động | Thêm GET `.../references` để giao diện hiện số đếm. |
| Ca đồng thời xoá và thêm tham chiếu | AC không có ca "một người xoá bản ghi trong khi người khác gán nó cho dịch vụ" | Khoá ngoại ở cơ sở dữ liệu là chốt cuối; thêm bài thử đồng thời vào ST-M01-F00-11. |

Điểm SRS cần người duyệt xem (ghi để người kiểm tra, kế hoạch không sửa SRS):

- `README.md` mục lục ghi MOD-02 có 15 chức năng và MOD-03 có 8 chức năng; thực tế MOD-02 có 16 (thêm M02-F16) và MOD-03 có 7 (không còn M03-F06). Không ảnh hưởng MOD-01.
- DC-12 loại trừ bảng nối thuần `RoomAdvancedNote` khỏi số đếm của phòng chủ, còn BR-M01-027 chặn xoá `AdvancedNote` khi còn dòng nối. Kế hoạch hiểu là hàm đếm tính dòng nối khi đếm cho `AdvancedNote`; cần người duyệt xác nhận.
- BR-M01-033 nêu bảng `StayDeclaration` của MOD-07 trong kết quả đếm, trong khi hợp đồng gọi dữ liệu này là "hồ sơ khai báo lưu trú (đề xuất)" ở mục 2.1 mà chưa chốt tên bảng; tên bảng chỉ có hiệu lực khi MOD-07 đăng ký khoá ngoại vào danh bạ của hàm đếm.

Phần chưa đọc: toàn văn `04_F04_nguon-dat-phong.md`, `04_F06_loai-khieu-nai.md`, `04_F07_hinh-thuc-thanh-toan.md` (chỉ đọc bảng Trường và các BR dành riêng; ba file này dùng khuôn chung), `09_truy-vet.md`, `10_kiem-tra.md`, và các mục 8 đến 14 của hợp đồng ngoài các mã đã tra bằng Grep.

## 9. Thứ tự cài đề xuất trong module

| Bước | Story hoặc nhóm story | Ghi chú |
|---|---|---|
| 1 | ST-M01-F00-01, ST-M01-F00-06, ST-M01-F00-09 | Bảy bảng, AUD4, adapter core và đăng ký mã hành động. |
| 2 | ST-M01-F00-02, ST-M01-F00-03 | Bộ kiểm `Code` và `Name`; dịch vụ danh sách. |
| 3 | ST-M01-F00-04, ST-M01-F00-05 | Xoá và ngừng sử dụng cần hàm đếm DC-12 của nền tảng; dùng bảng giả nếu nền tảng chưa có danh bạ khoá ngoại. |
| 4 | ST-M01-F01-01 đến ST-M01-F01-05, ST-M01-F02-01, ST-M01-F03-01, ST-M01-F04-01, ST-M01-F05-01, ST-M01-F05-02, ST-M01-F06-01, ST-M01-F07-01 | Lệnh riêng của từng chức năng; làm F01 trước vì nhiều rủi ro nhất. |
| 5 | ST-M01-F00-08 | VW-10 sau khi có lệnh và danh sách; MOD-02 cần ngay ở đợt 1. |
| 6 | ST-M01-F00-07 và các story dữ liệu khởi tạo (ST-M01-F01-06, ST-M01-F02-02, ST-M01-F03-02, ST-M01-F04-02, ST-M01-F07-02) | Tập lệnh nạp và 47 dòng; cần có trước khi MOD-02 thêm khách sạn đầu tiên (XF-01 bước 1). |
| 7 | ST-M01-F00-10 rồi các story giao diện của từng chức năng | Thành phần chung trước, sau đó bảy màn. |
| 8 | ST-M01-F00-11 và các story kiểm thử của từng chức năng | Chạy toàn bộ nhóm AC ở mục 7; đóng đợt 1 khi MOD-02 đọc được VW-10. |
