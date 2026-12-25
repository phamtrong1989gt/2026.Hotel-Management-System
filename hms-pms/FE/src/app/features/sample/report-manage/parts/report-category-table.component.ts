// report-category-table.component.ts — khối HIỂN THỊ: bảng loại báo cáo (đổi thứ tự, đổi tên tại dòng, quyền xem, ngừng dùng / dùng lại). Chỉ phát sự kiện.
import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { ControlOptions } from '@core/models/app.model';
import { notBlank } from '@core/utils/field-validators.util';
import { cellPill } from '@ui/table/g-cell/cell.model';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';

export interface ReportCategoryRow {
  id: number;
  name: string;
  order: number;
  active: boolean;
  statusValue: number;
  total: number;
  using: number;
}

@Component({
  selector: 'app-report-category-table',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-category-table.component.html',
  styleUrl: './report-category-table.component.scss',
})
export class ReportCategoryTableComponent {
  private readonly translate = inject(TranslateService);
  readonly rows = input.required<readonly ReportCategoryRow[]>();

  readonly move = output<{ id: number; step: -1 | 1 }>();
  readonly rename = output<{ id: number; name: string }>();
  readonly permission = output<number>();
  readonly toggle = output<number>();

  readonly editingId = signal<number | null>(null);
  readonly renameForm = new FormGroup({ name: new FormControl('', { nonNullable: true, validators: [Validators.required, notBlank, Validators.maxLength(100)] }) });
  readonly nameOptions = new ControlOptions({ form: this.renameForm, key: 'name', label: 'report-manage.category.name', required: true, maxLength: 100 });

  readonly lastId = computed(() => this.rows().at(-1)?.id);
  readonly firstId = computed(() => this.rows().at(0)?.id);

  readonly columns: SimpleTableColumn<ReportCategoryRow>[] = [
    { key: 'order', label: 'report-manage.order', width: '84px' },
    { key: 'name', label: 'report-manage.category.name' },
    { key: 'total', label: 'report-manage.category.total', type: 'number', width: '96px' },
    {
      key: 'statusValue', label: 'report-manage.status', width: '140px',
      cell: cellPill({ 1: { text: this.translate.instant('report-manage.statuses.1') as string, icon: 'check_circle', color: 'success' }, 0: { text: this.translate.instant('report-manage.statuses.0') as string, icon: 'cancel', color: 'muted' } }),
    },
    { key: 'actions', label: 'base.action', hideLabel: true, width: '132px' },
  ];

  start(row: ReportCategoryRow): void {
    this.renameForm.reset({ name: row.name });
    this.editingId.set(row.id);
  }

  cancel(event?: Event): void {
    event?.stopPropagation();
    this.editingId.set(null);
  }

  apply(row: ReportCategoryRow): void {
    const control = this.renameForm.controls.name;
    const name = control.value.trim();
    const taken = this.rows().some((r) => r.id !== row.id && r.name.toLocaleLowerCase('vi') === name.toLocaleLowerCase('vi'));
    if (taken) control.setErrors({ taken: { messageKey: 'report-manage.category.taken' } });
    if (control.invalid || taken) {
      control.markAsTouched();
      return;
    }
    this.editingId.set(null);
    this.rename.emit({ id: row.id, name });
  }
}
