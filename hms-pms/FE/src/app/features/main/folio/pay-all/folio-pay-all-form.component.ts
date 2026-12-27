// pay-all/folio-pay-all-form.component.ts — M12 «Hộp Thanh toán các bill còn số dư» (form-dialog create-only, dialog-xl, tông warn; F-08-03 R-08-03-27…31, lệnh `PostPaymentAllBills`; hành động NHẠY CẢM, MỘT lệnh nguyên tử).
// Bảng chỉ đọc: bill Folio chưa đóng sổ có số dư khác 0 (`SearchBills` BalanceSign = NonZero, OnlyOpenFolios; đọc tối đa hai trang × 100 để đủ 200 bill) — dư dương ⇒ Payment, dư âm ⇒ Refund, số tiền = |số dư|;
// «Còn [M] bill chưa hiện» khi vượt 200. MỘT dịch vụ Payment (bill dư dương) + MỘT dịch vụ Refund (bill dư âm) + Mã tham chiếu dùng chung. Lệnh mang số dư KỲ VỌNG của từng bill lúc mở: máy chủ so lại (ERR-STATE khi đã đổi ⇒ «Tải lại bảng»).
// Có hộp xác nhận trước khi gửi và cảnh báo MỀM trùng mã tham chiếu. KHÔNG «LƯU & THÊM MỚI» (UL22). UI/UX HOÃN (ui-debt.md UI-08-03-2): control có sẵn, KHÔNG SCSS riêng.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { OpenShiftButtonComponent } from '../../../shared/open-shift-button.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_MAX_BILLS, FOLIO_PAYMENT_KIND, FolioBillDTO, FolioPostContextDTO, FolioServiceOptionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { IntentSend } from '../folio.intent';
import { folioMoney, methodLabel, mustStop, numOrNull } from '../folio.util';
import { PAY_ALL_PAGE_SIZE, PayAllPlan, PayAllRow, buildPayAllPayload, payAllPlan } from '../folio.dot2.util';
import type { SimpleTableColumn } from '@ui/simple-table';
import { balanceToneClass } from '../../../shared/balance-tone.util';

export interface FolioPayAllData extends FolioWriteData {}

