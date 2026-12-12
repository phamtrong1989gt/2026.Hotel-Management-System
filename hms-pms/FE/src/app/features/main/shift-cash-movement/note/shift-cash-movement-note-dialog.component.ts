// note/shift-cash-movement-note-dialog.component.ts — M3 «Huỷ khoản» · M4 «Xác nhận / Từ chối khoản chi» (confirm có ghi chú BẮT BUỘC 1–500 ký tự, dialog-md; R-10-08-12 / 16; UI-10-08-3). Một hộp, ba loại (`kind`).
// Thân: g-note hậu quả + khung thông tin khoản (Loại / Chủ ca, Số tiền, Lý do, Giờ ghi) + ô ghi chú. `requestId` theo ý định RIÊNG mỗi (loại, khoản) — giữ khi bấm lại / mở lại hộp, mã mới sau OK / ERR-STATE (lessons #22).
// ERR-STATE / OK / ERR-DUP ⇒ báo màn nạp lại; từ chối khác giữ hộp + ghi chú; dừng sau await khi hộp đóng / đổi khách sạn (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { formatMoneyVi } from '@core/utils/money.util';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { SCM_TEXT_MAX, ShiftCashMovementDTO } from '../shift-cash-movement.model';
import { ShiftCashMovementService } from '../shift-cash-movement.service';
import { buildDecidePayload, buildVoidPayload, cleanText, fingerprintOf, formatDateTime, mustStop, outcomeKind, trimmedMaxLength, typeKey } from '../shift-cash-movement.util';
import { dupIsSame, newCashIntent, sendWithIntent } from '../shift-cash-movement.intent';
import { systemAt } from '../../shift/shift.util';

export type CashNoteKind = 'void' | 'confirm' | 'reject';

export interface CashNoteData {
  dto: ShiftCashMovementDTO;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  kind: CashNoteKind;
  /** Gọi sau khi lệnh ĐÃ ghi hoặc ERR-STATE — màn nạp lại. */
  onChanged?: () => void;
}

@Component({
  selector: 'app-shift-cash-movement-note-dialog',
  templateUrl: './shift-cash-movement-note-dialog.component.html',
  imports: [SharedModule],
  providers: [ShiftCashMovementService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashMovementNoteDialogComponent extends BaseDialogModuleComponent<ShiftCashMovementDTO, unknown, ShiftCashMovementService> implements OnInit, OnDestroy {
  override moduleName = 'ShiftCashMovement';
  override modulePrefix = 'shift-cash-movement';

  saving = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;

  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng form một ô ghi chú bắt buộc và bộ giữ mã RequestIntent theo (loại lệnh, khoản). */
  constructor(
    dialogRef: MatDialogRef<ShiftCashMovementNoteDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: CashNoteData,
    injector: Injector,
  ) {
    super(injector, ShiftCashMovementService, dialogRef);
    this.intent = newCashIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `${data.kind}:${data.dto?.id ?? 0}`);
    this.form = this.fb.group({
      note: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), (c: AbstractControl) => trimmedMaxLength(c.value, SCM_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn dịch cho ô ghi chú (hộp không nạp dữ liệu). */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['note'];
    if (options) options.label = 'shift-cash-movement.note.label';
  }

  /** Đánh dấu hộp đã đóng để lượt gửi đang bay không báo kết quả lên hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Tiêu đề hộp theo loại (kèm mã khoản). */
  get titleText(): string { return this.translate.instant(`shift-cash-movement.${this.data.kind}.title`, { id: this.data.dto?.id ?? '' }); }

  /** Câu hậu quả của hộp theo loại. */
  get consequenceText(): string { return this.translate.instant(`shift-cash-movement.${this.data.kind}.consequence`); }

  /** Tông của câu hậu quả (từ chối / huỷ ⇒ cảnh báo; xác nhận ⇒ thông tin). */
  get consequenceTone(): 'info' | 'warn' { return this.data.kind === 'confirm' ? 'info' : 'warn'; }

  /** Nhãn nút xác nhận theo loại. */
  get okLabel(): string { return this.translate.instant(`shift-cash-movement.${this.data.kind}.ok`); }

  /** Khoá quyền của hành động tương ứng. */
  get role(): string {
    const key = this.data.kind === 'void' ? 'Void' : this.data.kind === 'confirm' ? 'Confirm' : 'Reject';
    return this.data.roleKey[key] as string;
  }

  /** Nhãn loại khoản. */
  get typeText(): string { return this.translate.instant(`shift-cash-movement.typeValue.${typeKey(this.data.dto?.type ?? -1)}`); }

  /** Số tiền khoản có dấu phân cách hàng nghìn. */
  get amountText(): string { return formatMoneyVi(this.data.dto?.amount ?? 0, { maxDecimals: 0 }); }

  /** Khung thông tin khoản (chỉ đọc): Loại · Chủ ca (M4) · Số tiền · Lý do · Giờ ghi. */
  get infoRows(): CtInfoOption[] {
    const dto = this.data.dto;
    const rows: CtInfoOption[] = [{ label: this.translate.instant('shift-cash-movement.columns.type'), value: this.typeText, isTranslate: false } as CtInfoOption];
    if (this.data.kind !== 'void') rows.push({ label: this.translate.instant('shift-cash-movement.columns.createdUser'), value: dto?.createdUserObject?.displayName || String(dto?.createdUser ?? ''), isTranslate: false } as CtInfoOption);
    rows.push(
      { label: this.translate.instant('shift-cash-movement.columns.amount'), value: this.amountText, isTranslate: false } as CtInfoOption,
      { label: this.translate.instant('shift-cash-movement.columns.reason'), value: dto?.reason ?? '', isTranslate: false } as CtInfoOption,
      { label: this.translate.instant('shift-cash-movement.columns.createdDate'), value: formatDateTime(systemAt(dto?.businessDate, dto?.createdDate)), isTranslate: false } as CtInfoOption,
    );
    return rows;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (!this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Huỷ / Xác nhận / Từ chối kèm ghi chú; xong / ERR-DUP / ERR-STATE thì báo màn nạp lại. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const note = this.form.getRawValue().note;
      const kind = this.data.kind;
      const id = this.data.dto?.id ?? null;
      const draft = kind === 'void' ? buildVoidPayload(id, note, '') : buildDecidePayload(id, note, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => {
        if (kind === 'void') return this.service.voidMovement({ ...(draft as ReturnType<typeof buildVoidPayload>), requestId });
        const payload = { ...(draft as ReturnType<typeof buildDecidePayload>), requestId };
        return kind === 'confirm' ? this.service.confirm(payload) : this.service.reject(payload);
      });
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const outcome = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (outcome === 'ok' || outcome === 'dup' || outcome === 'state') this.data.onChanged?.();
      if (outcome === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift-cash-movement.duplicateCheck') };
        return null;
      }
      if (outcome === 'ok' || outcome === 'dup') return { ...(sent.res as object), message: this.translate.instant(`shift-cash-movement.${kind}.done`) };
      if (outcome === 'field' && /note|reason/i.test(sent.outcome.field)) return { ...(sent.res as object), field: 'note' };
      this.topNote = { tone: outcome === 'state' || outcome === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift-cash-movement.saveFailed') };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: interceptor đã báo; giữ ghi chú + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
