// reservation.transactions.util.ts — tab «Giao dịch» của hộp chi tiết đơn (CHỈ XEM — dev CHỐT 2026-12-11): toàn bộ giao dịch của đơn trong MỘT bảng nhóm Folio → Trang,
// lọc loại · Folio · phòng được ĐÍNH khoản tiền. Hàm thuần: gom nhóm, cộng tiền, dựng dòng. Cùng dấu với sổ: dịch vụ DƯƠNG, thanh toán ÂM; số dư = Σ Total các dòng còn hiệu lực.
import type { ReservationFolioDTO, ReservationTransactionDTO } from './reservation.detail.model';

/** «Tất cả» của hai ô lọc (0 đã dùng cho sổ quỹ chung / chưa gắn phòng). */
export const TX_ALL = -1;
/** Nhiều giao dịch hơn mức này (đơn đoàn) ⇒ bảng mở ở dạng thu gọn. */
export const TX_OPEN_ALL_LIMIT = 40;
/** Bản chất giao dịch (`Nature`): 0 dịch vụ · 1 thanh toán. */
export const TX_NATURE = { service: 0, payment: 1 } as const;
/** Trang chứa giao dịch đã huỷ. */
export const TX_CANCELLED_PAGE = 100;

/** Bộ lọc của tab: Folio (khoá thẻ) · phòng đính (0 = chưa gắn phòng, n = phòng-đơn) · bản chất (null = mọi loại). */
export interface TxFilter { folio: number; room: number; nature: number | null; showCancelled: boolean }

/** Tiền dịch vụ · tiền thanh toán (số dương) · số dư (còn thiếu dương, thừa âm). */
export interface TxTotals { service: number; paid: number; balance: number }

/** Một dòng của bảng: dòng Folio, dòng Trang hoặc một giao dịch. */
export interface TxViewRow {
  id: string;
  type: 'folio' | 'page' | 'tx';
  folio: number;
  page?: number;
  open?: boolean;
  /** Folio chưa có giao dịch nào. */
  empty?: boolean;
  /** Không có dòng nào để mở theo bộ lọc hiện tại ⇒ khoá nút mở. */
  bare?: boolean;
  /** Số của CẢ Folio / trang (không đổi theo bộ lọc loại); trang «Đã huỷ» không có số. */
  totals?: TxTotals;
  tx?: ReservationTransactionDTO;
}

/**
 * Số liệu hàng tổng (dev 2026-12-25 — cùng kiểu Màn Folio): KHÔNG cộng lẫn dịch vụ với thanh toán. `kind` = loại đang được cộng: «payment» khi đang lọc riêng thanh toán, còn lại «service»;
 * `count` · `discount` · `total` là của các dòng còn hiệu lực thuộc loại đó; `cancelled` = dòng đã huỷ CÙNG LOẠI đang hiện (nhãn «Tiền DV (n dòng) · k đã huỷ» chỉ nói về một loại);
 * `shown` = mọi dòng đang hiện, mọi loại, kể cả đã huỷ (còn dòng thì có hàng tổng); `room` có khi đang lọc theo phòng (mọi loại): ba số CỦA PHÒNG — dịch vụ của phòng đã được thanh toán theo phòng chưa.
 */
export interface TxSummary { kind: 'service' | 'payment'; count: number; cancelled: number; shown: number; discount: number; total: number; room: TxTotals | null }

/** Cộng tiền một nhóm giao dịch (dòng đã huỷ không tính). Tham số: các dòng. Trả về: tiền DV, tiền thanh toán, số dư. */
export function txTotals(lines: readonly ReservationTransactionDTO[]): TxTotals {
  let service = 0;
  let paid = 0;
  for (const x of lines) {
    if (x.isCancelled) continue;
    if (x.nature === TX_NATURE.payment) paid -= x.total; else service += x.total;
  }
  return { service, paid, balance: service - paid };
}

/** Giao dịch có đính phòng đang lọc không. Tham số: giao dịch, phòng lọc. Trả về: true khi khớp. */
export function txInRoom(x: ReservationTransactionDTO, room: number): boolean {
  return room === TX_ALL || (x.useReservationRoomId ?? 0) === room;
}

/** Danh sách Folio để vẽ: theo máy chủ, thêm Folio có giao dịch mà không nằm trong danh sách (không để mất dòng tiền). */
export function txFolios(folios: readonly ReservationFolioDTO[], items: readonly ReservationTransactionDTO[]): ReservationFolioDTO[] {
  const known = new Set(folios.map((f) => f.key));
  const extra = [...new Set(items.map((x) => x.folioKey))].filter((key) => !known.has(key)).sort((a, b) => a - b);
  return [...folios, ...extra.map((key): ReservationFolioDTO => ({ key }))];
}