@Component({
  selector: 'app-folio-pay-all-form',
  templateUrl: './folio-pay-all-form.component.html',
  imports: [SharedModule, OpenShiftButtonComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioPayAllFormComponent extends FolioWriteBase implements OnInit {
  /** Màu số dư dùng chung của mọi màn (A-237). */
  readonly toneClass = balanceToneClass;
  paymentOptions: { id: number; name: string }[] = [];
  refundOptions: { id: number; name: string }[] = [];
  /** Nạp danh sách dịch vụ hoàn tiền (vòng 4 R4-5): lỗi ⇒ câu báo + «Tải lại» như bảng bill (không im lặng để ô Refund trống). */
  refundState: 'loading' | 'ready' | 'error' = 'loading';
  /** Bảng bill còn số dư: trạng thái nạp riêng (lỗi ⇒ «Tải lại bảng», không để người dùng kẹt — lessons #27). */
  billsState: 'loading' | 'ready' | 'error' = 'loading';
  plan: PayAllPlan = payAllPlan([]);
  readonly maxBills = FOLIO_MAX_BILLS;
  /** Cột bảng «Bill còn số dư» (vòng 2 R2-6: g-simple-table của lõi — tiêu đề thẳng giá trị; tiền canh phải, Trang canh giữa). */
  readonly billColumns: SimpleTableColumn<PayAllRow>[] = [
    { key: 'folioName', label: 'folio.payAll.col.folio', ellipsis: true },
    { key: 'page', label: 'folio.col.page', type: 'number', align: 'center' },
    { key: 'balance', label: 'folio.payAll.col.balance', type: 'number', format: (v) => (typeof v === 'number' ? this.money(v) : String(v ?? '')) },
    { key: 'kind', label: 'folio.payAll.col.kind', format: (v) => this.translate.instant(`folio.payAll.kind.${String(v)}`) },
    { key: 'amount', label: 'folio.payAll.col.amount', type: 'number', format: (v) => (typeof v === 'number' ? this.money(v) : String(v ?? '')) },
  ];
  /** Hàng tổng của bảng bill (thay dòng chữ tổng cũ): «n bill» · «Tổng thu / Tổng hoàn» · số thu / số hoàn — dựng MỘT lần khi bảng về. */
  billFooter: Record<string, unknown> = {};
  private refundServices: FolioServiceOptionDTO[] = [];
  private billsSeq = 0;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (ba ô) và bộ giữ mã RequestIntent riêng cho (thanh toán các bill, đơn). */
  constructor(
    dialogRef: MatDialogRef<FolioPayAllFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioPayAllData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `payall:${data.reservationId}`);
    this.form = this.fb.group({
      paymentServiceId: [null, [(c: AbstractControl) => (this.plan.hasPayment && (c.value === null || c.value === '') ? { required: true } : null)]],
      refundServiceId: [null, [(c: AbstractControl) => (this.plan.hasRefund && (c.value === null || c.value === '') ? { required: true } : null)]],
      paymentRef: [null, [(c: AbstractControl) => (this.refRequired && !String(c.value ?? '').trim() ? { required: true } : null), Validators.maxLength(50)]],
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc rồi nạp ngữ cảnh, dịch vụ hoàn tiền và bảng bill. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['paymentServiceId', 'refundServiceId']) {
      this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
        this.form.get('paymentRef')!.updateValueAndValidity({ emitEvent: false });
        this.updateControlOptionsValueByName('paymentRef');
      });
    }
    this.load();
  }

  /** Tiêu đề hộp. */
  get titleText(): string { return this.translate.instant('folio.payAll.title'); }

  /** Mã tham chiếu bắt buộc khi MỘT trong hai dịch vụ đã chọn (của loại bill có mặt) có cờ `RequirePaymentRef`. */
  get refRequired(): boolean {
    const pay = this.plan.hasPayment ? this.context?.services.find((s) => s.id === numOrNull(this.form?.get('paymentServiceId')?.value)) : null;
    const refund = this.plan.hasRefund ? this.refundServices.find((s) => s.id === numOrNull(this.form?.get('refundServiceId')?.value)) : null;
    return !!pay?.requirePaymentRef || !!refund?.requirePaymentRef;
  }

  /** Nạp ngữ cảnh Thanh toán (ngày hệ thống, dịch vụ Payment) → dịch vụ Refund → bảng bill. */
  load(): void {
    this.loadContext('payment', FOLIO_PAYMENT_KIND.Payment, (ctx) => {
      this.paymentOptions = ctx.services.map((s) => ({ id: s.id, name: methodLabel(s.name, s.isCash, this.translate.instant('folio.post.payment.cash')) }));
      this.loadRefundServices();
      this.loadBills();
    });
  }

  /** Dịch vụ Refund (ngữ cảnh «payment» loại Hoàn tiền); lỗi / phản hồi không đọc được ⇒ `refundState = 'error'`: câu báo + «Tải lại» (vòng 4 R4-5); ô Refund vẫn bắt buộc khi có bill thừa. */
  loadRefundServices(): void {
    if (this.refundServices.length > 0) return;
    const turn = this.roleContext.currentDepartment;
    this.refundState = 'loading';
    this.service.postContext(this.reservationId, 'payment', FOLIO_PAYMENT_KIND.Refund).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const ctx = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioPostContextDTO>(res) : null;
        this.refundServices = ctx?.services ?? [];
        this.refundOptions = this.refundServices.map((s) => ({ id: s.id, name: methodLabel(s.name, s.isCash, this.translate.instant('folio.post.payment.cash')) }));
        this.refundState = ctx ? 'ready' : 'error';
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        this.refundState = 'error';
        this.cdr.markForCheck();
      },
    });
  }

  /** Nạp bảng bill còn số dư (lọc ở máy chủ); nạp lại sau ERR-STATE / lỗi giữ hộp và bỏ lượt cũ. */
  loadBills(): void {
    const seq = ++this.billsSeq;
    const turn = this.roleContext.currentDepartment;
    if (this.billsState !== 'ready') this.billsState = 'loading';
    this.fetchBills().then((result) => {
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.billsSeq) return;
      if (!result) {
        this.billsState = 'error';
      } else {
        this.plan = payAllPlan(result.rows, result.total);
        this.billFooter = { folioName: this.translate.instant('folio.payAll.footerCount', { n: this.plan.rows.length }), amount: `${this.money(this.plan.collect)} / ${this.money(this.plan.refund)}` };
        this.billsState = 'ready';
        // Vòng 2 m4: ô Payment / Refund bắt buộc THEO bảng (có bill dư dương / âm) ⇒ đọc lại ràng buộc vào controlOptions bằng hàm lõi ⇒ nhãn có dấu * đúng lúc.
        for (const name of ['paymentServiceId', 'refundServiceId', 'paymentRef']) {
          this.form.get(name)?.updateValueAndValidity({ emitEvent: false });
          this.updateControlOptionsValueByName(name);
        }
      }
      this.cdr.markForCheck();
    }).catch(() => {
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.billsSeq) return;
      this.billsState = 'error';
      this.cdr.markForCheck();
    });
  }

  /** Đọc tối đa hai trang bill (100 + 100) để đủ trần 200 của lệnh; lỗi ⇒ null. */
  private async fetchBills(): Promise<{ rows: FolioBillDTO[]; total: number } | null> {
    const query = (pageIndex: number) => ({ reservationId: this.reservationId, balanceSign: 'NonZero', onlyOpenFolios: true, pageIndex, pageSize: PAY_ALL_PAGE_SIZE });
    const first = await firstValueFrom(this.service.bills(query(1)));
    if (!this.responseAdapter.mutation(first).ok) return null;
    const head = this.responseAdapter.paged<FolioBillDTO>(first);
    let rows = [...head.rows];
    if (head.total > PAY_ALL_PAGE_SIZE && rows.length >= PAY_ALL_PAGE_SIZE) {
      const second = await firstValueFrom(this.service.bills(query(2)));
      if (!this.responseAdapter.mutation(second).ok) return null;
      rows = rows.concat(this.responseAdapter.paged<FolioBillDTO>(second).rows);
    }
    return { rows, total: head.total };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || this.billsState !== 'ready' || this.plan.rows.length === 0 || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi xác nhận (hành động nhạy cảm) rồi gửi lệnh; mọi lệnh không thành công đọc lại bảng bill. */
  private async save(): Promise<any> {
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.payAll.confirmTitle'),
      message: this.translate.instant('folio.payAll.confirmMessage', { n: this.plan.rows.length, collect: folioMoney(this.plan.collect), refund: folioMoney(this.plan.refund) }),
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('folio.payAll.ok'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    return this.send(false);
  }

  /** Gửi lệnh, kèm cờ xác nhận khi người dùng chọn «Vẫn ghi» sau cảnh báo trùng mã. */
  private async send(confirmDuplicateRef: boolean): Promise<any> {
    const draft = buildPayAllPayload(this.form.getRawValue(), this.reservationId, this.plan, confirmDuplicateRef, this.expectedDate, '');
    const result = await this.submit(draft, (requestId) => this.service.postPaymentAllBills({ ...draft, requestId }), { kind: 'payment', paymentKind: FOLIO_PAYMENT_KIND.Payment }, (sent) => this.askDuplicateRef(sent));
    if (!result && !this.destroyed) this.loadBills();
    return result;
  }

  /** Cảnh báo MỀM trùng mã tham chiếu: «Vẫn ghi» gửi lại với `confirmDuplicateRef`, «Quay lại» giữ hộp. */
  private async askDuplicateRef(sent: IntentSend): Promise<any> {
    const again = await this.askConfirm({
      title: this.translate.instant('folio.post.payment.dupRefTitle'), message: sent.outcome.message || this.translate.instant('folio.post.payment.dupRefMessage'),
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('folio.post.payment.dupRefOk'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!again || this.destroyed) return null;
    return this.send(true);
  }

  /** Câu thành công: «Đã thanh toán [N] bill». */
  protected override successMessage(_result: unknown, repeated: boolean): string {
    return this.translate.instant(repeated ? 'folio.payAll.doneAgain' : 'folio.payAll.done', { n: this.plan.rows.length });
  }
}
