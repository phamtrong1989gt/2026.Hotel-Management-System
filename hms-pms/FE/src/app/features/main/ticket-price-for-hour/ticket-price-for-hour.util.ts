// ticket-price-for-hour.util.ts — HÀM THUẦN của màn «Giá theo giờ» (F-04-02): trạng thái giá từng loại phòng, bảng đang xem, bảng mới, thân lệnh lưu cả bảng, giữ bản không đổi khi nạp lại,
// giá bất thường và tham số giá giờ. Không phụ thuộc Angular để bài thử node nạp được (scripts/tests/ticket-price-for-hour-*.test.mjs).

import type {
  SaveTicketPriceForHourTableCommand, TicketPriceForHourTierCommand, TicketPriceForHourGroupDTO, TicketPriceForHourRoomDTO, TicketPriceHourSettingDTO, TicketPriceHourSettingWarningsDTO,
} from './ticket-price-for-hour.model';
import { numOrNull, ratePriceValidator } from '../../shared/rate-price.util';
import { editStamp } from '../../shared/catalog-edit-stamp.util';
import { HOUR_BOARD_DAYS } from './parts/tpfh-board.model';
import type { HourBoardDay, TpfhBoardSave, TpfhRoomStatus, TpfhRoomView, TpfhTable, TpfhTierDraft } from './parts/tpfh-board.model';
import { gapUpTo, validHours } from './parts/tpfh-tier-range.util';

// Phần chung với phụ phí đến sớm / về muộn nằm ở features/shared/rate-price.util; tệp này xuất lại để màn chỉ nhập một nơi.
export { findAbnormalPrices, isZeroPrice, numOrNull } from '../../shared/rate-price.util';

/** Validator một ô giá (R-04-02-17): số lẻ, âm, quá trần bị TỪ CHỐI kèm câu của màn. */
export const priceValidator = ratePriceValidator('ticket-price-for-hour.priceInvalid');

/** Bảy ô giá còn trống. */
export function emptyPrices(): Record<HourBoardDay, number | null> {
  return Object.fromEntries(HOUR_BOARD_DAYS.map((day) => [day, null])) as Record<HourBoardDay, number | null>;
}

/** Bảng đang xem của một loại phòng: bảng được chọn, không có thì bảng đang áp dụng, không có nữa thì bảng đầu; chưa có bảng ⇒ null. */
export function tableOf<T extends TpfhTable>(tables: readonly T[], roomTypeId: number | null, tableId: number | null): T | null {
  const list = tables.filter((t) => t.roomTypeId === roomTypeId);
  return list.find((t) => t.id === tableId) ?? list.find((t) => t.isActive) ?? list[0] ?? null;
}

/**
 * Cột loại phòng: mỗi loại một trạng thái theo bảng ĐANG ÁP DỤNG của nhóm đang xem — chưa có bảng · có bảng nhưng tắt · áp dụng mà chưa có mốc ·
 * áp dụng mà thiếu giá giờ đầu (cách «mốc thấp hơn», R-04-02-28) · đủ. Tham số: loại phòng, mọi bảng của nhóm, cách chọn mốc.
 */
export function roomViews(rooms: readonly TicketPriceForHourRoomDTO[], tables: readonly TpfhTable[], mode: number): TpfhRoomView[] {
  return rooms.map((room) => {
    const active = tables.find((t) => t.roomTypeId === room.id && t.isActive);
    const shown = tableOf(tables, room.id, null);
    let status: TpfhRoomStatus = 'none';
    if (active) {
      status = !active.items.length ? 'noTier' : gapUpTo(validHours(active.items.map((item) => item.hour)), mode) !== null ? 'gap' : 'ok';
    } else if (shown) {
      status = 'off';
    }
    return { id: room.id, name: room.name, stopped: !room.status, status, tiers: shown?.items.length ?? 0 };
  });
}

/** Bảng mới chưa lưu của một (loại phòng, nhóm): hai mốc 1 và 2 giờ để trống giá; bật sẵn khi chưa có bảng nào đang áp dụng (dev duyệt 2026-12-13). */
export function draftTable(roomTypeId: number, partnerGroupId: number, roomName: string, groupName: string, tables: readonly TpfhTable[]): TpfhTable {
  const siblings = tables.filter((t) => t.roomTypeId === roomTypeId && t.partnerGroupId === partnerGroupId);
  const blank = (hour: number): TpfhTierDraft => ({ id: 0, hour, ...emptyPrices() });
  return {
    id: 0,
    roomTypeId,
    partnerGroupId,
    name: `${roomName} · ${groupName}${siblings.length ? ` (${siblings.length + 1})` : ''}`,
    isActive: !siblings.some((t) => t.isActive),
    items: [blank(1), blank(2)],
  };
}

/**
 * Thân lệnh lưu cả bảng. Bảng mới mà tên còn nguyên tên gợi ý ⇒ gửi TRỐNG để máy chủ tự đặt (và tự thêm «(n)» khi trùng). Sửa ⇒ kèm mốc của bản ĐANG SỬA.
 * Mốc mới gửi `id` null; ô trống giữ null (không thành 0).
 */
