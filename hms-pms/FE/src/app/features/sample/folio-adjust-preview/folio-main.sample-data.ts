// folio-main.sample-data.ts — DỮ LIỆU GIẢ của «Màn Folio của đơn» (M1) và hộp Chi tiết, hình = DTO THẬT của `main/folio/folio.model.ts` (FolioOverviewDTO · FolioCardDTO · FolioTransactionDTO ·
// FolioTransactionDetailDTO) — dev vòng 5: «Folio theo cả đơn kiến trúc gần như hiện tại chạy thật trong module» ⇒ màn mẫu ăn ĐÚNG hình dữ liệu của màn thật; chỉ số liệu là giả.
// Số tiền khớp nhau: số dư thẻ Folio / bill = Σ Total các dòng hiệu lực (không tính dòng đã huỷ); dải 7 ô = Σ các Folio. Máy chủ thật tính (FolioMath) — ở đây chỉ cộng cho nhất quán.
import type {
  FolioCardDTO, FolioOverviewDTO, FolioPageTabDTO, FolioServiceTypeTotalDTO, FolioTransactionDetailDTO, FolioTransactionDTO, FolioTransactionPageDTO,
} from '../../main/folio/folio.model';
import { FOLIO_CANCELLED_PAGE } from '../../main/folio/folio.model';

// ───────────────────────────── Ca (?state=) của «Màn Folio» ─────────────────────────────

/** Mười một ca của M1: mặc định · Sổ quỹ chung · bill rỗng · bill đã huỷ · nạp · lỗi nạp · đang chọn dòng · đã đổi Folio ghi · nhiều Folio (16: cuộn + phân trang + tìm) · tên phòng dài / nhiều phòng · lồng sâu (Folio 3 trang + HỦY, đang ở Trang 2). Folio KHÔNG có điều chỉnh (dev 2026-12-08): ghi sai thì huỷ rồi ghi lại. */
export const MAIN_STATES = ['default', 'main', 'empty', 'cancelled', 'no-post-role', 'types-loading', 'types-error', 'loading', 'error', 'selection', 'switched', 'many', 'long', 'deep', 'auto-move'] as const;
export type MainState = (typeof MAIN_STATES)[number];

/** Đọc `?state=` của khung nhìn «Màn Folio»; lạ ⇒ `default`. */
export function mainStateOf(raw: string | null): MainState {
  return (MAIN_STATES as readonly string[]).includes(raw ?? '') ? (raw as MainState) : 'default';
}

/** Pha nạp của cả màn. */
export type MainPhase = 'ready' | 'loading' | 'error';

/** Cấu hình ban đầu của một ca. */
export interface MainCase {
  phase: MainPhase;
  /** Thẻ Folio đang chọn (0 = Sổ quỹ chung). */
  folioKey: number;
  /** Bill (trang) đang xem. */
  page: number;
  /** Mã giao dịch đã tích sẵn. */
  selected: number[];
  /** Bộ Folio của đơn: 5 (mặc định) · 16 (phân trang) · tên dài. */
  cards: CardSet;
  /** v2.8: người dùng KHÔNG có quyền PostService ⇒ cả dãy nút loại dịch vụ ẨN (mục thiếu quyền ẨN, không khoá). */
  noPostRole?: boolean;
  /** v2.8: loại dịch vụ (nạp riêng bằng `postContext(…, 'service')` — đã có ở màn thật) đang nạp hoặc lỗi nạp; phần còn lại của màn đã sẵn sàng. */
  types?: 'loading' | 'error';
}

/** Bộ Folio của đơn mẫu. */
export type CardSet = 'few' | 'many' | 'long';

