---
id: SRS-STD-MD
type: standard
title: Chuẩn viết SRS cho AI và core đọc
version: 0.3
status: draft
updated: 2026-11-18
---

# Chuẩn viết SRS cho AI và core đọc

Chuẩn này áp dụng cho mọi module trong `SRS/docs/modules/` (mỗi module là một thư mục gồm nhiều file nhỏ, mục 11; nội dung mục 1 đến 10 của chuẩn áp cho văn bản ghép của thư mục). Mục tiêu: một AI đọc một module không bỏ sót ý nào, và core của người dùng (tự đọc tài liệu và tổng hợp, không bắt buộc lược đồ riêng) hiểu tài liệu dễ hơn (D18, D20). Người viết SRS và công cụ kiểm tra tự động (mục 9) cùng bám chuẩn này.

## 1. Nguyên tắc

| Mã | Nguyên tắc | Cách thực hiện |
|---|---|---|
| P1 | Một ý một dòng | Mỗi quy tắc, yêu cầu, điều kiện là một hàng bảng hoặc một dòng; không gộp nhiều ý trong một đoạn văn |
| P2 | Mọi thứ có mã ổn định và duy nhất | Mã không đổi sau khi đã dùng; mã bị bỏ thì ghi trạng thái "bỏ", không đánh lại số |
| P3 | Tham chiếu chỉ bằng mã | Không viết "như trên", "tương tự", "xem mục trước", "v.v.", "và các trường khác"; không viết khoảng mã kiểu "BR-001 đến BR-009", phải liệt kê từng mã |
| P4 | Cấu trúc cố định | Mọi module cùng thứ tự tiêu đề, cùng tên khối, cùng tên cột bảng |
| P5 | Khối rỗng ghi rõ | Khối nào không có nội dung phải ghi "Không áp dụng." kèm lý do một dòng; không bỏ khối |
| P6 | Từ khoá bắt buộc | Quy tắc dùng PHẢI, KHÔNG ĐƯỢC, NÊN, CÓ THỂ theo nghĩa của RFC 2119; chỉ PHẢI và KHÔNG ĐƯỢC mới là yêu cầu bắt buộc |
| P7 | Điểm chưa chắc gắn thẻ và có mã | Viết thẻ `[CẦN XÁC NHẬN: OQ-Mxx-nnn]` hoặc `[LỆCH: OQ-Mxx-nnn]` tại chỗ liên quan; câu hỏi đầy đủ nằm ở một hàng của mục Điểm mở |
| P8 | Truy vết hai chiều | Mỗi mục của tài liệu nguồn dẫn tới mã yêu cầu hoặc quy tắc (mục Truy vết nguồn); mỗi quy tắc dẫn tới ít nhất một điều kiện nghiệm thu |
| P9 | Mỗi khối chức năng đọc riêng được | Khối chức năng ghi rõ mã module, phạm vi khách sạn, mã mọi quy tắc chung áp dụng, mã nghiệm thu áp dụng. Nội dung đầy đủ của quy tắc chung chỉ nằm một nơi (mục 3 của file module). Khi đưa một khối chức năng cho AI, kèm mục 3 và mục 7 |
| P10 | Tự chứa | Không dựa vào thư mục `Source/`; mã `QĐ #n` và `BP-xx` của SRS cũ chỉ là nhãn truy vết, nội dung cần dùng phải chép vào tài liệu |
| P11 | Tham chiếu chéo module chỉ bằng mã module | Nhắc tới module khác chỉ viết `MOD-xx` kèm mô tả bằng lời; không dùng mã chức năng, quy tắc, nghiệm thu của module khác, vì các mã đó có thể đổi khi module kia viết xong. Công cụ kiểm tra coi mã chức năng của module khác là lỗi |
| P12 | Bám hợp đồng luồng | Mỗi module tuân theo `03_luong-xuyen-module.md` và ghi khoá `contract` ở YAML cho biết viết theo bản nào: các bước thuộc module mình viết đúng điều kiện chặn, kết quả, khoá giao dịch (`TX`) và sự kiện của hợp đồng; mục 6 của file module liệt kê mọi luồng `XF`, sự kiện `EV` và bất biến `INV` mà module tham gia, mọi khung nhìn `VW`, lệnh `CMD`, cổng `GATE` mà module công bố hoặc đăng ký. Thấy hợp đồng sai hoặc thiếu thì ghi một hàng `OQ`, không tự viết lệch hợp đồng. Công cụ kiểm tra bắt lỗi thiếu hoặc sai mã, sai phiên bản hợp đồng và phụ thuộc trỏ lên tầng cao |

