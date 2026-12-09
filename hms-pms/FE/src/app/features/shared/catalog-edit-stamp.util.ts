// catalog-edit-stamp.util.ts — HÀM THUẦN dùng chung (không Angular / DOM; test node `scripts/tests/catalog-edit-stamp.test.mjs`) cho hộp Sửa của danh mục THEO KHÁCH SẠN có bật / tắt (đợt A-140):
//   • C2 khoá lạc quan: lệnh Sửa gửi `expectedUpdatedDate` = mốc của bản ghi lúc mở hộp (`updatedDate`, chưa sửa lần nào thì `createdDate`) NGUYÊN CHUỖI máy chủ trả; máy chủ so theo tick,
//     lệch ⇒ ERR-STATE (phong bì `status: false` + `field: 'ExpectedUpdatedDate'`, BE `CatalogEditStamp`) ⇒ hộp nạp lại bản mới nhất. «Lưu» giữ hộp: `dialog-save-flow` thay `data.dto` bằng phản hồi
//     CÓ `id` (Edit trả bản ghi) ⇒ lần lưu sau đọc mốc MỚI từ `data.dto` — nên mốc phải đọc ở LÚC GỬI, không chụp lúc mở.
//   • C7 đổi khách sạn khi hộp đang mở (lessons #25): đơn vị của vai trò khác lúc mở ⇒ khách sạn khác ⇒ không gửi lệnh ghi / xoá nào nữa.
// Dùng bởi: guest-class, measure-unit, booking-status (nhóm 1); module danh mục khác của A-140 dùng lại, KHÔNG chép.

/** Khoá trường máy chủ gắn vào phong bì ERR-STATE của lệnh Sửa danh mục (BE `CatalogEditStamp.Field`). */
export const STALE_FIELD = 'ExpectedUpdatedDate';

/** Phần đọc của bản ghi cần cho mốc: hai cột kiểm toán ở dạng máy chủ trả (chuỗi ISO lúc chạy thật, dù model khai `Date`). */
export interface StampSource {
  createdDate?: unknown;
  updatedDate?: unknown;
}

/** Chuỗi khác rỗng ⇒ giữ NGUYÊN VĂN (không đổi qua `Date` — mất tick / lệch múi giờ thì máy chủ báo ERR-STATE oan); còn lại ⇒ null. */
function raw(value: unknown): string | null {
  return typeof value === 'string' && value.trim() !== '' ? value : null;
}

/**
 * Hàm làm gì: mốc khoá lạc quan của bản ghi đang sửa — `updatedDate` nếu có, CHỈ khi `updatedDate` null / vắng (chưa sửa lần nào) thì `createdDate`, NGUYÊN chuỗi máy chủ trả.
 * Trả về: chuỗi mốc; không có ⇒ null (máy chủ từ chối «Thiếu mốc…», không ghi). Không tác dụng phụ.
 */
export function editStamp(dto: StampSource | null | undefined): string | null {
  // CHỈ rơi về createdDate khi bản ghi CHƯA sửa lần nào (updatedDate null / vắng). updatedDate có mà sai dạng (rỗng, không phải chuỗi) ⇒ null — máy chủ từ chối «thiếu mốc»,
  // KHÔNG gửi createdDate thay (sẽ lệch mốc thật ⇒ ERR-STATE oan, hoặc tệ hơn khớp nhầm nếu hai cột trùng giá trị).
  const updated = dto?.updatedDate;
  return updated === null || updated === undefined ? raw(dto?.createdDate) : raw(updated);
}

/** Hàm làm gì: payload lệnh Sửa = giá trị form + `expectedUpdatedDate` đọc từ bản ghi HIỆN TẠI của hộp (`data.dto`). Không đổi `value`. */
export function withEditStamp<T extends object>(value: T, dto: StampSource | null | undefined): T & { expectedUpdatedDate: string | null } {
  return { ...value, expectedUpdatedDate: editStamp(dto) };
}

/** Hàm làm gì: phản hồi lệnh Sửa / Xoá có phải ERR-STATE «đã được người khác thay đổi» không (so khoá trường không phân biệt hoa thường). Không tác dụng phụ. */
export function isStaleReply(m: { ok: boolean; field?: string | null } | null | undefined): boolean {
  return !!m && !m.ok && (m.field ?? '').toLowerCase() === STALE_FIELD.toLowerCase();
}

/**
 * Hàm làm gì: hộp mở ở đơn vị `openedDepartment` còn được GỬI lệnh ghi / xoá không khi đơn vị hiện tại là `currentDepartment` — khác ⇒ khách sạn đã đổi ⇒ false (lessons #25).
 * Không tác dụng phụ.
 */
export function sameHotel(openedDepartment: number | null | undefined, currentDepartment: number | null | undefined): boolean {
  return (openedDepartment ?? 0) === (currentDepartment ?? 0);
}
