/**
 * notification-template-form.util.ts — HÀM THUẦN của hộp Thêm / sửa mẫu thông báo (M2, F-14-01): ô phụ thuộc theo loại và kênh, danh sách biến được dùng, chèn biến tại con trỏ, đếm ký tự,
 * thân lệnh gửi máy chủ, nhận biết phản hồi «cần xác nhận». Không Angular ⇒ `node --test`. Luật thật nằm ở MÁY CHỦ (NotificationTemplateRules) — đây chỉ để giao diện chọn đúng ô.
 */
import { FIELD_CONFIRM_DEACTIVATE, FIELD_CONFIRM_MISSING_OPT_OUT, FIELD_ROW_VERSION, NOTIFICATION_CHANNEL } from './notification-template.model';
import type { NotificationChannelRule, NotificationTriggerCatalog, NotificationVariable } from './notification-template.model';

/** Ô đang nhận biến chèn vào. */
export type VariableTarget = 'subject' | 'bodyTemplate';

/** Số hoặc null — ô chọn có thể trả chuỗi / undefined; 0 (Email) là giá trị hợp lệ. */
export function numberOrNull(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : null;
}

/** Định nghĩa của một loại trong danh mục (không có ⇒ null). */
export function findTrigger(catalog: ReadonlyArray<NotificationTriggerCatalog> | null | undefined, trigger: unknown): NotificationTriggerCatalog | null {
  const id = numberOrNull(trigger);
  return id === null ? null : (catalog ?? []).find((x) => x.triggerCode === id) ?? null;
}

/** Luật của kênh trong loại (loại hoặc kênh chưa chọn, hoặc kênh không thuộc loại ⇒ null). */
export function channelRule(catalog: ReadonlyArray<NotificationTriggerCatalog> | null | undefined, trigger: unknown, channel: unknown): NotificationChannelRule | null {
  const id = numberOrNull(channel);
  return id === null ? null : findTrigger(catalog, trigger)?.channels.find((x) => x.channel === id) ?? null;
}

/** Kênh giữ lại khi đổi loại: kênh đang chọn còn hợp lệ thì giữ, ngược lại bỏ trống (người dùng tự chọn — R-14-01-6). */
export function channelAfterTriggerChange(catalog: ReadonlyArray<NotificationTriggerCatalog> | null | undefined, trigger: unknown, channel: unknown): number | null {
  return channelRule(catalog, trigger, channel) ? numberOrNull(channel) : null;
}

/** Ô chọn Kênh: chỉ còn kênh cho phép của loại; tên lấy từ danh mục kênh. Chưa chọn loại ⇒ rỗng. */
export function channelOptions(
  catalog: ReadonlyArray<NotificationTriggerCatalog> | null | undefined,
  trigger: unknown,
  channels: ReadonlyArray<{ id: number; name: string }> | null | undefined,
): { id: number; name: string }[] {
  const allowed = findTrigger(catalog, trigger)?.channels.map((x) => x.channel) ?? [];
  return allowed.map((id) => ({ id, name: (channels ?? []).find((c) => Number(c.id) === id)?.name ?? String(id) }));
}

/** Ô chọn Loại thông báo: theo thứ tự nhóm máy chủ trả, nhãn «Tên (mã) · Nhóm» (UI-14-01-7; ô chọn của khung không có đầu nhóm). */
export function triggerOptions(catalog: ReadonlyArray<NotificationTriggerCatalog> | null | undefined): { id: number; name: string }[] {
  return (catalog ?? []).map((x) => ({ id: x.triggerCode, name: `${x.name} (${x.code}) · ${x.groupName}` }));
}

/** Tiêu đề bị khoá khi đã chọn kênh không dùng tiêu đề (SMS — R-14-01-7). Chưa chọn kênh ⇒ không khoá. */
export function isSubjectLocked(channel: unknown): boolean {
  return numberOrNull(channel) === NOTIFICATION_CHANNEL.sms;
}

/** Chip biến cho phép: biến của loại, đúng kênh (chưa chọn đủ loại + kênh ⇒ rỗng). */
export function allowedVariables(catalog: ReadonlyArray<NotificationTriggerCatalog> | null | undefined, trigger: unknown, channel: unknown): NotificationVariable[] {
  const rule = channelRule(catalog, trigger, channel);
  return rule ? (findTrigger(catalog, trigger)?.variables ?? []).filter((v) => v.channels.includes(rule.channel)) : [];
}

