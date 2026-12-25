// report-draft.ts — hàm thuần của màn «Tạo báo cáo»: dòng tham số, đọc `@tên` trong câu truy vấn, đổi dòng thành tham số của hàng ô lọc.
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { paramControlNames } from '../../report-view/parts/report-param-form';
import type { ReportOption, ReportParam, ReportParamType, ReportValue } from '../../report-view/parts/report.model';

export interface ParamRow {
  name: string;
  label: string;
  type: ReportParamType;
  required: boolean;
  /** Mặc định dạng chữ; giá trị không hợp với kiểu thì bỏ qua. */
  def: string;
  /** Kiểu danh sách chọn: câu truy vấn trả (giá trị, tên hiển thị). */
  optionsQuery: string;
  /** Do đọc từ câu truy vấn mà có; chưa sửa gì thì tự bỏ khi truy vấn không còn dùng. */
  auto: boolean;
}

export type ParamRowForm = FormGroup<{ [K in keyof ParamRow]: FormControl<ParamRow[K]> }>;

/** Tên tham số SQL: chữ đầu, rồi chữ / số / gạch dưới. */
export const PARAM_NAME = /^[A-Za-z][A-Za-z0-9_]{0,63}$/;

export function newParamRow(value: Partial<ParamRow> = {}): ParamRowForm {
  const of = <T>(v: T, required = false) => new FormControl<T>(v, { nonNullable: true, validators: required ? [Validators.required] : [] });
  return new FormGroup({
    name: new FormControl(value.name ?? '', { nonNullable: true, validators: [Validators.required, Validators.pattern(PARAM_NAME)] }),
    label: of(value.label ?? '', true),
    type: of<ReportParamType>(value.type ?? 'text'),
    required: of(value.required ?? false),
    def: of(value.def ?? ''),
    optionsQuery: of(value.optionsQuery ?? ''),
    auto: of(value.auto ?? false),
  });
}

/** Tên tham số SQL mà một dòng cung cấp (khoảng ngày = hai tên `…From` / `…To`). */
export function sqlNames(row: ParamRowForm): string[] {
  const { name, type } = row.getRawValue();
  return name ? paramControlNames({ name, type, label: '', required: false }) : [];
}

/** Tên `@x` dùng trong truy vấn, bỏ chuỗi '…', chú thích và biến hệ thống `@@…`; SQL không phân biệt hoa thường. */
export function queryParamNames(query: string): string[] {
  const code = query.replace(/'(?:[^']|'')*'|--[^\n]*|\/\*[\s\S]*?\*\//g, ' ');
  const names = new Map<string, string>();
  for (const [, name] of code.matchAll(/(?<!@)@([A-Za-z_][A-Za-z0-9_]*)/g)) {
    if (!names.has(name.toLowerCase())) names.set(name.toLowerCase(), name);
  }
  return [...names.values()];
}

export function guessType(name: string): ReportParamType {
  if (/ngay|date|day/i.test(name)) return 'date';
  return /(id|loai)/i.test(name) ? 'select' : 'text';
}

function defaultValue(row: ParamRow): ReportValue | undefined {
  switch (row.type) {
    case 'date': return row.def === 'today' || row.def === 'month-start' ? row.def : undefined;
    case 'date-range': return row.def === 'month-to-date' ? row.def : undefined;
    case 'checkbox': return row.def === 'true';
    case 'number': return row.def.trim() && Number.isFinite(Number(row.def)) ? Number(row.def) : undefined;
    case 'text': return row.def || undefined;
    default: return undefined;
  }
}

/** Dòng hợp lệ và không trùng tên → tham số cho hàng ô lọc (đúng khối mà người xem sẽ thấy). */
export function toReportParams(rows: readonly ParamRowForm[], options: ReportOption[]): ReportParam[] {
  const seen = new Set<string>();
  return rows.flatMap((form) => {
    const row = form.getRawValue();
    const names = sqlNames(form).map((n) => n.toLowerCase());
    if (!PARAM_NAME.test(row.name) || names.some((n) => seen.has(n))) return [];
    names.forEach((n) => seen.add(n));
    return [{
      name: row.name,
      label: row.label || row.name,
      type: row.type,
      required: row.type !== 'checkbox' && row.required,
      defaultValue: defaultValue(row),
      options: row.type === 'select' ? options : undefined,
    }];
  });
}
