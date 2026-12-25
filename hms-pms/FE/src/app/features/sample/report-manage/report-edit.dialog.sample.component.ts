// report-edit.dialog.sample.component.ts — BẢN MẪU «Sửa báo cáo»: tên, loại, thứ tự, trạng thái, mô tả. Mã / nguồn / bộ dữ liệu chỉ để đọc (báo cáo hệ thống không xoá, không đổi dữ liệu nguồn).
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom, of } from 'rxjs';
import { AppCommonService } from '@core/services/app.common.service';
import { notBlank } from '@core/utils/field-validators.util';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { SharedModule } from '@ui/shared.module';
import type { ReportCategory, ReportItem } from '../report-view/parts/report.model';
import { ReportEditFieldsComponent } from './parts/report-edit-fields.component';

export interface ReportEditData {
  command: { id: number };
  report: ReportItem;
  categories: ReportCategory[];
  datasetName: string;
  copiedFromName?: string;
  apply: (patch: Pick<ReportItem, 'name' | 'categoryId' | 'order' | 'active' | 'description'>) => void;
}

@Component({
  selector: 'app-report-edit-dialog-sample',
  standalone: true,
  imports: [SharedModule, ReportEditFieldsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-edit.dialog.sample.component.html',
})
export class ReportEditDialogSampleComponent {
  readonly data = inject<ReportEditData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ReportEditDialogSampleComponent>);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);

  readonly form = inject(FormBuilder).group({
    name: [this.data.report.name, [Validators.required, notBlank, Validators.maxLength(200)]],
    categoryId: [this.data.report.categoryId, [Validators.required]],
    order: [this.data.report.order, [Validators.min(0), Validators.max(9999)]],
    active: [this.data.report.active],
    description: [this.data.report.description, [Validators.maxLength(500)]],
  });
  readonly options = inject(AppCommonService).getAllControlOptions(this.form, 'report-manage');

  readonly info = [
    { label: 'report-manage.code', value: this.data.report.code, valueClass: 'g-text--mono' },
    { label: 'report-manage.source', value: this.translate.instant(`report-view.source.${this.data.report.source}`) as string },
    { label: 'report-manage.dataset', value: this.data.datasetName },
    ...(this.data.copiedFromName ? [{ label: 'report-manage.copiedFrom', value: this.data.copiedFromName }] : []),
  ];

  readonly saveApi = () => {
    const v = this.form.getRawValue();
    this.data.apply({ name: (v.name ?? '').trim(), categoryId: v.categoryId ?? 0, order: Number(v.order ?? 0), active: !!v.active, description: (v.description ?? '').trim() });
    this.form.markAsPristine();
    return of({ status: true, message: this.translate.instant('report-manage.saved') as string });
  };

  readonly canClose = async (): Promise<boolean> => !this.form.dirty || firstValueFrom(confirmDiscard(this.dialog, this.translate));

  /** × ở đầu hộp: `canClose` đã hỏi rồi mới gọi. */
  readonly closeFn = (): void => this.ref.close();

  /** Chân hộp: có kết quả (đã lưu) thì đóng; bấm «Đóng» thì hỏi nếu còn sửa dở. */
  readonly footerClose = (result?: unknown): void => {
    if (result) {
      this.ref.close(result);
      return;
    }
    void this.canClose().then((ok) => { if (ok) this.ref.close(); });
  };
}