export const MAIN_CASES: Record<MainState, MainCase> = {
  default: { phase: 'ready', folioKey: 10, page: 1, selected: [], cards: 'few' },
  main: { phase: 'ready', folioKey: 0, page: 1, selected: [], cards: 'few' },
  empty: { phase: 'ready', folioKey: 12, page: 1, selected: [], cards: 'few' },
  cancelled: { phase: 'ready', folioKey: 10, page: FOLIO_CANCELLED_PAGE, selected: [], cards: 'few' },
  'no-post-role': { phase: 'ready', folioKey: 10, page: 1, selected: [], cards: 'few', noPostRole: true },
  'types-loading': { phase: 'ready', folioKey: 10, page: 1, selected: [], cards: 'few', types: 'loading' },
  'types-error': { phase: 'ready', folioKey: 10, page: 1, selected: [], cards: 'few', types: 'error' },
  loading: { phase: 'loading', folioKey: 10, page: 1, selected: [], cards: 'few' },
  error: { phase: 'error', folioKey: 10, page: 1, selected: [], cards: 'few' },
  selection: { phase: 'ready', folioKey: 10, page: 1, selected: [3101, 3102, 3103], cards: 'few' },
  switched: { phase: 'ready', folioKey: 11, page: 1, selected: [], cards: 'few' },
  many: { phase: 'ready', folioKey: 10, page: 1, selected: [], cards: 'many' },
  long: { phase: 'ready', folioKey: 10, page: 1, selected: [], cards: 'long' },
  deep: { phase: 'ready', folioKey: 10, page: 2, selected: [], cards: 'few' },
  /** Đơn bật tự chuyển ghi sang sổ quỹ chung (AutoMoveToMain). */
  'auto-move': { phase: 'ready', folioKey: 10, page: 1, selected: [], cards: 'few' },
};

/** Giao dịch ghi lại → giao dịch đã huỷ mà nó thay thế (chỉ còn ở dữ liệu cũ). */
export const REPLACES: Record<number, number> = { 3101: 3105 };

// ───────────────────────────── Giao dịch ─────────────────────────────

/** Cấu hình giảm RIÊNG của giao dịch (DiscountRate / DiscountPrice của `FolioTransactionDetailDTO`) và cờ giá-đã-gồm-thuế-phí (IsNET) — `FolioTransactionDTO` thật không mang hai thứ này. */
const OWN: Record<number, { rate?: number; price?: number; net?: boolean }> = {
  3101: { rate: 20 }, 3102: { price: 50_000 }, 3104: { rate: 10, net: true }, 3105: { rate: 20 },
};

function tx(id: number, p: Partial<FolioTransactionDTO> & Pick<FolioTransactionDTO, 'serviceName' | 'total'>): FolioTransactionDTO {
  return {
    id, reservationId: 18, useReservationRoomId: 10, folioReservationRoomId: 10, roomId: 103, roomCode: '103', serviceId: 1, serviceTypeId: 1, serviceTypeName: 'Dịch vụ', bindingCode: null,
    nature: 0, paymentKind: null, isCash: false, sourceShiftClosed: false, isDiscountTrans: false, billType: 0, page: 1, price: 0, quantity: 1, taxRate: 0, serviceRate: 0, totalDiscount: 0,
    totalFirstTax: 0, totalService: 0, totalTax: 0, referentId: null, referentType: null, dateSystem: '2026-12-02', shiftId: 5, paymentRef: null, postMode: 0, hasRealCash: false, note: null,
    createdDate: '2026-12-04T11:13:21', createdUser: 1, createdUserName: 'Thu ngân A', isCancelled: false, canSelect: true, ...p,
  };
}

