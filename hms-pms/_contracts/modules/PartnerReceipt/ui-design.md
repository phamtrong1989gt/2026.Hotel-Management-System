# UI/UX — PartnerReceipt (thiết kế lại «Công nợ đối tác»)

> **Trạng thái:** bản 2, 2026-12-13 — bố cục A «hộp vừa» dev đã chọn, hai nhóm xếp dọc thay tab (dev); chờ dev chốt trên BẢN MẪU `features/sample/partner-debt` (mục 7b). Màn thật CHƯA sửa.
> Nhìn ảnh bản mẫu: có (mục 7b). Nguồn: F-08-11 (R-08-11-1…53, UI-08-11-1…11), SRS `doc/modules/MOD-08_giao-dich-folio/04_F11_thu-cong-no-doi-tac.md`, `screens.yaml`, mã màn thật `features/main/partner-receipt`, luật `_bmad/custom/fe/ux/**`, doc-v3. Thiết kế ban đầu từ mã + đặc tả, sau đó soi ảnh bản mẫu.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|---|
| M2 Công nợ của đối tác | nghiệp vụ, thiết kế lại theo yêu cầu dev | 2 bảng · dev yêu cầu | 1 dòng tóm tắt · 2 nhóm bảng |
| M3 Thu công nợ | nghiệp vụ | ô phụ thuộc · lưới con có ô nhập | 4 ô + bảng phân bổ |

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Rà lại theo chuẩn core | yêu cầu 2026-12-13 | đạt (mục 3 ghi điểm lệch) |
| 2 | Màn chi tiết không cần toàn màn hình | yêu cầu 2026-12-13 | đạt trên mẫu (M2 `xl`, M3 `lg`) |
| 3 | Dễ sử dụng, không rối mắt | yêu cầu 2026-12-13 | dev «chốt UI» 2026-12-13 |
| 4 | Theo việc người dùng trong vai trò cần làm | yêu cầu 2026-12-13 | dev «chốt UI» 2026-12-13 |
| 5 | Làm theo bố cục A «hộp vừa» (danh sách đưa tuổi nợ ra · chi tiết `xl` · phiếu mở rộng tại dòng · thu tiền tự phân bổ, bảng đóng sẵn) | trả lời đề xuất 2026-12-13 | đạt trên mẫu |
| 6 | Danh sách trong hộp dùng bảng gọn của lõi; không ô số to; không nhóm nút liền khối | chuẩn chung PMS | đạt |
| 7 | Cột hành động ở danh sách vừa đủ, không giãn | dev xem mẫu-1 | dev «chốt UI» 2026-12-13 |
| 8 | Màn chi tiết chia theo nhóm, mỗi nhóm một bảng, từ trên xuống, không tab | dev xem mẫu-1 | dev «chốt UI» 2026-12-13 |

## 0c. Nguồn đã nhìn
- Ví dụ doc-v3 đã đọc mã: `table/simple-table-row-detail`, `ct-misc/ct-misc-slide-toggle-standalone`, `dialog-parts/dialog-parts-title-suffix`, `tabs/tabs-gtabs-badge`.
- Ảnh đã nhìn: ảnh bản mẫu (mục 7b); chưa nhìn ảnh màn thật hay doc-v3.

## 1. Người dùng và việc chính
- Người dùng: kế toán công nợ (và thu ngân).
- Việc chính theo thứ tự: (1) xem đối tác nào còn nợ, nợ đã lâu chưa; (2) xem nợ gồm những đơn nào; (3) thu tiền và trừ vào khoản nợ; (4) đảo phiếu khi ghi sai.
- Lỗi hay gặp: ghi phiếu mà không trừ vào khoản nợ nào (lỗi thật của màn hiện tại, mục 8) · nhập sai mã tham chiếu · thu nhầm đối tác.

## 1b. Bối cảnh và chuẩn ngành
Phần mềm quản lý khách sạn, dùng trên máy bàn ở quầy kế toán, theo đợt đối soát với đối tác.