## 2. Định dạng kỹ thuật

- Tệp UTF-8, xuống dòng LF, đuôi `.md`. Tên file không dấu, chữ thường, nối bằng gạch ngang; module đặt tên thư mục `MOD-xx_<ten>/` (các file bên trong theo mục 11).
- CommonMark cộng bảng GFM. Không dùng HTML, không nhúng ảnh. Sơ đồ viết bằng khối mã `mermaid` hoặc mô tả chữ; bố cục màn hình mô tả bằng bảng hoặc khối mã văn bản.
- Không biểu tượng cảm xúc. Ngày ghi `YYYY-MM-DD`. Số thập phân dùng dấu chấm.
- Tên trường, tên bảng, tên enum, mã hành động đặt trong dấu huyền (`Code`, `Reservation`). Giá trị enum liệt kê đủ, kèm số.
- Bảng không gộp ô; ô trống ghi `-`. Trong ô bảng không xuống dòng; dùng dấu chấm phẩy để liệt kê ngắn.
- Tiếng Việt cho nội dung; giữ nguyên tiếng Anh cho tên trường, tên bảng, mã và thuật ngữ kỹ thuật theo từ điển dữ liệu.
- Tiêu đề: `#` đúng một lần (tên module), `##` cho mục chính đánh số, `###` cho từng chức năng, `####` cho khối trong chức năng. Không thêm cấp khác.

## 3. Đầu file (YAML front matter)

Mọi file module mở đầu bằng khối YAML giữa hai dòng `---`. Core đọc khối này trước tiên.

| Khoá | Bắt buộc | Giá trị |
|---|---|---|
| `id` | có | Mã module, ví dụ `MOD-01` |
| `type` | có | `module-spec` |
| `title` | có | Tên module |
| `version` | có | Số phiên bản tài liệu, ví dụ `0.1` |
| `status` | có | `draft`, `reviewed` hoặc `approved` |
| `contract` | có | Phiên bản hợp đồng luồng module viết theo, dạng `SRS-FLOWS@x.y.z`; công cụ so với `version` của `03_luong-xuyen-module.md` (số đầu khác nhau là lỗi; khi số đầu bằng 0 thì số thứ hai cũng phải khớp) |
| `phase` | có | Số giai đoạn, hiện là `1` |
| `hotel_scope` | có | `shared` (dùng chung, không chọn khách sạn), `per_hotel` (một khách sạn đã chọn), `mixed` (có phần chung, có phần riêng) |
| `depends_on` | có | Danh sách mã module cần có trước; rỗng thì ghi `[]`. Chỉ trỏ xuống tầng thấp hơn (mục 3.1 của hợp đồng luồng); chiều ngược lên đi bằng sự kiện và cổng chặn, không khai ở đây |
| `used_by` | có | Danh sách mã module khai `depends_on` tới module này; đúng bằng đảo ngược của `depends_on` ở mọi module (`check-deps.js` kiểm). Module chỉ nhận sự kiện hoặc đăng ký cổng chặn không phải là bên dùng theo nghĩa này |
| `actors` | có | Danh sách tác nhân |
| `functions` | có | Danh sách mã chức năng `Mxx-Fnn` của module |
| `sources` | có | Danh sách tài liệu nguồn (đường dẫn tương đối trong `SRS/`) |
| `updated` | có | Ngày cập nhật gần nhất |

File `type: index`, `overview`, `flows` hoặc `standard` dùng bộ khoá rút gọn: `id`, `type`, `title`, `version`, `status`, `updated`; file chỉ mục và file luồng có thêm khoá `modules`; `version` của file luồng dạng `x.y.z` (CR-08 của hợp đồng).

Ví dụ:

