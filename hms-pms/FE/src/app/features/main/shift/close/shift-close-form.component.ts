// close/shift-close-form.component.ts — «Hộp Đóng ca» của chủ ca (form-dialog, dialog-md; F-10-02, M4; dev 2026-12-12: bấm «Đóng ca» mở popup nhập số đếm). Đóng ca MỘT bước (decisions #39): hộp tự đọc phiếu đóng ca
// (`GET Shift/GetCloseSheet`, quyền Close) khi mở nên số tiền phải có trong két luôn mới; thân hộp = `parts/shift-close-body` (bảng phép tính, bấm khoản mở hộp Chi tiết chồng lên — decisions #52); gõ số đếm thấy thiếu / thừa ngay; nút chính là «Đóng ca» (vượt ngưỡng: «Gửi duyệt», D3) — nút đó chính là lời xác nhận, không hỏi thêm hộp nữa.
// `requestId` theo ý định; ERR-STATE (số két đã đổi / ca đã đổi) ⇒ giữ số đang gõ, nạp lại phiếu, báo màn nạp lại; từ chối khác giữ hộp và giá trị. Thành công ⇒ `data.onClosed(kết quả)` để trang nạp lại và báo.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { SHIFT_CODES, SHIFT_TEXT_MAX, ShiftCloseSheetDTO, ShiftDTO, ShiftLineKind, ShiftSaveResultDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { buildClosePayload, cleanText, differenceOf, fingerprintOf, isWholeMoney, mustStop, needsApproval, outcomeKind } from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';
import { openShiftCashLines } from '../lines/shift-cash-lines-dialog.component';
import { ShiftCloseBodyComponent } from '../parts/shift-close-body.component';

export interface ShiftCloseData {
  dto: ShiftDTO | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Số khoản chi chờ xác nhận lúc mở hộp (còn thì chưa đóng được ca). */
  pendingPayoutCount: number;
  /** Gọi khi máy chủ nhận lệnh đóng (đóng ngay hoặc chờ duyệt): trang nạp lại ca và báo kết quả. */
  onClosed: (result: ShiftSaveResultDTO | null) => void;
  /** Gọi khi máy chủ báo dữ liệu đã cũ (ca / số két đổi, còn khoản chi chờ): trang nạp lại. */
  onStale?: () => void;
}

