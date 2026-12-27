// balance-tone.util.ts — MỘT quy ước màu cho SỐ DƯ (A-237 mục 6, K4-4; dev duyệt 2026-12-27): còn nợ (> 0) đỏ `error` · khách thừa (< 0) cam `warn` · đã cân (= 0) xanh lá `success`.
// Đơn / Folio CHƯA phát sinh gì (`untouched`) ⇒ chữ mờ. Chỉ dùng cho SỐ DƯ — tổng tiền, tiền dịch vụ, tiền đã thu không tô. Hàm thuần.

export type BalanceTone = 'error' | 'warn' | 'success';

/** Tông của một số dư; không có số ⇒ null. */
export function balanceTone(balance: number): BalanceTone;
/** Nhận cả số dư trống. */
export function balanceTone(balance: number | null | undefined): BalanceTone | null;
/** Xét dấu của số dư để chọn tông. */
export function balanceTone(balance: number | null | undefined): BalanceTone | null {
  if (typeof balance !== 'number' || !Number.isFinite(balance)) return null;
  return balance > 0 ? 'error' : balance < 0 ? 'warn' : 'success';
}

/** Lớp chữ của một số dư: `untouched` (chưa phát sinh gì) và số dư 0 ⇒ chữ mờ; không có số ⇒ ''. */
export function balanceToneClass(balance: number | null | undefined, untouched = false): string {
  const tone = balanceTone(balance);
  if (tone === null) return '';
  return untouched && balance === 0 ? 'g-text--muted' : `g-text--${tone}`;
}

/** Tông ô «số dư các bill» của hộp Check-out / Huỷ phòng: theo dấu của tổng (A-237); tổng 0 mà còn bill chặn (dư nợ bù nhau) ⇒ vẫn đỏ. */
export function billsTone(total: number, blocking: boolean): BalanceTone {
  return blocking && total === 0 ? 'error' : balanceTone(total) ?? 'success';
}

/** Chưa phát sinh gì: MỌI số (phí, thu, số dư) đều 0 hoặc trống. */
export function nothingPosted(...amounts: readonly (number | null | undefined)[]): boolean {
  return amounts.every((x) => !x);
}
