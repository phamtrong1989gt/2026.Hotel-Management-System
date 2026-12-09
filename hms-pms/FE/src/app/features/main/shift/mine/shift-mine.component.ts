// mine/shift-mine.component.ts — «Ca của tôi» (M1 Mở ca · M4 / M5 Đóng ca theo trạng thái; F-10-01 / F-10-02; dialog-lg). UI/UX HOÃN (ui-debt.md): ct-info + control có sẵn, không SCSS riêng.
// ĐẾM MÙ (R-10-01-31, R-10-02-8): màn KHÔNG hiện số kỳ vọng trước khi bấm «Xem chênh lệch»; sáu số chỉ lấy từ KẾT QUẢ lệnh Xem (`viewed`), ẩn lại + mở khoá ô khi «Đếm lại».
// Hai bước: Xem (RequestId riêng, mã mới khi đổi số đếm — dấu nội dung khác) → Đóng (hộp xác nhận M6; mang `expectedCashSeen` của lần Xem cuối). ERR-STATE do số đổi ⇒ giữ số đếm, cho Xem lại kèm `rejectedCloseRequestId` (R-10-02-14).
// Dừng sau mỗi await khi hộp đóng / khách sạn đổi (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { SHIFT_CODES, SHIFT_STATUS, SHIFT_TEXT_MAX, ShiftCurrentDTO, ShiftDTO, ShiftDifferenceResultDTO, ShiftOpenContextDTO, ShiftSaveResultDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import {
  MineActions, buildClosePayload, buildViewPayload, cleanText, fingerprintOf, isWholeMoney, mineActions, mustStop, openBlocked, openDurationText, outcomeKind, rejectedIdFor,
} from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';
import { ShiftDifferencePanelComponent } from '../difference-panel/shift-difference-panel.component';
import { ShiftOpenFormComponent } from '../open/shift-open-form.component';
import { ShiftEditOpeningFormComponent } from '../edit-opening/shift-edit-opening-form.component';
import { ShiftNoteDialogComponent } from '../note/shift-note-dialog.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

interface TopNote {
  tone: 'warn' | 'error' | 'info';
  text: string;
}