/** Ô nhận biến: biến chỉ dùng ở nội dung, hoặc Tiêu đề đang khoá ⇒ luôn vào Nội dung. */
export function variableTarget(variable: Pick<NotificationVariable, 'bodyOnly'>, focused: VariableTarget, subjectLocked: boolean): VariableTarget {
  return variable.bodyOnly || subjectLocked ? 'bodyTemplate' : focused;
}

/** Chữ của biến chèn vào ô. */
export function variableToken(name: string): string {
  return '{' + '{' + name + '}' + '}';
}

/** Chèn chữ vào vị trí đang chọn (thay phần bôi đen); vị trí không biết ⇒ nối cuối. Trả về chữ mới và vị trí con trỏ sau chèn. */
export function insertAt(value: unknown, token: string, start?: number | null, end?: number | null): { value: string; caret: number } {
  const text = typeof value === 'string' ? value : '';
  const from = typeof start === 'number' && start >= 0 && start <= text.length ? start : text.length;
  const to = typeof end === 'number' && end >= from && end <= text.length ? end : from;
  return { value: text.slice(0, from) + token + text.slice(to), caret: from + token.length };
}

/** Số ký tự Unicode (điểm mã) — cùng cách đếm với máy chủ (R-14-01-8). */
export function countCharacters(value: unknown): number {
  return typeof value === 'string' ? [...value].length : 0;
}

/** Khoá i18n các câu lỗi của đặc tả (F-14-01 bảng «Ngoại lệ & mã lỗi») — ô của khung dịch `messageKey` và hiện dưới ô. */
export const ERROR_CODE_KEY = 'notification-template.error.code';
export const ERROR_SUBJECT_KEY = 'notification-template.error.subject';
export const ERROR_BODY_KEY = 'notification-template.error.body';
export const ERROR_BODY_REQUIRED_KEY = 'notification-template.error.bodyRequired';
export const ERROR_DETAIL_MISSING_KEY = 'notification-template.error.detailMissing';
export const ERROR_HOTEL_CHANGED_KEY = 'notification-template.error.hotelChanged';

/** Mẫu của ô Mã, kiểm trên chữ ĐÃ cắt khoảng trắng hai đầu (như máy chủ); chữ thường được nhận vì máy chủ đổi chữ hoa (R-14-01-2). */
export const CODE_PATTERN = /^[A-Za-z0-9_]{1,50}$/;

/** Độ dài tối đa của Tiêu đề (R-14-01-7). */
export const SUBJECT_MAX_LENGTH = 200;

/** Ký tự điều khiển (gồm xuống dòng) hoặc ngắt dòng Unicode — cùng tập máy chủ từ chối ở Tiêu đề. */
function isControlOrBreak(code: number): boolean {
  return code < 0x20 || (code >= 0x7f && code <= 0x9f) || code === 0x2028 || code === 0x2029;
}

/** Lỗi ô Tiêu đề của kênh Email / nội bộ: trống, quá 200 ký tự hoặc có xuống dòng — MỘT câu của đặc tả (R-14-01-7). */
export function subjectError(value: unknown): { subjectInvalid: { messageKey: string } } | null {
  const subject = text(value);
  const invalid = subject.trim() === '' || subject.length > SUBJECT_MAX_LENGTH
    || Array.from(subject).some((ch) => isControlOrBreak(ch.charCodeAt(0)));
  return invalid ? { subjectInvalid: { messageKey: ERROR_SUBJECT_KEY } } : null;
}

/** Lỗi ô Nội dung: trống hoặc vượt giới hạn của kênh — câu của đặc tả kèm số tối đa (R-14-01-8). Chưa biết kênh ⇒ chỉ đòi không trống. */
export function bodyError(value: unknown, rule: NotificationChannelRule | null): { bodyInvalid: { messageKey: string; params?: { max: string } } } | null {
  const blank = text(value).trim() === '';
  if (!rule) return blank ? { bodyInvalid: { messageKey: ERROR_BODY_REQUIRED_KEY } } : null;
  return blank || countCharacters(value) > rule.maxBodyLength ? { bodyInvalid: { messageKey: ERROR_BODY_KEY, params: { max: rule.maxBodyLength.toLocaleString('vi-VN') } } } : null;
}

/**
 * Ô Tiêu đề trống ⇒ lỗi `required` mang CÂU của đặc tả (cùng khoá với `subjectError`): lõi suy dấu * của nhãn từ khoá `required`, câu giữ nguyên (UI/UX đợt 5 — không gõ « *» vào nhãn).
 * Chỉ dùng khi ô đang mở (SMS khoá ô thì bỏ bộ kiểm). Không tác dụng phụ.
 */
