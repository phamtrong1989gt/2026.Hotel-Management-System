/**
 * notification-rule-form.util.ts — HÀM THUẦN của màn Quy tắc thông báo (F-14-02, #43 đợt 1): ô phụ thuộc của hộp Thêm / sửa (Kênh theo Loại; Số nhắc, Giờ gửi khoá + điền sẵn theo Loại; Mẫu theo Loại + Kênh),
 * chữ ô lưới, thân lệnh gửi máy chủ (lessons #13: lệnh Sửa luôn đủ trường), gộp với bản vừa đọc lại (lessons #20), vòng lưu có hỏi cảnh báo (R-14-02-9, -18). Không Angular ⇒ `node --test`.
 * Luật thật nằm ở MÁY CHỦ (NotificationRuleRules) — đây chỉ để giao diện chọn đúng ô.
 */
import { FIELD_CONFIRM_WARNINGS, FIELD_EXPECTED_UPDATED_DATE, LEAD_UNIT } from './notification-rule.model';
import type { NotificationRuleCatalog, NotificationRuleTemplateOption } from './notification-rule.model';

/** Số hoặc null — ô chọn có thể trả chuỗi / undefined; 0 (Email, 0 ngày) là giá trị hợp lệ. */
export function numberOrNull(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : null;
}

/** Định nghĩa của một loại trong danh mục (không có ⇒ null). */
export function findTrigger(catalog: ReadonlyArray<NotificationRuleCatalog> | null | undefined, trigger: unknown): NotificationRuleCatalog | null {
  const id = numberOrNull(trigger);
  return id === null ? null : (catalog ?? []).find((x) => x.triggerCode === id) ?? null;
}

/** Kênh còn hợp lệ sau khi đổi loại: giữ kênh đang chọn nếu thuộc loại, ngược lại bỏ trống (R-14-02-4). */
export function channelAfterTriggerChange(catalog: ReadonlyArray<NotificationRuleCatalog> | null | undefined, trigger: unknown, channel: unknown): number | null {
  const id = numberOrNull(channel);
  return id !== null && (findTrigger(catalog, trigger)?.channels ?? []).includes(id) ? id : null;
}

/** Ô chọn Kênh: chỉ còn kênh cho phép của loại; tên lấy từ danh mục kênh. Chưa chọn loại ⇒ rỗng. */
export function channelOptions(
  catalog: ReadonlyArray<NotificationRuleCatalog> | null | undefined,
  trigger: unknown,
  channels: ReadonlyArray<{ id: number; name: string }> | null | undefined,
): { id: number; name: string }[] {
  return (findTrigger(catalog, trigger)?.channels ?? []).map((id) => ({ id, name: (channels ?? []).find((c) => Number(c.id) === id)?.name ?? String(id) }));
}

/** Ô chọn Loại thông báo: theo thứ tự nhóm máy chủ trả, nhãn «Tên (mã) · Nhóm» (ô chọn của khung không có đầu nhóm). */
export function triggerOptions(catalog: ReadonlyArray<NotificationRuleCatalog> | null | undefined): { id: number; name: string }[] {
  return (catalog ?? []).map((x) => ({ id: x.triggerCode, name: `${x.name} (${x.code}) · ${x.groupName}` }));
}

/** Trạng thái hai ô Số nhắc / Giờ gửi theo loại (R-14-02-7, -8). Chưa chọn loại ⇒ khoá cả hai. */
export interface TimingRule {
  leadLocked: boolean;
  leadUnit: number;
  leadMin: number;
  leadMax: number;
  leadDefault: number | null;
  sendAtLocked: boolean;
  sendAtDefault: string | null;
}

