// add/shift-cash-movement-add-form.component.ts — M2 «Hộp ghi khoản» (form-dialog create-only, dialog-md; F-10-08 R-10-08-3…11; UI-10-08-2). MỘT hộp, hai chế độ: loại CỐ ĐỊNH theo nút đã bấm (Nộp quỹ / Chi tiền mặt).
// Ô: Số tiền* (ô tiền `money` — PMS bật `moneyInput`, chuỗi xấu ⇒ mô hình null + lỗi ô; xét hợp lệ trước khi đọc — lessons #18) · Người nhận (CHỈ Nộp, ≤ 200) · Lý do* (≤ 500; Nộp điền sẵn, Chi hỏi «Chi cho ai, việc gì»).
// Gợi ý (dev chốt 2026-12-13): «Trong két phải có» đọc từ phiếu đóng ca (quyền Shift/Close — `showDrawer`; không đọc được thì ẩn, KHÔNG chặn) · còn lại sau khi ghi · vượt tiền trong két · vượt hạn mức CF-19 báo TRƯỚC khi ghi.
// `requestId` theo ý định (lessons #22) — giữ khi bấm lại, mã mới sau OK / ERR-STATE. Lỗi / từ chối (CA_CHUA_MO, CA_CHO_DUYET, ERR-STATE, ERR-BUSY): giữ hộp + mọi giá trị, thông điệp ở ĐẦU thân.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { loadAll } from '../../../shared/stable-load.util';
import type { ShiftCloseSheetDTO } from '../../shift/shift.model';
import { ShiftService } from '../../shift/shift.service';
import { SCM_RECIPIENT_MAX, SCM_TEXT_MAX, SCM_TYPE, ShiftCashMovementContextDTO, ShiftCashMovementItemDTO, ShiftCashMovementSaveResultDTO } from '../shift-cash-movement.model';
import { ShiftCashMovementService } from '../shift-cash-movement.service';
import { DrawerHint, addState, buildAddPayload, cleanText, drawerHint, fingerprintOf, formFieldOf, isValidAmount, mustStop, outcomeKind, sameHotelTurn, surplusOverOpening, trimmedMaxLength } from '../shift-cash-movement.util';
import { dupIsSame, newCashIntent, sendWithIntent } from '../shift-cash-movement.intent';

interface TopNote {
  tone: 'warn' | 'error';
  text: string;
}

export interface CashAddData {
  dto: null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Loại khoản theo nút đã bấm (0 Nộp quỹ · 1 Chi tiền mặt). */
  type: number;
  /** Người ghi đọc được phiếu đóng ca (quyền Shift/Close) ⇒ hộp hiện «Trong két phải có». */
  showDrawer?: boolean;
  /** Gọi sau khi lệnh ĐÃ ghi hoặc ERR-STATE — màn nạp lại. */
  onChanged?: () => void;
}

