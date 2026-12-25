// report-param-editor.component.ts — danh sách tham số sửa được: thêm (một ô hoặc «từ ngày – đến ngày»), đổi kiểu / mặc định, đổi thứ tự ô lọc, xoá.
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { FormArray } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { newParamRow, sqlNames } from './report-draft';
import type { ParamRowForm } from './report-draft';

type RowFields = Record<'name' | 'label' | 'type' | 'required' | 'def' | 'optionsQuery', ControlOptions>;

@Component({
  selector: 'app-report-param-editor',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-param-editor.component.html',
  styleUrl: './report-param-editor.component.scss',
})
export class ReportParamEditorComponent {
  private readonly translate = inject(TranslateService);

  readonly rows = input.required<FormArray<ParamRowForm>>();
  /** Tên `@x` (chữ thường) đang có trong câu truy vấn. */
  readonly used = input.required<ReadonlySet<string>>();

  private readonly fields = new WeakMap<ParamRowForm, RowFields>();

  readonly types = this.choices('type', ['date-range', 'date', 'select', 'number', 'text', 'checkbox']);
  readonly dateDefaults = this.choices('default', ['today', 'month-start']);
  readonly rangeDefaults = this.choices('default', ['month-to-date']);
  readonly flagDefaults = this.choices('default', ['true']);

  co(row: ParamRowForm): RowFields {
    let found = this.fields.get(row);
    if (!found) {
      const of = (key: keyof RowFields, required = false) => new ControlOptions({ form: row, key, label: `report-create.param.${key}`, required });
      found = { name: of('name', true), label: of('label', true), type: of('type'), required: of('required'), def: of('def'), optionsQuery: of('optionsQuery', true) };
      this.fields.set(row, found);
    }
    return found;
  }

  usage(row: ParamRowForm): string { return sqlNames(row).map((n) => `@${n}`).join(', '); }
  unused(row: ParamRowForm): boolean { return sqlNames(row).some((n) => !this.used().has(n.toLowerCase())); }

  add(): void {
    this.rows().push(newParamRow({ name: this.freeName('thamSo'), type: 'text' }));
  }

  /** Cặp «Từ ngày – Đến ngày»: một ô lọc, hai tham số. Dòng tự nhận trùng tên (chưa sửa) được gộp vào cặp này. */
  addRange(): void {
    const rows = this.rows();
    const row = newParamRow({ name: this.freeName('ngay'), label: this.translate.instant('report-create.param.rangeLabel') as string, type: 'date-range', required: true, def: 'month-to-date' });
    const covered = new Set(sqlNames(row).map((n) => n.toLowerCase()));
    for (let i = rows.length - 1; i >= 0; i--) {
      const other = rows.at(i);
      if (other.controls.auto.value && other.pristine && sqlNames(other).some((n) => covered.has(n.toLowerCase()))) rows.removeAt(i);
    }
    rows.push(row);
  }

  move(index: number, step: 1 | -1): void {
    const rows = this.rows();
    const row = rows.at(index);
    rows.removeAt(index, { emitEvent: false });
    rows.insert(index + step, row);
  }

  remove(index: number): void { this.rows().removeAt(index); }

  private freeName(base: string): string {
    const taken = new Set(this.rows().controls.map((r) => r.controls.name.value.toLowerCase()));
    let name = base;
    for (let i = 2; taken.has(name.toLowerCase()); i++) name = `${base}${i}`;
    return name;
  }

  private choices(group: 'type' | 'default', ids: string[]): { id: string; name: string }[] {
    return ids.map((id) => ({ id, name: this.translate.instant(`report-create.${group}.${id}`) as string }));
  }
}
