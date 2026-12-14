# UI/UX — TicketPriceForHour (làm lại màn «Giá theo giờ»)

> **Trạng thái:** ĐÃ LÀM MÀN THẬT (dev chốt bản mẫu 2026-12-13, bản mẫu đã gỡ) · chỉnh UI 2026-12-13…14 (0b #6…#11, decisions #50…#53) · dev xem màn thật và chốt toàn màn 2026-12-14 (decisions #55) ⇒ các dòng «chờ dev xem» bên dưới đã hết chờ. Nguồn: `_architecture/features/F-04-02-gia-theo-gio.md` (R-04-02-…), `modules/TicketPriceForHour/{screens.yaml,_session/decisions.md}`, màn thật đang chạy, ví dụ `doc-v3`. Nhìn ảnh: chưa (thiết kế từ mã + ví dụ sống; ảnh chụp bản mẫu ghi ở mục 7b).

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|---|
| Giá theo giờ (gộp M1 + M2 + M3) | danh mục — dev yêu cầu làm lại | lưới con · dev yêu cầu | 1 bảng 5 mốc hiện cần 6 hộp, 40 ô gõ, rồi bật «Hoạt động» và Lưu |

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Làm lại «sao cho dễ hiểu, dễ sử dụng nhất» | dev 2026-12-13 | đạt (chờ dev xem) |
| 2 | Một màn 2 cột: chọn nhóm đối tác, loại phòng bên trái (đánh dấu có / chưa có giá), lưới giá bên phải; bỏ hộp nhập từng mốc | dev chốt 2026-12-13 | đạt |
| 3 | Gõ một giá thì ô còn TRỐNG cùng mốc tự điền; ô đã có giá không bị đè | dev chốt 2026-12-13 (đổi R-04-02-16) | đạt |
| 4 | Lưu cả bảng một lần (thêm API BE; lỗi thì không ghi dòng nào) | dev chốt 2026-12-13 | đạt ở bản mẫu (dữ liệu giả); BE làm ở lượt sau |
| 5 | Chữ «đến 1 giờ» dưới ô giờ làm vỡ ô nhập ⇒ bỏ; muốn biết vì sao thì bấm icon ⓘ | dev 2026-12-13 (ảnh khoanh) | đạt (chờ dev xem) |
| 6 | Màn thật «không mượt và giật» | dev 2026-12-13 | đã sửa, chờ dev xem: đầu thẻ cao cố định, đọc nhanh không mờ, lưu xong không dựng lại lưới, khung chờ hai cột |
| 7 | Cột Loại phòng: chữ không mượt, icon quá to và dính | dev 2026-12-13 | đã sửa, chờ dev xem: chữ 14 / 13px không giãn, dấu 16px cách chữ, màu theo trạng thái |
| 8 | Loại phòng thành tab như màn FOLIO, ô Nhóm đối tác xuống dưới (đầu cột loại phòng) | dev 2026-12-13 (ảnh khoanh) | đã sửa, chờ dev xem |
| 9 | Đầu bảng giá tô màu, bảng viền mảnh («table slim border»); ô nhập sai không được vỡ lưới | dev 2026-12-13 | đã sửa, chờ dev xem: ô sai viền đỏ, câu lỗi ở chân thẻ kèm thứ và mốc |
| 10 | Tab loại phòng chỉ để tên; «chưa có giá» và thông tin khác dạng icon | dev 2026-12-14 | đã sửa, chờ dev xem |
| 11 | Cột giờ thuê nhỏ lại vừa đủ; rà lại UI | dev 2026-12-14 | đã sửa, chờ dev xem: 84px «Số giờ»; cửa sổ hẹp tab thành hàng ngang; ô lọc bỏ dấu * |

## 0c. Nguồn đã nhìn
- Ví dụ doc-v3 đã đọc mã: `layout/layout-split`, `table/simple-table-invalid`, `cards/cards-pick-list`.
- Màn cùng phần mềm: «Giá theo ngày» (ô `ct-money` trong `g-simple-table`, tô nền ô đã đổi / bất thường).

## 1. Người dùng và việc chính
- Actor: Quản lý khách sạn (R: tiền điều kiện F-04-02). Máy bàn 1366–1920.
- Việc chính: đặt / đổi giá thuê giờ của từng loại phòng cho từng nhóm đối tác. Tần suất thấp (lúc dựng khách sạn, khi đổi giá).
- Lỗi hay gặp: quên khai một loại phòng (khách không thuê giờ được), gõ thừa / thiếu số 0, giá mốc dài thấp hơn mốc ngắn, không hiểu «cách chọn mốc».

## 1b. Bối cảnh và chuẩn ngành `[AI-PROPOSED]`
| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được? | Cách áp dụng |
|---|---|---|---|
| Lưới giá: hàng = bậc thời lượng, cột = thứ, gõ thẳng | Thấy cả bảng, so giá ngay | có | `g-simple-table` + `ct-money` trong ô |
| Cột trái là loại phòng kèm trạng thái đã khai | Thấy ngay chỗ còn thiếu | có | `.g-split` + `mat-action-list` |
| Diễn giải cấu hình thành câu cụ thể, mở khi cần | Không phải đọc thuật ngữ, không chiếm chỗ của ô gõ | có | nút ⓘ trên tiêu đề cột giờ mở hộp nổi `gPopover` |
| Điền nhanh giá cho cả tuần | Giảm gõ lặp | có | tự điền ô trống khi rời ô |

## 2. Thiết kế

### 2.1 Giá theo giờ (trang, `.fix-page--fill` + `.g-split`)
| Khối | Vị trí | Nội dung | Luôn thấy 1366×768? | Trạng thái của khối | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| ① Đầu trang | hàng trên | Tiêu đề, «Cách tính giờ», «Lịch sử» | có | — | `layout/layout-page-shell` |
| ② Lọc | hàng 2 | Một ô «Nhóm đối tác» | có | nhóm chưa có giá ghi «(chưa có giá giờ)» (R-04-02-29) | — |
| ③ Loại phòng | cột trái (≈1/5) | Danh sách + số «đã có giá n/N»; mỗi dòng: tên + trạng thái (n mốc · đang tắt · chưa có giá · thiếu giá giờ đầu) | có | rỗng (khách sạn chưa có loại phòng) ⇒ câu dẫn tới danh mục | `layout/layout-split` |
| ④ Bảng giá | cột phải (≈4/5) | Đầu thẻ: loại phòng · nhóm · chọn bảng (khi ≥ 2) · công tắc «Đang áp dụng» · menu ⋮. Thân: lưới mốc + «Thêm mốc giờ»; giải thích cách tính ở nút ⓘ trên tiêu đề cột giờ. Chân (đứng yên): số ô đã đổi · «Hoàn tác» · «Lưu bảng giá» | có (lưới cuộn trong thẻ khi nhiều mốc) | chưa có giá ⇒ `g-empty-state` + «Tạo bảng giá»; đang tải ⇒ `g-skeleton`; lỗi ⇒ `g-error-state`; chỉ xem ⇒ giá hiện bằng chữ (không ô nhập), không nút | `table/simple-table-invalid`, `states/states-lifecycle` |

**Thứ tự mắt đọc = thứ tự Tab:** nhóm đối tác → loại phòng → giờ của mốc → T2 … CN → mốc kế → Lưu.

**Hình phác:**
```
 Giá theo giờ                                              [Cách tính giờ] [Lịch sử]
 Nhóm đối tác [Khách lẻ v]
 +-- Loại phòng  3/5 --+  +-- Deluxe · Khách lẻ ------------------- (o) Đang áp dụng  ⋮ --+
 | > Deluxe   3 mốc    |  | Thuê (giờ) (i)      T2      T3    …   T7      CN             |
 |   Standard 2 mốc    |  | [1]              100.000 100.000 … 150.000 120.000      x    |
 |   VIP  Chưa có giá  |  | [2]              150.000 …                              x    |
 |   Family  Đang tắt  |  | + Thêm mốc giờ                                               |
 |                     |  |                        1 ô đã đổi  [Hoàn tác] [Lưu bảng giá] |
 +---------------------+  +--------------------------------------------------------------+
```

**Ô trong lưới**
| Ô | Control | Tham số | Bắt buộc | Ghi chú | Nguồn |
|---|---|---|---|---|---|
| Thuê (giờ) | `ct-field type="number"` sm | 0…24, số nguyên, không trùng | có | lỗi hiện trên ô | R-04-02-14, -15 |
| Giá T2…CN | `ct-money` sm, `currency=null` | số nguyên đồng 0…9.999.999.999.999 | có đủ 7 | rời ô ⇒ điền ô trống cùng mốc; vào ô ⇒ bôi đen để gõ đè; Enter ⇒ ô kế | R-04-02-16 (đổi), -17 |
| Mốc nào được tính (ⓘ) | `gPopover` mở từ nút trên tiêu đề cột giờ | rộng 320 | — | mỗi mốc một dòng «Mốc N giờ — trong phút ân hạn / đến N giờ / trên A đến B giờ»; quá mốc cuối tính sao; phút ân hạn; nút «Đổi cách tính» (ẩn khi chỉ xem). Dưới ô giờ KHÔNG có chữ (ô giờ thẳng hàng với ô giá) | R-04-02-35, -37 |
| Đang áp dụng | `ct-slide-toggle` | — | — | khoá khi bảng chưa có mốc | R-04-02-10, -11 |

**Nút:** chính «Lưu bảng giá»; phụ «Hoàn tác», «Thêm mốc giờ», «Cách tính giờ», «Lịch sử»; ⋮: «Đổi tên bảng giá», «Thêm bảng giá khác», «Xoá bảng giá».

**Màu ô:** đã đổi = `info`; bất thường (R-04-02-18) = `warn`; T7 / CN = `muted`. Luôn kèm chữ (chú giải + số đếm ở chân).

**Xác nhận giữ nguyên nghiệp vụ:** giá bất thường ⇒ hộp «Vẫn lưu / Sửa lại» (M5); bật bảng khi cặp đang có bảng bật khác ⇒ hộp M4; xoá bảng ⇒ xác nhận; rời bảng đang sửa dở ⇒ hỏi «Bỏ thay đổi?».

**Câu chữ đổi:** «tiêu đề giá giờ» → «bảng giá»; «Cách chọn mốc» → «Cách tính giờ» với hai lựa chọn «Mốc cao hơn» / «Mốc thấp hơn» kèm ví dụ; «Nhóm nguồn khách» → «Nhóm đối tác» (dev chốt 2026-12-03, Reservation decisions #93).

## 3. Lệch luật lõi (`ux/kinds`, `ux-global`)
| Điểm | Luật lõi | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| Lưới nhập thẳng trên trang thay danh sách + hộp Thêm / Sửa | `kinds/list.md` (danh mục CRUD dùng `g-table-template` + hộp) | list + master-detail-dialog | trang master-detail `.g-split` + `g-simple-table` | 6 hộp cho một bảng giá; so giá giữa các mốc cần thấy cùng lúc | AI đề xuất, dev chọn bố cục | dev duyệt 2026-12-13 |

| Ô sai trong lưới không hiện biểu tượng và hộp lỗi nổi của lõi; câu lỗi đọc ở chân thẻ | `ux-global.md` «Chế độ hiển thị lỗi» (ô trong bảng giữ tooltip) | viền đỏ + biểu tượng + hộp nổi dưới ô | viền đỏ + câu ở chân thẻ kèm thứ và mốc | ô rộng ~86px: biểu tượng đè số, hộp nổi cao vài trăm px đè cả lưới (dev chụp 2026-12-13, 0b #9) | AI, theo nhận xét của dev | chờ dev xác nhận (backlog: phiếu lõi) |

## 4. Ánh xạ cho `/analyst` (gợi ý)
- Màn `TicketPriceForHourList` đổi thành màn làm việc (`kind: workspace`: lọc + danh sách chọn + lưới sửa). Hộp M2, M3 bỏ; M8 giữ (đổi chữ).
- API mới (lượt sau): một lệnh ĐỌC theo nhóm đối tác (loại phòng + bảng + mốc + tham số + phút ân hạn) và một lệnh LƯU cả bảng trong một giao dịch (thêm / sửa / xoá mốc, tên, «Đang áp dụng»), giữ khoá lạc quan (A-141, A-142), nhật ký từng trường (R-04-02-42), EV-22 (R-04-02-41).

## 5. CẦN CONTROL MỚI
không có.

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI
| Tên | Vì sao hay | Phương án hôm nay | Module dùng lại |
|---|---|---|---|
| Lưới ma trận NHẬP (ô là control, điều hướng phím mũi tên / Enter, dán từ Excel) | gõ nhanh, dán cả bảng giá | `g-simple-table` + ô mẫu `gSimpleCell` + Enter tự xử lý | Giá theo ngày, giá theo giờ, phụ phí sớm / muộn |

## 6. Điểm cần dev quyết (đã áp mặc định trong bản mẫu)
| Mã | Đề xuất mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-H-1 | Thứ tự cột T2 → CN (T2 gõ trước, điền cả tuần, sửa cuối tuần sau) | CN → T7 như UI-04-02-9 cũ: gõ giá CN trước, cả tuần nhận giá cuối tuần |
| UI-H-2 | Không hiện ô «Tên bảng giá»; tên tự đặt «{loại phòng} · {nhóm}», đổi ở ⋮ | Bắt nhập tên khi tạo: thêm một bước |
| UI-H-3 | Bảng mới bật sẵn «Đang áp dụng» khi cặp chưa có bảng bật; lưu một lần là dùng được | Luôn tắt như R-04-02-9: phải bật và lưu lần hai |
| UI-H-4 | Bỏ «Ngừng hoạt động / Xoá hàng loạt» (R-04-02-46, -47): mỗi loại phòng một bảng, tắt / xoá tại chỗ | Giữ thêm màn danh sách cũ làm tab «Tất cả bảng giá» |
| UI-H-5 | Chưa có «Chép giá từ loại phòng khác» | Thêm nút ở khối «chưa có giá»: chỉ FE, chép vào lưới rồi Lưu |
| UI-H-6 | Đổi tên hiển thị «Nhóm nguồn khách» → «Nhóm đối tác» ở màn này | Giữ chữ cũ |
| UI-H-7 | «Xoá bảng giá» xoá luôn các mốc sau một lần xác nhận (xác nhận ghi số mốc) | Giữ luật cũ «còn mốc thì không xoá được»: phải bỏ hết mốc, Lưu, rồi mới xoá |

## 7. Tự kiểm
- 0b: #1 chờ dev xem · #2 đạt · #3 đạt · #4 đạt ở mức bản mẫu · #5 đạt (ảnh `20261213-1332-2`).
- Vừa 1366×768: đạt — bảy cột giá hiện đủ, không cuộn ngang (ảnh mục 7b).
- Luật đã đối chiếu: U1, U9, U10, U12, U23, U24, `kinds/list.md` L4 (không áp — không còn lưới danh sách).
- Máy kiểm (2026-12-13): `ngc --noEmit` sạch · `fe-layout-lint` PASS thư mục mẫu · `check-ui-rules` 0 vi phạm · `check-i18n` thoát 0 · hàm diễn giải mốc chạy thử 7 ca đúng.
- Thử trên trình duyệt: bấm «Lưu bảng giá» khi còn ô trống ⇒ ô trống đỏ, con trỏ vào ô đầu (đạt). **Chưa thử** (công cụ không gõ được): tự điền ô trống khi rời ô, Enter sang ô kế, hỏi «Bỏ thay đổi?», lưu / xoá bảng.

## 7b. Bản mẫu (module sample)
- Route: `/manage/<vai trò>/sample/ticket-price-for-hour` (chỉ dev) · thư mục `FE/src/app/features/sample/ticket-price-for-hour/`.
- Khối `parts/`: `tpfh-room-list`, `tpfh-price-board`, `tpfh-setting-fields`, `tpfh-tier-range.util`, `tpfh-board.model`.
- Các ca `?state=`: `default · new · none · off · two · dirty · invalid · gap · to-day · many · long · loading · error · readonly · empty`.
- Nhãn mới nằm ở `features/main/ticket-price-for-hour/i18n/{vi,en}.json`, nhóm `ticket-price-for-hour.board.*` (chỉ thêm).
- Ảnh `ui-snap` (dev cho phép 2026-12-13), thư mục `0.Core/.local/ui-snap/`: `20261213-1303` (đủ ca ở 1366) · `20261213-1308` (ca đang có giá, tên dài, chỉ xem — bản sau sửa, 1366 + 1920: mã 0) · `20261213-1314` (thăm dò form: XANH) · `20261213-1318` (hộp «Cách tính giờ»).
- Đã sửa theo ảnh: ô giá bị cắt số ⇒ bỏ cột diễn giải riêng, thu đệm ô (câu diễn giải nay ở hộp ⓘ, 0b #5); tên loại phòng bị cắt ⇒ biểu tượng xuống dòng trạng thái, cột trái 220px; công tắc / ⋮ rớt dòng ⇒ đầu thẻ một dòng; chỉ xem trông như gõ được ⇒ hiện chữ; lỗi trùng giờ chỉ có biểu tượng ⇒ thêm câu ở chân thẻ; ô giá khai bắt buộc.
- Còn thấy (của lõi, chưa sửa): câu lỗi nổi của ô ở hàng cuối có thể bị khung lưới che một phần.
- Vòng 2 (0b #5): `20261213-1332-2` (đang có giá, có chuyển giá ngày, chỉ xem, có mở hộp ⓘ; 1366: mã 0).
- Dev «chốt UI»: 2026-12-13 — kèm duyệt: bảng mới bật sẵn «Đang áp dụng»; bỏ ngừng hoạt động / xoá hàng loạt; xoá bảng giá xoá luôn mốc (một lần xác nhận); gỡ API cũ.

## 8. VIỆC ÁP DỤNG (sau khi dev chốt UI, áp bằng `/vibe`)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| (i) FE `ticket-price-for-hour.component.*` | Thay danh sách bằng trang 2 cột | `git mv` `parts/` từ sample; nối service | mất bộ lọc / hàng loạt cũ (UI-H-4) |
| (i) FE `edit/`, `item/`, `item-edit/` | Bỏ | xoá sau khi trang mới chạy | test nối dây cũ phải viết lại |
| (i) FE `setting/` | Đổi chữ, dùng `tpfh-setting-fields` | — | thấp |
| (ii) BE + `api.yaml` | Lệnh đọc theo nhóm, lệnh lưu cả bảng | theo mục 4 | giữ khoá lạc quan, nhật ký, EV-22, phạm vi khách sạn |
| (ii) `screens.yaml`, F-04-02 | Màn mới, sửa R-04-02-16, R-04-02-9 (nếu UI-H-3), UI-04-02-9 (nếu UI-H-1) | `spec-update` | — |

## 9. Vòng duyệt
| Vòng | Ngày | Ảnh | Dev nhận xét → dòng 0b | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-13 | `20261213-1303`, `-1308`, `-1314`, `-1318` | — (tự soi ảnh) | chi tiết | đã sửa; dev đã xem |
| mẫu-2 | 2026-12-13 | `20261213-1332-2` | chữ dưới ô giờ làm vỡ ô ⇒ icon ⓘ → #5 | chi tiết | đã sửa; chờ dev xem |
| thật-1 | 2026-12-13 | màn thật 1366 / 1920 (ảnh tạm, không lưu kho) | giật + cột loại phòng → #6, #7 | chi tiết | đã sửa, đo lại trên màn thật; căn số tiền sang phải theo tiêu đề thứ; chờ dev xem |