/** Bill P.103 trang 1 — ba giao dịch đầu cùng số với hộp Điều chỉnh (R = 1.100.000 / 550.000 / 330.000). */
const P103_PAGE1: FolioTransactionDTO[] = [
  tx(3101, { serviceName: 'Ăn sáng buffet', serviceTypeId: 2, serviceTypeName: 'Ăn uống', quantity: 2, price: 625_000, totalDiscount: 250_000, totalFirstTax: 1_000_000, taxRate: 10, totalTax: 100_000, total: 1_100_000, dateSystem: '2026-12-04' }),
  tx(3102, { serviceName: 'Giặt ủi', serviceTypeId: 3, serviceTypeName: 'Tiện ích và vận chuyển', quantity: 5, price: 110_000, totalDiscount: 50_000, totalFirstTax: 500_000, taxRate: 10, totalTax: 50_000, total: 550_000, dateSystem: '2026-12-03', note: 'Giặt gấp trong ngày' }),
  tx(3103, { serviceName: 'Minibar', billType: 1, serviceTypeId: 4, serviceTypeName: 'Minibar và đồ uống', quantity: 1, price: 300_000, totalFirstTax: 300_000, taxRate: 10, totalTax: 30_000, total: 330_000, dateSystem: '2026-12-03' }),
  tx(3104, { serviceName: 'Nước suối (giá đã gồm phí, thuế)', serviceTypeId: 4, serviceTypeName: 'Minibar và đồ uống', quantity: 4, price: 25_000, totalDiscount: 10_000, totalFirstTax: 79_365, taxRate: 8, totalTax: 6_667, serviceRate: 5, totalService: 3_968, total: 90_000, dateSystem: '2026-12-03' }),
  tx(3110, { serviceName: 'Tiền phòng đêm', serviceTypeId: 1, serviceTypeName: 'Tiền phòng', bindingCode: 'ROOM_DAY', quantity: 1, price: 800_000, totalFirstTax: 800_000, taxRate: 10, totalTax: 80_000, total: 880_000, dateSystem: '2026-12-02' }),
  tx(3111, { serviceName: 'Tiền phòng đêm', serviceTypeId: 1, serviceTypeName: 'Tiền phòng', bindingCode: 'ROOM_DAY', quantity: 1, price: 800_000, totalFirstTax: 800_000, taxRate: 10, totalTax: 80_000, total: 880_000, dateSystem: '2026-12-03' }),
  tx(3120, { serviceName: 'Thanh toán tiền mặt', serviceTypeId: 9, serviceTypeName: 'Thanh toán', nature: 1, paymentKind: 0, isCash: true, hasRealCash: true, quantity: 1, price: -2_000_000, totalFirstTax: -2_000_000, total: -2_000_000, dateSystem: '2026-12-04', paymentRef: 'PT-0001' }),
];

const P103_PAGE2: FolioTransactionDTO[] = [
  tx(3130, { serviceName: 'Cà phê sáng', serviceTypeId: 2, serviceTypeName: 'Ăn uống', quantity: 2, price: 45_000, totalFirstTax: 90_000, taxRate: 10, totalTax: 9_000, total: 99_000, page: 2, dateSystem: '2026-12-04' }),
  tx(3131, { serviceName: 'Đưa đón sân bay', serviceTypeId: 3, serviceTypeName: 'Tiện ích và vận chuyển', quantity: 1, price: 50_000, totalFirstTax: 50_000, taxRate: 10, totalTax: 5_000, total: 55_000, page: 2, dateSystem: '2026-12-04' }),
];

const P103_PAGE3: FolioTransactionDTO[] = [
  tx(3160, { serviceName: 'Spa thư giãn', serviceTypeId: 6, serviceTypeName: 'Spa & giải trí', quantity: 1, price: 600_000, totalFirstTax: 600_000, taxRate: 10, totalTax: 60_000, total: 660_000, page: 3, dateSystem: '2026-12-04' }),
  tx(3161, { serviceName: 'Thanh toán thẻ', serviceTypeId: 9, serviceTypeName: 'Thanh toán', nature: 1, paymentKind: 0, quantity: 1, price: -660_000, totalFirstTax: -660_000, total: -660_000, page: 3, paymentRef: 'POS-5521', dateSystem: '2026-12-04' }),
];

/** Giao dịch đã huỷ nằm ở trang 100 (HỦY): khoá hộp chọn. */
const P103_CANCELLED: FolioTransactionDTO[] = [
  tx(3105, { serviceName: 'Ăn sáng buffet', serviceTypeId: 2, serviceTypeName: 'Ăn uống', quantity: 2, price: 625_000, totalDiscount: 250_000, totalFirstTax: 1_000_000, taxRate: 10, totalTax: 100_000, total: 1_100_000, page: FOLIO_CANCELLED_PAGE, isCancelled: true, canSelect: false, dateSystem: '2026-12-02', note: 'Huỷ nhầm phòng' }),
];

const MAIN_PAGE1: FolioTransactionDTO[] = [
  tx(3200, { serviceName: 'Đặt cọc tiền mặt', serviceTypeId: 9, serviceTypeName: 'Thanh toán', nature: 1, paymentKind: 1, isCash: true, hasRealCash: true, quantity: 1, price: -500_000, totalFirstTax: -500_000, total: -500_000,
    folioReservationRoomId: 0, useReservationRoomId: null, roomId: null, roomCode: null, dateSystem: '2026-12-01' }),
];

