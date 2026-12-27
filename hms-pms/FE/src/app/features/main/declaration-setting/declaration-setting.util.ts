// declaration-setting.util.ts — HÀM THUẦN của trang «Hạn khai báo và thời hạn lưu» (không Angular / DOM; test node `scripts/tests/declaration-setting-util.test.mjs`):
// đổi DTO ↔ giá trị form, cặp giờ (R-07-05-9), nút Lưu (UI-07-05-8), gộp ô chưa chạm với giá trị mới (lessons #20), payload ĐỦ trường,
// `requestId` theo ý định (`SaveIntent`): giữ khi bấm lại / gửi lại; lúc nạp trang giữ khi máy chủ còn ở mốc lần gửi đầu (R-07-05-20).
// Giờ nghiệp vụ là CHUỖI «HH:mm» — không đồng hồ máy.

import { integerOrNull, minutesOf, newRequestId, normalizeTime, trimmedText } from '../shift-definition/shift-definition.util';
import {
  DECLARATION_SETTING_DEFAULT_FORMAT_ID, DECLARATION_SETTING_REQUEST_ID_MAX,
  type DeclarationSettingFormValues, type DeclarationSettingFormatOptionDTO, type DeclarationSettingValuesDTO, type EditDeclarationSettingPayload,
} from './declaration-setting.model';
import { fingerprintText } from '../../shared/write-command.util';

/** Bảy khoá của form, theo thứ tự ô trên màn. */
export const DECLARATION_SETTING_KEYS = [
  'domesticCutoffTime', 'domesticNextDayDeadlineTime', 'foreignDeadlineHours',
  'exportFileRetentionHours', 'recordRetentionYears', 'noIdAgeThreshold', 'formatCode',
] as const;

export type DeclarationSettingKey = (typeof DECLARATION_SETTING_KEYS)[number];

/** Mục của ô «Bộ chuyển đổi định dạng». */
export interface DeclarationFormatChoice {
  id: string;
  name: string;
}

/** `formatCode` ở dạng giá trị ô chọn: null / rỗng / mục mặc định ⇒ mục mặc định. */
function formatChoiceId(v: unknown): string {
  const text = trimmedText(v);
  return text === '' ? DECLARATION_SETTING_DEFAULT_FORMAT_ID : text;
}

/** Danh sách của ô chọn từ `formatOptions` của máy chủ (`code` null ⇒ mục mặc định). */
export function formatChoicesOf(options: readonly DeclarationSettingFormatOptionDTO[] | null | undefined): DeclarationFormatChoice[] {
  return (options ?? []).map((o) => ({ id: formatChoiceId(o.code), name: o.name }));
}

/** Giá trị form từ bảy tham số của máy chủ (giờ chuẩn «HH:mm»). */
export function formValuesOf(dto: DeclarationSettingValuesDTO): DeclarationSettingFormValues {
  return {
    domesticCutoffTime: normalizeTime(dto.domesticCutoffTime) ?? '',
    domesticNextDayDeadlineTime: normalizeTime(dto.domesticNextDayDeadlineTime) ?? '',
    foreignDeadlineHours: dto.foreignDeadlineHours,
    exportFileRetentionHours: dto.exportFileRetentionHours,
    recordRetentionYears: dto.recordRetentionYears,
    noIdAgeThreshold: dto.noIdAgeThreshold,
    formatCode: formatChoiceId(dto.formatCode),
  };
}

/** Dạng so sánh của MỘT ô: «23:00» ≡ «23:00», 12 ≡ "12", null ≡ rỗng ≡ mục mặc định (ô bộ chuyển đổi). Giá trị không đọc được giữ nguyên chữ (khác mọi giá trị hợp lệ). */
function canonical(key: DeclarationSettingKey, v: unknown): string {
  if (key === 'formatCode') return formatChoiceId(v);
  if (v === null || v === undefined || v === '') return '';
  const parsed = key === 'domesticCutoffTime' || key === 'domesticNextDayDeadlineTime' ? normalizeTime(v) : integerOrNull(v);
  return parsed === null ? `?${String(v)}` : String(parsed);
}

/** Form có KHÁC bản đã lưu không (so theo giá trị, không theo cờ `pristine` — đổi rồi đổi lại là chưa đổi). Chưa có bản so ⇒ false. */
export function isChanged(current: DeclarationSettingFormValues, saved: DeclarationSettingFormValues | null): boolean {
  return !!saved && DECLARATION_SETTING_KEYS.some((k) => canonical(k, current[k]) !== canonical(k, saved[k]));
}