@Component({
  selector: 'app-shift-mine',
  templateUrl: './shift-mine.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ShiftDifferencePanelComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftMineComponent extends BaseDialogModuleComponent<ShiftDTO, unknown, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  busy = false;
  topNote: TopNote | null = null;
  current: ShiftCurrentDTO | null = null;
  context: ShiftOpenContextDTO | null = null;
  /** Kết quả lệnh Xem chênh lệch gần nhất (null = chưa Xem / đã Đếm lại): NƠI DUY NHẤT của sáu số kỳ vọng. */
  viewed: ShiftDifferenceResultDTO | null = null;
  /** Ca vừa đóng thành công (chủ ca thấy đủ số vì ca Closed — R-10-02-41). */
  closed: ShiftSaveResultDTO | null = null;

  private readonly viewIntent: RequestIntent;
  private readonly closeIntent: RequestIntent;
  private lastRejected: { requestId: string; countedCash: number } | null = null;
  private loadSubscription?: Subscription;
  private destroyed = false;

  /** Dựng form (số đếm, lý do chênh lệch, ghi chú) và hai bộ giữ mã RequestIntent (Xem, Đóng). */
  constructor(
    dialogRef: MatDialogRef<ShiftMineComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: ShiftDTO | null; modulePrefix: string; roleKey: any; moduleName?: string; onChanged?: () => void },
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    const account = this.roleContext.accountInfo?.id;
    const department = this.roleContext.currentDepartment;
    this.viewIntent = newShiftIntent(account, department, 'view');
    this.closeIntent = newShiftIntent(account, department, 'close');
    this.form = this.fb.group({
      countedCash: [null, [(c: AbstractControl) => this.countedRule(c)]],
      differenceReason: [null, [(c: AbstractControl) => this.reasonRule(c), Validators.maxLength(SHIFT_TEXT_MAX)]],
      closeNote: [null, [Validators.maxLength(SHIFT_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn dịch cho các ô rồi nạp ca của tôi. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['countedCash', 'differenceReason', 'closeNote']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `shift.form.${name}`;
    }
    this.load();
  }

  /** Đánh dấu hộp đã đóng và huỷ lượt nạp đang chờ để lệnh đang bay không ghi đè màn đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Trạng thái các nút của «Ca của tôi» theo ca hiện tại và việc Mở ca có bị chặn không (mineActions). */
  get actions(): MineActions { return mineActions(this.current, openBlocked(this.context?.blockedCode)); }

  /** Thời gian đã mở của ca dạng «Hh Mm». */
  get durationText(): string { return openDurationText(this.current?.openMinutes ?? 0); }

  /** Ca đang mở. */
  get isOpen(): boolean { return this.current?.hasShift === true && this.current.status === SHIFT_STATUS.Open; }

  /** Ca đang chờ duyệt đóng. */
  get isPending(): boolean { return this.current?.hasShift === true && this.current.status === SHIFT_STATUS.PendingClose; }

  /** Chênh lệch khác 0 ⇒ lý do chênh lệch bắt buộc. */
  get differenceNonZero(): boolean { return !!this.viewed && this.viewed.difference !== 0; }

  /** Dòng «đã dùng X / Y lần» khi CF-20 có giới hạn. */
  get recountsLeftText(): string {
    const max = this.current?.maxRecountCount;
    return max === null || max === undefined ? '' : this.translate.instant('shift.recountLeft', { used: this.current?.recountCount ?? 0, max });
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Luật ô tiền đếm: bắt buộc, số nguyên đồng từ 0, tối đa 13 chữ số. */
  private countedRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return { required: true };
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey: 'shift.err.countedCash' } };
  }

  /** Luật ô lý do: bắt buộc khi điều kiện nghiệp vụ của hộp đòi hỏi. */
  private reasonRule(control: AbstractControl): { [key: string]: unknown } | null {
    return this.differenceNonZero && cleanText(control.value) === null ? { required: true } : null;
  }

  /** Nạp ca của tôi; chưa có ca thì nạp tiếp ngữ cảnh Mở ca để biết lý do chặn. */
  load(): void {
    this.loadSubscription?.unsubscribe();
    this.state = 'loading';
    this.loadSubscription = this.service.current().subscribe({
      next: (res) => {
        const current = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftCurrentDTO>(res) : null;
        if (!current) {
          this.state = 'failed';
          this.cdr.markForCheck();
          return;
        }
        this.current = current;
        if (current.hasShift) {
          this.state = 'ready';
          this.cdr.markForCheck();
        } else {
          this.loadContext();
        }
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Nạp ngữ cảnh hộp Mở ca khi chưa có ca (để biết lý do chặn). */
  private loadContext(): void {
    this.loadSubscription = this.service.openContext().subscribe({
      next: (res) => {
        this.context = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftOpenContextDTO>(res) : null;
        this.state = 'ready';
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Mở lại màn sau một lệnh ghi: số đã Xem KHÔNG còn đúng ⇒ xoá. */
  private refresh(clearCount: boolean): void {
    this.viewed = null;
    if (clearCount) this.form.reset({ countedCash: null, differenceReason: null, closeNote: null });
    this.form.get('countedCash')?.enable({ emitEvent: false });
    this.data.onChanged?.();
    this.load();
  }

  /** Mở hộp Mở ca; lưu xong thì nạp lại ca của tôi. */
  openShift(): void {
    this.dialog.open(ShiftOpenFormComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey }, autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    }).afterClosed().subscribe((saved) => { if (saved) this.refresh(true); else this.load(); });
  }

  /** Mở hộp Sửa tiền đầu ca; sau khi lưu nạp lại màn. */
  editOpening(): void {
    if (!this.current) return;
    this.dialog.open(ShiftEditOpeningFormComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, currentOpeningCash: this.current.openingCash, onStale: () => this.refresh(false) },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    }).afterClosed().subscribe((saved) => { if (saved) this.refresh(false); });
  }

  /** Mở hộp Rút yêu cầu đóng ca (ghi chú bắt buộc). */
  withdraw(): void {
    this.dialog.open(ShiftNoteDialogComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, kind: 'withdraw', onChanged: () => this.refresh(true) },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Bước một: Xem chênh lệch (đếm mù → hiện sáu số). */
  async view(): Promise<void> {
    const control = this.form.get('countedCash')!;
    control.markAsTouched();
    if (control.invalid || this.busy) return;
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const counted = control.value as number;
      const draft = buildViewPayload(null, counted, rejectedIdFor(this.lastRejected, counted), '');
      const sent = await sendWithIntent(this.viewIntent, fingerprintOf(draft), (requestId) => this.service.viewDifference({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return;
      }
      if (kind === 'ok' || kind === 'dup') {
        this.viewed = this.responseAdapter.payload<ShiftDifferenceResultDTO>(sent.res);
        this.lastRejected = null;
        control.disable({ emitEvent: false });
        this.form.get('differenceReason')!.updateValueAndValidity({ emitEvent: false });
        this.data.onChanged?.();
      } else {
        this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.viewFailed') };
        if (kind === 'state') this.load();
      }
    } catch {
      // lỗi mạng: interceptor đã báo; giữ số đếm và mã chờ để bấm lại
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** «Đếm lại»: ẩn sáu số, mở khoá ô số đếm; lần Xem sau là đếm lại (R-10-02-8). */
  recount(): void {
    this.viewed = null;
    this.form.get('countedCash')!.enable({ emitEvent: false });
    this.form.get('differenceReason')!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Bước hai: hộp xác nhận M6 rồi lệnh Đóng ca. */
  async closeShift(): Promise<void> {
    const viewed = this.viewed;
    if (!viewed || this.busy) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    const ask: ConfirmationDialogData = {
      title: this.translate.instant('shift.confirmClose.title'),
      message: this.translate.instant('shift.confirmClose.message', { counted: this.money(viewed.countedCash), difference: this.money(viewed.difference) }),
      okLabel: this.translate.instant('shift.confirmClose.ok'), cancelLabel: this.translate.instant('shift.close'), variant: 'primary',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data: ask, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    const agreed = !!(await firstValueFrom(ref.afterClosed()));
    if (!agreed || this.destroyed) return;
    await this.sendClose(viewed);
  }

  /** Bước hai của Đóng ca: gửi lệnh Đóng kèm ExpectedCashSeen; xử lý đóng ngay / chờ duyệt / ERR-STATE. */
  private async sendClose(viewed: ShiftDifferenceResultDTO): Promise<void> {
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const raw = this.form.getRawValue();
      const draft = buildClosePayload({ ...raw, countedCash: viewed.countedCash }, viewed.expectedCash, '');
      const sent = await sendWithIntent(this.closeIntent, fingerprintOf(draft), (requestId) => this.service.closeShift({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.data.onChanged?.();
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        this.load();
        return;
      }
      if (kind === 'ok' || kind === 'dup') {
        const result = this.responseAdapter.payload<ShiftSaveResultDTO>(sent.res);
        this.data.onChanged?.();
        if (result?.needsApproval) {
          this.topNote = { tone: 'warn', text: result.message ?? this.translate.instant('shift.needsApproval') };
          this.viewed = null;
          this.load();
        } else {
          this.closed = result;
          this.viewed = null;
          this.load();
        }
        return;
      }
      if (kind === 'state') {
        this.lastRejected = { requestId: sent.attempt.requestId, countedCash: viewed.countedCash };   // Xem lại KHÔNG tính một lượt đếm lại nếu số đếm giữ nguyên (R-10-02-14)
        this.viewed = null;
        this.form.get('countedCash')!.enable({ emitEvent: false });
      }
      if (kind === 'field') placeServerFieldError(this.form, sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1), sent.outcome.message);
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.closeFailed') };
      if (kind === 'blocked' && (sent.outcome.code === SHIFT_CODES.PendingPayout || sent.outcome.code === SHIFT_CODES.NoOpenShift)) this.load();
    } catch {
      // lỗi mạng: giữ số đã xem + mã chờ
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