| Mẫu thiết kế thường gặp `[AI-PROPOSED]` | Vì sao dễ dùng | Áp dụng được? | Cách áp dụng |
|---|---|---|---|
| Danh sách công nợ có cột theo nhóm tuổi nợ | Nhìn là biết đòi ai trước | Có | 4 cột tuổi nợ hiện trên danh sách, nhóm quá hạn lâu tô màu |
| Thu tiền tự trừ khoản cũ nhất, cho sửa tay | Phần lớn lần thu chỉ cần nhập số tiền | Có | tự tính khi gõ; «Sửa phân bổ» khi cần |
| Mở rộng dòng để xem chi tiết chứng từ | Không chồng hộp, không mất chỗ đang đọc | Có | `g-simple-table` `rowDetailTemplate` |

## 2. Thiết kế từng màn

### 2.1 M1 — Danh sách công nợ đối tác (loại `list`, giữ khung màn thật)
| Khối | Vị trí | Nội dung | Thấy ở 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| Đầu trang | hàng 1 | tiêu đề, «Tải lại» | có | — | `table/table-core-host` |
| Bảng | hàng 2 | STT · Mã · Tên đối tác (một dòng; đối tác ngừng dùng có biểu tượng kèm tooltip) · Công nợ còn lại · 0–30 · 31–60 · 61–90 · Trên 90 · Xem; ô tìm ở cột Mã, Tên | có, đủ cả bảy cột, không cuộn ngang | rỗng · rỗng do lọc · đang tải · lỗi + thử lại | `table/table-find-cells` |
| Chân bảng | hàng 3 | tổng + phân trang | có | — | `table/table-core-host` |

Cột «Tên đối tác» không khai độ rộng nên nhận phần dư; cột hành động giữ đúng cỡ lõi tính ở mọi bề rộng.

Số 0 ở cột tuổi nợ hiện «—» mờ. 61–90 màu cảnh báo, trên 90 màu lỗi. Bấm dòng hoặc «Xem» mở M2.

### 2.2 M2 — Công nợ của đối tác (`detail-dialog`, `dialog-xl`, chân hộp chỉ «Đóng»)
| Khối | Vị trí | Nội dung | Thấy ở 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| ① Đầu hộp | dính trên | tên + mã, nhãn «Ngừng sử dụng»; Tải lại · Lịch sử · **Thu công nợ** | có | nút thu khoá + tooltip khi Khách lẻ / hết nợ; ẩn khi không có quyền ghi | `dialog-parts/dialog-parts-title-suffix` |
| ② Tóm tắt | hàng 1 | «Công nợ còn lại» (to) · các nhóm tuổi nợ KHÁC 0 · Dư chưa phân bổ khi > 0 | có | — | `layout` lõi (`g-cluster`) |
| ③ Nhóm «Giao dịch công nợ (n)» | dưới ② | tiêu đề nhóm + công tắc «Cả khoản đã trả»; bảng STT · Ngày · Mã đơn · Tuổi nợ · Số tiền · Còn nợ (biểu tượng ⓘ khi đã thu / đảo một phần) | có | đang tải · rỗng · phân trang 10 | `ct-misc/ct-misc-slide-toggle-standalone`, `table/simple-table-custom` |
| ④ Nhóm «Phiếu thu (n)» | dưới ③ | tiêu đề nhóm; Ngày · Dịch vụ · Mã tham chiếu · Số tiền · Trạng thái · Đảo phiếu; mở rộng: trừ vào đơn nào, lý do / ghi chú, người ghi, «Lịch sử phiếu» | cuộn thân hộp khi nhóm trên dài | đang tải · rỗng · đang nạp chi tiết · phân trang 10 | `table/simple-table-row-detail` |

