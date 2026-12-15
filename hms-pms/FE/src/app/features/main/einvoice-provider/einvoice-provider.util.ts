// einvoice-provider.util.ts — HÀM THUẦN của trang «Cấu hình hoá đơn điện tử» và hộp cấu hình (F-09-04; không Angular / DOM; test node `scripts/tests/einvoice-provider-util.test.mjs`):
// giữ / thay / xoá khoá (R-09-04-9), ô khoá khi dòng đã dùng (R-09-04-16), payload đủ trường (kèm mốc đối chiếu), dấu nội dung KHÔNG chứa giá trị khoá, thiết lập, bảng khả năng (5 nhóm theo việc), trạng thái hiệu lực.

import {
  ACCOUNT_TAX_CODE_KEY, EINVOICE_ENVIRONMENT, EINVOICE_SETTING_RANGES, EINVOICE_TEST_ONLY_PROVIDERS,
  type CreateEInvoiceProviderPayload, type EInvoiceProviderAdapterDTO, type EInvoiceProviderCapabilityDTO, type EInvoiceProviderConfigDTO, type EInvoiceProviderConfigDetailDTO, type EInvoiceProviderFormValues,
  type EInvoiceProviderKeyInput, type EInvoiceSettingValuesDTO, type EditEInvoiceProviderPayload, type EditEInvoiceSettingPayload,
} from './einvoice-provider.model';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';

/** Tiền tố control của khoá riêng trong form phẳng (để máy chủ đặt lỗi đúng ô). */
export const KEY_CONTROL_PREFIX = 'key_';

/** Tên control của một khoá riêng. */
export const keyControlName = (keyName: string): string => `${KEY_CONTROL_PREFIX}${keyName}`;

/** Chữ đã bỏ khoảng trắng; không phải chữ ⇒ ''. */
export function textOf(v: unknown): string {
  return typeof v === 'string' ? v.trim() : v === null || v === undefined ? '' : String(v).trim();
}

/** Số nguyên hoặc null (ô trống / chữ lạ KHÔNG thành 0). */
export function intOrNull(v: unknown): number | null {
  if (v === null || v === undefined || (typeof v === 'string' && v.trim() === '')) return null;
  const n = Number(v);
  return Number.isInteger(n) ? n : null;
}

/** Giá trị ô ngày giờ gửi đi: chuỗi giữ NGUYÊN (mốc máy chủ trả / «yyyy-MM-dd HH:mm:ss» của ô); Date ⇒ «yyyy-MM-dd HH:mm:ss» giờ máy; trống ⇒ null. */
export function momentValue(v: unknown): string | null {
  if (v instanceof Date) {
    if (Number.isNaN(v.getTime())) return null;
    const p = (n: number) => String(n).padStart(2, '0');
    return `${v.getFullYear()}-${p(v.getMonth() + 1)}-${p(v.getDate())} ${p(v.getHours())}:${p(v.getMinutes())}:${p(v.getSeconds())}`;
  }
  const text = textOf(v);
  return text === '' ? null : text;
}

/** Phần «yyyy-MM-dd HH:mm» của một mốc (giờ Việt Nam, không đổi múi giờ); không đọc được ⇒ ''. */
export function minuteOf(v: unknown): string {
  const match = /^(\d{4}-\d{2}-\d{2})[T ](\d{2}:\d{2})/.exec(momentValue(v) ?? '');
  return match ? `${match[1]} ${match[2]}` : '';
}

/** Thời điểm hiện tại cắt tới phút — giá trị điền sẵn «Hiệu lực từ» của hộp Thêm (UI-09-04-6). */
export function nowMinute(now: Date): string {
  return momentValue(new Date(now.getFullYear(), now.getMonth(), now.getDate(), now.getHours(), now.getMinutes(), 0)) as string;
}

/**
 * Giá trị gán vào ô «ct-datetime»: ô CHỈ đọc chuỗi ISO có «T» («yyyy-MM-ddTHH:mm:ss»); chuỗi dùng dấu cách hiện TRỐNG. Trống ⇒ null; đã có «T» ⇒ giữ nguyên.
 * Chỉ đổi dạng chuỗi để ô hiện đúng — phút và giây giữ nguyên; `minuteOf` / `momentValue` đọc được cả hai dạng nên dấu ý định (R-09-04-33) không đổi.
 */
