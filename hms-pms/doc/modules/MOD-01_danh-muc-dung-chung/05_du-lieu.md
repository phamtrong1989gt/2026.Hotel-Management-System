---
part_of: MOD-01
file: 05_du-lieu.md
kind: data
read_first: 00_index.md
---
## 5. Dữ liệu

| Bảng | Khoá chính | Tham chiếu | Ràng buộc duy nhất | Audit | Ghi chú |
|---|---|---|---|---|---|
| `Nationality` | `Id` | `Customer.NationalityId` (bắt buộc ở `Customer`) | `Code`; `Name`; `Currency` (chỉ mục duy nhất có điều kiện, bỏ qua dòng trống) | AUD4 | Bảy bảng đều dùng chung, không có `HotelId`; có `PrefixPhone` (nvarchar 10, dạng dấu cộng rồi 1 đến 4 chữ số, BR-M01-016, công bố qua VW-10 từ hợp đồng 0.4.41, BR-M01-054), `IsDomestic` (cờ khách trong nước, bit, mặc định false, công bố qua VW-10), `Currency` (nvarchar 20, 3 chữ cái hoa, không bắt buộc, BR-M01-042) và `Exchange` (decimal 18,4, từ 0.0001 đến 1,000,000, số đồng VND cho một đơn vị tiền tệ, BR-M01-043), cả hai công bố qua VW-10 |
| `GuestClass` | `Id` | `Customer.GuestClassId` (không bắt buộc) | `Code`; `Name` | AUD4 | Nhãn CRM, không ảnh hưởng giá; có `IsHighlighted` (cờ nổi bật, bit, mặc định false, công bố qua VW-10) |
| `Unit` | `Id` | `Service.UnitId`, `Product.UnitId` (bắt buộc) | `Code`; `Name` | AUD4 | Đổi `Name` của đơn vị còn tham chiếu phải qua cảnh báo xác nhận (BR-M01-056) |
| `BookingStatus` | `Id` | `Reservation.BookingStatusId` (không bắt buộc) | `Code`; `Name` | AUD4 | Nhãn, không điều khiển logic |
| `AdvancedNote` | `Id` | `RoomAdvancedNote.AdvancedNoteId` (khoá ghép cùng `RoomId`) | `Code`; `Name` | AUD4 | Có `Type` (trống được; giai đoạn 1 chưa có màn hình cho khách dùng) |
| `ComplaintCategory` | `Id` | `Complaint.ComplaintCategoryId` (bắt buộc) | `Code`; `Name` | AUD4 | Bảng mới |
| `Payment` | `Id` | `Reservation.PaymentId` (bắt buộc khi tạo đơn mới, BR-M01-031, D15) | `Code`; `Name` | AUD4 | Nhãn tham khảo, giữ theo D15 |
| `SeedLedger` | (`CatalogTable`, `SeedKey`) | - | (`CatalogTable`, `SeedKey`); so sánh `SeedKey` không phân biệt hoa thường | Không có AUD4; có `SeededAt` | Bảng nội bộ của MOD-01 ghi mỗi dòng dữ liệu khởi tạo đã nạp (BR-M01-049): `CatalogTable` (nvarchar 50: `Nationality`, `GuestClass`, `Unit`, `BookingStatus` hoặc `Payment`), `SeedKey` (nvarchar 50, là `Code` của dòng khởi tạo), `SeededAt` (datetime2, thời điểm nạp); không công bố qua khung nhìn nào, không có màn hình, không có `HotelId`; thêm bảng là thay đổi cộng thêm (CR-01) |

AUD4 là bốn cột `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (BR-M01-013); `CreatedUser` của bảy bảng cho phép NULL, chỉ ở bản ghi do nạp dữ liệu khởi tạo khi core chưa cấp người dùng hệ thống (BR-M01-036, OQ-M01-009; ngoại lệ có tên của DC-07). `Code` và `Name` của bảy bảng được bỏ khoảng trắng đầu và cuối trước khi lưu (BR-M01-047) và `Code` chỉ gồm chữ không dấu, chữ số, gạch dưới, gạch nối (BR-M01-048). Ràng buộc duy nhất của `Code` và `Name` là toàn hệ thống (BR-M01-002, BR-M01-004); riêng `Nationality.Currency` duy nhất giữa các dòng có giá trị (BR-M01-042). Cột công bố cho module khác đọc qua khung nhìn VW-10 là `Id`, `Code`, `Name`, `Status` của cả bảy bảng, `Type` của `AdvancedNote`, `IsDomestic`, `PrefixPhone`, `Currency` và `Exchange` của `Nationality` và `IsHighlighted` của `GuestClass`; cột khác là nội bộ, kể cả toàn bộ bảng `SeedLedger`. `PrefixPhone` là cột công bố từ hợp đồng 0.4.41 (MOD-03 đọc để gợi ý đầu số điện thoại, BR-M01-054, OQ-M01-015 đã đóng). Hai cột `IsDomestic` và `IsHighlighted` là cột thêm có mặc định false, hai cột `Currency` và `Exchange` là cột thêm nhận trống (CR-01).

