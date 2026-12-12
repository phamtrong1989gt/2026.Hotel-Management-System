// folio-box.sample-data.ts — DỮ LIỆU GIẢ của đợt 1 «HỘP GHI» (Đền bù · Giảm giá · Thu thay khách bỏ đi · dịch vụ ghi ở chỗ khác). CHỈ FE, không API.
// Cùng đơn BK-2026-00018 của Màn Folio mẫu: P.103 trang 1 còn nợ 1.830.000, trang 2 còn nợ 154.000, P.105 đã cân, Sổ quỹ chung thừa 500.000.
import type { FolioDebtBill, FolioElsewhereService, FolioWriteCtx } from './parts/folio-write.model';

export const BOOKING_REF = 'BK-2026-00018';

export const BOX_ROOM_CTX: FolioWriteCtx = { folioLabel: 'P.103 · Folio 10', isMain: false, page: 1, roomName: 'P.103', roomId: 10, roomMode: 'fixed' };
const ROOM_PAGE2: FolioWriteCtx = { ...BOX_ROOM_CTX, page: 2 };
const SETTLED_CTX: FolioWriteCtx = { folioLabel: 'P.105 · Folio 11', isMain: false, page: 1, roomName: 'P.105', roomId: 11, roomMode: 'fixed' };
const MAIN_CTX: FolioWriteCtx = { folioLabel: 'Sổ quỹ chung', isMain: true, page: 1, roomName: null, roomId: null, roomMode: 'pick' };

export const BOX_ROOMS = [{ id: 10, name: 'P.103' }, { id: 11, name: 'P.105' }, { id: 12, name: 'P.203' }, { id: 13, name: 'P.302' }];

export const DEBT_BILLS: FolioDebtBill[] = [
  { folioKey: 10, page: 1, balance: 1_830_000, ctx: BOX_ROOM_CTX },
  { folioKey: 10, page: 2, balance: 154_000, ctx: ROOM_PAGE2 },
];

/** Ca chung của hộp Đền bù / Giảm giá / Thu thay: chỗ đang đứng (ctx + số dư), các bill còn nợ, giá trị người ghi đã gõ (ca «đã nhập»). */
export interface BoxCase {
  phase: 'ready' | 'error';
  ctx: FolioWriteCtx;
  balance: number;
  bills: FolioDebtBill[];
  typed?: Record<string, unknown>;
  /** Hộp bị chặn từ trước (khoá i18n câu chặn). */
  blockedKey?: string;
}

const HERE: BoxCase = { phase: 'ready', ctx: BOX_ROOM_CTX, balance: 1_830_000, bills: DEBT_BILLS };
const AWAY: BoxCase = { phase: 'ready', ctx: MAIN_CTX, balance: -500_000, bills: DEBT_BILLS };
const SETTLED: BoxCase = { phase: 'ready', ctx: SETTLED_CTX, balance: 0, bills: [] };

export const COMP_STATES = ['default', 'typed', 'auto-bill', 'blocked', 'error'] as const;
export type CompState = (typeof COMP_STATES)[number];
export const COMP_CASES: Record<CompState, BoxCase> = {
  default: HERE,
  typed: { ...HERE, typed: { amount: 300_000, reason: 'Điều hoà hỏng một đêm, giảm bù cho khách' } },
  'auto-bill': AWAY,
  blocked: SETTLED,
  error: { ...HERE, phase: 'error' },
};

export const ONBEHALF_STATES = ['default', 'typed', 'auto-bill', 'blocked'] as const;
export type OnBehalfState = (typeof ONBEHALF_STATES)[number];
export const ONBEHALF_CASES: Record<OnBehalfState, BoxCase> = {
  default: HERE,
  typed: { ...HERE, typed: { serviceId: 1, amount: 1_830_000, reason: 'Khách rời đi lúc 6 giờ, không liên lạc được' } },
  'auto-bill': AWAY,
  blocked: SETTLED,
};

export const DISCOUNT_STATES = ['default', 'typed', 'many-services', 'blocked'] as const;
export type DiscountState = (typeof DISCOUNT_STATES)[number];

/** Dịch vụ giảm giá (`isNET` ⇒ cho giảm theo phần trăm). Khách sạn mẫu chỉ có MỘT ⇒ chọn sẵn; ca `many-services` có thêm dịch vụ giá chưa gồm thuế phí (công tắc khoá). */
export interface DiscountService { id: number; name: string; isNET: boolean }
export const DISCOUNT_SERVICES: DiscountService[] = [{ id: 40, name: 'Giảm giá toàn đơn', isNET: true }];
export const DISCOUNT_SERVICES_MANY: DiscountService[] = [...DISCOUNT_SERVICES, { id: 41, name: 'Giảm giá phòng', isNET: false }];

export interface DiscountCase extends BoxCase { services: DiscountService[] }
export const DISCOUNT_CASES: Record<DiscountState, DiscountCase> = {
  default: { ...HERE, services: DISCOUNT_SERVICES },
  typed: { ...HERE, services: DISCOUNT_SERVICES, typed: { amount: 200_000, reason: 'Khách quen, quản lý duyệt giảm' } },
  'many-services': { ...HERE, services: DISCOUNT_SERVICES_MANY },
  blocked: { ...HERE, services: DISCOUNT_SERVICES, blockedKey: 'folio.blocked' },
};

/** Dịch vụ của loại «Phụ phí và đền bù» KHÔNG ghi tay được (tên theo bộ dịch vụ chuẩn): chỉ chỗ ghi. Hai mã loại = hai bộ nút của thanh dev. */
export const ELSEWHERE: FolioElsewhereService[] = [14, 8].flatMap((serviceTypeId): FolioElsewhereService[] => [
  { serviceTypeId, name: 'Đền bù cho khách', route: 'compensation' },
  { serviceTypeId, name: 'Phụ phí nhận phòng sớm', route: 'roomCharge' },
  { serviceTypeId, name: 'Phụ phí trả phòng muộn', route: 'roomCharge' },
  { serviceTypeId, name: 'Phí huỷ phòng', route: 'cancelFee' },
]);

/** Chỗ ghi của Đền bù / Thu thay: đang đứng ở bill không nợ mà bill khác có ⇒ tự chọn bill còn nợ đầu tiên (kèm danh sách để «Đổi»); không bill nào nợ ⇒ chặn. */
export function debtTarget(c: Pick<BoxCase, 'ctx' | 'balance' | 'bills'>): { ctx: FolioWriteCtx; balance: number; autoBills: FolioDebtBill[] | null; noDebt: boolean } {
  if (c.balance > 0) return { ctx: c.ctx, balance: c.balance, autoBills: null, noDebt: false };
  const first = c.bills[0];
  return first ? { ctx: first.ctx, balance: first.balance, autoBills: c.bills, noDebt: false } : { ctx: c.ctx, balance: c.balance, autoBills: null, noDebt: true };
}

/** Đền bù / giảm giá ghi ÂM: đổi dấu mọi phần tiền của dòng «máy chủ giả». */
export function negative<T extends { totalFirstTax: number; totalService: number; totalTax: number; total: number; totalDiscount: number }>(row: T): T {
  return { ...row, totalFirstTax: -row.totalFirstTax, totalService: -row.totalService, totalTax: -row.totalTax, total: -row.total };
}