export function toPickerMoment(v: unknown): string | null {
  const text = momentValue(v);
  return text === null ? null : text.replace(' ', 'T');
}

/** «Hiệu lực đến» phải sau «Hiệu lực từ»; thiếu một đầu ⇒ hợp lệ. */
export function isRangeInvalid(from: unknown, to: unknown): boolean {
  const a = minuteOf(from);
  const b = minuteOf(to);
  return a !== '' && b !== '' && b <= a;
}

/**
 * Giá trị gửi lên của MỘT khoá (R-09-04-9): đã bấm «Xoá giá trị» ⇒ `""`; có gõ ⇒ chữ đã bỏ khoảng trắng; để trống hoặc chỉ khoảng trắng ⇒ `null` (giữ).
 * `""` CHỈ phát sinh từ nút «Xoá giá trị» — ô trống không bao giờ thành xoá.
 */
export function secretToSend(typed: unknown, cleared: boolean): string | null {
  if (cleared) return '';
  const text = textOf(typed);
  return text === '' ? null : text;
}

/** Khoá bắt buộc đang THIẾU (khoá nút Lưu — R-09-04-6 / 7): không đã đặt (hoặc giá trị cũ không còn tính) mà ô trống, hoặc đã đánh dấu xoá. */
export function isSecretMissing(state: { required: boolean; storedSet: boolean; storedCounts: boolean; typed: unknown; cleared: boolean }): boolean {
  if (!state.required) return false;
  if (state.cleared) return true;
  return textOf(state.typed) === '' && !(state.storedSet && state.storedCounts);
}

/** Bộ chuyển đổi theo mã (đúng chữ). */
export function adapterOf(adapters: readonly EInvoiceProviderAdapterDTO[], code: unknown): EInvoiceProviderAdapterDTO | null {
  const text = textOf(code);
  return adapters.find((a) => a.providerCode === text) ?? null;
}

/** Bộ chuyển đổi chỉ dùng với nhãn Thử (bộ giả lập SIMULATOR — so đúng chữ như máy chủ). */
export function isTestOnlyProvider(code: unknown): boolean {
  return EINVOICE_TEST_ONLY_PROVIDERS.includes(textOf(code));
}

/** Nhà cung cấp `code` có chọn được cùng môi trường `environment` không: bộ chỉ dùng thử + Thật ⇒ không (SIMULATOR_REAL_ENVIRONMENT — máy chủ vẫn chặn khi lưu); môi trường chưa chọn ⇒ được. */
export function isProviderAllowed(code: unknown, environment: unknown): boolean {
  return !(isTestOnlyProvider(code) && intOrNull(environment) === EINVOICE_ENVIRONMENT.That);
}

/**
 * Mục ô «Nhà cung cấp»: các bộ đã cài theo thứ tự máy chủ trả (bộ giả lập đứng cuối); dòng đang sửa mang mã không còn bộ thì thêm chính mã đó (R-09-04-23).
 * Môi trường = Thật ⇒ bỏ bộ chỉ dùng thử (kể cả khi là mã của dòng đang sửa — hộp xoá chọn khi đổi sang Thật).
 */
export function providerOptions(adapters: readonly EInvoiceProviderAdapterDTO[], currentCode?: string | null, environment?: unknown): { id: string; name: string }[] {
  const codes = adapters.map((a) => a.providerCode);
  const current = textOf(currentCode);
  if (current !== '' && !codes.includes(current)) codes.push(current);
  return codes.filter((c) => isProviderAllowed(c, environment)).map((c) => ({ id: c, name: c }));
}

/** Một ô khoá riêng của hộp. */
export interface KeyFieldState {
  keyName: string;
  required: boolean;
  defaultValue: string | null;
  isSet: boolean;
  locked: boolean;
  canClear: boolean;
}

