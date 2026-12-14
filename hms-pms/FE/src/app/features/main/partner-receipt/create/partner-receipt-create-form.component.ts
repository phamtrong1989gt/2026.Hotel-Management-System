// create/partner-receipt-create-form.component.ts — M3 «Hộp Thu công nợ» (form-dialog create, dialog-lg, có footer; F-08-11 R-08-11-15…34, 41; UI-08-11-7/8) + M4 «Xác nhận thu» (ConfirmationDialog).
// Thân ở parts/partner-receive-body: còn nợ + «Thu đủ» · Số tiền* (nguyên đồng) · Dịch vụ* (Payment không tiền mặt) · Mã tham chiếu (* theo cờ dịch vụ) · Ghi chú; ngày hệ thống = ExpectedDate, đọc lại lúc ghi.
// Phân bổ TỰ TÍNH khi đổi số tiền (cũ nhất trước, ≤ 200 dòng); người dùng sửa một dòng thì thôi tính, «Tự phân bổ lại» trả về tự động. Bảng ô tiền đóng sẵn, mở khi «Sửa phân bổ» hoặc có ô sai.
// `requestId` theo ý định (lessons #22): giữ khi bấm lại / mất phản hồi; mã mới sau OK / ERR-STATE. ERR-STATE ⇒ nạp lại công nợ + phần còn nợ, giữ giá trị; ERR-DAY ⇒ làm mới ngày; ERR-BUSY ⇒ giữ hộp + mã.
// Ô tiền `moneyInput` (lessons #18): chuỗi xấu ⇒ mô hình null ⇒ coi như thiếu / sai, KHÔNG đọc `.value` để tự điền. Dừng sau await khi hộp đóng / đổi khách sạn (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { notBlank } from '@core/utils/field-validators.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { PR_REF_MAX, PR_TEXT_MAX, PartnerReceiptCreateContextDTO, PartnerReceiptSaveResultDTO, PartnerReceiptServiceOptionDTO, PartnerReceivableLineDTO } from '../partner-receipt.model';
import { PartnerReceiptService } from '../partner-receipt.service';
import {
  AllocationSummary, CreateBlock, allocationSummary, allocationValid, autoAllocate, buildCreatePayload, cleanText, createBlock, fingerprintOf, formFieldOf, isBlocked, isValidAmount, mustStop,
  outcomeKind, sameHotelTurn, trimmedMaxLength, allocationGroupError,
} from '../partner-receipt.util';
import { PartnerReceiveBodyComponent } from '../parts/partner-receive-body.component';
import { dupIsSame, newReceiptIntent, sendWithIntent } from '../partner-receipt.intent';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { LoadGate } from '../../../shared/stable-load.util';

interface TopNote {
  tone: 'warn' | 'error';
  text: string;
}

export interface PartnerReceiptCreateData {
  dto: null;
  partnerId: number;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Gọi sau khi lệnh ĐÃ ghi hoặc ERR-STATE — hộp cha nạp lại. */
  onChanged?: () => void;
}

