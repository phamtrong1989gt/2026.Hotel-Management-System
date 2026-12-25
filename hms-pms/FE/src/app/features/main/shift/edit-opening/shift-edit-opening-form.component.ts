// edit-opening/shift-edit-opening-form.component.ts — M3 «Hộp Sửa tiền đầu ca» (form-dialog edit-only, dialog-md; F-10-01, R-10-01-25…28). Số mới KHÁC số hiện tại, lý do 1–500; ca PendingClose không sửa được (nút ở màn Ca của tôi đã ẩn).
// `requestId` theo ý định; ERR-STATE (ca đã đổi) ⇒ ghi chú đầu thân + báo màn nạp lại; từ chối khác giữ hộp và giá trị.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { formatMoneyVi } from '@core/utils/money.util';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { SHIFT_TEXT_MAX, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { buildEditOpeningPayload, cleanText, fingerprintOf, isWholeMoney, newEqualsOld, outcomeKind, mustStop } from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';

export interface ShiftEditOpeningData {
  dto: ShiftDTO | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Tiền đầu ca hiện tại của ca đang mở (từ «Ca của tôi»). */
  currentOpeningCash: number;
  onStale?: () => void;
}

@Component({
  selector: 'app-shift-edit-opening-form',
  templateUrl: './shift-edit-opening-form.component.html',
  imports: [SharedModule],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftEditOpeningFormComponent extends BaseDialogModuleComponent<ShiftDTO, unknown, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  saving = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;

  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng form (số mới, lý do) và bộ giữ mã RequestIntent riêng cho lệnh Sửa tiền đầu ca. */
  constructor(
    dialogRef: MatDialogRef<ShiftEditOpeningFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftEditOpeningData,
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.intent = newShiftIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'edit-opening');
    this.form = this.fb.group({
      newOpeningCash: [null, [(c: AbstractControl) => this.cashRule(c)]],
      editReason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(SHIFT_TEXT_MAX)]],
    });
  }

  /** Tiền đầu ca hiện tại viết kiểu Việt («500.000», không «500000») — dev 2026-12-24 S2. */
  get currentOpeningText(): string { return formatMoneyVi(this.data.currentOpeningCash, { maxDecimals: 0 }); }

  /** Gắn nhãn dịch cho hai ô nhập (hộp không nạp dữ liệu). */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['newOpeningCash', 'editReason']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `shift.form.${name}`;
    }
  }

  /** Đánh dấu hộp đã đóng để lượt gửi đang bay không báo kết quả lên hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Luật ô tiền: bắt buộc, số nguyên đồng từ 0, tối đa 13 chữ số (và khác số cũ khi sửa tiền đầu ca). */
  private cashRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return { required: true };
    if (!isWholeMoney(value)) return { wholeMoney: { messageKey: 'shift.err.openingCash' } };
    return newEqualsOld(value, this.data.currentOpeningCash) ? { sameAsOld: { messageKey: 'shift.err.newEqualsOld' } } : null;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (!this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Sửa tiền đầu ca theo ý định; ERR-STATE báo màn nạp lại, lỗi khác giữ hộp + giá trị. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildEditOpeningPayload(this.form.getRawValue(), '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.editOpening({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.data.onStale?.();
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') return { ...(sent.res as object), message: this.translate.instant('shift.openingEdited') };
      if (kind === 'field') {
        const control = sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1);
        if (this.form.get(control)?.enabled) return { ...(sent.res as object), field: control };
      }
      if (kind === 'state') this.data.onStale?.();
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.saveFailed') };
      return null;
    } catch {
      return null;
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