/**
 * Các ô khoá riêng cho nhà cung cấp đang chọn (R-09-04-7, -9): cùng nhà cung cấp với dòng đang lưu ⇒ trạng thái của máy chủ; hộp Thêm hoặc ĐỔI nhà cung cấp ⇒ không có gì «đã đặt» (giá trị cũ không còn tính).
 */
export function keyFields(adapter: EInvoiceProviderAdapterDTO | null, detail: EInvoiceProviderConfigDetailDTO | null): KeyFieldState[] {
  if (!adapter) return [];
  const same = !!detail && detail.providerCode === adapter.providerCode;
  return adapter.keys.map((k) => {
    const stored = same ? detail!.keys.find((x) => x.keyName === k.keyName) : undefined;
    return {
      keyName: k.keyName, required: k.isRequired, defaultValue: k.defaultValue ?? null,
      isSet: !!stored?.isSet, locked: !!stored?.isLocked, canClear: !!stored?.canClear,
    };
  });
}

/** Giá trị cũ còn được tính không: đang sửa và KHÔNG đổi nhà cung cấp. */
export function storedValuesCount(detail: EInvoiceProviderConfigDetailDTO | null, providerCode: unknown): boolean {
  return !!detail && detail.providerCode === textOf(providerCode);
}

/** Giá trị điền sẵn của ô khoá khi giá trị cũ không tính (mặc định của nhà cung cấp — vd CustomerCode «KVL»); còn tính thì để TRỐNG (trống = giữ). */
export function prefillOf(field: KeyFieldState, storedCounts: boolean): string | null {
  return storedCounts ? null : field.defaultValue;
}

/** Có cho nút «Xoá giá trị» của khoá bí mật: sửa, còn tính giá trị cũ, đã đặt và bộ không bắt buộc (R-09-04-9). */
export function canClearSecret(detail: EInvoiceProviderConfigDetailDTO | null, adapter: EInvoiceProviderAdapterDTO | null, providerCode: unknown): boolean {
  return storedValuesCount(detail, providerCode) && !!detail!.hasApiSecret && !(adapter?.requiresSecret ?? detail!.requiresSecret);
}

/** Trạng thái cạnh một dòng của bảng «Tài khoản và khoá»: «Chưa có gì để so» (hộp Thêm / đổi nhà cung cấp) · «Sẽ xoá khi lưu» · «Đã có hoá đơn» · «Đã đặt» · «Chưa đặt». */
export type CredentialStatus = 'none' | 'set' | 'notSet' | 'willClear' | 'locked';

/**
 * Trạng thái của MỘT dòng khoá: đã bấm «Xoá giá trị» ⇒ `willClear`; giá trị cũ không còn tính (hộp Thêm / đổi nhà cung cấp) ⇒ `none` (không hiện «Chưa đặt» từng dòng — UI-09-04-13);
 * còn tính thì ô bị khoá vì hoá đơn đã dùng ⇒ `locked`, đã đặt ⇒ `set`, còn lại ⇒ `notSet`.
 */
export function credentialStatus(state: { storedCounts: boolean; isSet: boolean; locked: boolean; cleared: boolean }): CredentialStatus {
  if (state.cleared) return 'willClear';
  if (!state.storedCounts) return 'none';
  return state.locked ? 'locked' : state.isSet ? 'set' : 'notSet';
}

/** Control bị khoá theo `lockedFields` của máy chủ (R-09-04-16): tên thuộc tính lệnh ⇒ tên control; khoá riêng `AccountTaxCode` ⇒ `key_AccountTaxCode`. */
export function lockedControls(lockedFields: readonly string[] | null | undefined): string[] {
  const names: Record<string, string> = {
    ProviderCode: 'providerCode', TemplateNo: 'templateNo', SeriesSymbol: 'seriesSymbol', EffectiveFrom: 'effectiveFrom',
    [ACCOUNT_TAX_CODE_KEY]: keyControlName(ACCOUNT_TAX_CODE_KEY),
  };
  return (lockedFields ?? []).map((f) => names[f]).filter((x): x is string => !!x);
}