```yaml
---
id: MOD-01
type: module-spec
title: Danh mục dùng chung
version: 0.1
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: shared
depends_on: []
used_by: [MOD-02, MOD-03, MOD-05, MOD-06, MOD-13]
actors: [Quản trị viên]
functions: [M01-F01, M01-F02]
sources:
  - _session/sources/docs/01_DanhMucDungChung/00_TongQuan.md.md
updated: 2026-11-14
---
```

## 4. Khung tiêu đề của file module

Thứ tự và tên cố định. Mục nào không có nội dung vẫn phải có tiêu đề và dòng "Không áp dụng. <lý do>".

| Mục | Tiêu đề | Nội dung |
|---|---|---|
| 1 | `## 1. Tóm tắt` | Mục đích (tối đa 3 câu), phạm vi dữ liệu, tác nhân, phụ thuộc, không làm gì (phạm vi loại trừ) |
| 2 | `## 2. Danh sách chức năng` | Bảng mọi chức năng kèm mã hành động |
| 3 | `## 3. Quy tắc nghiệp vụ chung` | Bảng quy tắc `BR` dùng cho nhiều chức năng; luồng chuẩn `LF`: mỗi luồng mở đầu bằng dòng `Luồng LF-Mxx-nn: <tên>.` rồi bảng Luồng; không thêm tiêu đề `###` ở mục này |
| 4 | `## 4. Đặc tả chức năng` | Mỗi chức năng một `###`, gồm đủ khối ở mục 5 |
| 5 | `## 5. Dữ liệu` | Bảng thực thể: khoá, tham chiếu, ràng buộc duy nhất, audit |
| 6 | `## 6. Tích hợp` | Dữ liệu và quy tắc trao đổi với module khác và với core |
| 7 | `## 7. Điều kiện nghiệm thu` | Bảng `AC` dạng Cho trước, Khi, Thì |
| 8 | `## 8. Điểm mở` | Bảng `OQ` |
| 9 | `## 9. Truy vết nguồn` | Bảng từ mục nguồn tới mã yêu cầu hoặc quy tắc |
| 10 | `## 10. Danh sách kiểm tra` | Danh sách kiểm tra tác giả tick trước khi chuyển trạng thái |

## 5. Khối bắt buộc trong mỗi chức năng

Mỗi chức năng là `### Mxx-Fnn <Tên>` và có đủ chín khối `####` sau, đúng thứ tự:

| Khối | Nội dung |
|---|---|
| `#### Mục đích` | Một đến hai câu: chức năng cho phép làm gì và vì sao |
| `#### Tác nhân và tiền điều kiện` | Ai dùng; điều kiện phải đúng trước khi dùng; phạm vi khách sạn (`shared` hoặc `per_hotel`) |
| `#### Hành động và nút` | Bảng Hành động (mục 6); mỗi nút, ô nhập có thao tác riêng là một hàng |
| `#### Trường dữ liệu` | Bảng Trường (mục 6); mọi trường nhập hoặc hiển thị |
| `#### Quy tắc áp dụng` | Liệt kê mã `BR` chung áp dụng (từng mã, không viết khoảng) và bảng `BR` riêng của chức năng |
| `#### Luồng` | Mã `LF` chuẩn áp dụng và các bước khác biệt dạng bảng Luồng |
| `#### Hậu điều kiện` | Trạng thái dữ liệu và hệ thống sau khi chức năng thành công |
| `#### Nghiệm thu` | Liệt kê mã `AC` áp dụng (từng mã) |
| `#### Nguồn` | Tài liệu nguồn, mã `BP` và `QĐ` cũ liên quan |

## 6. Bảng chuẩn

Tên cột cố định như dưới đây (đúng chính tả, đúng thứ tự). Core nhận diện bảng bằng hàng tiêu đề.