const P105_PAGE1: FolioTransactionDTO[] = [
  tx(3300, { serviceName: 'Tiền phòng đêm', serviceTypeId: 1, serviceTypeName: 'Tiền phòng', bindingCode: 'ROOM_DAY', quantity: 1, price: 800_000, totalFirstTax: 800_000, taxRate: 10, totalTax: 80_000, total: 880_000, folioReservationRoomId: 11, useReservationRoomId: 11, roomId: 105, roomCode: '105' }),
  tx(3301, { serviceName: 'Tiền phòng đêm', serviceTypeId: 1, serviceTypeName: 'Tiền phòng', bindingCode: 'ROOM_DAY', quantity: 1, price: 800_000, totalFirstTax: 800_000, taxRate: 10, totalTax: 80_000, total: 880_000, folioReservationRoomId: 11, useReservationRoomId: 11, roomId: 105, roomCode: '105', dateSystem: '2026-12-03' }),
  tx(3302, { serviceName: 'Thanh toán chuyển khoản', serviceTypeId: 9, serviceTypeName: 'Thanh toán', nature: 1, paymentKind: 0, quantity: 1, price: -1_760_000, totalFirstTax: -1_760_000, total: -1_760_000, folioReservationRoomId: 11, useReservationRoomId: 11, roomId: 105, roomCode: '105', paymentRef: 'CK-7788', dateSystem: '2026-12-03' }),
];

/** Mọi dòng của một Folio theo trang (khoá ngoài = mã Folio; 0 = Sổ quỹ chung). Folio 10 có đủ Trang 1, 2, 3 và HỦY khi `deep`. */
function rowsOf(folioKey: number, deep: boolean): Record<number, FolioTransactionDTO[]> {
  switch (folioKey) {
    case 0: return { 1: MAIN_PAGE1 };
    case 10: return deep ? { 1: P103_PAGE1, 2: P103_PAGE2, 3: P103_PAGE3, [FOLIO_CANCELLED_PAGE]: P103_CANCELLED } : { 1: P103_PAGE1, 2: P103_PAGE2, [FOLIO_CANCELLED_PAGE]: P103_CANCELLED };
    case 11: return { 1: P105_PAGE1 };
    default: return {};
  }
}

const sum = (rows: readonly FolioTransactionDTO[]): number => rows.filter((r) => !r.isCancelled).reduce((s, r) => s + r.total, 0);

// ───────────────────────────── Tổng quan đơn (FolioOverviewDTO) ─────────────────────────────

interface CardDef { key: number; code: string; room: string | null; status: number | null; closed?: boolean }

const CARDS_FEW: CardDef[] = [
  { key: 0, code: 'MAIN', room: null, status: null },
  { key: 10, code: '10', room: '103', status: 3 },
  { key: 11, code: '11', room: '105', status: 3 },
  { key: 12, code: '12', room: '203', status: 1 },
  { key: 13, code: '13', room: '302', status: 1 },
];

/** Ca «nhiều Folio»: 16 Folio (MAIN + 15 phòng) ⇒ cột tab cuộn + phân trang 10 Folio + tìm / lọc. Số dư các Folio thêm lấy ở `EXTRA_BALANCE` (chưa có dòng giao dịch mẫu). */
const CARDS_MANY: CardDef[] = [
  ...CARDS_FEW,
  { key: 14, code: '14', room: '106', status: 3 }, { key: 15, code: '15', room: '107', status: 3 }, { key: 16, code: '16', room: '108', status: 4 },
  { key: 17, code: '17', room: '201', status: 3 }, { key: 18, code: '18', room: '202', status: 3 }, { key: 19, code: '19', room: '204', status: 1 },
  { key: 20, code: '20', room: '205', status: 3 }, { key: 21, code: '21', room: '301', status: 3 }, { key: 22, code: '22', room: '303', status: 1 },
  { key: 23, code: '23', room: '304', status: 4 }, { key: 24, code: '24', room: '401', status: 3 },
];