/** Thân lệnh Thêm: đủ trường; khoá gửi theo danh sách của bộ chuyển đổi đang chọn (giá trị của bộ khác đã bỏ). */
export function buildCreatePayload(
  raw: EInvoiceProviderFormValues, fields: readonly KeyFieldState[], cleared: ReadonlySet<string>, requestId: string, confirmCloseConfigId: number | null = null,
): CreateEInvoiceProviderPayload {
  const keys: EInvoiceProviderKeyInput[] = fields.map((f) => ({
    keyName: f.keyName, value: secretToSend(raw[keyControlName(f.keyName)], cleared.has(keyControlName(f.keyName))),
  }));
  const username = textOf(raw.apiUsername);
  return {
    providerCode: textOf(raw.providerCode),
    templateNo: textOf(raw.templateNo),
    seriesSymbol: textOf(raw.seriesSymbol),
    apiEndpoint: textOf(raw.apiEndpoint),
    apiUsername: username === '' ? null : username,
    apiSecret: secretToSend(raw.apiSecret, cleared.has('apiSecret')),
    keys,
    environmentLabel: intOrNull(raw.environmentLabel),
    effectiveFrom: momentValue(raw.effectiveFrom),
    confirmCloseConfigId,
    requestId,
  };
}

/** Thân lệnh Sửa: như Thêm + trạng thái, mốc đối chiếu CHÉP NGUYÊN từ bản chi tiết đang mở (`expectedIsActive`, `expectedEffectiveTo`, `expectedUpdatedDate` — A-140 C2) và cờ xác nhận xoá giá trị. */
export function buildEditPayload(
  raw: EInvoiceProviderFormValues, fields: readonly KeyFieldState[], cleared: ReadonlySet<string>, requestId: string,
  detail: EInvoiceProviderConfigDetailDTO, confirmRemoveValues = false,
): EditEInvoiceProviderPayload {
  const { confirmCloseConfigId: _unused, ...common } = buildCreatePayload(raw, fields, cleared, requestId);
  return {
    ...common,
    id: detail.id,
    isActive: raw.isActive === true,
    effectiveTo: momentValue(raw.effectiveTo),
    expectedIsActive: detail.isActive,
    expectedEffectiveTo: detail.effectiveTo ?? null,
    expectedUpdatedDate: detail.updatedDate ?? detail.createdDate ?? null,   // chuỗi NGUYÊN của máy chủ, không qua Date (mất độ chính xác dưới mili-giây)
    confirmRemoveValues,
  };
}

/** Dấu của «Hiệu lực từ» còn nguyên giá trị điền sẵn. */
export const PREFILLED_FROM = 'default';

/** Việc làm với một giá trị bí mật — dùng trong dấu nội dung THAY cho giá trị. */
const actionOf = (v: string | null): 'keep' | 'clear' | 'replace' => (v === null ? 'keep' : v === '' ? 'clear' : 'replace');

/**
 * Dấu nội dung của một lần gửi để chọn `requestId`: trường không bí mật đã chuẩn hoá + VIỆC LÀM với từng khoá (giữ / xoá / thay). KHÔNG BAO GIỜ chứa giá trị khoá (dấu được ghi vào kho trình duyệt).
 * Không gồm cờ xác nhận (cùng một ý định) và mốc đối chiếu (đổi do chính lần ghi trước).
 * `prefilledFrom` = «Hiệu lực từ» hộp Thêm điền sẵn: người dùng không đổi thì dấu ghi hằng `PREFILLED_FROM` — đóng / mở lại ở phút khác rồi nhập y hệt vẫn là CÙNG ý định (không thêm dòng thứ hai).
 */
export function providerFingerprint(payload: CreateEInvoiceProviderPayload | EditEInvoiceProviderPayload, prefilledFrom: string | null = null): string {
  const edit = 'id' in payload ? payload : null;
  const from = minuteOf(payload.effectiveFrom);
  return JSON.stringify([
    edit?.id ?? 0, payload.providerCode, payload.templateNo, payload.seriesSymbol, payload.apiEndpoint, payload.apiUsername, payload.environmentLabel,
    prefilledFrom !== null && from === minuteOf(prefilledFrom) ? PREFILLED_FROM : from,
    edit ? edit.isActive : null, edit ? minuteOf(edit.effectiveTo) : null,
    actionOf(payload.apiSecret), payload.keys.map((k) => [k.keyName, actionOf(k.value)]),
  ]);
}