export function subjectRequiredError(value: unknown): { required: { messageKey: string } } | null {
  return text(value).trim() === '' ? { required: { messageKey: ERROR_SUBJECT_KEY } } : null;
}

/** Ô Nội dung trống ⇒ lỗi `required` mang câu của đặc tả (kèm số tối đa của kênh khi đã biết kênh); cùng ý với `subjectRequiredError`. Không tác dụng phụ. */
export function bodyRequiredError(value: unknown, rule: NotificationChannelRule | null): { required: { messageKey: string; params?: { max: string } } } | null {
  if (text(value).trim() !== '') return null;
  return rule ? { required: { messageKey: ERROR_BODY_KEY, params: { max: rule.maxBodyLength.toLocaleString('vi-VN') } } } : { required: { messageKey: ERROR_BODY_REQUIRED_KEY } };
}

/**
 * Chặn Lưu, theo thứ tự: khách sạn đã đổi từ lúc mở hộp (hộp Thêm sẽ tạo mẫu ở khách sạn MỚI — lessons #25, A-140 C7) → Sửa mà chưa nạp được bản đầy đủ (lưới không mang nội dung).
 * Trả khoá câu báo, hoặc null khi được lưu. Không tác dụng phụ.
 */
export function saveBlockedKey(isEdit: boolean, detailLoaded: boolean, hotelChanged = false): string | null {
  if (hotelChanged) return ERROR_HOTEL_CHANGED_KEY;
  return isEdit && !detailLoaded ? ERROR_DETAIL_MISSING_KEY : null;
}

/** Hàm làm gì: hộp đã đóng hoặc khách sạn đã đổi ⇒ KHÔNG gửi ghi / xoá (đổi khách sạn được báo trước). Trả về: lý do hoặc null. Không tác dụng phụ (khuôn notification-rule). */
export function writeGuard(state: { closed: boolean; hotelChanged: boolean }): 'closed' | 'hotelChanged' | null {
  return state.hotelChanged ? 'hotelChanged' : state.closed ? 'closed' : null;
}

/** Phong bì máy chủ đã đọc (phần luồng lưu cần). */
export interface SaveReply {
  ok: boolean;
  field?: string;
  message?: string;
}

/** Cảnh báo phải hỏi người dùng trước khi gửi lại. */
export type ConfirmKind = keyof ConfirmFlags;

/** Việc kế tiếp sau một lượt gửi. */
export type SaveStep = { step: 'ask'; kind: ConfirmKind } | { step: 'stale' } | { step: 'done' };

/**
 * Quyết định việc kế tiếp theo phản hồi: máy chủ đòi cờ CHƯA gửi ⇒ hỏi; bản đã bị người khác sửa ⇒ `stale`; còn lại (thành công, lỗi theo ô, hoặc cờ đã gửi mà vẫn bị đòi) ⇒ `done`.
 */
export function nextSaveStep(reply: SaveReply, flags: ConfirmFlags): SaveStep {
  if (reply.ok || !reply.field) return { step: 'done' };
  if (isField(reply.field, FIELD_CONFIRM_MISSING_OPT_OUT) && !flags.missingOptOut) return { step: 'ask', kind: 'missingOptOut' };
  if (isField(reply.field, FIELD_CONFIRM_DEACTIVATE) && !flags.deactivate) return { step: 'ask', kind: 'deactivate' };
  if (isField(reply.field, FIELD_ROW_VERSION)) return { step: 'stale' };
  return { step: 'done' };
}

/** Ba việc có tác dụng phụ mà vòng lưu cần (màn cấp: gọi API, đọc phong bì, mở hộp M6). */
export interface SaveDeps<T> {
  send: (flags: ConfirmFlags) => Promise<T>;
  read: (response: T) => SaveReply;
  ask: (kind: ConfirmKind, message: string | undefined) => Promise<boolean>;
}

/**
 * Vòng lưu có hỏi lại (R-14-01-12, -13): gửi → máy chủ đòi cờ nào thì hỏi, đồng ý thì gửi lại KÈM cờ đó (giữ cờ đã đồng ý trước); mỗi cờ hỏi tối đa một lần.
 * Trả về `response` = phong bì cuối cho footer xử lý, hoặc null khi người dùng từ chối / phải nạp lại (`stale` = câu của máy chủ).
 */