@Component({
  selector: 'app-shift-cash-movement-add-form',
  templateUrl: './shift-cash-movement-add-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftCashMovementService, ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashMovementAddFormComponent extends BaseDialogModuleComponent<ShiftCashMovementItemDTO, unknown, ShiftCashMovementService> implements OnInit, OnDestroy {
  override moduleName = 'ShiftCashMovement';
  override modulePrefix = 'shift-cash-movement';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: TopNote | null = null;
  context: ShiftCashMovementContextDTO | null = null;
  /** Tiền phải có trong két và tiền đầu ca; null = không được đọc hoặc đọc lỗi (hộp vẫn ghi được). */
  drawer: { expected: number; opening: number } | null = null;

  private readonly shiftService: ShiftService;
  private readonly intent: RequestIntent;
  private loadSubscription?: Subscription;
  private destroyed = false;

  /** Dựng form (số tiền, lý do, người nhận) và bộ giữ mã RequestIntent theo loại khoản. */
  constructor(
    dialogRef: MatDialogRef<ShiftCashMovementAddFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: CashAddData,
    injector: Injector,
  ) {
    super(injector, ShiftCashMovementService, dialogRef);
    this.shiftService = injector.get(ShiftService);
    this.intent = newCashIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `add:${data.type}`);
    this.form = this.fb.group({
      amount: [null, [(c: AbstractControl) => this.amountRule(c)]],
      reason: [this.isDrop ? this.translate.instant('shift-cash-movement.form.dropReason') : null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), (c: AbstractControl) => trimmedMaxLength(c.value, SCM_TEXT_MAX)]],
      recipient: [null, [(c: AbstractControl) => trimmedMaxLength(c.value, SCM_RECIPIENT_MAX)]],
    });
  }

  /** Gắn nhãn dịch rồi nạp ngữ cảnh ca (trạng thái, hạn mức) và tiền trong két. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['amount', 'reason', 'recipient']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `shift-cash-movement.form.${name === 'reason' && !this.isDrop ? 'payoutReason' : name}`;
    }
    this.load();
  }

  /** Đánh dấu hộp đã đóng và huỷ lượt nạp đang chờ. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
  }

  /** Hộp đang ở chế độ Nộp quỹ (có ô Người nhận). */
  get isDrop(): boolean { return this.data.type === SCM_TYPE.NopKet; }

  /** Tiêu đề hộp theo loại. */
  get titleText(): string { return this.translate.instant(this.isDrop ? 'shift-cash-movement.addDrop' : 'shift-cash-movement.addPayout'); }

  /** Gợi ý quanh ô Số tiền: còn lại trong két, vượt tiền trong két, vượt hạn mức chi. */
  get hint(): DrawerHint { return drawerHint(this.data.type, this.form.get('amount')?.value, this.drawer?.expected ?? null, this.context?.payoutApprovalLimit); }

  /** Đang chờ phiếu đóng ca để hiện «Tiền phải có trong két» (người đọc được phiếu): giữ chỗ bằng khung chờ cùng cỡ. */
  get drawerPending(): boolean { return this.state === 'loading' && !!this.data.showDrawer && !this.drawer; }

  /** Phần vượt tiền đầu ca để gợi ý nộp; khoản Chi hoặc chưa biết tiền trong két ⇒ 0 (nút ẩn). */
  get surplus(): number { return this.isDrop && this.drawer ? surplusOverOpening(this.drawer.expected, this.drawer.opening) : 0; }

  /** Điền phần vượt tiền đầu ca vào ô Số tiền. */
  takeSurplus(): void {
    const amount = this.form.get('amount')!;
    amount.setValue(this.surplus);
    amount.markAsDirty();
    this.cdr.markForCheck();
  }

  /** Số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nút chính mang số tiền («Chi 200.000 đ») khi số hợp lệ. */
  get saveLabel(): string {
    const amount = this.form.get('amount')?.value;
    const key = this.isDrop ? 'shift-cash-movement.form.saveDrop' : 'shift-cash-movement.form.savePayout';
    return isValidAmount(amount) ? this.translate.instant(key, { amount: this.money(amount) }) : this.translate.instant(`${key}Empty`);
  }

  /** Ca không còn Open (chưa có ca / chờ duyệt đóng) ⇒ khoá nút ghi. */
  get blocked(): boolean { return !addState(this.context).enabled; }

  /** Nạp ngữ cảnh ca và (khi được đọc) phiếu đóng ca CÙNG LÚC rồi vẽ một lượt; phiếu lỗi chỉ làm mất dòng tiền trong két. Bản đọc về chỉ gộp khi còn cùng khách sạn (lessons #25). */
  load(): void {
    this.loadSubscription?.unsubscribe();
    this.state = 'loading';
    const turn = this.roleContext.currentDepartment;
    this.loadSubscription = loadAll({ context: this.service.context(), sheet: this.data.showDrawer ? this.shiftService.closeSheet() : of(null) }, ['sheet']).subscribe({
      next: ({ context: res, sheet: sheetRes }) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const sheet = sheetRes && this.responseAdapter.mutation(sheetRes).ok ? this.responseAdapter.payload<ShiftCloseSheetDTO>(sheetRes) : null;
        this.drawer = sheet ? { expected: sheet.expectedCash, opening: sheet.openingCash } : null;
        const outcome = this.responseAdapter.mutation(res);
        const context = outcome.ok ? this.responseAdapter.payload<ShiftCashMovementContextDTO>(res) : null;
        if (!context) {
          this.state = 'failed';
        } else {
          this.context = context;
          const add = addState(context);
          if (!add.enabled && add.reasonKey) this.topNote = { tone: 'warn', text: this.translate.instant(add.reasonKey) };
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Luật ô Số tiền: bắt buộc, số nguyên đồng từ 1, tối đa 13 chữ số (R-10-08-4). Ô `moneyInput` báo chuỗi xấu bằng giá trị null ⇒ coi như thiếu (lessons #18). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return { required: true };
    return isValidAmount(value) ? null : { amountInvalid: { messageKey: 'shift-cash-movement.err.amount' } };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.state !== 'ready' || this.blocked || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Ghi khoản theo ý định; OK / ERR-DUP đóng hộp (kèm cảnh báo vượt hạn mức nếu có), lỗi và từ chối giữ hộp + giá trị với thông điệp ở đầu thân. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildAddPayload(this.data.type, this.form.getRawValue(), '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.add({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'ok' || kind === 'dup' || kind === 'state') this.data.onChanged?.();
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift-cash-movement.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') {
        const result = this.responseAdapter.payload<ShiftCashMovementSaveResultDTO>(sent.res);
        const message = result?.overLimit
          ? this.translate.instant('shift-cash-movement.overLimit', { limit: formatMoneyVi(result.payoutApprovalLimit ?? 0, { maxDecimals: 0 }) })
          : this.translate.instant('shift-cash-movement.added');
        return { ...(sent.res as object), message };
      }
      const field = formFieldOf(sent.outcome.field);
      if (kind === 'field' && this.form.get(field)?.enabled) return { ...(sent.res as object), field };
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift-cash-movement.saveFailed') };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: interceptor đã báo; giữ giá trị + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