/** Lệnh có mang giá trị bí mật MỚI không (không so được với bản máy chủ giữ). */
export function carriesSecret(payload: CreateEInvoiceProviderPayload | EditEInvoiceProviderPayload): boolean {
  return actionOf(payload.apiSecret) === 'replace' || payload.keys.some((k) => actionOf(k.value) === 'replace');
}

/** Bản ghi máy chủ trả có khớp phần không bí mật vừa gửi không. */
export function matchesItem(item: EInvoiceProviderConfigDTO | null | undefined, payload: CreateEInvoiceProviderPayload | EditEInvoiceProviderPayload): boolean {
  if (!item) return false;
  const base = item.providerCode === payload.providerCode && item.templateNo === payload.templateNo && item.seriesSymbol === payload.seriesSymbol
    && item.apiEndpoint === payload.apiEndpoint && (item.apiUsername ?? null) === payload.apiUsername && (item.environmentLabel ?? null) === payload.environmentLabel
    && minuteOf(item.effectiveFrom) === minuteOf(payload.effectiveFrom);
  return base && (!('id' in payload) || (item.isActive === payload.isActive && minuteOf(item.effectiveTo) === minuteOf(payload.effectiveTo)));
}

/**
 * Control hiện lỗi `server` dưới ô: ô chữ, ô mật khẩu và ô chọn «Môi trường» (ct-select-for-storage hiện khoá `server` từ 2026-11-22 — `@core/utils/server-field-error.util`;
 * lỗi SIMULATOR_REAL_ENVIRONMENT gắn field `EnvironmentLabel`, decisions #33). «Nhà cung cấp», ô ngày giờ hoặc trường không có control ⇒ `null`: câu của máy chủ lên ghi chú đầu thân
 * (đúng F-09-04 Giao diện M2 cho «nhà cung cấp chưa cài» và «khoảng hiệu lực trùng»).
 */
export function serverFieldControl(field: string, fields: readonly KeyFieldState[]): string | null {
  if (!field) return null;
  if (fields.some((f) => f.keyName === field)) return keyControlName(field);
  const name = field.charAt(0).toLowerCase() + field.slice(1);
  return ['templateNo', 'seriesSymbol', 'apiEndpoint', 'apiUsername', 'apiSecret', 'environmentLabel'].includes(name) ? name : null;
}

/** Trạng thái hiệu lực của một dòng trên lưới (R-09-04-11; `isEffective` do máy chủ tính). */
export type ConfigState = 'effective' | 'pending' | 'closed' | 'off';

/** Trạng thái hiển thị: tắt ⇒ `off`; máy chủ báo hiệu lực ⇒ `effective`; còn lại theo «Hiệu lực từ» so với hiện tại (`pending` / `closed`). */
export function configState(row: Pick<EInvoiceProviderConfigDTO, 'isActive' | 'isEffective' | 'effectiveFrom'>, now: Date): ConfigState {
  if (!row.isActive) return 'off';
  if (row.isEffective) return 'effective';
  return minuteOf(row.effectiveFrom) > minuteOf(now) ? 'pending' : 'closed';
}

/** Một nhóm của bảng khả năng (hộp M5/M6): khoá nhóm (khoá i18n `capGroup.<key>`), biểu tượng, và mã các khả năng của nhóm theo thứ tự hiện. */
export interface CapabilityGroupDef {
  key: string;
  icon: string;
  codes: readonly string[];
}