/** Dòng nằm trong Folio đang lọc. */
function inFolio(x: ReservationTransactionDTO, folio: number): boolean { return folio === TX_ALL || x.folioKey === folio; }

/** Dòng được vẽ theo cả bộ lọc (Folio xét riêng). */
function visible(x: ReservationTransactionDTO, filter: TxFilter): boolean {
  return (filter.showCancelled || !x.isCancelled) && (filter.nature === null || x.nature === filter.nature) && txInRoom(x, filter.room);
}

/** Số trên chip loại: giao dịch còn hiệu lực trong phạm vi Folio + phòng (không theo chip đang bấm). */
export function txChipCounts(items: readonly ReservationTransactionDTO[], filter: TxFilter): { all: number; service: number; payment: number } {
  const live = items.filter((x) => !x.isCancelled && inFolio(x, filter.folio) && txInRoom(x, filter.room));
  const payment = live.filter((x) => x.nature === TX_NATURE.payment).length;
  return { all: live.length, service: live.length - payment, payment };
}

/** Folio mở sẵn: đang lọc Folio / phòng hoặc ít giao dịch ⇒ mở hết; đơn nhiều giao dịch ⇒ thu gọn. */
export function txOpenKeys(folios: readonly ReservationFolioDTO[], items: readonly ReservationTransactionDTO[], filter: TxFilter): Set<number> {
  const open = filter.folio !== TX_ALL || filter.room !== TX_ALL || items.length <= TX_OPEN_ALL_LIMIT;
  return new Set(open ? folios.map((f) => f.key) : []);
}

/** Dựng dòng bảng: dòng Folio → (khi mở) dòng Trang nếu Folio có từ 2 trang → giao dịch. Đang lọc phòng ⇒ ẩn Folio không có dòng khớp. */
export function txRows(folios: readonly ReservationFolioDTO[], items: readonly ReservationTransactionDTO[], filter: TxFilter, openKeys: ReadonlySet<number>): TxViewRow[] {
  const rows: TxViewRow[] = [];
  for (const folio of folios) {
    if (filter.folio !== TX_ALL && folio.key !== filter.folio) continue;
    const own = items.filter((x) => x.folioKey === folio.key);
    const lines = own.filter((x) => visible(x, filter));
    if (filter.room !== TX_ALL && !lines.length) continue;
    const open = openKeys.has(folio.key) && lines.length > 0;
    rows.push({ id: `f${folio.key}`, type: 'folio', folio: folio.key, open, empty: !own.length, bare: !lines.length, totals: txTotals(own) });
    if (!open) continue;
    // Số trang tính trên những dòng bộ lọc «đã huỷ» cho thấy — Folio chỉ có trang 1 + dòng huỷ đang ẩn thì không vẽ dòng «Trang 1».
    const pages = [...new Set(own.filter((x) => filter.showCancelled || !x.isCancelled).map((x) => x.page))].sort((a, b) => a - b);
    for (const page of pages) {
      const shown = lines.filter((x) => x.page === page);
      if (!shown.length) continue;
      if (pages.length > 1) {
        rows.push({ id: `f${folio.key}p${page}`, type: 'page', folio: folio.key, page, totals: page === TX_CANCELLED_PAGE ? undefined : txTotals(own.filter((x) => x.page === page)) });
      }
      rows.push(...shown.map((x): TxViewRow => ({ id: `t${x.id}`, type: 'tx', folio: folio.key, tx: x })));
    }
  }
  return rows;
}

/** Số liệu hàng tổng của những dòng khớp bộ lọc (kể cả dòng trong Folio đang thu gọn). */
export function txSummary(items: readonly ReservationTransactionDTO[], filter: TxFilter): TxSummary {
  const shown = items.filter((x) => inFolio(x, filter.folio) && visible(x, filter));
  const live = shown.filter((x) => !x.isCancelled);
  const room = filter.room !== TX_ALL && filter.nature === null
    ? txTotals(items.filter((x) => inFolio(x, filter.folio) && txInRoom(x, filter.room)))
    : null;
  const kind = filter.nature === TX_NATURE.payment ? 'payment' : 'service';
  const ofKind = (x: ReservationTransactionDTO): boolean => (x.nature === TX_NATURE.payment) === (kind === 'payment');
  const summed = live.filter(ofKind);
  return {
    kind, count: summed.length, cancelled: shown.filter((x) => x.isCancelled && ofKind(x)).length, shown: shown.length, room,
    discount: summed.reduce((s, x) => s + x.discount, 0), total: summed.reduce((s, x) => s + x.total, 0),
  };
}
