// room-edit-open.util.ts — nạp hộp SỬA phòng MỘT LƯỢT, không nháy nhãn (máy canh `ui-snap --probe-form` bước d, đỏ 2026-12-06; `ux/kinds/form-dialog.md` T2 + T5; dev: «form gọi API không nháy»).
//   Bệnh: dòng lưới chỉ có TÊN («Tầng 1») còn danh sách ô chọn trả «Mã - Tên» («TANG_1 - Tầng 1») ⇒ ô chọn Khu vực · Tầng · Loại phòng vẽ nhãn nháp từ dòng lưới rồi ĐỔI CHỮ khi danh sách về (~390 ms sau khi mở).
//   Cách chữa: KHÔNG đổ dto (thân hộp vô hình giữ chỗ — `patchDtoOnce`) cho tới khi chi tiết VÀ ba danh sách ban đầu cùng về (`detailWithOptions`); ô chọn nhận giá trị khi danh sách đã có ⇒ nhãn lấy từ MỘT nguồn (mục của danh sách).
//   Mục đã lưu mà danh sách không có (khu vực ngừng sử dụng, ngoài trang đầu) ⇒ vẫn nhãn tên từ dòng lưới (`selectedLabel`) và KHÔNG bao giờ đổi vì danh sách không bao giờ có nó.
// HÀM THUẦN (rxjs + `stable-load.util`, không Angular / DOM). Test: scripts/tests/probe-3-hop-edit.test.mjs.

import { Observable, map, take } from 'rxjs';
import { loadAll } from '../../../shared/stable-load.util';
import { positiveIntOrNull } from '../room.util';

/**
 * Khu vực dùng để nạp danh sách Tầng NGAY LÚC MỞ hộp Sửa. Hộp bật `patchDtoOnce` chưa đổ dto vào form khi `ngOnInit` chạy (ô `zoneId` còn trống) ⇒ lấy khu vực của dòng lưới;
 * form đã có giá trị (hộp Thêm điền sẵn, nạp lại) ⇒ giá trị của form thắng.
 *
 * @param formZoneId giá trị ô `zoneId` của form lúc gọi
 * @param dto bản ghi dòng lưới của hộp Sửa (null khi Thêm)
 * @returns Id khu vực dương, hoặc null khi chưa biết
 */
export function zoneIdAtOpen(formZoneId: unknown, dto: { zoneId?: unknown } | null | undefined): number | null {
  return positiveIntOrNull(formZoneId) ?? positiveIntOrNull(dto?.zoneId);
}

/**
 * Chờ cả lượt nạp chi tiết LẪN các danh sách ban đầu của ô chọn rồi mới phát MỘT lần phong bì chi tiết (kết quả đúng như `detail$` — chỉ trễ tới khi mọi danh sách đã về).
 * Mọi nguồn chạy SONG SONG (`loadAll` — không nối đuôi). Danh sách lỗi / rỗng không chặn hộp (ô chọn vẫn gõ để tìm); chi tiết lỗi ⇒ lỗi như cũ (hộp đổ dòng lưới + báo).
 * Danh sách không bao giờ hoàn tất (vd Tầng theo khu vực — `BehaviorSubject`) chỉ lấy lần phát ĐẦU (`take(1)`).
 *
 * @param detail$ lượt nạp chi tiết của hộp (`super.detailApi()`)
 * @param options danh sách ban đầu theo tên (tên chỉ để đặt khoá)
 * @returns Observable phát đúng một phong bì chi tiết
 */
export function detailWithOptions<T>(detail$: Observable<T>, options: Readonly<Record<string, Observable<unknown>>>): Observable<T> {
  const sources: Record<string, Observable<unknown>> = { detail: detail$ };
  const soft: string[] = [];
  for (const [name, source] of Object.entries(options)) {
    const key = `options:${name}`;
    sources[key] = source.pipe(take(1));
    soft.push(key);
  }
  return loadAll(sources, soft).pipe(map((result) => result['detail'] as T));
}