/** Cặp giờ sai thứ tự (R-07-05-9): cả hai đọc được VÀ giờ hôm sau KHÔNG sớm hơn giờ trong ngày. Thiếu / sai định dạng ⇒ false (luật khác báo). */
export function isPairInvalid(cutoff: unknown, nextDay: unknown): boolean {
  const c = minutesOf(cutoff);
  const n = minutesOf(nextDay);
  return c !== null && n !== null && n >= c;
}

/** Điều kiện bật nút Lưu (UI-07-05-8, R-07-05-22): có quyền + đã nạp + form hợp lệ + không đang lưu; chưa có hàng ⇒ bật ngay cả khi chưa đổi (tạo hàng), đã có hàng ⇒ phải đổi. */
export function canSave(state: { canEdit: boolean; loaded: boolean; valid: boolean; saving: boolean; isDefault: boolean; changed: boolean }): boolean {
  return state.canEdit && state.loaded && state.valid && !state.saving && (state.isDefault || state.changed);
}

/**
 * Trước khi Lưu (lessons #20): ô người dùng CHƯA đổi so với bản lúc nạp lấy giá trị MỚI của máy chủ (không lặng lẽ hoàn lại thay đổi của người khác); ô đã đổi giữ giá trị người dùng.
 */
export function mergeUntouched(current: DeclarationSettingFormValues, loaded: DeclarationSettingFormValues, fresh: DeclarationSettingFormValues): DeclarationSettingFormValues {
  const merged = { ...current };
  for (const key of DECLARATION_SETTING_KEYS) {
    if (canonical(key, current[key]) === canonical(key, loaded[key])) merged[key] = fresh[key];
  }
  return merged;
}

/** Payload ĐỦ trường: giờ «HH:mm», số nguyên (ô trống ⇒ null, KHÔNG thành 0), mục mặc định ⇒ `formatCode` null. */
export function buildPayload(v: DeclarationSettingFormValues, requestId: string): EditDeclarationSettingPayload {
  const format = formatChoiceId(v.formatCode);
  return {
    domesticCutoffTime: normalizeTime(v.domesticCutoffTime) ?? '',
    domesticNextDayDeadlineTime: normalizeTime(v.domesticNextDayDeadlineTime) ?? '',
    foreignDeadlineHours: integerOrNull(v.foreignDeadlineHours),
    exportFileRetentionHours: integerOrNull(v.exportFileRetentionHours),
    recordRetentionYears: integerOrNull(v.recordRetentionYears),
    noIdAgeThreshold: integerOrNull(v.noIdAgeThreshold),
    formatCode: format === DECLARATION_SETTING_DEFAULT_FORMAT_ID ? null : format,
    requestId: trimmedText(requestId).slice(0, DECLARATION_SETTING_REQUEST_ID_MAX),
  };
}

// ─── RequestId theo ý định (R-07-05-20) ──────────────────────────────────────

/** Một lần gửi CHƯA biết kết quả (giữ qua tải lại trang): mã + «dấu» nội dung gửi gần nhất + mốc máy chủ lúc gửi ĐẦU của mã. */
export interface PendingSave {
  requestId: string;
  fingerprint: string;
  serverMark: string;
}

/** Kho giữ lần chờ qua tải lại trang (phiên trình duyệt có namespace của lõi) — có thể ném khi trình duyệt chặn lưu trữ. */
export interface PendingStorage {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
  removeItem(key: string): void;
}

/** Dấu nội dung của lần Lưu: bảy giá trị đã chuẩn hoá (không gồm `requestId`) — chỉ lưu BĂM (A-109). */
export function fingerprintOf(v: DeclarationSettingFormValues): string {
  return fingerprintText(DECLARATION_SETTING_KEYS.map((k) => canonical(k, v[k])).join('|'));
}

/**
 * Mốc của cấu hình trên máy chủ: có hàng hay chưa + `updatedDate` + bảy giá trị đang lưu. Mỗi lần Lưu thành công đổi ít nhất một phần (tạo hàng / đóng `updatedDate` — R-07-05-18),
 * nên mốc khác ⇒ đã có lần ghi sau thời điểm gửi.
 */
export function serverMarkOf(dto: DeclarationSettingValuesDTO & { isDefault: boolean; updatedDate?: string | null }): string {
  return [dto.isDefault ? 'default' : 'row', trimmedText(dto.updatedDate), fingerprintOf(formValuesOf(dto))].join('#');
}

/**
 * Bản đọc lại có đúng của khách sạn đang hiện không (khách sạn suy từ vai trò nên có thể đổi giữa chừng — A-145, khuôn notification-setting). Thiếu mã ở một bên ⇒ false
 * (thà dừng còn hơn ghi sang khách sạn khác). Tham số: `shownHotelId` khách sạn của những ô người dùng đang sửa; `freshHotelId` khách sạn của bản vừa đọc lại. Không tác dụng phụ.
 */