```
 Công nợ đối tác · C0123 Công ty ABC          [⟳] [Lịch sử] [Thu công nợ]  ×
 Công nợ còn lại 80.000.000            31–60 ngày 30.000.000 · 61–90 ngày 50.000.000
 Giao dịch công nợ (2)                                   ( ) Cả khoản đã trả
 STT  Ngày         Mã đơn          Tuổi nợ        Số tiền       Còn nợ
  1   01/09/2026   BK-2026-00412   80 ngày    100.000.000   50.000.000 ⓘ
  2   20/10/2026   BK-2026-00500   31 ngày     30.000.000   30.000.000
 Phiếu thu (4)
     Ngày         Dịch vụ        Mã tham chiếu     Số tiền   Trạng thái   Hành động
  ›  05/11/2026   Chuyển khoản   FT150          50.000.000   Đã ghi       Đảo phiếu
                                                                    [Đóng]
```
**Thứ tự Tab:** nút đầu hộp → công tắc → bảng công nợ → bảng phiếu → Đóng.
**Cuộn:** cả thân hộp một thanh cuộn; bảng không cuộn riêng.
**Khi lỗi tải:** thay ②③④ bằng khối lỗi + «Thử lại».

### 2.3 M3 — Thu công nợ (`form-dialog`, `dialog-lg`)
| Khối | Vị trí | Nội dung | Thấy ở 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| ① Số đang nợ | hàng 1 | Công nợ còn lại · «Thu đủ» · Ngày hệ thống | có | — | `layout` lõi (`g-cluster`) |
| ② Ô nhập | lưới 4 cột, 2 hàng (2+2) | Số tiền · Dịch vụ / Mã tham chiếu · Ghi chú | có | chưa có dịch vụ ⇒ hộp lỗi trên đầu, khoá lưu | `ct-money/ct-money-form-mode` |
| ③ Tóm tắt phân bổ | hàng 3 | câu kết quả + «Tự phân bổ lại» (khi đã sửa tay) + «Sửa phân bổ» | có | chưa nhập số / tự / tay / vượt | `layout` lõi |
| ④ Bảng phân bổ | dưới ③, đóng sẵn | Mã đơn · Ngày · Tuổi nợ · Còn nợ · Số phân bổ | cuộn trong thân hộp | phân trang 50 | `table/simple-table-custom` |

| # | Ô | Control | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|
| 1 | Số tiền | `ct-field money` | có, > 0, ≤ công nợ | đổi ⇒ tính lại phân bổ (trừ khi đã sửa tay) | R-08-11-23 |
| 2 | Dịch vụ | `ct-field select` | có; chọn sẵn khi chỉ có một | quyết định ô 3 có bắt buộc không | SRS |
| 3 | Mã tham chiếu | `ct-field text`, ≤ 50 | theo dịch vụ | ô 2 | R-08-11-20 |
| 4 | Ghi chú | `ct-field text`, ≤ 500 | không | — | R-08-11-22 |
| 5 | Số phân bổ mỗi khoản | `ct-field money` trong `g-simple-table` | 0 … còn nợ | tổng ≤ số tiền | R-08-11-24/25 |

**Nút:** chính «Xác nhận thực hiện»; «Đóng». Bấm chính khi còn lỗi ⇒ lõi nhảy tới ô lỗi (`jumpToInvalid`). Không «Lưu và thêm mới».
**Xác nhận:** hộp `md`, mỗi thông tin một dòng: số tiền, dịch vụ, mã tham chiếu, trừ vào mấy khoản, dư, công nợ còn lại sau khi thu, câu «không sửa hay xoá được».
**Tiếp cận:** lỗi gắn đúng ô (lõi); nút chỉ có biểu tượng có nhãn đọc; mỗi nhóm có tiêu đề thật (`h3`); màu cảnh báo luôn đi kèm chữ / số.

### 2.4 M4 xác nhận · M5 đảo phiếu · M6 chi tiết phiếu
M4 giữ, đổi cách trình bày. M5 giữ nguyên màn thật. M6 bỏ: nội dung vào dòng mở rộng của ④.

