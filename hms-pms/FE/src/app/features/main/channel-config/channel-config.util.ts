// channel-config.util.ts — HÀM THUẦN của trang «Cấu hình Hotel Link» (không Angular / DOM; test node `scripts/tests/channel-config-util.test.mjs`):
// giới hạn ô (R-16-01-5, R-16-01-12, R-16-02-4), dải trạng thái, giá trị form từ DTO, bảng ghép loại phòng (R-16-02-1, R-16-02-2, R-16-02-5), dòng lần chạy gần nhất.

import type {
  ChannelBand, ChannelConnectionDTO, ChannelRoomMapLinePayload, ChannelRoomMapRowDTO,
} from './channel-config.model';

export const CHANNEL_MODE = { Test: 0, Live: 1 } as const;

/** Giá trị của ô chọn khi loại phòng không ghép. */
export const NOT_MAPPED = '-';

/** Giới hạn ô nhập, cùng luật máy chủ. */
export const CHANNEL_LIMITS = {
  propertyCode: 100,
  authKey: 200,
  pushIntervalMinutes: { min: 1, max: 1440 },
  pushDays: { min: 1, max: 720 },
  pullIntervalMinutes: { min: 1, max: 1440 },
  pullLookbackDays: { min: 1, max: 30 },
} as const;

/** Ô số phải là số nguyên; ô trống để luật bắt buộc lo. */
export const isWholeOrEmpty = (value: unknown): boolean => value === null || value === undefined || value === '' || Number.isInteger(Number(value));

export interface ChannelBandLook { key: ChannelBand; tone: 'ok' | 'warn' | 'error' | null; icon: string; }

const BAND_LOOKS: Record<ChannelBand, Omit<ChannelBandLook, 'key'>> = {
  off: { tone: null, icon: 'power_settings_new' },
  unset: { tone: 'warn', icon: 'link_off' },
  failed: { tone: 'error', icon: 'error' },
  test: { tone: 'warn', icon: 'science' },
  noPush: { tone: 'warn', icon: 'pause_circle' },
  ok: { tone: 'ok', icon: 'check_circle' },
};

export const bandLookOf = (band: ChannelBand): ChannelBandLook => {
  const key: ChannelBand = BAND_LOOKS[band] ? band : 'off';
  return { key, ...BAND_LOOKS[key] };
};

export const connectValuesOf = (dto: ChannelConnectionDTO) => ({ propertyCode: dto.propertyCode ?? '', authKey: '', mode: dto.mode });

export const defaultsValuesOf = (dto: ChannelConnectionDTO) => ({
  bookingStatusId: dto.bookingStatusId ?? null, partnerId: dto.partnerId ?? null, paymentId: dto.paymentId ?? null,
});

export const scheduleValuesOf = (dto: ChannelConnectionDTO) => ({
  pushEnabled: dto.pushEnabled, pushIntervalMinutes: dto.pushIntervalMinutes, pushDays: dto.pushDays,
  pullEnabled: dto.pullEnabled, pullIntervalMinutes: dto.pullIntervalMinutes, pullLookbackDays: dto.pullLookbackDays,
});

/** Khoá bắt buộc khi chưa có khoá đã lưu, hoặc khoá đã lưu không đọc được. */
export const isKeyRequired = (dto: Pick<ChannelConnectionDTO, 'hasAuthKey' | 'authKeyUnreadable'>): boolean => !dto.hasAuthKey || dto.authKeyUnreadable;

/** Kết quả kiểm tra hiện cạnh tiêu đề thẻ: đang sửa mã hoặc khoá ⇒ kết quả cũ không còn đúng. */
export const authStateOf = (lastAuthOk: boolean | null | undefined, editing: boolean): boolean | null => (editing ? null : lastAuthOk ?? null);

/** Lựa chọn của ô chọn: «Không đồng bộ», danh sách đã lấy, rồi mã đang ghép mà danh sách mới không còn (hiện tên đã lưu). */
export function channelChoicesOf(dto: Pick<ChannelConnectionDTO, 'channelRooms' | 'roomTypes'>, notMappedLabel: string): { id: string; name: string }[] {
  const choices = [{ id: NOT_MAPPED, name: notMappedLabel }, ...dto.channelRooms.map((r) => ({ id: r.code, name: r.name }))];
  for (const row of dto.roomTypes) {
    const code = row.channelRoomCode;
    if (code && !choices.some((c) => c.id === code)) choices.push({ id: code, name: row.channelRoomName || code });
  }
  return choices;
}

/** Trần ô «Giữ lại»: chỉ dòng ĐANG GHÉP mới bắt buộc và bị trần quỹ phòng (R-16-02-4); «Không đồng bộ» ⇒ null = không kiểm. */
export const keepLimitOf = (code: unknown, roomCount: number): { min: number; max: number } | null =>
  (typeof code === 'string' && code !== NOT_MAPPED && code !== '' ? { min: 0, max: roomCount } : null);

/** Thân lệnh lưu ghép: cả bảng; dòng «Không đồng bộ» gửi số giữ lại 0. `values` là giá trị thô của form bảng (`code_<id>`, `keep_<id>`). */
export function roomMapLinesOf(rows: readonly ChannelRoomMapRowDTO[], values: Record<string, unknown>): ChannelRoomMapLinePayload[] {
  return rows.map((row) => {
    const code = values[`code_${row.roomTypeId}`];
    const keep = values[`keep_${row.roomTypeId}`];
    const channelRoomCode = keepLimitOf(code, row.roomCount) ? (code as string) : null;
    const reserve = keep === null || keep === undefined || keep === '' ? null : Number(keep);
    return { roomTypeId: row.roomTypeId, channelRoomCode, reserveRooms: channelRoomCode === null ? 0 : reserve };
  });
}