/** Ca «tên dài»: mã phòng dài / nhiều phòng nối thông / Folio không phòng / Folio đã đóng sổ. */
const CARDS_LONG: CardDef[] = [
  CARDS_FEW[0], CARDS_FEW[1],
  { key: 11, code: '11', room: 'Suite Hoàng gia 1201 · 1202 · 1203 (nối thông)', status: 3 },
  { key: 12, code: '12', room: 'Phòng họp lớn A–B (tầng 3, thuê theo giờ)', status: 1 },
  { key: 13, code: '13', room: null, status: 1 },
  { key: 14, code: '14', room: 'Villa ven hồ 05 · 06 · 07', status: 4, closed: true },
];

const CARD_SETS: Record<CardSet, CardDef[]> = { few: CARDS_FEW, many: CARDS_MANY, long: CARDS_LONG };

/** Số dư của các Folio chưa có dòng giao dịch mẫu (dương = còn nợ, âm = thừa, 0 = đã cân). */
const EXTRA_BALANCE: Record<number, number> = { 14: 1_250_000, 15: 0, 16: 320_000, 17: -150_000, 18: 0, 19: 0, 20: 4_680_000, 21: 0, 22: 0, 23: 85_000, 24: 0 };
const LONG_BALANCE: Record<number, number> = { 11: 12_300_000, 12: 0, 13: -500_000, 14: 2_750_000 };

/** Dựng FolioOverviewDTO của đơn BK-2026-00018 cho Folio đang chọn `folioKey`: thẻ Folio, các thẻ Trang (bill), dải 7 ô. */
export function overviewOf(folioKey: number, deep: boolean, cards: CardSet = 'few', autoMove = false): FolioOverviewDTO {
  const defs = CARD_SETS[cards];
  const extra = cards === 'long' ? LONG_BALANCE : EXTRA_BALANCE;
  const folios: FolioCardDTO[] = defs.map((c) => ({
    folioKey: c.key, code: c.code, roomCode: c.room, roomStatus: c.status, isClosed: !!c.closed,
    balance: (cards === 'long' ? [0, 10] : [0, 10, 11, 12, 13]).includes(c.key) ? Object.values(rowsOf(c.key, deep)).reduce((s, rs) => s + sum(rs), 0) : (extra[c.key] ?? 0),
  }));
  const pageRows = rowsOf(folioKey, deep);
  const pages: FolioPageTabDTO[] = [1, 2, 3, 4, FOLIO_CANCELLED_PAGE].map((p) => ({ page: p, balance: sum(pageRows[p] ?? []), count: (pageRows[p] ?? []).length, hasInfo: folioKey === 10 && p === 1 }));
  const all = defs.flatMap((c) => Object.values(rowsOf(c.key, deep)).flat());
  const live = all.filter((r) => !r.isCancelled);
  const revenue = live.filter((r) => r.nature === 0);
  const byType = new Map<number, FolioServiceTypeTotalDTO>();
  for (const r of revenue.filter((x) => x.bindingCode !== 'ROOM_DAY')) {
    const cur = byType.get(r.serviceTypeId) ?? { serviceTypeId: r.serviceTypeId, serviceTypeName: r.serviceTypeName, count: 0, total: 0 };
    byType.set(r.serviceTypeId, { ...cur, count: cur.count + 1, total: cur.total + r.total });
  }
  return {
    billsWithInfoCount: 1, reservationId: 18, bookingReference: 'BK-2026-00018', bookingName: 'Đoàn ABC', ordererFullName: 'Lê Minh Quân', autoMoveToMain: autoMove,
    totalBalance: folios.reduce((s, c) => s + c.balance, 0), totalPaid: -live.filter((r) => r.nature === 1).reduce((s, r) => s + r.total, 0),
    totalRoom: revenue.filter((r) => r.bindingCode === 'ROOM_DAY').reduce((s, r) => s + r.total, 0), totalCancelFee: 0, totalCompensation: 0,
    totalService: revenue.filter((r) => r.bindingCode !== 'ROOM_DAY').reduce((s, r) => s + r.total, 0), partnerDebt: 0,
    byServiceType: [...byType.values()], folioTotal: folios.length, folios, countZero: folios.filter((c) => c.balance === 0).length,
    countNegative: folios.filter((c) => c.balance < 0).length, countPositive: folios.filter((c) => c.balance > 0).length, selectedFolioKey: folioKey, pages, maxPage: 4,
    systemDate: '2026-12-04T00:00:00', delayDays: 2,
  };
}