## 3. Lệch luật lõi
| Điểm | Luật lõi | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| M2 không toàn màn hình | `detail-dialog` · R-fe.8 | `dialog-fullscreen`, không footer | `dialog-xl`, footer chỉ «Đóng» | một số chính + hai bảng ngắn, toàn màn thừa chỗ | dev yêu cầu | dev duyệt 2026-12-13 |
| M3 không toàn màn hình | `form-dialog` E1 (form có lưới con) | `dialog-fullscreen` | `dialog-lg` | thường chỉ nhập 3 ô; bảng đóng sẵn | AI (trong bố cục A) | dev duyệt 2026-12-13 |
| Chi tiết phiếu mở tại dòng | `detail-dialog` (chi tiết mở hộp) | hộp `xl` chồng lên | mở rộng dòng | bớt một tầng hộp | AI (trong bố cục A) | dev duyệt 2026-12-13 |

## 3b. Đối chiếu SRS ↔ bản mẫu ↔ màn thật
| Ý của SRS / đặc tả | Bản mẫu | Màn thật hiện tại |
|---|---|---|
| Danh sách nợ khác 0, tìm tên / mã, phân trang | KHỚP | KHỚP |
| Cột tuổi nợ ở danh sách (UI-08-11-2: ẩn sẵn) | LỆCH-có-duyệt (bố cục A: hiện) | khớp đặc tả (ẩn) |
| Bốn thẻ tuổi nợ | LỆCH-có-duyệt (một dòng, chỉ nhóm khác 0, như phác A) | KHỚP (5 ô số) |
| Dòng «Dư chưa phân bổ» | LỆCH-chưa-duyệt (chỉ hiện khi > 0) | KHỚP |
| Bảng giao dịch còn nợ | LỆCH-có-duyệt (đã đảo / đã phân bổ gộp vào ⓘ) | KHỚP |
| Bảng phiếu thu + hộp chi tiết phiếu | LỆCH-có-duyệt (mở tại dòng) | KHỚP |
| «Thu công nợ» khoá khi Khách lẻ / hết nợ | KHỚP | KHỚP |
| Ô Dịch vụ, Số tiền, Mã tham chiếu, Ghi chú, bảng phân bổ | KHỚP (bảng đóng sẵn: LỆCH-có-duyệt) | KHỚP |
| Phân bổ tự điền cũ nhất trước (R-08-11-23) | KHỚP | **LỆCH — chỉ chạy khi bấm nút** |
| Nút «Tự phân bổ» | LỆCH-chưa-duyệt (chỉ hiện sau khi sửa tay) | KHỚP |
| Chặn vượt, mã tham chiếu bắt buộc, chưa có dịch vụ | KHỚP | KHỚP |
| Cảnh báo mềm trùng mã tham chiếu (R-08-11-21) | không vẽ — giữ màn thật | KHỚP |
| Đảo phiếu có lý do | giữ màn thật (mẫu chỉ báo) | KHỚP |
| Lịch sử (đặc tả im lặng) | nhật ký hồ sơ đối tác + «Lịch sử phiếu» | **lấy Id đối tác tra nhật ký phiếu ⇒ sai bản ghi** |

## 4. Ánh xạ cho `/analyst`
`PartnerReceipt` M2 `dialog.size: xl` (có footer «Đóng»); M3 `size: lg`; M6 bỏ, thay bằng dòng mở rộng của bảng phiếu (quyền `Detail` giữ nguyên cho việc nạp chi tiết). Dòng mở rộng và tóm tắt một dòng có thể phải ghi `GAPS`.

## 5. CẦN CONTROL MỚI
Không có.

### 5b. Đề xuất nâng lên lõi
Không có.

