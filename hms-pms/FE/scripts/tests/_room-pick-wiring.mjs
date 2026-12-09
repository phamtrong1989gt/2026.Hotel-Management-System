// =============================================================================
// _room-pick-wiring.mjs — HÀM KIỂM DÙNG CHUNG (không phải tệp test: không khớp *.test.mjs) của hai test node room-note-options.test.mjs · room-connection-pick.test.mjs:
//   nối dây «đổi khách sạn khi hộp chọn đang mở» của hộp chọn phòng thông nhau và hộp Gắn một ghi chú (review lại đợt 2 Lô 5; lessons #25; RoomConnection decisions #14, RoomAdvancedNote decisions #9).
//   Đọc mã nguồn bằng chuỗi (component cần Angular) — hành vi trên trình duyệt CHƯA KIỂM.
// =============================================================================

/**
 * Hàm làm gì: các lỗi nối dây «đổi khách sạn» của MỘT hộp chọn gắn với một phòng (hộp chọn phòng thông nhau · hộp Gắn một ghi chú — review lại đợt 2 Lô 5; lessons #25).
 * Tham số: `ts` / `html` mã đã bỏ chú thích; `loader` tên bộ nạp; `ctrl` tên ô. Trả về: danh sách lỗi (rỗng = đúng).
 */
export function pickWiringProblems(ts, html, { loader, ctrl }) {
  const problems = [];
  const bodyOfTs = (sig) => new RegExp(`${sig}[\\s\\S]*?\\n  \\}`).exec(ts)?.[0] ?? '';
  const hook = bodyOfTs('protected override onContextChanged\\(change: ContextChange\\)');
  if (!/const effect = pickContextEffect\(change, sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\);/.test(hook)) problems.push('onContextChanged không gọi pickContextEffect + sameHotel');
  if (!/if \(effect === 'lock'\) this\.lockForHotelChange\(\);/.test(hook)) problems.push('đổi khách sạn không khoá hộp');
  if (!new RegExp(`else if \\(effect === 'reload' && !this\\.hotelChanged\\) \\{ this\\.${loader}\\.reset\\(\\); this\\.${loader}\\.load\\(\\); \\}`).test(hook)) problems.push('«Tải lại tất cả» không nạp lại');
  if (/setValue\(null\)/.test(hook)) problems.push('onContextChanged còn tự bỏ lựa chọn (làm mới cùng khách sạn phải GIỮ)');
  if (!/private readonly openedDepartment = this\.roleContext\.currentDepartment;/.test(ts)) problems.push('thiếu openedDepartment lúc mở');
  if (!/import \{ sameHotel \} from '\.\.\/\.\.\/\.\.\/shared\/catalog-edit-stamp\.util';/.test(ts)) problems.push('không dùng sameHotel của catalog-edit-stamp.util');
  const lock = bodyOfTs('private lockForHotelChange\\(\\): void');
  if (!/if \(this\.hotelChanged\) return;\s*this\.hotelChanged = true;/.test(lock)) problems.push('lockForHotelChange không bật hotelChanged MỘT lần');
  if (!new RegExp(`this\\.form\\.get\\('${ctrl}'\\)\\?\\.setValue\\(null\\);\\s*this\\.${loader}\\.reset\\(\\);`).test(lock)) problems.push('khoá không bỏ lựa chọn + danh sách của khách sạn cũ');
  if (!/this\.gSnack\.warn\(\{ title: this\.translate\.instant\('room\.blocks\.hotelChanged'\) \}\);/.test(lock)) problems.push('khoá không báo room.blocks.hotelChanged');
  const save = /override saveApi = \(_isEdit: boolean\): any => \{[\s\S]*?\n  \};/.exec(ts)?.[0] ?? '';
  if (!/^\s*override saveApi = \(_isEdit: boolean\): any => \{\s*if \(this\.hotelChanged \|\| !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) return this\.errorResult\(this\.translate\.instant\('room\.blocks\.hotelChanged'\)\);/.test(save)) problems.push('Lưu không chặn khi khách sạn đổi (dòng ĐẦU saveApi)');
  if (!/<ct-select-for-api[^>]*\[disabled\]="hotelChanged"/.test(html)) problems.push('ô chọn không khoá');
  if (!/<g-dialog-footer[^>]*\[readonly\]="hotelChanged"/.test(html)) problems.push('footer không readonly khi đổi khách sạn');
  if (!/@if \(hotelChanged\) \{\s*<p[^>]*>\{\{ 'room\.blocks\.hotelChanged' \| translate \}\}<\/p>/.test(html)) problems.push('không hiện câu room.blocks.hotelChanged');
  return problems;
}
