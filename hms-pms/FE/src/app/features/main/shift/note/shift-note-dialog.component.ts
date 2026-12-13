// note/shift-note-dialog.component.ts — M7 «Rút yêu cầu» · M9 «Duyệt» · M10 «Từ chối» (confirm có ghi chú BẮT BUỘC 1–500 ký tự, dialog-md; R-10-02-29, R-10-03-5). Một hộp, ba loại (`kind`).
// `requestId` theo ý định RIÊNG mỗi (loại, yêu cầu) — mã sinh một lần, giữ khi bấm lại / mở lại hộp, mã mới sau OK / ERR-STATE (lessons #22). ERR-STATE ⇒ báo màn nạp lại; từ chối khác giữ hộp + ghi chú.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { SHIFT_TEXT_MAX, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { buildDecidePayload, buildWithdrawPayload, cleanText, fingerprintOf, outcomeKind, mustStop } from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';

export type ShiftNoteKind = 'withdraw' | 'approve' | 'reject';

export interface ShiftNoteData {
  dto: ShiftDTO | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  kind: ShiftNoteKind;
  /** Mã yêu cầu đóng ca (Duyệt / Từ chối). */
  closeRequestId?: number;
  /** Gọi sau khi lệnh ĐÃ ghi hoặc ERR-STATE — màn nạp lại. */
  onChanged?: () => void;
}

@Component({
  selector: 'app-shift-note-dialog',
  templateUrl: './shift-note-dialog.component.html',
  imports: [SharedModule],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftNoteDialogComponent extends BaseDialogModuleComponent<ShiftDTO, unknown, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  saving = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;

  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng form một ô ghi chú bắt buộc và bộ giữ mã RequestIntent theo (loại lệnh, yêu cầu). */
  constructor(
    dialogRef: MatDialogRef<ShiftNoteDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftNoteData,
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.intent = newShiftIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `${data.kind}:${data.closeRequestId ?? 0}`);
    this.form = this.fb.group({
      note: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(SHIFT_TEXT_MAX)]],
    });
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25); làm mới tài khoản CÙNG khách sạn thì giữ ghi chú đang gõ. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Gắn nhãn dịch cho ô ghi chú theo loại lệnh (hộp không nạp dữ liệu). */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['note'];
    if (options) options.label = `shift.note.${this.data.kind}.label`;
  }

  /** Đánh dấu hộp đã đóng để lượt gửi đang bay không báo kết quả lên hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Tiêu đề hộp theo loại lệnh (rút / duyệt / từ chối). */
  get titleText(): string { return this.translate.instant(`shift.note.${this.data.kind}.title`); }

  /** Lời nhắc của hộp ghi chú theo loại. */
  get messageText(): string { return this.translate.instant(`shift.note.${this.data.kind}.message`, { id: this.data.closeRequestId ?? '' }); }

  /** Nhãn nút xác nhận theo loại ghi chú. */
  get okLabel(): string { return this.translate.instant(`shift.note.${this.data.kind}.ok`); }

  /** Khoá quyền của hành động tương ứng với loại ghi chú (rút / duyệt / từ chối). */
  get role(): string {
    const key = this.data.kind === 'withdraw' ? 'WithdrawClose' : this.data.kind === 'approve' ? 'Approve' : 'Reject';
    return this.data.roleKey[key] as string;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (!this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Rút / Duyệt / Từ chối (theo loại hộp) kèm ghi chú; xong hoặc ERR-STATE thì báo màn nạp lại. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const note = this.form.getRawValue().note;
      const kind = this.data.kind;
      const draft = kind === 'withdraw' ? buildWithdrawPayload(note, '') : buildDecidePayload(this.data.closeRequestId ?? null, note, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => {
        if (kind === 'withdraw') return this.service.withdrawClose({ ...(draft as ReturnType<typeof buildWithdrawPayload>), requestId });
        const payload = { ...(draft as ReturnType<typeof buildDecidePayload>), requestId };
        return kind === 'approve' ? this.service.approve(payload) : this.service.reject(payload);
      });
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const outcome = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (outcome === 'ok' || outcome === 'dup' || outcome === 'state') this.data.onChanged?.();
      if (outcome === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return null;
      }
      if (outcome === 'ok' || outcome === 'dup') return { ...(sent.res as object), message: this.translate.instant(`shift.note.${kind}.done`) };
      if (outcome === 'field' && sent.outcome.field.toLowerCase().includes('note')) return { ...(sent.res as object), field: 'note' };
      if (outcome === 'field' && sent.outcome.field.toLowerCase().includes('reason')) return { ...(sent.res as object), field: 'note' };
      this.topNote = { tone: outcome === 'state' || outcome === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.saveFailed') };
      return null;
    } catch {
      return null;
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