/** Hàm làm gì: gom luật số nhắc / giờ gửi của MỘT loại từ danh mục (khoá ô, khoảng, giá trị điền sẵn); chưa chọn loại thì khoá cả hai ô. Không tác dụng phụ. */
export function timingRule(catalog: ReadonlyArray<NotificationRuleCatalog> | null | undefined, trigger: unknown): TimingRule {
  const t = findTrigger(catalog, trigger);
  if (!t) return { leadLocked: true, leadUnit: LEAD_UNIT.none, leadMin: 0, leadMax: 0, leadDefault: null, sendAtLocked: true, sendAtDefault: null };
  return {
    leadLocked: t.leadUnit === LEAD_UNIT.none, leadUnit: t.leadUnit, leadMin: t.leadMin, leadMax: t.leadMax, leadDefault: numberOrNull(t.leadDefault),
    sendAtLocked: !t.sendAtRequired, sendAtDefault: t.sendAtRequired ? t.sendAtDefault ?? null : null,
  };
}

/** Giá trị điền sẵn khi NGƯỜI DÙNG chọn loại: số nhắc và giờ gửi mặc định của loại (loại không dùng ⇒ null để ô trống). */
export function timingDefaults(catalog: ReadonlyArray<NotificationRuleCatalog> | null | undefined, trigger: unknown): { leadOffset: number | null; sendAtTime: string | null } {
  const rule = timingRule(catalog, trigger);
  return { leadOffset: rule.leadLocked ? null : rule.leadDefault, sendAtTime: rule.sendAtLocked ? null : rule.sendAtDefault };
}

/** Khoá nhãn của ô Số nhắc theo đơn vị của loại (nhãn đổi theo loại — M2). */
export function leadLabelKey(unit: number): string {
  return unit === LEAD_UNIT.day ? 'leadOffsetDay' : unit === LEAD_UNIT.minute ? 'leadOffsetMinute' : 'leadOffset';
}

/** Chữ cột Số nhắc ở lưới: «1 ngày», «60 phút», «—». */
export function leadText(unit: number | null | undefined, value: number | null | undefined, labels: { day: string; minute: string; none: string }): string {
  if (value === null || value === undefined) return labels.none;
  return unit === LEAD_UNIT.day ? `${value} ${labels.day}` : unit === LEAD_UNIT.minute ? `${value} ${labels.minute}` : String(value);
}

/** Khoá câu lỗi của ô Số nhắc theo đơn vị + khoảng của loại (một câu cho cả trống lẫn ngoài khoảng). */
function leadMessageKey(rule: TimingRule): string {
  return rule.leadUnit === LEAD_UNIT.day ? 'notification-rule.error.leadDay' : rule.leadMax === 720 ? 'notification-rule.error.leadCheckOut' : 'notification-rule.error.leadHold';
}

/** Lỗi ô Số nhắc: bắt buộc và trong khoảng của loại; loại không dùng ⇒ ô khoá nên không có lỗi. Câu lỗi lấy ở i18n theo đơn vị + khoảng. */
export function leadError(rule: TimingRule, value: unknown): { leadInvalid: { messageKey: string } } | null {
  if (rule.leadLocked) return null;
  const n = numberOrNull(value);
  if (n !== null && Number.isInteger(n) && n >= rule.leadMin && n <= rule.leadMax) return null;
  return { leadInvalid: { messageKey: leadMessageKey(rule) } };
}

/**
 * Ô Số nhắc trống ⇒ lỗi `required` mang CÂU của đặc tả (cùng khoá với `leadError`): lõi suy dấu * của nhãn từ khoá `required` (UI/UX đợt 5 — không gõ « *» vào nhãn).
 * Loại không dùng ô ⇒ null nên ô khoá không có dấu *. Không tác dụng phụ.
 */
export function leadRequired(rule: TimingRule, value: unknown): { required: { messageKey: string } } | null {
  if (rule.leadLocked) return null;
  return numberOrNull(value) === null ? { required: { messageKey: leadMessageKey(rule) } } : null;
}

/** Giờ gửi hợp lệ: HH:mm (giờ 00–23, phút 00–59, không giây). */
export function isSendAt(value: unknown): boolean {
  return typeof value === 'string' && /^([01]\d|2[0-3]):[0-5]\d$/.test(value);
}

/** Lỗi ô Giờ gửi: bắt buộc HH:mm khi loại dùng giờ; loại không dùng ⇒ không có lỗi. */
export function sendAtError(rule: TimingRule, value: unknown): { sendAtInvalid: { messageKey: string } } | null {
  if (rule.sendAtLocked) return null;
  return isSendAt(value) ? null : { sendAtInvalid: { messageKey: 'notification-rule.error.sendAt' } };
}