export function isSameHotel(shownHotelId: number | null | undefined, freshHotelId: number | null | undefined): boolean {
  return typeof shownHotelId === 'number' && shownHotelId > 0 && shownHotelId === freshHotelId;
}

/** Đọc lần gửi đang chờ từ chuỗi lưu ở phiên trình duyệt; vắng / hỏng / thiếu mốc ⇒ null. */
export function parsePending(raw: string | null | undefined): PendingSave | null {
  if (!raw) return null;
  try {
    const v = JSON.parse(raw) as Partial<PendingSave> | null;
    const requestId = trimmedText(v?.requestId);
    const fingerprint = typeof v?.fingerprint === 'string' ? v.fingerprint : '';
    const serverMark = typeof v?.serverMark === 'string' ? v.serverMark : '';
    return requestId && requestId.length <= DECLARATION_SETTING_REQUEST_ID_MAX && fingerprint && serverMark ? { requestId, fingerprint, serverMark } : null;
  } catch {
    return null;
  }
}

/**
 * Ý định Lưu của MỘT trang (R-07-05-20). Lần chờ giữ ở TRƯỜNG của đối tượng (nguồn đúng trong trang); kho phiên trình duyệt chỉ để sống qua tải lại trang — kho ném lỗi thì bỏ qua.
 * Bấm lại / gửi lại (form còn đúng nội dung đã gửi) GIỮ mã, kể cả khi máy chủ đã đổi — lần đầu đã ghi thì máy chủ trả kết quả cũ, không ghi lần hai và không đè người khác.
 * Mã mới khi: đã khép ý định (Thành công), người dùng đổi nội dung, hoặc NẠP TRANG / «Tải lại» (`observe`) thấy máy chủ khác mốc của lần gửi ĐẦU.
 */
export class SaveIntent {
  /** Mã sinh khi mở form / sau khi một lần chờ khép lại. */
  private openId: string;
  private pending: PendingSave | null;

  /** Mở trang: sinh mã mới và khôi phục lần chờ (nếu có) từ kho. `random` chỉ để test cố định mã. */
  constructor(private readonly storage: PendingStorage, private readonly key: string, private readonly random?: () => string) {
    this.openId = newRequestId(random);
    try {
      this.pending = parsePending(storage.getItem(key));
    } catch {
      this.pending = null;
    }
  }

  /**
   * CHỈ gọi khi NẠP cấu hình vào form (mở trang, «Tải lại», nạp sau Lưu): mốc KHÁC mốc lần gửi đầu ⇒ người dùng đã thấy trạng thái mới, bỏ lần chờ.
   * KHÔNG gọi trên đường Lưu: lần ghi đã vào mà mất phản hồi luôn đổi mốc, bỏ mã ở đó là ghi lần hai.
   */
  observe(serverMark: string): void {
    if (this.pending && this.pending.serverMark !== serverMark) this.finish();
  }

  /**
   * Mã cho lần gửi sắp tới và ghi lần chờ TRƯỚC khi gọi API. `held` = dấu nội dung form lúc bấm Lưu (TRƯỚC khi gộp giá trị mới của máy chủ), `sending` = dấu nội dung sẽ gửi,
   * `serverMark` = mốc máy chủ vừa đọc. Form còn đúng nội dung đã gửi ⇒ gửi lại: GIỮ mã và mốc của lần gửi ĐẦU (dấu cập nhật theo lần gửi này, để bấm lần nữa vẫn là gửi lại).
   * Khác nội dung ⇒ thao tác khác: mã mới, mốc mới.
   */
  next(held: string, sending: string, serverMark: string): string {
    const waiting = this.pending;
    const resent = waiting?.fingerprint === held ? waiting : null;
    const requestId = resent ? resent.requestId : waiting ? newRequestId(this.random) : this.openId;
    this.keep({ requestId, fingerprint: sending, serverMark: resent ? resent.serverMark : serverMark });
    return requestId;
  }

  /** Khép ý định (Thành công, hoặc lần chờ hết hiệu lực): bỏ lần chờ, lần gửi sau là ý định MỚI. */
  finish(): void {
    this.openId = newRequestId(this.random);
    this.keep(null);
  }

  /** Giữ lần chờ ở trường rồi chép ra kho (lỗi kho không ảnh hưởng trang đang mở). */
  private keep(pending: PendingSave | null): void {
    this.pending = pending;
    try {
      if (pending) this.storage.setItem(this.key, JSON.stringify(pending));
      else this.storage.removeItem(this.key);
    } catch {
      // trình duyệt chặn lưu trữ: chỉ mất khả năng giữ mã qua tải lại trang
    }
  }
}
