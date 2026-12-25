// report-param-form.ts — dựng FormGroup từ danh sách tham số (hàm thuần, dùng chung cho thanh lọc và phần «Tham số đặt sẵn» của hộp sao chép). Chuyển nguyên sang module lõi.
import { FormControl, FormGroup, Validators } from '@angular/forms';
import type { ReportParam, ReportValue } from './report.model';

/** `filter` = ô lọc lúc xem (giá trị đặt sẵn → mặc định, bắt buộc theo khai) · `preset` = đặt sẵn cho bản sao (để trống được, không bắt buộc). */
export type ReportParamMode = 'filter' | 'preset';

/** Đặt sẵn ô đúng / sai cần ba trạng thái: để người xem tự chọn · Có · Không. */
export const PRESET_FLAG = { viewer: 0, yes: 1, no: 2 } as const;

export function paramControlNames(param: ReportParam): string[] {
  return param.type === 'date-range' ? [`${param.name}From`, `${param.name}To`] : [param.name];
}

function parseDate(value: string): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

export function toIsoDate(value: Date): string {
  const two = (n: number): string => String(n).padStart(2, '0');
  return `${value.getFullYear()}-${two(value.getMonth() + 1)}-${two(value.getDate())}`;
}

function defaultOf(param: ReportParam, index: number, today: Date): Date | ReportValue {
  const value = param.defaultValue;
  const monthStart = new Date(today.getFullYear(), today.getMonth(), 1);
  if (param.type === 'date-range') return value === 'month-to-date' ? (index === 0 ? monthStart : today) : null;
  if (param.type === 'date') {
    if (value === 'today') return today;
    if (value === 'month-start') return monthStart;
    return typeof value === 'string' && value ? parseDate(value) : null;
  }
  if (param.type === 'checkbox') return value === true;
  if (param.type === 'select') return value ?? '';
  return value ?? null;
}

function initialValue(param: ReportParam, index: number, preset: Record<string, ReportValue>, today: Date, mode: ReportParamMode): Date | ReportValue {
  const key = paramControlNames(param)[index];
  const has = Object.prototype.hasOwnProperty.call(preset, key);
  if (mode === 'preset') {
    if (param.type === 'checkbox') return has ? (preset[key] ? PRESET_FLAG.yes : PRESET_FLAG.no) : PRESET_FLAG.viewer;
    if (!has) return param.type === 'select' ? '' : null;
  } else if (!has) {
    return defaultOf(param, index, today);
  }
  const value = preset[key];
  const isDate = param.type === 'date' || param.type === 'date-range';
  return isDate && typeof value === 'string' ? parseDate(value) : value;
}

export function buildParamForm(params: readonly ReportParam[], preset: Record<string, ReportValue> | undefined, today: Date, mode: ReportParamMode): FormGroup {
  const controls: Record<string, FormControl> = {};
  for (const param of params) {
    paramControlNames(param).forEach((key, index) => {
      const validators = mode === 'filter' && param.required && param.type !== 'checkbox' ? [Validators.required] : [];
      controls[key] = new FormControl(initialValue(param, index, preset ?? {}, today, mode), validators);
    });
  }
  return new FormGroup(controls);
}

/** Giá trị đặt sẵn để lưu: chỉ giữ ô có nhập; ô đúng / sai đổi từ ba trạng thái. */
export function readPreset(form: FormGroup, params: readonly ReportParam[]): Record<string, ReportValue> {
  const out: Record<string, ReportValue> = {};
  for (const param of params) {
    for (const key of paramControlNames(param)) {
      const value = form.get(key)?.value as Date | ReportValue | undefined;
      if (param.type === 'checkbox') {
        if (value === PRESET_FLAG.yes || value === PRESET_FLAG.no) out[key] = value === PRESET_FLAG.yes;
        continue;
      }
      if (value === null || value === undefined || value === '') continue;
      out[key] = value instanceof Date ? toIsoDate(value) : value;
    }
  }
  return out;
}