/** Ô Giờ gửi trống ⇒ lỗi `required` mang câu của đặc tả (như `leadRequired`); loại không dùng ô ⇒ null. Không tác dụng phụ. */
export function sendAtRequired(rule: TimingRule, value: unknown): { required: { messageKey: string } } | null {
  if (rule.sendAtLocked) return null;
  return value === null || value === undefined || String(value).trim() === '' ? { required: { messageKey: 'notification-rule.error.sendAt' } } : null;
}

/** Giờ gửi chuẩn HH:mm từ ô giờ của khung (có thể trả «09:00:00») — không đọc được ⇒ null. */
export function normalizeSendAt(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const m = /^(\d{1,2}):(\d{2})(?::\d{2})?$/.exec(value.trim());
  return m ? `${m[1].padStart(2, '0')}:${m[2]}` : null;
}

/** Nhãn dòng của ô Mẫu: «Mã — Tên», mẫu đã ngừng kèm chữ cho trước (R-14-02-6). */
export function templateLabel(option: Pick<NotificationRuleTemplateOption, 'code' | 'name' | 'isActive'>, inactiveText: string): string {
  return `${option.code} — ${option.name}${option.isActive ? '' : ` (${inactiveText})`}`;
}

/** Ô chọn Mẫu từ phản hồi TemplateOptions. */
export function templateChoices(options: ReadonlyArray<NotificationRuleTemplateOption> | null | undefined, inactiveText: string): { id: number; name: string }[] {
  return (options ?? []).map((o) => ({ id: o.id, name: templateLabel(o, inactiveText) }));
}

/** Mẫu đang chọn còn trong danh sách? Không ⇒ đặt lại về trống khi NGƯỜI DÙNG đổi loại / kênh. */
export function templateAfterOptions(current: unknown, options: ReadonlyArray<{ id: number }> | null | undefined): number | null {
  const id = numberOrNull(current);
  return id !== null && (options ?? []).some((o) => o.id === id) ? id : null;
}

/** Khoá nút Lưu khi chọn đủ loại + kênh mà không có mẫu nào (R-14-02-6). */
export function noTemplateAvailable(trigger: unknown, channel: unknown, options: ReadonlyArray<unknown> | null | undefined, loaded: boolean): boolean {
  return loaded && numberOrNull(trigger) !== null && numberOrNull(channel) !== null && (options ?? []).length === 0;
}

/** Sửa mà chưa nạp được bản đầy đủ ⇒ KHÔNG cho lưu; trả khoá câu báo, hoặc null khi được lưu. */
export function saveBlockedKey(isEdit: boolean, detailLoaded: boolean, hotelChanged: boolean, noTemplate: boolean): string | null {
  if (hotelChanged) return 'notification-rule.error.hotelChanged';
  if (isEdit && !detailLoaded) return 'notification-rule.error.detailMissing';
  return noTemplate ? 'notification-rule.noTemplate' : null;
}

export interface NotificationRuleFormValue {
  triggerCode?: unknown;
  channel?: unknown;
  templateId?: unknown;
  leadOffset?: unknown;
  sendAtTime?: unknown;
  isActive?: unknown;
  /** Mốc của bản vừa đọc lại (NGUYÊN chuỗi máy chủ) — gửi làm ExpectedUpdatedDate (A-140 C2). */
  expectedUpdatedDate?: unknown;
}

/** Cờ xác nhận gửi kèm — chỉ true sau khi người dùng bấm Xác nhận. */
export interface ConfirmFlags {
  warnings?: boolean;
}

/** Thân lệnh Thêm. Loại không dùng số nhắc / giờ gửi ⇒ gửi null (máy chủ đòi trống). */
export function buildCreatePayload(raw: NotificationRuleFormValue, flags: ConfirmFlags = {}) {
  return {
    triggerCode: numberOrNull(raw.triggerCode),
    channel: numberOrNull(raw.channel),
    templateId: numberOrNull(raw.templateId),
    leadOffset: numberOrNull(raw.leadOffset),
    sendAtTime: normalizeSendAt(raw.sendAtTime),
    isActive: raw.isActive === true,
    confirmWarnings: flags.warnings === true,
  };
}