/** Tên các loại phòng mà loại Hotel Link đang ghép với nó sẽ không còn ai đẩy số sau lần lưu này: bỏ ghép, hoặc đổi sang mã khác (R-16-02-5). Hai loại đổi mã cho nhau thì không tính. */
export function unmappedNamesOf(rows: readonly ChannelRoomMapRowDTO[], values: Record<string, unknown>): string[] {
  const lines = roomMapLinesOf(rows, values);
  const kept = new Set(lines.map((line) => line.channelRoomCode));
  return rows.filter((row) => !!row.channelRoomCode && !kept.has(row.channelRoomCode)).map((row) => row.roomTypeName);
}

/** Đang chạy thật mà giảm số ngày đẩy: các ngày bỏ ra đứng yên trên kênh ⇒ phải hỏi (R-16-01-12). */
export function losesPushDays(live: boolean, before: number | null | undefined, after: number): boolean {
  return live && !!before && after < before;
}

/** Ô chọn của CÁC DÒNG KHÁC đang cùng loại Hotel Link với dòng máy chủ báo lỗi ⇒ tô đỏ cả hai dòng (R-16-02-1). */
export function sameCodeFields(values: Record<string, unknown>, field: string): string[] {
  const code = field.startsWith('code_') ? values[field] : undefined;
  if (!code || code === NOT_MAPPED) return [];
  return Object.keys(values).filter((name) => name !== field && name.startsWith('code_') && values[name] === code);
}

/** Phần của một ô mà `dropServerErrors` cần. */
export interface ServerChecked { errors: Record<string, unknown> | null; updateValueAndValidity(options: { emitEvent: boolean }): void; }

/** Lỗi máy chủ trả chỉ nói về LẦN GỬI TRƯỚC: trước lần gửi sau, chạy lại bộ kiểm của ô để bỏ nó đi (lỗi của chính ô vẫn còn). */
export function dropServerErrors(controls: readonly ServerChecked[]): void {
  for (const control of controls) if (control.errors?.['server']) control.updateValueAndValidity({ emitEvent: false });
}

/** «Kiểm tra kết nối» / «Lấy loại phòng» dùng cấu hình ĐÃ LƯU, không phụ thuộc ô Chế độ: chưa lưu mã + khoá hoặc đang sửa dở hai ô đó ⇒ nhắc lưu trước. */
export function linkCallStep(s: { canEdit: boolean; busy: boolean; savedCode: boolean; savedKey: boolean; editing: boolean }): 'ignore' | 'saveFirst' | 'call' {
  if (!s.canEdit || s.busy) return 'ignore';
  return s.savedCode && s.savedKey && !s.editing ? 'call' : 'saveFirst';
}

/** Kết thúc một lượt nạp (được hay hỏng): ý «bỏ thay đổi» chỉ dùng cho đúng lượt đó; hỏng thì màn đang cũ. */
export const finishLoad = (ok: boolean): { discardTyped: false; loadFailed: boolean } => ({ discardTyped: false, loadFailed: !ok });

/** Nút Lưu / Kiểm tra / Lấy loại phòng bị khoá: đang gửi, đang nạp lại, hoặc lượt nạp gần nhất hỏng (mốc trên màn đã cũ). */
export const isSaveBlocked = (s: { saving: boolean; switching: boolean; reloading: boolean; loadFailed: boolean }): boolean => s.saving || s.switching || s.reloading || s.loadFailed;

/** Công tắc khoá: chỉ xem, máy chủ chưa có tài khoản, đang gửi, đang lưu thẻ, hoặc màn đang cũ. */
export const isSwitchLocked = (s: { canEdit: boolean; unavailable: boolean; saving: boolean; switching: boolean; loadFailed: boolean }): boolean =>
  !s.canEdit || s.unavailable || s.saving || s.switching || s.loadFailed;

/** Việc component cung cấp cho `runSwitch` (test thay bằng bản giả). */
export interface SwitchDeps {
  confirmDiscard: () => Promise<boolean>;
  confirmOff: () => Promise<boolean>;
  discard: () => void;
  send: (active: boolean) => Promise<void>;
  restore: () => void;
}

/**
 * Một cú gạt công tắc: bật gửi ngay; tắt khi thẻ còn sửa dở thì hỏi bỏ thay đổi, rồi hỏi tắt; đồng ý cả hai mới xoá nội dung đã gõ và gửi.
 * Không đồng ý ở bước nào ⇒ trả công tắc về, giữ nguyên nội dung.
 */
export async function runSwitch(s: { desired: boolean; dirty: boolean }, deps: SwitchDeps): Promise<'sent' | 'restored'> {
  if (!s.desired) {
    if ((s.dirty && !(await deps.confirmDiscard())) || !(await deps.confirmOff())) { deps.restore(); return 'restored'; }
    if (s.dirty) deps.discard();
  }
  await deps.send(s.desired);
  return 'sent';
}

/** «dd/MM HH:mm» từ chuỗi giờ máy chủ; không đọc được ⇒ chuỗi rỗng. */
export function dayTimeOf(value: string | null | undefined): string {
  const match = /^\d{4}-(\d{2})-(\d{2})T(\d{2}:\d{2})/.exec(value ?? '');
  return match ? `${match[2]}/${match[1]} ${match[3]}` : '';
}

export interface ChannelRun { at: string; ok: boolean; message: string | null; count: number | null; }

/** Lần chạy gần nhất; null = chưa chạy lần nào. */
export function runOf(at: string | null | undefined, ok: boolean | null | undefined, message: string | null | undefined, count: number | null | undefined): ChannelRun | null {
  const when = dayTimeOf(at);
  return when || ok === false ? { at: when, ok: ok !== false, message: message?.trim() || null, count: count ?? null } : null;
}
