// report-permission.dialog.sample.component.ts — BẢN MẪU «Quyền xem» của một báo cáo HOẶC một loại: chọn vai trò. Danh sách của báo cáo thay danh sách của loại.
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, FormControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom, of } from 'rxjs';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { SharedModule } from '@ui/shared.module';
import type { ReportRole } from '../report-view/parts/report.model';
import { ReportRolePickerComponent } from './parts/report-role-picker.component';

export interface ReportPermissionData {
  command: { id: number };
  targetKind: 'report' | 'category';
  targetName: string;
  categoryName: string;
  roles: ReportRole[];
  /** Vai trò mà loại đang giới hạn (chỉ khi đích là báo cáo). */
  inherited: string[];
  /** Danh sách riêng của đích. */
  granted: string[];
  save: (codes: string[]) => void;
}

@Component({
  selector: 'app-report-permission-dialog-sample',
  standalone: true,
  imports: [SharedModule, ReportRolePickerComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-permission.dialog.sample.component.html',
})
export class ReportPermissionDialogSampleComponent {
  readonly data = inject<ReportPermissionData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ReportPermissionDialogSampleComponent>);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);

  readonly form = inject(FormBuilder).group({
    roles: new FormControl<string[]>([...this.data.granted]),
  });

  readonly info = [
    { label: this.data.targetKind === 'category' ? 'report-manage.category.name' : 'report-manage.name', value: this.data.targetName },
    ...(this.data.targetKind === 'report' ? [{ label: 'report-manage.categoryName', value: this.data.categoryName }] : []),
  ];

  readonly saveApi = () => {
    this.data.save(this.form.controls.roles.value ?? []);
    this.form.markAsPristine();
    return of({ status: true, message: this.translate.instant('report-manage.permission.saved') as string });
  };

  readonly canClose = async (): Promise<boolean> => !this.form.dirty || firstValueFrom(confirmDiscard(this.dialog, this.translate));
  readonly closeFn = (): void => this.ref.close();

  readonly footerClose = (result?: unknown): void => {
    if (result) {
      this.ref.close(result);
      return;
    }
    void this.canClose().then((ok) => { if (ok) this.ref.close(); });
  };
}