## 6. Điểm cần dev quyết (không chặn — mẫu đã áp mặc định)
| Mã | Đề xuất mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-PR-1 | Tóm tắt chỉ hiện nhóm tuổi nợ khác 0 | Luôn đủ bốn nhóm (đúng chữ SRS, thêm số 0) |
| UI-PR-2 | Dư chưa phân bổ chỉ hiện khi > 0 | Luôn hiện |
| UI-PR-3 | «Lịch sử» đầu hộp = nhật ký hồ sơ đối tác; nhật ký phiếu ở dòng mở rộng | Bỏ nút đầu hộp (mất đường xem nhật ký đối tác tại đây) |
| UI-PR-4 | Ghi chú một dòng | Ô nhiều dòng (hộp cao hơn) |
| UI-PR-5 | Giữ hộp xác nhận, mỗi thông tin một dòng | Bỏ hộp xác nhận (nhanh hơn, dễ ghi nhầm) |
| UI-PR-6 | Danh sách ẩn «Trạng thái» và «Dư chưa phân bổ»; đối tác ngừng dùng có dấu cạnh tên | Giữ hai cột (vượt 8 cột cùng bốn cột tuổi nợ) |
| UI-PR-12 | Đối tác ngừng dùng ở danh sách: biểu tượng + tooltip (nhãn chữ làm rớt dòng ở 1366) | Cột «Trạng thái» riêng (thêm cột, phải cuộn ngang ở 1366) |
| UI-PR-7 | Giữ chữ của SRS / màn thật: «Dịch vụ», «Giao dịch công nợ», «Công nợ còn lại» | Đổi thành «Hình thức», «Khoản còn nợ», «Còn nợ» như phác A |
| UI-PR-8 | «Tự phân bổ lại» chỉ hiện sau khi sửa tay | Luôn hiện |
| UI-PR-9 | Công tắc «Cả khoản đã trả» thay hai nút «Còn nợ · Tất cả» | Giữ hai nút |
| UI-PR-10 | Thêm nút «Thu đủ» (SRS không nói) | Bỏ |
| UI-PR-11 | Bảng phiếu bỏ cột «Loại» và «Người ghi» (vào nhãn trạng thái và dòng mở rộng) | Giữ cột |
| UI-PR-13 | Mỗi nhóm 10 dòng một trang, cả hộp một thanh cuộn | Mỗi bảng cuộn riêng trong khung (thấy cả hai tiêu đề nhưng mỗi bảng chỉ còn vài dòng, cuộn lồng) |
| UI-PR-14 | **Dev chốt 2026-12-13** (`_session/decisions.md` #29): cột «Mã đối tác» khai `codeLength: 19` (≈ 190px, bằng màn thật cũ và danh sách Đối tác; mã nhập tay, tối đa 50). Ở 1366 cột tên hoặc cột «Trên 90 ngày» mất khoảng 45px . Chụp thật `20261213-partner-debt-col19`: 1366 tên đối tác bị cắt «…» (thiếu 44px, có tooltip), không cuộn ngang; 1920 đủ chỗ | `codeLength: 14` (146px) như bản mẫu: mã từ khoảng 18 ký tự tràn sang cột tên |

## 7. Tự kiểm
- Mục 0b: #1 đạt · #2 đạt · #3, #4 chờ dev xem · #5 đạt · #6 đạt.
- Vừa 1366×768: danh sách đủ cột; M2, M3 nằm trọn trong khung; nhóm dài phân trang 10, cuộn thân hộp (bản 2 đã chụp kiểm).
- Ví dụ doc-v3 nêu ở mục 2 có trong thư mục `examples`.
- Kiểm trên mẫu (2026-12-13): `ngc --noEmit` riêng cho bản mẫu 0 lỗi · `check:i18n` đạt · `fe-layout-lint` không lỗi ở thư mục mẫu. Toàn ứng dụng, lúc kiểm còn lỗi KHÔNG thuộc mẫu (phiên khác đang sửa dở nên đổi theo giờ): `shift`, `shift-cash-movement`, `sample/declaration`.

## 7b. Bản mẫu
- Route: `/manage/<vai trò>/sample/partner-debt` (chỉ dev) · thư mục `FE/src/app/features/sample/partner-debt/`.
- Khối `parts/`: `partner-debt-summary` · `partner-receivable-table` · `partner-receipt-table` · `partner-receive-body`.
- Ca: `?view=list&state=default|many|empty|loading|error` · `?view=debt&state=default|receipts|long|unallocated|khachle|nodebt|noperm|loading|error` · `?view=receive&state=default|edit|long|noservice`.
- Ảnh `ui-snap` 2026-12-13: `hms-pms/.local/ui-snap/20261213-partner-debt-mau1` (1366 + 1920, dừng ở ca 8 vì phiên đăng nhập bị lượt chụp khác đẩy ra) · `…-mau1b` (13 ca còn lại, 1366, mã 0) · `…-mau1c`, `-mau1e`, `-mau1g` (chụp lại sau sửa, mã 0; `-mau1g` có 1366 + 1920 của ca nợ dài). `-mau1d`, `-mau1f` là lượt đo tạm, không dùng để duyệt. Chưa chụp 1920 cho: debt unallocated / khachle / nodebt / noperm / loading / error · receive.
- Ảnh ở trên là BẢN 1 (hộp chi tiết còn tab). Bản 2: `…-mau2`, `…-mau2c` (mã 0; `-mau2b` chụp lúc dev server chưa dựng lại, không dùng). `ngc` toàn ứng dụng 0 lỗi lúc chụp `-mau2c`, `fe-layout-lint` 0 lỗi.
- Dev «chốt UI»: 2026-12-13 · đã chuyển `parts/` sang `FE/src/app/features/main/partner-receipt/parts/`, xoá trang mẫu và route mẫu, bỏ `detail/` (M6). Route mẫu và thư mục mẫu ở trên không còn.
- Màn thật khác bản mẫu: dòng mở rộng thêm «Phiếu {số}» trước người ghi · khối `parts/` dùng OnPush, có trạng thái lỗi / thử lại theo nhóm và theo dòng mở · ngày hệ thống qua định dạng ngày chung. Màn thật đã chụp `ui-snap` 2026-12-13 (mục 9, vòng thật-1).

## 8. VIỆC ÁP DỤNG (sau khi dev «chốt UI»)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| `partner-receipt.component.*` | cột M1 theo 2.1; cột tên KHÔNG khai `width` | đổi `columnConfigs` | cấu hình cột người dùng đã lưu có thể giữ bộ cũ |
| `debt/*` | `xl`, dòng tóm tắt, hai nhóm bảng xếp dọc từ `parts/` (bỏ tab), mở tại dòng; sửa nhật ký sai bản ghi | giữ phân trang máy chủ (cỡ trang 10), trạng thái tải / lỗi theo nhóm | mở dòng phải giữ quyền `Detail` như M6 |
| `create/*` | `lg`, tự phân bổ khi gõ, bảng đóng sẵn | giữ lỗi máy chủ (`g-note`), ghi chú «hiện n khoản cũ nhất», lỗi quá 200 dòng, hộp trùng mã tham chiếu, ý định ghi, hỏi khi đóng dở dang | tự tính không được đè số đã sửa tay |
| `detail/*` | bỏ | xoá sau khi dòng mở rộng đủ nội dung | — |
| `screens.yaml`, F-08-11 (UI-08-11-2, 4, 5, 7, 11) | theo thiết kế mới | `/vibe` đồng bộ đặc tả | — |

Không đổi API, quyền, tên trường. i18n đã thêm khoá `debtView.*`, `receiveForm.*` (chỉ thêm).

## 9. Vòng duyệt
| Vòng | Ngày | Ảnh | Dev nhận xét | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-13 | `20261213-partner-debt-mau1`, `-mau1b`, `-mau1c`, `-mau1e`, `-mau1g` | (trước đó AI tự soi ảnh, đã sửa: cột «Trên 90 ngày» bị khuất · nhãn «Ngừng sử dụng» rớt dòng · ca lỗi ghi «Tổng: 5» · danh sách nợ dài cuộn lồng · mã đơn bẻ ba dòng · nhãn ô chạm nút «Thu đủ») | chi tiết | dev xem: «list cần tối ưu lại cột hành động vừa đủ như đã chốt, màn xem chi tiết theo group mỗi group 1 table từ trên xuống dưới ko cần theo tab» |
| mẫu-2 | 2026-12-13 | `20261213-partner-debt-mau2` (danh sách, hết nợ), `-mau2c` (chi tiết sau sửa khoảng cách) | «chốt UI» | bố cục · chi tiết | hai nhóm xếp dọc, cột hành động giữ đúng cỡ; AI soi ảnh rồi sửa: ba khối dính sát nhau (thẻ thành phần nội dòng không nhận lề của `body-modal`) |
| thật-1 | 2026-12-13 | `20261213-partner-debt-that1` (danh sách), `-that2` (hộp công nợ, hộp Thu công nợ, thăm dò form) — 1366 + 1920, mã 0, thăm dò XANH | chờ dev xem | chi tiết | Khớp mẫu. Nút «Lịch sử» đầu hộp ẩn vì tài khoản dev không có quyền nhật ký; soát ra nút «Lịch sử phiếu» ở dòng mở rộng chưa chặn cùng quyền — đã sửa sau lượt chụp. CHƯA thấy trên trình duyệt: dòng phiếu mở rộng · hộp đảo phiếu (đối tác chưa có phiếu thu) · tự phân bổ khi gõ số tiền (công cụ không gõ chữ). |
| thật-2 | 2026-12-13 | `20261213-partner-debt-col19` (danh sách, 1366 + 1920, mã 0) | chờ dev xem | chi tiết | Cột mã 19 ký tự. 1366: tên «Công ty CP Du lịch Sao Việt (thử)» và chữ mờ ô lọc tên bị cắt; không cuộn ngang. 1920: đủ chỗ. |
| thật-3 | 2026-12-13 | (chưa chụp) | «chưa thấy chuẩn core» | chuẩn lõi | Đối chiếu golden-list + ux/kinds/list: thêm «Bộ lọc nâng cao» (máy chủ lọc qua `SearchBuilder`, thêm `Status`) · hàng ô lọc, Tải lại, nhãn trạng thái chuyển về phần lõi vẽ (decisions #30). Độ rộng cột giữ nguyên. |
| thật-4 | 2026-12-13 | ảnh dev gửi (hộp công nợ, hộp Thu công nợ) | «group chưa chuẩn lắm» · «mỗi row input cách row input kia chưa chuẩn core» · «Sửa phân bổ không cần label» | chuẩn lõi | Hai nhóm dùng `section.g-fg` (icon 20px màu chính, tiêu đề ↔ bảng 24), chưa có dòng ⇒ dòng rỗng của bảng thay khối rỗng to · ô hộp thu nằm trong `.g-fg` ⇒ hàng cách hàng 24 (trước 36) · ô phân bổ bỏ nhãn, đứng giữa dòng. Chưa chụp lại. |
| thật-5 | 2026-12-13 | (chưa chụp) | «công nợ cho xuất excel nữa nhé» · «có hiển thị những item đã xử lý công nợ k» | nghiệp vụ | Thêm ba lựa chọn kèm số đếm trên danh sách (mặc định «Còn nợ») · nút `Xuất Excel` ở đầu trang và cạnh công tắc «Cả khoản đã trả» trong hộp công nợ (decisions #31, #32). |
| thật-6 | 2026-12-14 | `20261214-partner-debt-excel-list`, `-settled` (1366 + 1920), `-export3` (mã 0) | chờ dev xem | chi tiết | Đã thấy trên trình duyệt: ba lựa chọn kèm số đếm · hai nút Xuất Excel (máy chủ ghi nhật ký thành công; chưa mở tệp) · công tắc «Cả khoản đã trả» · dòng phiếu mở rộng · hộp đảo phiếu (không bấm xác nhận). CHƯA chụp hộp Thu công nợ (không còn đối tác nào còn nợ). Soát ra: danh sách tự về «Còn nợ» khi lõi nạp lại thông tin tài khoản. |
| thật-7 | 2026-12-24 | (chưa chụp) | «chốt review UX» (cụm C, Folio + PartnerReceipt) | chữ · khoá dòng | Phiếu thu hiện «Phiếu thu ngày 12/12/2026 (500.000)», «Đã bị đảo ngày … (500.000)», «Đảo phiếu thu ngày … (500.000)» thay Id (decisions #34); nhãn nút mở rộng / thu gọn và tiêu đề nhật ký theo tên; hai bảng có `[trackBy]` theo Id thật. KHÔNG đổi: «Dịch vụ» vs «Phương thức» (UI-PR-7), căn số / màu số âm (backlog). Test `partner-receipt-ux-20261224.test.mjs`. |