export function savePayload(table: TpfhTable, value: TpfhBoardSave): SaveTicketPriceForHourTableCommand {
  const isNew = !table.id;
  return {
    id: isNew ? null : table.id,
    roomTypeId: table.roomTypeId,
    partnerGroupId: table.partnerGroupId,
    name: isNew && value.name === table.name ? '' : value.name,
    isActive: value.isActive,
    items: value.items.map((item): TicketPriceForHourTierCommand => ({
      id: item.id || null,
      hour: numOrNull(item.hour),
      ...(Object.fromEntries(HOUR_BOARD_DAYS.map((day) => [day, numOrNull(item[day])])) as Record<HourBoardDay, number | null>),
    })),
    expectedUpdatedDate: isNew ? null : editStamp(table),
  };
}

/** Hai danh sách mốc cùng giờ và cùng bảy giá (không xét Id và thứ tự). */
export function sameTiers(a: readonly Pick<TpfhTierDraft, 'hour' | HourBoardDay>[], b: readonly Pick<TpfhTierDraft, 'hour' | HourBoardDay>[]): boolean {
  const key = (list: typeof a) => list.map((t) => [t.hour, ...HOUR_BOARD_DAYS.map((day) => t[day])].join('|')).sort().join(';');
  return key(a) === key(b);
}

/** Danh sách bảng sau khi máy chủ lưu `saved`: thay / thêm theo Id; `saved` đang áp dụng thì bảng đang áp dụng khác của cùng loại phòng tắt (R-04-02-11). Cùng một nhóm đối tác. */
export function withSaved<T extends TpfhTable>(tables: readonly T[], saved: T): T[] {
  const others = tables
    .filter((t) => t.id !== saved.id)
    .map((t) => (saved.isActive && t.isActive && t.roomTypeId === saved.roomTypeId ? { ...t, isActive: false } : t));
  return [...others, saved].sort((a, b) => a.id - b.id);
}

/** Bảng KHÁC cùng loại phòng đang áp dụng (một cặp chỉ một bảng áp dụng) — bật `shown` thì bảng này bị tắt. Cùng một nhóm đối tác. */
export function activeRival<T extends Pick<TpfhTable, 'id' | 'roomTypeId' | 'isActive'>>(tables: readonly T[], shown: Pick<TpfhTable, 'id' | 'roomTypeId'>): T | null {
  return tables.find((t) => t.isActive && t.roomTypeId === shown.roomTypeId && t.id !== shown.id) ?? null;
}

/** Nạp lại: bảng có CÙNG mốc phiên bản giữ nguyên đối tượng cũ (lưới không dựng lại, không mất ô đang gõ); bảng đã đổi lấy bản mới. */
export function keepUnchanged<T extends TpfhTable>(previous: readonly T[], next: readonly T[]): T[] {
  return next.map((table) => {
    const old = previous.find((p) => p.id === table.id);
    const stamp = editStamp(table);
    return old && stamp !== null && editStamp(old) === stamp ? old : table;
  });
}

/** Lựa chọn của ô «Nhóm đối tác»: thêm hậu tố cho nhóm đã ngừng sử dụng và nhóm chưa có giá giờ đang áp dụng (R-04-02-29). */
export function groupChoices(groups: readonly TicketPriceForHourGroupDTO[], suffix: { noPrice: string; stopped: string }): { id: number; name: string }[] {
  return groups.map((group) => ({
    id: group.id,
    name: [group.name, group.status ? '' : suffix.stopped, group.hasActivePrice ? '' : suffix.noPrice].filter(Boolean).join(' '),
  }));
}

// ─── Tham số giá giờ (R-04-02-30…33) ─────────────────────────────────────────

/** Hai tham số ở dạng đã chuẩn hoá. */
export interface HourSettingValue {
  hourTierMode: number | null;
  hourToDayAfterHours: number | null;
}

/**
 * Thân lệnh lưu tham số: LUÔN mang đủ HAI khoá (số giờ trống gửi `null` = không chuyển giá ngày — bỏ khoá thì máy chủ hiểu là xoá giá trị mà người dùng không thấy). Ô số giờ là ô chữ: toàn khoảng trắng là trống;
 * chữ không đọc được cũng ra `null` ở đây nên PHẢI bị validator của ô chặn trước khi gọi (form không hợp lệ thì không gửi).
 */
export function buildSettingPayload(value: { hourTierMode?: unknown; hourToDayAfterHours?: unknown } | null | undefined): HourSettingValue {
  const hours = value?.hourToDayAfterHours;
  return { hourTierMode: numOrNull(value?.hourTierMode), hourToDayAfterHours: numOrNull(typeof hours === 'string' ? hours.trim() : hours) };
}

