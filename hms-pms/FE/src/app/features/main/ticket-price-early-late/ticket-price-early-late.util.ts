// ticket-price-early-late.util.ts — HÀM THUẦN của màn «Phụ phí đến sớm và về muộn» (F-04-03): đổi bản máy chủ sang bảng hai phần, trạng thái từng loại phòng, bảng đang xem, bảng mới,
// thân lệnh lưu cả bảng, giữ bản không đổi khi nạp lại, ô chọn nhóm. Không phụ thuộc Angular để bài thử node nạp được (scripts/tests/ticket-price-early-late-util.test.mjs).

import { EAL_TYPE_CHECK_IN, EAL_TYPE_CHECK_OUT } from './ticket-price-early-late.model';
import type {
  SaveTicketPriceEALTableCommand, TicketPriceEALGroupDTO, TicketPriceEALRoomDTO, TicketPriceEALTableDTO, TicketPriceEALTierCommand,
} from './ticket-price-early-late.model';
import { numOrNull } from '../../shared/rate-price.util';
import { editStamp } from '../../shared/catalog-edit-stamp.util';
import { TPEL_DAYS, TPEL_PHASES } from './parts/tpel-board.model';
import type { TpelBoardSave, TpelDay, TpelPhase, TpelRoomStatus, TpelRoomView, TpelTable, TpelTier } from './parts/tpel-board.model';
import { gapUpTo, validHours } from './parts/tpel-tier-range.util';

/** Bảng đang hiện trên màn: hai phần tách sẵn + mốc phiên bản của bản đã lưu. */
export type TpelView = TpelTable & { createdDate?: string | null; updatedDate?: string | null };

/** Loại mốc của máy chủ ứng với mỗi phần của lưới. */
export const PHASE_TYPE: Record<TpelPhase, number> = { early: EAL_TYPE_CHECK_IN, late: EAL_TYPE_CHECK_OUT };

/** Bảy giá của một mốc. */
function pricesOf(source: Partial<Record<TpelDay, unknown>>): Record<TpelDay, number | null> {
  return Object.fromEntries(TPEL_DAYS.map((day) => [day, numOrNull(source[day])])) as Record<TpelDay, number | null>;
}

/** Bảy ô giá còn trống. */
export function emptyPrices(): Record<TpelDay, number | null> {
  return pricesOf({});
}

/** Bản máy chủ ⇒ bảng hai phần của lưới (mốc tách theo loại, giờ tăng dần). */
export function viewOf(dto: TicketPriceEALTableDTO): TpelView {
  const tiers = (phase: TpelPhase): TpelTier[] => dto.items
    .filter((item) => item.type === PHASE_TYPE[phase])
    .sort((a, b) => a.hour - b.hour)
    .map((item) => ({ id: item.id, hour: item.hour, ...pricesOf(item) }));
  return {
    id: dto.id,
    roomTypeId: dto.roomTypeId,
    partnerGroupId: dto.partnerGroupId,
    name: dto.name,
    isActive: dto.isActive,
    createdDate: dto.createdDate,
    updatedDate: dto.updatedDate,
    early: tiers('early'),
    late: tiers('late'),
  };
}

/** Bảng đang xem của một loại phòng: bảng được chọn, không có thì bảng đang áp dụng, không có nữa thì bảng đầu; chưa có bảng ⇒ null. */
export function tableOf<T extends TpelTable>(tables: readonly T[], roomTypeId: number | null, tableId: number | null): T | null {
  const list = tables.filter((t) => t.roomTypeId === roomTypeId);
  return list.find((t) => t.id === tableId) ?? list.find((t) => t.isActive) ?? list[0] ?? null;
}

/**
 * Cột loại phòng: mỗi loại một trạng thái của bảng đang xét (đang áp dụng, không có thì bảng đầu) — chưa có bảng · đang tắt ·
 * áp dụng mà một phần thiếu giá giờ đầu (cách «mốc thấp hơn», R-04-03-31) · đủ. Kèm số mốc mỗi phần.
 */
export function roomViews(rooms: readonly TicketPriceEALRoomDTO[], tables: readonly TpelTable[], mode: number): TpelRoomView[] {
  return rooms.map((room) => {
    const table = tableOf(tables, room.id, null);
    let status: TpelRoomStatus = 'none';
    if (table) {
      const gap = TPEL_PHASES.some((phase) => gapUpTo(validHours(table[phase].map((t) => t.hour)), mode) !== null);
      status = !table.isActive ? 'off' : gap ? 'gap' : 'ok';
    }
    return { id: room.id, name: room.name, stopped: !room.status, status, early: table?.early.length ?? 0, late: table?.late.length ?? 0 };
  });
}

