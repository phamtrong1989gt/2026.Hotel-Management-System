// report-copy.dialog.sample.component.ts — BẢN MẪU «Sao chép báo cáo»: mã mới (a-z 0-9 -), tên, loại + tham số đặt sẵn SINH TỪ cùng định nghĩa tham số với thanh lọc.
import { AfterViewInit, ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom, of } from 'rxjs';
import { AppCommonService } from '@core/services/app.common.service';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { SharedModule } from '@ui/shared.module';
import { ReportParamFieldsComponent } from '../report-view/parts/report-param-fields.component';
import { buildParamForm, readPreset } from '../report-view/parts/report-param-form';
import type { ReportCategory, ReportItem, ReportParam, ReportValue } from '../report-view/parts/report.model';
import { SAMPLE_TODAY } from '../report-view/report-view.sample-data';
import { ReportCopyFieldsComponent } from './parts/report-copy-fields.component';

export interface ReportCopyData {
  command: null;
  source: ReportItem;
  categories: ReportCategory[];
  datasetName: string;
  params: ReportParam[];
  /** Mã đã dùng (kiểm trùng tại ô). */
  codes: string[];
  add: (report: Pick<ReportItem, 'code' | 'name' | 'categoryId' | 'order' | 'description'> & { preset: Record<string, ReportValue> }) => void;
  /** Chỉ bản mẫu: mở sẵn hộp đang lỗi để xem cách báo lỗi trên ô. */
  invalid?: boolean;
}

@Component({
  selector: 'app-report-copy-dialog-sample',
  standalone: true,
  imports: [SharedModule, ReportParamFieldsComponent, ReportCopyFieldsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-copy.dialog.sample.component.html',
})
export class ReportCopyDialogSampleComponent implements AfterViewInit {
  readonly data = inject<ReportCopyData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ReportCopyDialogSampleComponent>);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);

  readonly presetForm = buildParamForm(this.data.params, this.data.source.preset, SAMPLE_TODAY, 'preset');
  readonly form = inject(FormBuilder).group({
    code: ['', [Validators.required, Validators.maxLength(64), patternWithMessage(/^[a-z0-9-]+$/, 'report-manage.codeRule'), (c: AbstractControl) => this.uniqueCode(c)]],
    name: ['', [Validators.required, notBlank, Validators.maxLength(200)]],
    categoryId: [this.data.source.categoryId, [Validators.required]],
    order: [this.data.source.order + 1, [Validators.min(0), Validators.max(9999)]],
    description: [this.data.source.description, [Validators.maxLength(500)]],
    preset: this.presetForm,
  });
  readonly options = inject(AppCommonService).getAllControlOptions(this.form, 'report-manage');

  readonly saveApi = () => {
    const v = this.form.getRawValue();
    this.data.add({
      code: v.code ?? '',
      name: (v.name ?? '').trim(),
      categoryId: v.categoryId ?? 0,
      order: Number(v.order ?? 0),
      description: (v.description ?? '').trim(),
      preset: readPreset(this.presetForm, this.data.params),
    });
    this.form.markAsPristine();
    return of({ status: true, message: this.translate.instant('report-manage.copy.saved') as string });
  };

  ngAfterViewInit(): void {
    if (!this.data.invalid) return;
    queueMicrotask(() => {
      this.form.patchValue({ code: 'Doanh Thu Mới', name: '' });
      this.form.markAllAsTouched();
    });
  }

  readonly canClose = async (): Promise<boolean> => !this.form.dirty || firstValueFrom(confirmDiscard(this.dialog, this.translate));
  readonly closeFn = (): void => this.ref.close();

  readonly footerClose = (result?: unknown): void => {
    if (result) {
      this.ref.close(result);
      return;
    }
    void this.canClose().then((ok) => { if (ok) this.ref.close(); });
  };

  private uniqueCode(control: AbstractControl): ValidationErrors | null {
    return this.data.codes.includes(String(control.value ?? '')) ? { taken: { messageKey: 'report-manage.codeExists' } } : null;
  }
}