/** 5 nhóm THEO VIỆC (decisions #45; ánh xạ mã → nhóm ở FE, thuần trình bày). Mã lạ (bộ mới thêm khả năng) rơi nhóm «Khác» chứ không mất. */
export const CAPABILITY_GROUPS: readonly CapabilityGroupDef[] = [
  { key: 'issue', icon: 'send', codes: ['1', '2', '13', '16', '17', '20'] },
  { key: 'revise', icon: 'edit_note', codes: ['3a', '3b', '3c'] },
  { key: 'content', icon: 'receipt_long', codes: ['4', '5', '6', '7', '8', '9', '18'] },
  { key: 'party', icon: 'groups', codes: ['10', '11', '12', '15'] },
  { key: 'keys', icon: 'key', codes: ['14', '19'] },
];
const OTHER_CAPABILITY_GROUP: CapabilityGroupDef = { key: 'other', icon: 'more_horiz', codes: [] };

/**
 * Dựng mảng `ct-info` của hộp bảng khả năng (R-09-04-26, UI-09-04-9): mỗi nhóm một hàng tiêu đề rồi các khả năng của nhóm; nhóm không có khả năng nào thì bỏ.
 * Nhãn = tên khả năng (không số «(3a)»); mục «không có» hiện câu chung, chữ mờ; KHÔNG hiện mức bằng chứng. `groupTitle` dịch khoá nhóm; giá trị là chữ đã dịch (`isTranslate: false`).
 */
export function capabilityOptions(
  adapter: EInvoiceProviderAdapterDTO | null,
  groupTitle: (key: string) => string,
  notSupportedText: string,
): CtInfoOption[] {
  const all = adapter?.capabilities ?? [];
  const known = new Set(CAPABILITY_GROUPS.flatMap((g) => g.codes));
  const byGroup: [CapabilityGroupDef, EInvoiceProviderCapabilityDTO[]][] = [
    ...CAPABILITY_GROUPS.map((g): [CapabilityGroupDef, EInvoiceProviderCapabilityDTO[]] => [g, g.codes.map((code) => all.find((c) => c.code === code)).filter((c): c is EInvoiceProviderCapabilityDTO => !!c)]),
    [OTHER_CAPABILITY_GROUP, all.filter((c) => !known.has(c.code))],
  ];
  return byGroup.filter(([, items]) => items.length > 0).flatMap(([g, items]) => [
    { header: groupTitle(g.key), icon: g.icon, label: '', value: null, isTranslate: false } as CtInfoOption,
    ...items.map((c): CtInfoOption => ({
      label: c.name,
      value: c.isSupported === false ? notSupportedText : c.description,
      isTranslate: false,
      valueClass: c.isSupported === false ? 'g-text--muted' : undefined,
    })),
  ]);
}

/** Mô tả của một khả năng theo số (bảng nhỏ «Bộ chuyển đổi đã cài»). */
export function capabilityText(adapter: EInvoiceProviderAdapterDTO, code: string): string {
  return adapter.capabilities.find((c) => c.code === code)?.description ?? '—';
}

// ─── Thiết lập ───────────────────────────────────────────────────────────────

export const EINVOICE_SETTING_KEYS = [
  'maxLinesPerInvoice', 'maxOrdersPerInvoice', 'lateInvoiceWarnDays', 'maxIssueAttempts', 'retentionYears', 'sendBuyerIdToProvider',
] as const;

export type EInvoiceSettingKey = (typeof EINVOICE_SETTING_KEYS)[number];

export type EInvoiceSettingForm = Record<EInvoiceSettingKey, unknown>;

/** Giá trị form từ máy chủ. */
export function settingFormValues(dto: EInvoiceSettingValuesDTO): EInvoiceSettingForm {
  return {
    maxLinesPerInvoice: dto.maxLinesPerInvoice,
    maxOrdersPerInvoice: dto.maxOrdersPerInvoice,
    lateInvoiceWarnDays: dto.lateInvoiceWarnDays ?? null,
    maxIssueAttempts: dto.maxIssueAttempts,
    retentionYears: dto.retentionYears,
    sendBuyerIdToProvider: !!dto.sendBuyerIdToProvider,
  };
}

/** Chuỗi chuẩn của một ô thiết lập để so (trống khác 0; chữ không phải số giữ dấu `?`). */
function canonicalSetting(key: EInvoiceSettingKey, v: unknown): string {
  if (key === 'sendBuyerIdToProvider') return v === true ? '1' : '0';
  if (v === null || v === undefined || v === '') return '';
  const n = intOrNull(v);
  return n === null ? `?${String(v)}` : String(n);
}