/** Bảng mới chưa lưu của một (loại phòng, nhóm): mỗi phần một mốc 1 giờ để trống giá; bật sẵn khi chưa có bảng nào đang áp dụng. */
export function draftTable(roomTypeId: number, partnerGroupId: number, roomName: string, groupName: string, tables: readonly TpelTable[]): TpelView {
  const siblings = tables.filter((t) => t.roomTypeId === roomTypeId && t.partnerGroupId === partnerGroupId);
  const blank = (): TpelTier => ({ id: 0, hour: 1, ...emptyPrices() });
  return {
    id: 0,
    roomTypeId,
    partnerGroupId,
    name: `${roomName} · ${groupName}${siblings.length ? ` (${siblings.length + 1})` : ''}`,
    isActive: !siblings.some((t) => t.isActive),
    early: [blank()],
    late: [blank()],
  };
}

/**
 * Thân lệnh lưu cả bảng. Bảng mới mà tên còn nguyên tên gợi ý ⇒ gửi TRỐNG để máy chủ tự đặt (và tự thêm «(n)» khi trùng). Sửa ⇒ kèm mốc của bản ĐANG SỬA.
 * Mốc mới gửi `id` null; ô trống giữ null (không thành 0). Phần quyết định loại mốc.
 */
export function savePayload(table: TpelView, value: TpelBoardSave): SaveTicketPriceEALTableCommand {
  const isNew = !table.id;
  return {
    id: isNew ? null : table.id,
    roomTypeId: table.roomTypeId,
    partnerGroupId: table.partnerGroupId,
    name: isNew && value.name === table.name ? '' : value.name,
    isActive: value.isActive,
    items: TPEL_PHASES.flatMap((phase) => value[phase].map((tier): TicketPriceEALTierCommand => ({
      id: tier.id || null, type: PHASE_TYPE[phase], hour: numOrNull(tier.hour), ...pricesOf(tier),
    }))),
    expectedUpdatedDate: isNew ? null : editStamp(table),
  };
}

/** Bảng đã lưu có đúng các mốc vừa gửi không (cùng phần, giờ, bảy giá; không xét Id và thứ tự). */
export function sameTiers(table: TpelTable, items: readonly TicketPriceEALTierCommand[]): boolean {
  const key = (type: number, tier: Partial<Record<TpelDay, number | null>> & { hour: number | null }) => [type, tier.hour, ...TPEL_DAYS.map((day) => tier[day])].join('|');
  const saved = TPEL_PHASES.flatMap((phase) => table[phase].map((tier) => key(PHASE_TYPE[phase], tier)));
  return saved.sort().join(';') === items.map((item) => key(item.type, item)).sort().join(';');
}

/** Danh sách bảng sau khi máy chủ lưu `saved`: thay / thêm theo Id; `saved` đang áp dụng thì bảng đang áp dụng khác của cùng loại phòng tắt (R-04-03-11). Cùng một nhóm đối tác. */
export function withSaved<T extends TpelTable>(tables: readonly T[], saved: T): T[] {
  const others = tables
    .filter((t) => t.id !== saved.id)
    .map((t) => (saved.isActive && t.isActive && t.roomTypeId === saved.roomTypeId ? { ...t, isActive: false } : t));
  return [...others, saved].sort((a, b) => a.id - b.id);
}

/** Bảng KHÁC cùng loại phòng đang áp dụng (một cặp chỉ một bảng áp dụng) — bật `shown` thì bảng này bị tắt. Cùng một nhóm đối tác. */
export function activeRival<T extends Pick<TpelTable, 'id' | 'roomTypeId' | 'isActive'>>(tables: readonly T[], shown: Pick<TpelTable, 'id' | 'roomTypeId'>): T | null {
  return tables.find((t) => t.isActive && t.roomTypeId === shown.roomTypeId && t.id !== shown.id) ?? null;
}

/** Nạp lại: bảng có CÙNG mốc phiên bản giữ nguyên đối tượng cũ (lưới không dựng lại, không mất ô đang gõ); bảng đã đổi lấy bản mới. */
export function keepUnchanged<T extends TpelView>(previous: readonly T[], next: readonly T[]): T[] {
  return next.map((table) => {
    const old = previous.find((p) => p.id === table.id);
    const stamp = editStamp(table);
    return old && stamp !== null && editStamp(old) === stamp ? old : table;
  });
}

/** Lựa chọn của ô «Nhóm đối tác»: thêm hậu tố cho nhóm đã ngừng sử dụng và nhóm chưa có phụ phí đang áp dụng (R-04-03-30). */
export function groupChoices(groups: readonly TicketPriceEALGroupDTO[], suffix: { noPrice: string; stopped: string }): { id: number; name: string }[] {
  return groups.map((group) => ({
    id: group.id,
    name: [group.name, group.status ? '' : suffix.stopped, group.hasActivePrice ? '' : suffix.noPrice].filter(Boolean).join(' '),
  }));
}
