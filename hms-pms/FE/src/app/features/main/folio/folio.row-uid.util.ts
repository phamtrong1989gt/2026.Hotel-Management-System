// folio.row-uid.util.ts — khoá ỔN ĐỊNH cho dòng NHẬP TAY chưa có Id (dòng «Thêm dòng» của hộp Ghi theo số phòng, dòng điều chỉnh / bổ sung của Điều chỉnh sau Check-out).
// `g-simple-table` mặc định theo dõi dòng theo SỐ THỨ TỰ: xoá dòng giữa hoặc đổi trang làm ô nhập của dòng này nhận nhầm chữ của dòng khác. Khoá theo dòng (đối tượng) thì ô đi theo dòng (dev 2026-12-24, S4).
// Khoá sinh MỘT lần cho mỗi đối tượng dòng, KHÔNG theo chỉ số, và KHÔNG nằm trong dữ liệu gửi máy chủ (WeakMap bên ngoài dòng). KHÔNG Angular.

const uids = new WeakMap<object, number>();
let sequence = 0;

/** Khoá của một dòng nhập tay: cùng đối tượng ⇒ cùng khoá cho tới khi dòng bị bỏ; dòng mới ⇒ khoá mới. */
export function rowUid(row: object): number {
  let uid = uids.get(row);
  if (uid === undefined) {
    uid = ++sequence;
    uids.set(row, uid);
  }
  return uid;
}

/** Hàm `[trackBy]` của `g-simple-table` cho bảng dòng nhập tay. */
export const trackRowUid = (_index: number, row: object): number => rowUid(row);