export async function saveWithConfirmations<T>(deps: SaveDeps<T>): Promise<{ response: T | null; stale?: string }> {
  let flags: ConfirmFlags = {};
  for (;;) {
    const response = await deps.send(flags);
    const reply = deps.read(response);
    const next = nextSaveStep(reply, flags);
    if (next.step === 'done') return { response };
    if (next.step === 'stale') return { response: null, stale: reply.message ?? '' };
    if (!(await deps.ask(next.kind, reply.message))) return { response: null };
    flags = { ...flags, [next.kind]: true };   // mỗi vòng thêm một cờ mới ⇒ vòng luôn dừng
  }
}

/** Tắt hàng loạt: có mẫu còn quy tắc hoạt động dùng (hộp M7 sẽ mở) ⇒ chỉ khi đó lượt ghi mới mang `confirmInUse` — cùng điều kiện mở hộp của lõi (`count` > 0). */
export function needsDeactivateConfirm(response: { status?: boolean; data?: ReadonlyArray<{ count?: number }> | null } | null | undefined): boolean {
  return response?.status === true && Array.isArray(response.data) && response.data.some((row) => (row?.count ?? 0) > 0);
}

/** Nút Xem trước chỉ mở khi đã chọn loại, kênh và đã nhập nội dung (F-14-01 luồng Xem trước). */
export function canPreview(raw: { triggerCode?: unknown; channel?: unknown; bodyTemplate?: unknown }): boolean {
  return numberOrNull(raw.triggerCode) !== null && numberOrNull(raw.channel) !== null
    && typeof raw.bodyTemplate === 'string' && raw.bodyTemplate.trim() !== '';
}

export interface NotificationTemplateFormValue {
  code?: unknown;
  name?: unknown;
  triggerCode?: unknown;
  channel?: unknown;
  subject?: unknown;
  bodyTemplate?: unknown;
  isActive?: unknown;
}

/** Cờ xác nhận gửi kèm — chỉ true sau khi người dùng bấm Xác nhận. */
export interface ConfirmFlags {
  missingOptOut?: boolean;
  deactivate?: boolean;
}

/** Chữ của một ô form; ô trống / không phải chuỗi ⇒ chuỗi rỗng. */
function text(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

/** Tiêu đề gửi đi: SMS luôn null. */
function subjectOf(raw: NotificationTemplateFormValue): string | null {
  return isSubjectLocked(raw.channel) ? null : text(raw.subject);
}

/** Thân lệnh Thêm (Mã đổi chữ hoa; máy chủ chuẩn hoá lại). */
export function buildCreatePayload(raw: NotificationTemplateFormValue, flags: ConfirmFlags = {}) {
  return {
    code: text(raw.code).trim().toUpperCase(),
    name: text(raw.name).trim(),
    triggerCode: numberOrNull(raw.triggerCode),
    channel: numberOrNull(raw.channel),
    subject: subjectOf(raw),
    bodyTemplate: text(raw.bodyTemplate),
    isActive: raw.isActive === true,
    confirmMissingOptOut: flags.missingOptOut === true,
  };
}

/**
 * Thân lệnh Sửa — LUÔN gửi đủ trường (lessons #13): Mã / Loại / Kênh gửi lại nguyên (máy chủ từ chối nếu khác), `isActive` không phải bool ⇒ null (máy chủ đòi),
 * `rowVersion` = bản đã nạp (R-14-01-17).
 */
export function buildEditPayload(raw: NotificationTemplateFormValue, id: number, rowVersion: string | null | undefined, flags: ConfirmFlags = {}) {
  return {
    id,
    code: text(raw.code),
    triggerCode: numberOrNull(raw.triggerCode),
    channel: numberOrNull(raw.channel),
    name: text(raw.name).trim(),
    subject: subjectOf(raw),
    bodyTemplate: text(raw.bodyTemplate),
    isActive: typeof raw.isActive === 'boolean' ? raw.isActive : null,
    rowVersion: rowVersion ?? null,
    confirmMissingOptOut: flags.missingOptOut === true,
    confirmDeactivate: flags.deactivate === true,
  };
}

/** Thân lệnh Xem trước. */
export function buildPreviewPayload(raw: NotificationTemplateFormValue) {
  return { triggerCode: numberOrNull(raw.triggerCode), channel: numberOrNull(raw.channel), subject: subjectOf(raw), bodyTemplate: text(raw.bodyTemplate) };
}

/** So tên trường máy chủ trả (không phân biệt hoa thường). */
export function isField(field: unknown, name: string): boolean {
  return typeof field === 'string' && field.toLowerCase() === name.toLowerCase();
}