| Loại bảng | Cột |
|---|---|
| Chức năng (mục 2) | `Mã chức năng` `Tên` `Tác nhân` `Bảng dữ liệu` `Mã hành động` |
| Hành động | `Mã hành động` `Nút hoặc điều khiển` `Mô tả` `Điều kiện hiển thị hoặc khoá` |
| Trường | `Trường` `Kiểu` `Bắt buộc` `Giới hạn` `Mặc định` `Quy tắc` |
| Quy tắc | `Mã` `Từ khoá` `Quy tắc` `Nguồn` |
| Luồng | `Bước` `Chủ thể` `Hành động` `Kết quả hoặc nhánh lỗi` |
| Nghiệm thu | `Mã` `Cho trước` `Khi` `Thì` `Quy tắc liên quan` |
| Điểm mở | `Mã` `Câu hỏi` `Ảnh hưởng` `Đề xuất mặc định` `Trạng thái` |
| Truy vết nguồn | `Mục nguồn` `Nội dung` `Mã đáp ứng` |
| Thực thể (mục 5 của module) | `Bảng` `Khoá chính` `Tham chiếu` `Ràng buộc duy nhất` `Audit` `Ghi chú` |
| Tích hợp (mục 6 của module) | `Module khác` `Chiều` `Dữ liệu` `Quy tắc liên quan` |
| Tham gia luồng (mục 6 của module) | `Mã luồng hoặc bất biến` `Vai trò` `Bước hoặc sự kiện` `Chức năng thực hiện` |

Giá trị cột `Bắt buộc`: `có` hoặc `không`. Giá trị cột `Từ khoá`: `PHẢI`, `KHÔNG ĐƯỢC`, `NÊN`, `CÓ THỂ`. Giá trị cột `Trạng thái` của điểm mở: `mở`, `đã trả lời`, `đã đóng`.

## 7. Quy ước mã

| Loại | Dạng mã | Ví dụ | Biểu thức kiểm tra |
|---|---|---|---|
| Module | `MOD-xx` | `MOD-01` | `MOD-\d\d` |
| Chức năng | `Mxx-Fnn` | `M01-F01` | `M\d\d-F\d\d` |
| Hành động | `Mxx-Fnn-<ĐỘNG TỪ>` | `M01-F01-ADD` | `M\d\d-F\d\d-[A-Z_]+` |
| Quy tắc nghiệp vụ | `BR-Mxx-nnn` | `BR-M01-001` | `BR-M\d\d-\d{3}` |
| Luồng chuẩn | `LF-Mxx-nn` | `LF-M01-01` | `LF-M\d\d-\d\d` |
| Nghiệm thu | `AC-Mxx-nnn` | `AC-M01-001` | `AC-M\d\d-\d{3}` |
| Điểm mở | `OQ-Mxx-nnn` | `OQ-M01-001` | `OQ-M\d\d-\d{3}` |
| Yêu cầu phi chức năng chung | `NFR-nnn` | `NFR-001` | `NFR-\d{3}` |

Động từ hành động chuẩn: `VIEW` (xem, tìm, lọc), `ADD` (thêm), `EDIT` (sửa), `DELETE` (xoá), `EXPORT` (xuất), `PRINT` (in). Hành động riêng của chức năng đặt tên động từ tiếng Anh viết hoa, nối bằng gạch dưới, ví dụ `SAVE_AND_NEW`, `CHECKIN`, `CANCEL`. Mọi mã hành động trong bảng Hành động phải bắt đầu bằng mã chức năng chứa nó. Các mã toàn hệ thống `XF` (luồng), `SM` (máy trạng thái), `EV` (sự kiện), `TX` (giao dịch và khoá), `INV` (bất biến), `DC` (dữ liệu chung), `CR` (quy tắc tương thích), `EP` (điểm mở rộng), `GAP` (chỗ hở), `CF` (cấu hình), `VW` (khung nhìn đọc), `CMD` (lệnh ghi), `GATE` (cổng chặn) chỉ được định nghĩa ở `03_luong-xuyen-module.md` (dạng `XF-nn`, hai chữ số); file module chỉ tham chiếu. Mã `BP-xx` và `QĐ #n` của SRS cũ chỉ xuất hiện ở cột `Nguồn`. Nút hoặc điều khiển không cần quyền (ví dụ nút Đóng) ghi mã hành động là `-`. Không dùng mã yêu cầu chức năng riêng: yêu cầu chức năng được thể hiện bằng chức năng `Mxx-Fnn`, các hành động của nó và các quy tắc `BR`.

## 8. Quy tắc viết

