// report-category.dialog.sample.component.ts — BẢN MẪU «Loại báo cáo»: thêm, đổi tên, đổi thứ tự, quyền xem theo loại, ngừng dùng. Không xoá; thay đổi có hiệu lực ngay.
import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroupDirective, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { notBlank } from '@core/utils/field-validators.util';
import { AppCommonService } from '@core/services/app.common.service';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import type { ReportCategory, ReportItem } from '../report-view/parts/report.model';
import { ReportCategoryTableComponent } from './parts/report-category-table.component';
import type { ReportCategoryRow } from './parts/report-category-table.component';

export interface ReportCategoryData {
  /** Sửa thẳng trên mảng này (bản mẫu: thay cho máy chủ). */
  categories: ReportCategory[];
  reports: () => readonly ReportItem[];
  openPermission: (category: ReportCategory) => void;
}

@Component({
  selector: 'app-report-category-dialog-sample',
  standalone: true,
  imports: [SharedModule, ReportCategoryTableComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-category.dialog.sample.component.html',
})
export class ReportCategoryDialogSampleComponent {
  readonly data = inject<ReportCategoryData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ReportCategoryDialogSampleComponent>);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly form = inject(FormBuilder).group({
    name: ['', [Validators.required, notBlank, Validators.maxLength(100), (c: AbstractControl) => this.uniqueName(c)]],
  });
  readonly options = inject(AppCommonService).getAllControlOptions(this.form, 'report-manage.category');

  readonly rows = signal<ReportCategoryRow[]>(this.build());
  /** Loại vừa bị chặn ngừng dùng (còn báo cáo đang dùng) — luật của cả loại, không thuộc ô nào. */
  readonly blocked = signal<{ name: string; n: number } | null>(null);

  add(directive: FormGroupDirective): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      void focusFirstInvalid(this.element.nativeElement);
      return;
    }
    const list = this.data.categories;
    list.push({ id: Math.max(0, ...list.map((c) => c.id)) + 1, name: (this.form.controls.name.value ?? '').trim(), order: Math.max(0, ...list.map((c) => c.order)) + 1, active: true });
    directive.resetForm({ name: '' });
    this.refresh();
  }

  move({ id, step }: { id: number; step: -1 | 1 }): void {
    const sorted = [...this.data.categories].sort((a, b) => a.order - b.order);
    const index = sorted.findIndex((c) => c.id === id);
    const other = sorted[index + step];
    if (!other) return;
    [sorted[index].order, other.order] = [other.order, sorted[index].order];
    this.refresh();
  }

  rename({ id, name }: { id: number; name: string }): void {
    const category = this.find(id);
    if (category) category.name = name;
    this.refresh();
  }

  permission(id: number): void {
    const category = this.find(id);
    if (category) this.data.openPermission(category);
  }

  toggle(id: number): void {
    const category = this.find(id);
    if (!category) return;
    const using = this.rows().find((r) => r.id === id)?.using ?? 0;
    if (category.active && using > 0) {
      this.blocked.set({ name: category.name, n: using });
      return;
    }
    category.active = !category.active;
    this.refresh();
  }

  readonly closeFn = (): void => this.ref.close();

  private find(id: number): ReportCategory | undefined {
    return this.data.categories.find((c) => c.id === id);
  }

  private refresh(): void {
    this.blocked.set(null);
    this.rows.set(this.build());
  }

  private build(): ReportCategoryRow[] {
    const reports = this.data.reports();
    return [...this.data.categories].sort((a, b) => a.order - b.order).map((c) => {
      const mine = reports.filter((r) => r.categoryId === c.id);
      return { ...c, statusValue: c.active ? 1 : 0, total: mine.length, using: mine.filter((r) => r.active).length };
    });
  }

  private uniqueName(control: AbstractControl): ValidationErrors | null {
    const name = String(control.value ?? '').trim().toLocaleLowerCase('vi');
    return this.data.categories.some((c) => c.name.toLocaleLowerCase('vi') === name) ? { taken: { messageKey: 'report-manage.category.taken' } } : null;
  }
}