/**
 * Thân lệnh Sửa — LUÔN gửi đủ trường (lessons #13): Loại / Kênh gửi lại nguyên (máy chủ từ chối nếu khác), `isActive` không phải bool ⇒ null (máy chủ đòi).
 */
export function buildEditPayload(raw: NotificationRuleFormValue, id: number, flags: ConfirmFlags = {}) {
  return {
    id,
    triggerCode: numberOrNull(raw.triggerCode),
    channel: numberOrNull(raw.channel),
    templateId: numberOrNull(raw.templateId),
    leadOffset: numberOrNull(raw.leadOffset),
    sendAtTime: normalizeSendAt(raw.sendAtTime),
    isActive: typeof raw.isActive === 'boolean' ? raw.isActive : null,
    expectedUpdatedDate: typeof raw.expectedUpdatedDate === 'string' ? raw.expectedUpdatedDate : null,   // thiếu ⇒ máy chủ từ chối, không lặng lẽ bỏ khoá
    confirmWarnings: flags.warnings === true,
  };
}

/** Bản quy tắc vừa đọc lại từ máy chủ trước khi Lưu (đủ các trường sửa được). */
export interface FreshRule {
  templateId?: number | null;
  leadOffset?: number | null;
  sendAtTime?: string | null;
  isActive?: boolean | null;
  createdDate?: unknown;
  updatedDate?: unknown;
}

/** Hàm làm gì: mốc khoá lạc quan của bản vừa đọc lại — `updatedDate`, chưa sửa lần nào thì `createdDate`; giữ NGUYÊN chuỗi máy chủ (không qua Date — mất độ chính xác dưới mili-giây). Trả về: chuỗi hoặc null. Không tác dụng phụ. */
export function freshStamp(fresh: FreshRule): string | null {
  const stamp = fresh.updatedDate ?? fresh.createdDate;
  return typeof stamp === 'string' && stamp !== '' ? stamp : null;
}

/**
 * Gộp giá trị form với bản VỪA ĐỌC LẠI (lessons #20): ô người dùng CHƯA chạm lấy giá trị mới của máy chủ (không bật lại / tắt lại quy tắc người khác vừa đổi, không đè mẫu / số nhắc người khác vừa sửa);
 * ô đã chạm giữ lựa chọn của người dùng. `touched` = tên các ô đã chạm.
 */
export function mergeWithFresh(raw: NotificationRuleFormValue, touched: ReadonlySet<string>, fresh: FreshRule): NotificationRuleFormValue {
  const pick = <K extends keyof FreshRule>(name: K, fromForm: unknown): unknown => (touched.has(name) ? fromForm : fresh[name] ?? null);
  return {
    ...raw,
    templateId: pick('templateId', raw.templateId),
    leadOffset: pick('leadOffset', raw.leadOffset),
    sendAtTime: pick('sendAtTime', raw.sendAtTime),
    isActive: pick('isActive', raw.isActive),
    expectedUpdatedDate: freshStamp(fresh),   // mốc của CHÍNH bản vừa đọc lại ⇒ máy chủ chặn khe giữa lúc đọc lại và lúc ghi (A-140 C2)
  };
}

/** Phong bì máy chủ đã đọc (phần luồng lưu cần). */
export interface SaveReply {
  ok: boolean;
  field?: string;
  message?: string;
}

/** So tên trường máy chủ trả (không phân biệt hoa thường). */
export function isField(field: unknown, name: string): boolean {
  return typeof field === 'string' && field.toLowerCase() === name.toLowerCase();
}

/** Máy chủ đòi xác nhận cảnh báo mà CHƯA gửi cờ ⇒ hỏi; còn lại (thành công, lỗi theo ô, hoặc cờ đã gửi mà vẫn bị đòi) ⇒ xong. */
export function needsWarningsConfirm(reply: SaveReply, flags: ConfirmFlags): boolean {
  return !reply.ok && isField(reply.field, FIELD_CONFIRM_WARNINGS) && !flags.warnings;
}