1. Câu khẳng định, đủ chủ ngữ và động từ: ai hoặc hệ thống làm gì, bằng gì, bao nhiêu.
2. Mỗi quy tắc có một điều kiện và một kết quả. Điều kiện phức tạp tách thành nhiều quy tắc.
3. Giá trị cụ thể thay cho tính từ: nêu độ dài, số lượng, thời hạn, đơn vị. Không viết "nhanh", "phù hợp", "thích hợp" khi không có số.
4. Liệt kê đủ giá trị của enum, đủ nút, đủ trường; không viết "ví dụ" trong quy tắc bắt buộc.
5. Một thuật ngữ một nghĩa, theo bảng thuật ngữ ở `01_tong-quan-va-quy-uoc.md`. Thuật ngữ mới phải thêm vào bảng đó.
6. Không suy đoán. Điều nguồn không nói ghi thẻ `[CẦN XÁC NHẬN: OQ-Mxx-nnn]`; mâu thuẫn trong nguồn ghi thẻ `[LỆCH: OQ-Mxx-nnn]`; cả hai tạo một hàng ở mục Điểm mở.
7. Hành vi giao diện (nút nào, khoá khi nào, thông báo gì) viết ở bảng Hành động và bảng Luồng, không viết trong quy tắc nghiệp vụ.

## 9. Kiểm tra tự động và đầy đủ

Sau khi viết hoặc sửa một file module, kiểm tra các điều sau (công cụ `_session/tools/lint-srs.js` tự kiểm các mục 1 đến 10, chạy bằng lệnh `node SRS/_session/tools/lint-srs.js <thư mục module>`, công cụ tự ghép các file nhỏ rồi kiểm như một file; mục 11 do người đọc duyệt):

1. Có khối YAML với đủ khoá ở mục 3, `functions` khớp các `###` ở mục 4 của file.
2. Có đủ 10 tiêu đề `##` đúng thứ tự; mỗi chức năng có đủ 9 khối `####` đúng thứ tự.
3. Mọi mã khớp biểu thức ở mục 7; không trùng mã định nghĩa.
4. Mọi mã được nhắc tới (trong bảng, trong khối `Quy tắc áp dụng`, `Nghiệm thu`) đã được định nghĩa trong file.
5. Mọi `BR` được ít nhất một `AC` nhắc tới ở cột `Quy tắc liên quan`.
6. Mọi mã hành động nằm trong bảng Hành động của đúng chức năng của nó và trong cột `Mã hành động` ở mục 2.
7. Mọi thẻ điểm chưa chắc trong thân file mang mã `OQ` có thật ở mục 8, và mỗi `OQ` được nhắc ít nhất một lần trong thân file.
8. Không còn các cụm: "như trên", "tương tự", "v.v.", "và các", khoảng mã dạng "đến BR-".
9. Mỗi mục nguồn (file trong `sources`) có ít nhất một hàng ở mục 9 của file.
10. Bám hợp đồng luồng: mọi mã `XF`, `EV`, `SM`, `INV`, `EP`, `GAP`, `CR`, `DC`, `TX`, `VW`, `CMD`, `GATE`, `CF` được nhắc tới có trong `03_luong-xuyen-module.md`; khoá `contract` khớp phiên bản hợp đồng; `depends_on` không trỏ lên tầng cao hơn (mục 3.1 của hợp đồng); mục 6 của file module nhắc đủ mọi luồng `XF` có tên module này, mọi sự kiện `EV` mà module là bên phát hoặc bên nhận, và nhắc trong thân file mọi bất biến `INV` mà module chịu trách nhiệm. Sau khi có từ hai file module trở lên, chạy thêm `node SRS/_session/tools/check-deps.js` để phát hiện vòng phụ thuộc.
11. Người đọc xác nhận đủ ý so với nguồn.

## 10. Core đọc tài liệu như thế nào

Người dùng cho biết (2026-11-14): core không quy định định dạng riêng. Core đọc những tài liệu có sẵn và tự tổng hợp, và hiểu tài liệu SRS này dễ hơn khi nó có cấu trúc rõ. Vì vậy chuẩn này là thiết kế của người viết nhằm giúp AI và core hiểu đúng, không bị ràng buộc bởi lược đồ cố định của core. Những chỗ cố định giúp nhận diện: khối YAML đầu file; tiêu đề `###` của từng chức năng; bảng Hành động (mã hành động và tên nút, dùng để cấu hình quyền theo nút); bảng Trường (dựng form và kiểm tra dữ liệu); bảng Nghiệm thu (sinh ca kiểm thử); bảng Quy tắc; bảng Điểm mở. Chuẩn sẽ chỉnh nếu core đòi hỏi thêm sau này.