@Component({
  selector: 'app-shift-close-form',
  templateUrl: './shift-close-form.component.html',
  imports: [SharedModule, ShiftCloseBodyComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCloseFormComponent extends BaseDialogModuleComponent<ShiftDTO, unknown, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  saving = false;
  noteOpen = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  /** Phiếu đóng ca đọc từ máy chủ (NƠI DUY NHẤT của tiền phải có trong két và ngưỡng ở hộp này). */
  sheet: ShiftCloseSheetDTO | null = null;
  sheetState: 'loading' | 'ready' | 'failed' = 'loading';

  private readonly intent: RequestIntent;
  private readonly openedHotel = this.roleContext.currentDepartment;
  private sheetSubscription?: Subscription;
  private destroyed = false;
  private openingLines = false;
  private cancelLines?: () => void;

  /** Dựng form (số đếm, lý do chênh lệch, ghi chú) và bộ giữ mã RequestIntent riêng cho lệnh Đóng ca. */
  constructor(
    dialogRef: MatDialogRef<ShiftCloseFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftCloseData,
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.intent = newShiftIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'close');
    this.form = this.fb.group({
      countedCash: [null, [Validators.required, (c: AbstractControl) => this.wholeMoneyRule(c)]],
      differenceReason: [null, [(c: AbstractControl) => this.differenceReasonRule(c), Validators.maxLength(SHIFT_TEXT_MAX)]],
      closeNote: [null, [Validators.maxLength(SHIFT_TEXT_MAX)]],
    });
    this.form.get('countedCash')!.valueChanges.subscribe(() => this.revalidateDifferenceReason());
  }

  /** Gắn nhãn dịch cho các ô rồi nạp phiếu đóng ca. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['countedCash', 'differenceReason', 'closeNote']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `shift.form.${name}`;
    }
    this.loadSheet();
  }

  /** Đánh dấu hộp đã đóng và huỷ lượt nạp phiếu đang chờ. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.sheetSubscription?.unsubscribe();
    this.cancelLines?.();
  }

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (không đóng ca bằng số của khách sạn cũ). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Nạp phiếu đóng ca; đọc LẠI thì giữ phiếu cũ trên màn tới khi có dữ liệu mới (không chớp khung chờ, không mất focus). Lỗi ⇒ báo «Thử lại» (không đóng được bằng số chưa chắc). Số đang gõ được giữ. */
  loadSheet(): void {
    this.sheetSubscription?.unsubscribe();
    if (!this.sheet) this.sheetState = 'loading';
    this.sheetSubscription = this.service.closeSheet().subscribe({
      next: (res) => {
        const sheet = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftCloseSheetDTO>(res) : null;
        this.setSheet(sheet);
      },
      error: () => this.setSheet(null),
    });
  }

  /** Nhận kết quả lượt nạp phiếu; chênh lệch đổi theo nên kiểm lại ô lý do. */
  private setSheet(sheet: ShiftCloseSheetDTO | null): void {
    this.sheet = sheet;
    this.sheetState = sheet ? 'ready' : 'failed';
    this.revalidateDifferenceReason();
    this.cdr.markForCheck();
  }

  /** Chênh lệch của số đang gõ so với phiếu; null khi chưa gõ số hợp lệ hoặc chưa có phiếu. */
  get difference(): number | null {
    const counted = this.form.get('countedCash')?.value;
    return this.sheet && isWholeMoney(counted) ? differenceOf(counted, this.sheet.expectedCash) : null;
  }

  /** Số đang gõ lệch quá ngưỡng ⇒ đóng ca phải chờ người thứ hai duyệt (cảnh báo trước khi bấm). */
  get overThreshold(): boolean {
    const difference = this.difference;
    return difference !== null && needsApproval(difference, this.sheet?.differenceThreshold);
  }

  /** Bấm một khoản ở bảng phép tính: mở hộp Chi tiết CHỒNG lên, đúng thẻ (đóng lại về hộp Đóng ca, số đang gõ giữ nguyên). */
  openLines(kind: ShiftLineKind): void {
    if (this.openingLines) return;
    this.cancelLines = openShiftCashLines(this.dialog, this.service, {
      dto: null, modulePrefix: this.data.modulePrefix, moduleName: this.data.moduleName, roleKey: this.data.roleKey, kind, sheet: this.sheet,
      // Có dòng mới ghi trong lúc hộp mở ⇒ số phải có trong két đã đổi: đọc lại phiếu ở đây và báo trang.
      onStale: () => { this.loadSheet(); this.data.onStale?.(); },
    }, (busy) => { this.openingLines = busy; });
  }

  /** Số tiền nguyên đồng từ 0, tối đa 13 chữ số (trống do `required` lo). */
  private wholeMoneyRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return null;
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey: 'shift.err.countedCash' } };
  }

  /** Lý do chênh lệch bắt buộc khi số đang gõ khác số tiền phải có trong két. */
  private differenceReasonRule(control: AbstractControl): { [key: string]: unknown } | null {
    const counted = this.form?.get('countedCash')?.value;
    if (!this.sheet || !isWholeMoney(counted) || differenceOf(counted, this.sheet.expectedCash) === 0) return null;
    return cleanText(control.value) === null ? { required: true } : null;
  }

  /** Số đếm hoặc phiếu đổi ⇒ chạy lại luật của ô lý do chênh lệch. */
  private revalidateDifferenceReason(): void {
    this.form?.get('differenceReason')?.updateValueAndValidity({ emitEvent: false });
  }

  override saveApi = (_isEdit: boolean): any => {
    const sheet = this.sheet;
    if (!sheet || this.sheetState !== 'ready') return this.errorResult(this.translate.instant('shift.calc.loadError'));
    if (this.data.pendingPayoutCount > 0) return this.errorResult(this.translate.instant('shift.pendingPayout', { count: this.data.pendingPayoutCount }));
    this.revalidateDifferenceReason();
    if (!this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save(sheet);
  };

  /** Gửi lệnh Đóng ca kèm ExpectedCashSeen theo ý định: đóng ngay / chờ duyệt ⇒ báo trang rồi đóng hộp; ERR-STATE ⇒ nạp lại phiếu, giữ số; lỗi khác giữ hộp + giá trị. */
  private async save(sheet: ShiftCloseSheetDTO): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const raw = this.form.getRawValue();
      const difference = differenceOf(raw.countedCash, sheet.expectedCash);
      // Lý do gõ trước khi số khớp lại thì không gửi (ca khớp không có lý do chênh lệch).
      const draft = buildClosePayload({ ...raw, differenceReason: difference === 0 ? null : raw.differenceReason }, sheet.expectedCash, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.closeShift({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.data.onStale?.();
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') {
        const result = this.responseAdapter.payload<ShiftSaveResultDTO>(sent.res);
        this.data.onClosed(result ?? null);
        // Chờ duyệt: lõi báo cảnh báo (errorCode PartialResult) — ca vẫn chưa đóng; đóng ngay: báo thành công.
        return result?.needsApproval
          ? { ...(sent.res as object), errorCode: 8, message: result.message ?? this.translate.instant('shift.needsApproval') }
          : { ...(sent.res as object), message: this.translate.instant('shift.closedDone') };
      }
      if (kind === 'state') {
        this.data.onStale?.();
        this.loadSheet();   // số phải có trong két vừa bị bác (hoặc ca đã đổi) ⇒ lấy phiếu mới; số đang gõ giữ nguyên
      }
      if (kind === 'field') {
        const field = sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1);
        if (field === 'closeNote') this.noteOpen = true;
        if (this.form.get(field)?.enabled) return { ...(sent.res as object), field };
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.closeFailed') };
      if (kind === 'blocked' && (sent.outcome.code === SHIFT_CODES.PendingPayout || sent.outcome.code === SHIFT_CODES.NoOpenShift)) this.data.onStale?.();
      return null;
    } catch {
      // lỗi mạng: interceptor đã báo; giữ giá trị đang gõ + mã chờ để bấm lại
      return null;
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