/** Lọc danh sách Folio theo ô tìm · trạng thái phòng · chip số dư (máy chủ giả: ở máy chủ thật việc này do BE làm, FE chỉ gửi tham số). */
export function filterCards(all: readonly FolioCardDTO[], f: { search: string; roomStatus: number; chip: 'all' | 'due' | 'credit' | 'even' }, allValue: number): FolioCardDTO[] {
  const q = f.search.trim().toLowerCase();
  return all.filter((c) => (!q || `${c.roomCode ?? ''} ${c.code} ${c.folioKey === 0 ? 'main sổ quỹ chung' : ''}`.toLowerCase().includes(q))
    && (f.roomStatus === allValue || c.roomStatus === f.roomStatus)
    && (f.chip === 'all' || (f.chip === 'due' ? c.balance > 0 : f.chip === 'credit' ? c.balance < 0 : c.balance === 0)));
}

/** Một trang giao dịch của bill (FolioTransactionPageDTO): 50 dòng mỗi trang ở máy chủ thật; bản mẫu ít dòng nên một trang. */
export function txPageOf(folioKey: number, page: number, deep: boolean): FolioTransactionPageDTO {
  const rows = rowsOf(folioKey, deep)[page] ?? [];
  return { rows, total: rows.length, pageIndex: 1, pageSize: 50, groups: [], discountTotal: 0 };
}

// ───────────────────────────── Hộp Chi tiết ─────────────────────────────

/** Ca của hộp Chi tiết (?view=detail&state=): đọc từ chính các dòng của M1; thêm hai ca nạp. */
export const DETAIL_STATES = ['pct', 'amount', 'net', 'payment', 'cancelled', 'none', 'loading', 'error'] as const;
export type DetailState = (typeof DETAIL_STATES)[number];

export function detailStateOf(raw: string | null): DetailState {
  return (DETAIL_STATES as readonly string[]).includes(raw ?? '') ? (raw as DetailState) : 'pct';
}

/** Giao dịch nào của M1 mỗi ca mở. */
const DETAIL_ROW: Record<DetailState, number> = { pct: 3101, amount: 3102, net: 3104, payment: 3120, cancelled: 3105, none: 3103, loading: 3101, error: 3101 };

export function detailRowOf(state: DetailState): number { return DETAIL_ROW[state]; }

/** FolioTransactionDetailDTO của một giao dịch (hộp Chi tiết thật nhận DTO này từ `service.transaction(id)`): thêm cấu hình giảm riêng và sản phẩm. */
export function detailOf(id: number): FolioTransactionDetailDTO | null {
  const all = [...P103_PAGE1, ...P103_PAGE2, ...P103_PAGE3, ...P103_CANCELLED, ...MAIN_PAGE1, ...P105_PAGE1];
  const row = all.find((r) => r.id === id);
  if (!row) return null;
  const own = OWN[id] ?? {};
  return {
    ...row, items: id === 3103 ? [{ id: 1, productId: 1, productName: 'Bia lon 330ml', warehouseId: 1, quantity: 2, price: 100_000, total: 200_000 }, { id: 2, productId: 2, productName: 'Snack khoai tây', warehouseId: 1, quantity: 1, price: 100_000, total: 100_000 }] : [], relatedIds: [], replacedById: id === 3105 ? 3101 : null, folioName: row.folioReservationRoomId === 0 ? 'MAIN' : `Folio ${row.folioReservationRoomId}`,
    remainingQuantity: null, remainingTotal: null, discountRate: own.rate ?? null, discountPrice: own.price ?? null,
  };
}

/** Giá của dịch vụ có ghi «đã gồm thuế phí» (IsNET) — nhãn chữ của nhóm «Tiền». */
export function isNetOf(id: number): boolean { return !!OWN[id]?.net; }