/** Hàm làm gì: máy chủ báo bản đang sửa đã bị người khác đổi (ERR-STATE, `Field = ExpectedUpdatedDate`) ⇒ hộp phải hiện dải «Nạp lại», không chỉ toast (A-145, khuôn notification-template). Không tác dụng phụ. */
export function isStaleReply(reply: SaveReply): boolean {
  return !reply.ok && isField(reply.field, FIELD_EXPECTED_UPDATED_DATE);
}

/** Việc có tác dụng phụ mà vòng lưu cần (màn cấp: gọi API, đọc phong bì, mở hộp cảnh báo). */
export interface SaveDeps<T> {
  send: (flags: ConfirmFlags) => Promise<T>;
  read: (response: T) => SaveReply;
  ask: (message: string | undefined) => Promise<boolean>;
}

/**
 * Vòng lưu có hỏi lại (R-14-02-9, -18): gửi → máy chủ đòi cờ thì hỏi MỘT hộp (nhiều câu cùng hộp), đồng ý thì gửi lại KÈM cờ; từ chối ⇒ không ghi.
 * Trả về `response` = phong bì cuối cho footer xử lý, hoặc null khi người dùng từ chối / phải nạp lại (`stale` = câu ERR-STATE của máy chủ ⇒ dải «Nạp lại»; A-145).
 */
export async function saveWithConfirmations<T>(deps: SaveDeps<T>): Promise<{ response: T | null; stale?: string }> {
  const first = await deps.send({});
  const reply = deps.read(first);
  if (isStaleReply(reply)) return { response: null, stale: reply.message ?? '' };
  if (!needsWarningsConfirm(reply, {})) return { response: first };
  if (!(await deps.ask(reply.message))) return { response: null };
  const second = await deps.send({ warnings: true });
  const secondReply = deps.read(second);
  return isStaleReply(secondReply) ? { response: null, stale: secondReply.message ?? '' } : { response: second };
}

/** Phản hồi Bật hàng loạt (status + field) cần hỏi cảnh báo? Cùng điều kiện với `needsWarningsConfirm`. */
export function bulkNeedsConfirm(reply: SaveReply): boolean {
  return needsWarningsConfirm(reply, {});
}

/**
 * Hàm làm gì: có được GỬI lệnh ghi / xoá nữa không — hộp / trang đã đóng ⇒ 'closed'; khách sạn đã đổi sau khi mở ⇒ 'hotelChanged' (khoá đúng khách sạn cũ, lessons #25); còn lại null. Không tác dụng phụ.
 */
export function writeGuard(state: { closed: boolean; hotelChanged: boolean }): 'closed' | 'hotelChanged' | null {
  return state.hotelChanged ? 'hotelChanged' : state.closed ? 'closed' : null;
}

/** Hàm làm gì: sau hộp cảnh báo của Bật hàng loạt, chỉ gửi lại kèm cờ khi người dùng Xác nhận VÀ trang chưa đóng VÀ chưa đổi khách sạn. Không tác dụng phụ. */
export function canSendConfirmedBulk(answeredYes: boolean, state: { closed: boolean; turnMatches: boolean }): boolean {
  return answeredYes && !state.closed && state.turnMatches;
}

/** Dòng đăng ký của module khác: chỉ đọc — không nút Sửa, bấm đúp không mở hộp (R-14-02-16). */
export function isEditable(row: { isRegistered?: boolean | null } | null | undefined): boolean {
  return !!row && row.isRegistered !== true;
}

/** Tên hiện ở bảng kết quả hàng loạt và hộp xoá: «Loại — Kênh». */
export function ruleDisplayName(row: { triggerName?: string; triggerCodeText?: string; channelName?: string; id?: number }): string {
  const name = row.triggerName || row.triggerCodeText || String(row.id ?? '');
  return row.channelName ? `${name} — ${row.channelName}` : name;
}
