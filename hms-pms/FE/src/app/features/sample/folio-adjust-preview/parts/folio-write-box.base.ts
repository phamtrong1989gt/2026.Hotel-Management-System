// parts/folio-write-box.base.ts — PHẦN LỚP chung của mọi hộp ghi đợt 1 (đóng hộp · hỏi khi đã nhập · câu xác nhận «việc · số tiền · nơi ghi»). Không giao diện: khung hộp ở `folio-write-shell`.
import { DestroyRef, Directive, inject } from '@angular/core';
import { FormBuilder, FormGroup } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { folioMoney } from '../../../main/folio/folio.util';
import type { SampleDialogData } from '../folio-sample.nav';
import type { FolioWriteCtx } from './folio-write.model';

@Directive()
export abstract class FolioWriteBoxBase<TData extends SampleDialogData> {
  protected readonly fb = inject(FormBuilder);
  protected readonly appCommon = inject(AppCommonService);
  protected readonly translate = inject(TranslateService);
  protected readonly dialog = inject(MatDialog);
  protected readonly destroyRef = inject(DestroyRef);
  protected readonly dialogRef = inject<MatDialogRef<unknown>>(MatDialogRef);
  readonly data = inject<TData>(MAT_DIALOG_DATA);

  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  /** Đang hỏi xác nhận: bỏ lần bấm thừa. */
  protected asking = false;
  readonly closeFn = (): void => this.dialogRef.close();

  /** Dấu × và nút «Đóng»: đã nhập gì thì hỏi trước. */
  readonly confirmClose = async (): Promise<boolean> =>
    !this.hasInput() || firstValueFrom(confirmDiscard(this.dialog, this.translate, { title: this.translate.instant('folio.postCols.discardTitle') }));

  /** Chân hộp gọi có kết quả khi lưu xong (đóng thẳng); không kết quả = bấm «Đóng». */
  readonly footerClose = (result?: unknown): void => {
    if (result != null) { this.closeFn(); return; }
    void this.confirmClose().then((ok) => { if (ok) this.closeFn(); });
  };

  /** Giá trị điền sẵn không tính là «đã nhập». */
  protected hasInput(): boolean { return !!this.form?.dirty; }

  money(value: number | null | undefined): string { return folioMoney(value); }

  /** Điền ca «đã nhập»: đặt giá trị như người ghi gõ (ô đổi thành dirty ⇒ đóng hộp thì hỏi). */
  protected typeIn(values: Record<string, unknown>): void {
    for (const [name, value] of Object.entries(values)) {
      const control = this.form.get(name)!;
      control.setValue(value);
      control.markAsDirty();
    }
  }

  /** Một mẫu xác nhận cho mọi hộp: «việc · số tiền · ghi vào … , Trang n» (khoá thật `folio.post.confirmLine`), nút xác nhận gọi đúng tên việc. */
  protected async confirmWrite(action: string, what: string, total: number, ctx: FolioWriteCtx, extra: string[] = [], title?: string): Promise<boolean> {
    const message = [this.translate.instant('folio.post.confirmLine', { service: what, total: folioMoney(total), target: ctx.folioLabel, page: ctx.page }), ...extra].join('\n');
    const data: ConfirmationDialogData = {
      title: title ?? this.translate.instant('folio.write.confirmTitle', { action }), message,
      icon: 'help_outline', variant: 'primary', okLabel: action, cancelLabel: this.translate.instant('folio.back'), focusOk: true,
    };
    this.asking = true;
    try {
      const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
      return !!(await firstValueFrom(ref.afterClosed()));
    } finally {
      this.asking = false;
    }
  }
}