/** Form khác bản đã lưu (so theo giá trị). */
export function isSettingChanged(current: EInvoiceSettingForm, saved: EInvoiceSettingForm | null): boolean {
  return !!saved && EINVOICE_SETTING_KEYS.some((k) => canonicalSetting(k, current[k]) !== canonicalSetting(k, saved[k]));
}

/** Trước khi Lưu (lessons #20): ô CHƯA đổi so với bản lúc nạp lấy giá trị mới của máy chủ; ô đã đổi giữ giá trị người dùng. */
export function mergeUntouchedSetting(current: EInvoiceSettingForm, loaded: EInvoiceSettingForm, fresh: EInvoiceSettingForm): EInvoiceSettingForm {
  const merged = { ...current };
  for (const key of EINVOICE_SETTING_KEYS) if (canonicalSetting(key, current[key]) === canonicalSetting(key, loaded[key])) merged[key] = fresh[key];
  return merged;
}

/** Thân lệnh thiết lập đủ bảy trường: ô trống ⇒ null (KHÔNG thành 0), công tắc luôn gửi. */
export function buildSettingPayload(v: EInvoiceSettingForm, requestId: string): EditEInvoiceSettingPayload {
  return {
    maxLinesPerInvoice: intOrNull(v.maxLinesPerInvoice),
    maxOrdersPerInvoice: intOrNull(v.maxOrdersPerInvoice),
    lateInvoiceWarnDays: intOrNull(v.lateInvoiceWarnDays),
    maxIssueAttempts: intOrNull(v.maxIssueAttempts),
    retentionYears: intOrNull(v.retentionYears),
    sendBuyerIdToProvider: v.sendBuyerIdToProvider === true,
    requestId,
  };
}

/** Dấu nội dung của lệnh thiết lập (không bí mật). */
export function settingFingerprint(v: EInvoiceSettingForm): string {
  return JSON.stringify(EINVOICE_SETTING_KEYS.map((k) => canonicalSetting(k, v[k])));
}

/** Miền của một ô số thiết lập (cho validator). */
export function settingRange(key: keyof typeof EINVOICE_SETTING_RANGES): { min: number; max: number } {
  return EINVOICE_SETTING_RANGES[key];
}

/** «dd/MM/yyyy HH:mm» từ mốc máy chủ; không đọc được ⇒ ''. */
export function displayMoment(v: unknown): string {
  const m = /^(\d{4})-(\d{2})-(\d{2}) (\d{2}:\d{2})$/.exec(minuteOf(v));
  return m ? `${m[3]}/${m[2]}/${m[1]} ${m[4]}` : '';
}

/** Lý do dừng vòng «Lưu thiết lập» sau một `await`: trang đã huỷ · khách sạn đã đổi · đang hỏi «Bỏ thay đổi?» (người dùng chưa quyết) — null = được đi tiếp. */
export type SettingSaveStop = 'destroyed' | 'hotelChanged' | 'asking' | null;

/**
 * Hàm làm gì: vòng «Lưu thiết lập» còn được đi tiếp (đọc lại / gộp / gửi PUT / đổ kết quả) không, xét SAU MỖI `await` (lessons #25, A-145 — dev chốt): trang đã huỷ ⇒ dừng im lặng;
 * khách sạn của thiết lập đang hiện (`shownHotel`, chụp lúc bấm Lưu) khác khách sạn hiện tại ⇒ dừng + báo `einvoice-provider.hotelChanged` (KHÔNG ghi giá trị của khách sạn cũ sang khách sạn mới);
 * hộp «Bỏ thay đổi?» đang mở ⇒ dừng im lặng. Thứ tự đúng như trên. Không tác dụng phụ.
 */
export function settingSaveStop(state: { destroyed: boolean; shownHotel: number | null | undefined; currentHotel: number | null | undefined; asking: boolean }): SettingSaveStop {
  if (state.destroyed) return 'destroyed';
  if (!sameHotel(state.shownHotel, state.currentHotel)) return 'hotelChanged';
  return state.asking ? 'asking' : null;
}