## 11. Bố cục thư mục của module (D47)

Mỗi module là một thư mục `SRS/docs/modules/MOD-xx_<ten>/` gồm nhiều file nhỏ, để AI chỉ đọc phần cần dùng (một file module nguyên khối từng lớn tới hơn 400 KB). Nội dung các mục 1 đến 10 của chuẩn không đổi, chỉ đổi nơi đặt.

| File | Chứa | Ghi chú |
|---|---|---|
| `00_index.md` | Khối YAML của module, tiêu đề, mục 1 Tóm tắt, mục 2 Danh sách chức năng, bản đồ file (khối giữa hai dòng chú thích `file-map`) | File duy nhất có khối YAML của module; luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung | Kèm khi làm bất kỳ chức năng nào |
| `04_Fnn_<ten>.md` | Một chức năng một file: màn hình, nút, trường, luồng, quy tắc của chức năng | File F01 mang tiêu đề `## 4. Đặc tả chức năng` |
| `05_du-lieu.md`, `06_tich-hop.md` | Mục 5 và mục 6 | Kèm khi cần cấu trúc dữ liệu hoặc làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: tiêu đề, tiêu đề bảng và các AC không gắn riêng một chức năng | |
| `07_nghiem-thu_Fnn.md` | AC gắn với chức năng Fnn | Gắn theo quy tắc `BR` đầu tiên thuộc một chức năng ở cột Quy tắc liên quan; không có thì theo mã chức năng nhắc nhiều nhất trong dòng |
| `08_diem-mo.md`, `09_truy-vet.md`, `10_kiem-tra.md` | Mục 8, 9, 10 | Khi duyệt hoặc đối chiếu |

Quy tắc:

1. File phần (mọi file trừ `00_index.md`) mở đầu bằng khối YAML ngắn gồm `part_of`, `file`, `kind`, `function` (nếu có), `read_first`, `also_read`. Khối này không thuộc nội dung chuẩn, công cụ ghép bỏ nó.
2. Mã `BR`, `AC`, `OQ`, `LF`, mã hành động và mọi mã khác giữ nguyên, không phụ thuộc file. P9 vẫn đúng: khi đưa một chức năng cho AI, kèm `01_quy-tac-chung.md`, `05_du-lieu.md` và file nghiệm thu của chức năng (trường `also_read` của file chức năng).
3. Thứ tự ghép: `00_index.md`, `01_quy-tac-chung.md`, các `04_Fnn_*` theo số, `05`, `06`, mục 7 (mọi dòng AC sắp theo số), `08`, `09`, `10`. Văn bản ghép phải đúng chuẩn mục 2 đến 9; lint, `check-deps.js` và `gen-action-appendix.js` đọc văn bản ghép.
4. Công cụ trong `SRS/_session/tools/`: `lint-srs.js <thư mục>` kiểm như một file; `build-module.js <thư mục> [file]` ghép thành một file để đọc trọn hoặc xuất Word; `split-modules.js` tách file một khối thành thư mục (dùng một lần ở D47: kiểm ghép lại đúng tập dòng và lint cho kết quả như cũ trước khi ghi); `lib-module.js` là thư viện chung.
5. Thêm chức năng: thêm `04_Fnn_<ten>.md` (và `07_nghiem-thu_Fnn.md` nếu có AC gắn riêng), cập nhật `functions` và mục 2 ở `00_index.md` và bản đồ file. AC gắn một chức năng nằm ở file nghiệm thu của chức năng đó; AC không gắn nằm ở `07_nghiem-thu.md`.
6. Tên file không dấu, chữ thường, nối bằng gạch ngang; phần `<ten>` rút từ tên chức năng, tối đa 40 ký tự.
7. Kích thước: mỗi file nên không quá 60 KB; vượt thì tách tiếp theo cùng nguyên tắc và ghi quyết định.