@Component({
  selector: 'app-partner-receipt-create-form',
  templateUrl: './partner-receipt-create-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, PartnerReceiveBodyComponent],
  providers: [PartnerReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerReceiptCreateFormComponent extends BaseDialogModuleComponent<PartnerReceiptCreateContextDTO, unknown, PartnerReceiptService> implements OnInit, OnDestroy {
  override moduleName = 'PartnerReceipt';
  override modulePrefix = 'partner-receipt';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: TopNote | null = null;
  context: PartnerReceiptCreateContextDTO | null = null;
  /** Ô phân bổ: một control `t<TransactionId>` mỗi Receivable còn nợ. */
  allocForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  allocOptions: any = {};
  /** Người dùng đã sửa số phân bổ khác đề xuất ⇒ thôi tự tính. */
  manual = false;
  /** Người dùng mở bảng phân bổ. */
  editing = false;
  /** Đang tự điền: bỏ qua sự kiện đổi giá trị của chính mình. */
  private filling = false;
  private allocSubscription?: Subscription;
  /** Khung xương chỉ hiện khi chờ lâu (không nháy lúc mở hộp). */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());

  private readonly intent: RequestIntent;
  private loadSubscription?: Subscription;
  private readonly subscriptions: Subscription[] = [];
  private destroyed = false;

  /** Dựng form phiếu (dịch vụ, số tiền, mã tham chiếu, ghi chú) và bộ giữ mã RequestIntent theo đối tác. */
  constructor(
    dialogRef: MatDialogRef<PartnerReceiptCreateFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: PartnerReceiptCreateData,
    injector: Injector,
  ) {
    super(injector, PartnerReceiptService, dialogRef);
    this.intent = newReceiptIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `create:${data.partnerId}`);
    this.form = this.fb.group({
      serviceId: [null, [Validators.required]],
      amount: [null, [Validators.required, (c: AbstractControl) => this.amountRule(c)]],                       // R-08-11-18 · bắt buộc ở FormControl ⇒ có dấu * (FORM-REQ-01)
      paymentRef: [null, [(c: AbstractControl) => trimmedMaxLength(c.value, PR_REF_MAX), (c: AbstractControl) => (c.hasValidator(Validators.required) ? notBlank(c) : null)]],   // bắt buộc THEO DỊCH VỤ — syncPaymentRefRule (FORM-REQ-03); toàn khoảng trắng = trống chỉ khi bắt buộc
      note: [null, [(c: AbstractControl) => trimmedMaxLength(c.value, PR_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn dịch rồi nạp ngữ cảnh (công nợ, dịch vụ, Receivable còn nợ). */
  ngOnInit(): void {
    this.initFormWithDto();
    // Lưới phân bổ là control CON của form footer + luật NHÓM (vượt / quá 200 / sai) ⇒ form không hợp lệ thì nút «Xác nhận thực hiện» khoá (R-08-11-41).
    this.form.addControl('alloc', this.allocForm);
    // FORM-REQ-NA: luật phân bổ cấp nhóm (vượt số tiền / quá 200 dòng / dòng sai — R-08-11-41), không phải luật bắt buộc của ô nào.
    this.form.addValidators(() => allocationGroupError(this.summary));
    for (const name of ['serviceId', 'amount', 'paymentRef', 'note']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `partner-receipt.form.${name}`;
    }
    this.subscriptions.push(this.form.get('serviceId')!.valueChanges.subscribe(() => this.syncPaymentRefRule()));
    this.subscriptions.push(this.form.get('amount')!.valueChanges.subscribe(() => { if (!this.manual) this.fill(); }));   // R-08-11-23
    this.load();
  }

  /** Đánh dấu hộp đã đóng và huỷ lượt nạp đang chờ. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
    this.allocSubscription?.unsubscribe();
    this.subscriptions.forEach((s) => s.unsubscribe());
    this.loadGate.dispose();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Thu công nợ · [Mã] [Tên đối tác]». */
  get titleText(): string { return this.translate.instant('partner-receipt.receiveForm.title', { code: this.context?.partnerCode ?? '', name: this.context?.partnerName ?? '' }); }

  /** Dịch vụ chọn được (R-08-11-15). */
  get services(): PartnerReceiptServiceOptionDTO[] { return this.context?.services ?? []; }

  /** Dịch vụ đang chọn. */
  get selectedService(): PartnerReceiptServiceOptionDTO | null {
    const id = this.form?.get('serviceId')?.value;
    return this.services.find((x) => x.id === id) ?? null;
  }

  /** Danh sách dịch vụ rỗng ⇒ khoá hộp (R-08-11-16). */
  get noService(): boolean { return this.state === 'ready' && this.services.length === 0; }

  /** Receivable còn nợ, cũ nhất trước. */
  get lines(): PartnerReceivableLineDTO[] { return this.context?.receivables ?? []; }

  /** Giá trị phân bổ theo giao dịch. */
  get allocationValues(): Record<number, unknown> {
    const raw = this.allocForm.getRawValue() as Record<string, unknown>;
    return Object.fromEntries(Object.entries(raw).map(([k, v]) => [Number(k.slice(1)), v]));
  }

  /** Tóm tắt A / B · C. */
  get summary(): AllocationSummary { return allocationSummary(this.allocationValues, this.lines, this.amountValue); }

  /** Lý do khoá «Xác nhận thực hiện» (R-08-11-41). */
  get block(): CreateBlock {
    return createBlock({ amount: this.amountValue, debt: this.context?.debt ?? 0, requireRef: !!this.selectedService?.requirePaymentRef, paymentRef: this.form.get('paymentRef')?.value, summary: this.summary });
  }

  /** Nút xác nhận khoá. */
  get blocked(): boolean { return this.state !== 'ready' || this.noService || !this.selectedService || isBlocked(this.block); }

  /** Số tiền VND nguyên. */
  money(value: number | null | undefined): string { return formatMoneyVi(value ?? 0, { maxDecimals: 0 }); }

  /** Nạp ngữ cảnh; bản đọc về chỉ gộp khi còn cùng khách sạn (lessons #25). Giữ số phân bổ đã nhập của các dòng còn trong danh sách mới (ERR-STATE / ERR-DAY). */
  load(): void {
    this.loadSubscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    if (!this.context) { this.state = 'loading'; this.loadGate.start(); }
    this.loadSubscription = this.service.createContext(this.data.partnerId).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const context = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<PartnerReceiptCreateContextDTO>(res) : null;
        if (!context) {
          this.state = this.context ? 'ready' : 'failed';
        } else {
          this.applyContext(context);
          this.state = 'ready';
        }
        this.loadGate.stop();
        this.cdr.markForCheck();
      },
      error: () => { this.state = this.context ? 'ready' : 'failed'; this.loadGate.stop(); this.cdr.markForCheck(); },
    });
  }

  /** Bảng phân bổ đang mở: người dùng mở, hoặc có ô sai (để nút chính còn nhảy tới được ô lỗi). */
  get allocationOpen(): boolean { return this.editing || this.summary.invalid; }

  /** «Thu đủ»: số tiền = công nợ còn lại. */
  payAll(): void {
    const control = this.form.get('amount')!;
    control.setValue(this.context?.debt ?? null);
    control.markAsDirty();
  }

  /** «Tự phân bổ lại»: bỏ phần đã sửa tay, chạy lại đề xuất cũ nhất trước (R-08-11-23). */
  autoAgain(): void {
    this.manual = false;
    this.fill();
  }

  /** Điền đề xuất cũ nhất trước theo số tiền hiện tại vào các ô phân bổ. Đặt từng ô tại chỗ rồi tính lại form MỘT lần (chạy mỗi lần gõ, tối đa vài trăm dòng). */
  private fill(): void {
    const suggestion = autoAllocate(this.lines, this.amountValue);
    this.filling = true;
    for (const line of this.lines) this.allocForm.get(this.key(line.transactionId))?.setValue(suggestion[line.transactionId] ?? null, { onlySelf: true });
    this.allocForm.updateValueAndValidity();
    this.filling = false;
    this.cdr.markForCheck();
  }

  /** Ô phân bổ đổi: khác đề xuất theo số tiền hiện tại ⇒ người dùng đang tự phân bổ. */
  private onAllocationChanged(): void {
    if (this.filling) return;
    const suggestion = autoAllocate(this.lines, this.amountValue);
    this.manual = this.lines.some((line) => (this.allocForm.get(this.key(line.transactionId))?.value || 0) !== (suggestion[line.transactionId] ?? 0));
    this.cdr.markForCheck();
  }

  /** Tên control của một dòng. */
  key(transactionId: number): string { return `t${transactionId}`; }

  override saveApi = (_isEdit: boolean): any => {
    if (this.blocked || !this.form.valid || this.allocForm.invalid) return this.errorResult(this.translate.instant('validate.format'));
    return this.confirmAndSave();
  };

  /** M4 «Thu công nợ [Tên]?» rồi gửi; trùng mã tham chiếu ⇒ hỏi tiếp rồi gửi lại cùng ý định với cờ xác nhận (R-08-11-21). */
  private async confirmAndSave(): Promise<any> {
    const summary = this.summary;
    const amount = this.amountValue ?? 0;
    const ok = await this.ask({
      title: this.translate.instant('partner-receipt.confirm.title', { name: this.context?.partnerName ?? '' }),
      message: this.confirmMessage(summary, amount),
      icon: 'payments', variant: 'info', okLabel: this.translate.instant('partner-receipt.confirm.ok'), focusOk: true,
    });
    if (!ok) return null;
    let result = await this.save(false);
    if (result === 'dupRef') {
      const again = await this.ask({ title: this.translate.instant('partner-receipt.dupRef.title'), message: this.topNote?.text ?? '', icon: 'warning', variant: 'warn', okLabel: this.translate.instant('partner-receipt.dupRef.ok') });
      if (!again) return null;
      result = await this.save(true);
    }
    return result === 'dupRef' ? null : result;
  }

  /** Câu xác nhận M4, mỗi ý một dòng (hộp lõi tách theo xuống dòng). */
  private confirmMessage(summary: AllocationSummary, amount: number): string {
    const line = (key: string, params: Record<string, unknown> = {}): string => this.translate.instant(`partner-receipt.receiveForm.confirm.${key}`, params);
    return [
      line('amount', { amount: this.money(amount) }),
      line('service', { service: this.selectedService?.name ?? '' }),
      line('ref', { ref: cleanText(this.form.get('paymentRef')?.value) ?? '—' }),
      line('allocated', { count: summary.count, total: this.money(summary.total) }),
      line('left', { left: this.money(summary.left) }),
      line('after', { after: this.money((this.context?.debt ?? 0) - amount) }),
      line('warning'),
    ].join('\n');
  }

  /** Hộp xác nhận lõi; true khi bấm xác nhận. */
  private async ask(data: { title: string; message: string; icon: string; variant: any; okLabel: string; focusOk?: boolean }): Promise<boolean> {
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  /** Gửi K20 theo ý định; trả phản hồi cho footer (đóng + toast) hoặc null (giữ hộp) / 'dupRef'. */
  private async save(confirmDuplicateRef: boolean): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildCreatePayload(this.data.partnerId, this.form.getRawValue(), this.allocationValues, this.context?.systemDate ?? null, confirmDuplicateRef, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.createReceipt({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'ok' || kind === 'dup' || kind === 'state') this.data.onChanged?.();
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('partner-receipt.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') {
        const result = this.responseAdapter.payload<PartnerReceiptSaveResultDTO>(sent.res);
        return { ...(sent.res as object), message: this.translate.instant('partner-receipt.create.done', { amount: this.money(result?.amount ?? draft.amount ?? 0), name: this.context?.partnerName ?? '' }) };
      }
      if (kind === 'dupRef') {
        this.topNote = { tone: 'warn', text: sent.outcome.message || this.translate.instant('partner-receipt.dupRef.title') };
        return 'dupRef';
      }
      if (kind === 'state' || kind === 'day') this.load();   // công nợ / phần còn nợ / ngày hệ thống mới; giữ giá trị đã nhập
      const field = formFieldOf(sent.outcome.field);
      if (kind === 'field' && this.form.get(field)?.enabled) return { ...(sent.res as object), field };
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('partner-receipt.saveFailed') };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: interceptor đã báo; giữ giá trị + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Số tiền đã nhập (null khi trống / chuỗi xấu — lessons #18). */
  get amountValue(): number | null {
    const value = this.form?.get('amount')?.value;
    return typeof value === 'number' && Number.isFinite(value) ? value : null;
  }

  /** Luật ô Số tiền: bắt buộc, nguyên đồng 1..9,999,999,999,999 (R-08-11-18), không vượt công nợ còn lại (R-08-11-19). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return null;   // trống: Validators.required của ô báo (FORM-REQ-01)
    if (value === 0) return { amountZero: { messageKey: 'partner-receipt.err.amountZero' } };
    if (!isValidAmount(value)) return { amountInvalid: { messageKey: 'partner-receipt.err.amount' } };
    const debt = this.context?.debt ?? 0;
    return value > debt ? { overDebt: { messageKey: 'partner-receipt.err.overDebt', params: { debt: this.money(debt) } } } : null;
  }

  /**
   * Mã tham chiếu bắt buộc THEO dịch vụ đang chọn (`requirePaymentRef`): thêm / bỏ `Validators.required` CHỈ khi trạng thái đổi, kiểm lại ô và dựng lại `controlOptions` để dấu * theo kịp (FORM-REQ-03).
   * Gọi khi đổi dịch vụ và sau mỗi lần nạp ngữ cảnh (danh sách dịch vụ về sau ô đã có giá trị). Tác dụng phụ: đổi validator của ô.
   */
  private syncPaymentRefRule(): void {
    const control = this.form.get('paymentRef');
    if (!control) return;
    const required = !!this.selectedService?.requirePaymentRef;
    if (required !== control.hasValidator(Validators.required)) {
      if (required) control.addValidators(Validators.required);
      else control.removeValidators(Validators.required);
      this.updateControlOptionsValueByName('paymentRef');
    }
    control.updateValueAndValidity({ emitEvent: false });
  }

  /** Nạp ngữ cảnh mới: dựng lại control phân bổ, giữ số đã nhập của dòng còn trong danh sách. */
  private applyContext(context: PartnerReceiptCreateContextDTO): void {
    const previous = this.allocForm.getRawValue() as Record<string, number | null>;
    const group = new FormGroup<Record<string, FormControl<number | null>>>({});
    for (const line of context.receivables) {
      const name = this.key(line.transactionId);
      const outstanding = line.outstanding;
      group.addControl(name, new FormControl<number | null>(previous[name] ?? null, [(c: AbstractControl) => (allocationValid(c.value, outstanding) ? null : { allocation: { messageKey: 'partner-receipt.err.allocation', params: { max: this.money(outstanding) } } })]));
    }
    this.context = context;
    this.allocForm = group;
    this.form.setControl('alloc', group);   // giữ lưới là control con của form footer (luật nhóm chạy lại)
    this.allocOptions = this.appCommon.getAllControlOptions(group, 'partner-receipt.alloc');
    for (const option of Object.values(this.allocOptions) as any[]) option.label = '';   // tên đã ở tiêu đề cột — ô trong bảng không lặp nhãn
    this.allocSubscription?.unsubscribe();
    this.allocSubscription = group.valueChanges.subscribe(() => this.onAllocationChanged());
    this.form.get('amount')?.updateValueAndValidity({ emitEvent: false });
    if (!this.manual) this.fill();   // danh sách khoản nợ mới ⇒ đề xuất lại; đang tự phân bổ thì giữ số đã nhập
    this.syncPaymentRefRule();
    if (context.services.length === 0) this.topNote = { tone: 'error', text: this.translate.instant('partner-receipt.err.noService') };
  }
}