/** Thân lệnh lưu tham số gửi thật: hai tham số + khách sạn của hộp LÚC MỞ + mốc của dòng tham số (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03). */
export interface HourSettingSaveBody extends HourSettingValue {
  hotelId: number | null;
  expectedUpdatedDate: string | null;
}

/**
 * Dựng thân lưu tham số từ giá trị form + bản đọc lúc mở (`dto` của GetSetting): `hotelId` để máy chủ TỪ CHỐI khi khách sạn đã đổi (không ghi nhầm khách sạn), `expectedUpdatedDate` = mốc dòng tham số
 * (`updatedDate ?? createdDate`; null khi khách sạn chưa có dòng) để máy chủ chặn «người ghi sau thắng» — lệch ⇒ ERR-STATE, hộp nạp lại.
 */
export function buildSettingSaveBody(value: { hourTierMode?: unknown; hourToDayAfterHours?: unknown } | null | undefined, dto: TicketPriceHourSettingDTO | null | undefined): HourSettingSaveBody {
  const hotelId = typeof dto?.hotelId === 'number' && dto.hotelId > 0 ? dto.hotelId : null;
  return { ...buildSettingPayload(value), hotelId, expectedUpdatedDate: editStamp(dto) };
}

/**
 * Lỗi mức form «chưa đổi» để nút «Lưu» khoá (R-04-02-31): chưa nạp được giá trị đang dùng (`baseline` null) hoặc hai ô bằng giá trị đang dùng ⇒ `{ unchanged: true }`; đã đổi ⇒ null.
 * Ô trống và null là một.
 */
export function settingUnchangedError(baseline: HourSettingValue | null, value: { hourTierMode?: unknown; hourToDayAfterHours?: unknown }): { unchanged: true } | null {
  if (!baseline) return { unchanged: true };
  const now = buildSettingPayload(value);
  const same = now.hourTierMode === baseline.hourTierMode && now.hourToDayAfterHours === baseline.hourToDayAfterHours;
  return same ? { unchanged: true } : null;
}

/** Một dòng của hộp cảnh báo sau lưu (M9): câu nguyên văn của máy chủ (`text`) hoặc khoá i18n + tham số. */
export type HourSettingWarningLine = { text: string } | { key: string; params: Record<string, unknown> };

/**
 * Các dòng của hộp M9 (R-04-02-33): (a) câu của máy chủ rồi mỗi cặp (loại phòng, nhóm) một dòng, thừa quá danh sách trả về thì một dòng «còn N cặp»;
 * (b) số và tên bảng giá giờ, rồi số và tên bảng phụ phí có mốc nhỏ nhất lớn hơn 1. Không có cảnh báo ⇒ mảng rỗng (không mở hộp).
 */
export function settingWarningLines(warnings: TicketPriceHourSettingWarningsDTO | null | undefined): HourSettingWarningLine[] {
  if (!warnings) return [];
  const lines: HourSettingWarningLine[] = [];
  const pairs = warnings.missingDayPricePairs ?? [];
  const pairCount = numOrNull(warnings.missingDayPricePairCount) ?? 0;
  if (pairCount > 0) {
    if (warnings.missingDayPriceMessage) lines.push({ text: warnings.missingDayPriceMessage });
    for (const pair of pairs) lines.push({ key: 'ticket-price-for-hour.warning.pair', params: { roomType: pair.roomTypeName, group: pair.partnerGroupName } });
    if (pairCount > pairs.length) lines.push({ key: 'ticket-price-for-hour.warning.morePairs', params: { n: pairCount - pairs.length } });
  }
  const hourNames = warnings.hourHeaderNames ?? [];
  if (hourNames.length) lines.push({ key: 'ticket-price-for-hour.warning.hourHeaders', params: { n: hourNames.length, names: hourNames.join(', ') } });
  const ealNames = warnings.ealHeaderNames ?? [];
  if (ealNames.length) lines.push({ key: 'ticket-price-for-hour.warning.ealHeaders', params: { n: ealNames.length, names: ealNames.join(', ') } });
  return lines;
}

/**
 * Lưới đang hiện có ĐÚNG như bảng `table` không: tên (bỏ khoảng trắng đầu / cuối), «Đang áp dụng», số mốc, giờ và bảy giá — các mốc của bảng xếp giờ tăng dần, `rows` theo thứ tự đang hiện.
 * Dùng cho hai việc: vừa lưu xong thì giữ nguyên lưới; bảng MỚI đã bị người dùng đổi gì chưa (đổi rồi thì rời phải hỏi).
 */
export function sameAsShown(table: Pick<TpfhTable, 'name' | 'isActive' | 'items'>, name: string | null, isActive: boolean, rows: readonly Pick<TpfhTierDraft, 'hour' | HourBoardDay>[]): boolean {
  const items = [...table.items].sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0));
  return (name ?? '').trim() === table.name.trim() && isActive === table.isActive && items.length === rows.length
    && items.every((item, index) => rows[index].hour === item.hour && HOUR_BOARD_DAYS.every((day) => rows[index][day] === item[day]));
}
