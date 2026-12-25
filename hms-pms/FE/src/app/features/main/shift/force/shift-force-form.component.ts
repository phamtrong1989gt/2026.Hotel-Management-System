// force/shift-force-form.component.ts — M13 «Hộp Đóng cưỡng bức» (form-dialog, dialog-lg; F-10-04, R-10-04-1…31). UI/UX HOÃN (ui-debt.md): control có sẵn, không SCSS riêng.
// Quản lý ĐẾM tiền → «Xem chênh lệch» (lệnh ForceViewDifference, CHỈ tính — không ghi dấu đếm vào ca) → mới thấy sáu số → lý do → «Xác nhận đóng cưỡng bức». Đếm mù: sáu số ẩn tới khi Xem; «Đếm lại» ẩn lại + mở khoá ô.
// `requestId`: Xem và Đóng mỗi lệnh một ý định theo ca (R-10-04-14); ERR-STATE do số đổi ⇒ giữ số đếm + lý do, cho Xem lại. Lỗi chặn (ca của mình, chờ duyệt, khoản chi chờ) ở ĐẦU thân, giữ giá trị.
import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { SHIFT_TEXT_MAX, ShiftDTO, ShiftDifferenceResultDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { buildForcePayload, buildViewPayload, cleanText, fingerprintOf, isWholeMoney, mustStop, outcomeKind, shiftWhoWhen } from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';
import { ShiftDifferencePanelComponent } from '../difference-panel/shift-difference-panel.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

export interface ShiftForceData {
  dto: ShiftDTO;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

@Component({
  selector: 'app-shift-force-form',
  templateUrl: './shift-force-form.component.html',
  imports: [SharedModule, ShiftDifferencePanelComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftForceFormComponent extends BaseDialogModuleComponent<ShiftDTO, unknown, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  busy = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  viewed: ShiftDifferenceResultDTO | null = null;

  private readonly viewIntent: RequestIntent;
  private readonly closeIntent: RequestIntent;
  private destroyed = false;
  private readonly host: ElementRef<HTMLElement>;

  /** Dựng form (số đếm, lý do) và hai bộ giữ mã RequestIntent (Xem, Đóng) theo từng ca. */
  constructor(
    dialogRef: MatDialogRef<ShiftForceFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftForceData,
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.host = injector.get<ElementRef<HTMLElement>>(ElementRef);
    const scope = String(data.dto.id);
    this.viewIntent = newShiftIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `force-view:${scope}`);
    this.closeIntent = newShiftIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `force-close:${scope}`);
    this.form = this.fb.group({
      countedCash: [null, [(c: AbstractControl) => this.countedRule(c)]],
      // Ô lý do chỉ được vẽ sau khi «Xem chênh lệch» ⇒ chỉ bắt buộc từ lúc đó (lỗi luôn nằm ở một ô đang thấy; bấm Xác nhận khi chưa Xem thì máy báo «xem trước»).
      forceReason: [null, [(c: AbstractControl) => (this.viewed && cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(SHIFT_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn dịch cho hai ô nhập (hộp không nạp dữ liệu; ca đã có trong data). */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['countedCash', 'forceReason']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `shift.form.${name}`;
    }
  }

  /** Đánh dấu hộp đã đóng để lượt Xem / Đóng đang bay không báo kết quả lên hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề hộp «Đóng cưỡng bức ca của <tên>, mở <giờ ngày>» (dev 2026-12-24 S1d: không hiện mã ca); thiếu tên / giờ thì tiêu đề không tên. */
  get titleText(): string {
    const who = shiftWhoWhen(this.data.dto);
    return who.ok ? this.translate.instant('shift.modal-force', { user: who.user, at: who.at }) : this.translate.instant('shift.modal-force-plain');
  }

  /** Luật ô tiền đếm: bắt buộc, số nguyên đồng từ 0, tối đa 13 chữ số. */
  private countedRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return { required: true };
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey: 'shift.err.countedCash' } };
  }

  /** Bước một của Đóng ca: gửi số đếm để thấy sáu số kỳ vọng (đếm mù); số hiện CHỈ từ kết quả này. */
  async view(): Promise<void> {
    const control = this.form.get('countedCash')!;
    if (control.invalid) {
      // Ô số đếm lỗi: lõi tô đỏ ô và nhảy tới ô (nút «Xem chênh lệch» không bị khoá theo form).
      // CHỈ chạm ô đếm: ô Lý do còn ẩn (chỉ bắt buộc sau khi xem) — `markAllAsTouched` làm nó đỏ sẵn khi hiện (review 24/12 R12-D).
      control.markAsTouched();
      this.cdr.detectChanges();
      await focusFirstInvalid(this.host.nativeElement);
      return;
    }
    if (this.busy) return;
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildViewPayload(this.data.dto.id, control.value as number, null, '');
      const sent = await sendWithIntent(this.viewIntent, fingerprintOf(draft), (requestId) => this.service.forceViewDifference({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return;
      }
      if (kind === 'ok' || kind === 'dup') {
        this.viewed = this.responseAdapter.payload<ShiftDifferenceResultDTO>(sent.res);
        control.disable({ emitEvent: false });
        this.form.get('forceReason')!.updateValueAndValidity({ emitEvent: false });
      } else {
        this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.viewFailed') };
        if (kind === 'state') this.data.onChanged?.();
      }
    } catch {
      // lỗi mạng: giữ số đếm + mã chờ
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Đếm lại: ẩn sáu số, mở khoá ô số đếm; lần Xem kế tiếp tính là đếm lại. */
  recount(): void {
    this.viewed = null;
    this.form.get('countedCash')!.enable({ emitEvent: false });
    this.form.get('forceReason')!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  override saveApi = (_isEdit: boolean): any => {
    if (!this.viewed || !this.form.valid) return this.errorResult(this.translate.instant('shift.force.viewFirst'));
    return this.save(this.viewed);
  };

  /** Gửi lệnh Đóng cưỡng bức với số đếm + ExpectedCashSeen của lần Xem; ERR-STATE giữ số đếm và lý do, cho Xem lại. */
  private async save(viewed: ShiftDifferenceResultDTO): Promise<any> {
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildForcePayload(this.data.dto.id, viewed.countedCash, viewed.expectedCash, this.form.getRawValue().forceReason, '');
      const sent = await sendWithIntent(this.closeIntent, fingerprintOf(draft), (requestId) => this.service.forceClose({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.data.onChanged?.();
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') {
        this.data.onChanged?.();
        return { ...(sent.res as object), message: this.translate.instant('shift.force.done') };
      }
      if (kind === 'field') {
        const control = sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1);
        if (this.form.get(control)?.enabled) return { ...(sent.res as object), field: control };
      }
      if (kind === 'state') {
        this.viewed = null;   // số đổi giữa lúc Xem và Đóng: giữ số đếm + lý do, cho Xem lại
        this.form.get('countedCash')!.enable({ emitEvent: false });
        this.data.onChanged?.();
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.closeFailed') };
      return null;
    } catch {
      return null;
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
