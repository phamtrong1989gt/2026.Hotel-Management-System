// compensate/complaint-compensate-form.component.ts — M4 «Ghi đền bù cho khiếu nại» (ComplaintCompensateForm, form-dialog edit, dialog-lg; F-13-02 M2) + M5 «Xác nhận ghi đền bù» (ComplaintCompensateConfirm, confirm dialog-md).
// Mở hộp ⇒ GetCompensationContext (mốc Status / UpdatedDate / TransactionId, dịch vụ COMPENSATION, ngày hệ thống = ExpectedDate, phòng-đơn, bill, mặc định, lý do chặn). Nhóm «Nơi ghi»: Phòng liên quan* · Folio chịu ghi*
// (Folio của phòng-đơn Giữ chỗ / Đang ở + «Sổ quỹ chung») · Trang* («Trang n · còn nợ X»). Nhóm «Khoản đền bù»: Số tiền* (ô tiền nguyên đồng, mặc định giá dịch vụ > 0; dòng «Số khách còn nợ · Còn lại sau đền bù»)
// · Lý do* ≤ 500. Ghi QUA Folio (DEV CHỐT 2): máy chủ từ chối (đơn hết phòng Giữ chỗ / Đang ở ⇒ ERR-STATE kèm câu đặc tả, vượt trần, Folio đóng sổ…) ⇒ hiện NGUYÊN VĂN ở đầu thân, giữ giá trị;
// ERR-STATE / ERR-DAY ⇒ nạp lại ngữ cảnh (mã mới). Ô tiền bị từ chối không coi là trống (lessons #18).
// «Validate = CHỈ lõi» (UL34): bill không còn nợ / vượt trần là lỗi CỦA ô Số tiền (`amountRule` mang câu, lõi hiện dưới ô) — không vẽ chữ đỏ ở dòng số dư. Nút tự dựng (M5 + ý định) nên bấm khi form còn lỗi
// ⇒ `markAllAsTouched` + `focusFirstInvalid` của lõi; nút chỉ khoá theo điều kiện nghiệp vụ (chưa nạp, bị chặn, thiếu ngày hệ thống, đang xử lý).
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { cellDate } from '@ui/base/base-main-module.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { formatMoneyVi } from '@core/utils/money.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { COMPLAINT_MAIN_FOLIO, COMPLAINT_REASON_MAX, ComplaintCompensationContextDTO, ComplaintSaveResultDTO } from '../complaint.model';
import { ComplaintService } from '../complaint.service';
import { ComplaintWriteBase, ComplaintWriteData } from '../complaint.write-base';
import {
  balanceAfter, billBalance, billsOf, buildCompensatePayload, compensationIssue, defaultAmount, folioChoices, idOrNull, readMoney, roomStatusKey, textIssue,
} from '../complaint.util';

@Component({
  selector: 'app-complaint-compensate-form',
  templateUrl: './complaint-compensate-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintCompensateFormComponent extends ComplaintWriteBase implements OnInit {
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  context: ComplaintCompensationContextDTO | null = null;
  info: CtInfoOption[] = [];
  roomOptions: { id: number; name: string }[] = [];
  folioOptions: { id: number; name: string }[] = [];
  pageOptions: { id: number; name: string }[] = [];
  private readonly intent: RequestIntent;
  private readonly destroyRef = inject(DestroyRef);
  /** Phần tử gốc của hộp — vùng `focusFirstInvalid` tìm ô lỗi đầu. */
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Dựng form năm ô và bộ giữ mã `compensate:<Id>`. */
  constructor(
    dialogRef: MatDialogRef<ComplaintCompensateFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ComplaintWriteData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`compensate:${data.complaint.id}`);
    this.form = this.fb.group({
      useReservationRoomId: [null, [(c: AbstractControl) => (idOrNull(c.value) === null ? { roomRequired: { messageKey: 'complaint.err.useRoomRequired' } } : null)]],
      folioReservationRoomId: [null, [(c: AbstractControl) => (c.value === null || c.value === undefined || c.value === '' ? { folioRequired: { messageKey: 'complaint.err.folioRequired' } } : null)]],
      page: [null, [(c: AbstractControl) => (idOrNull(c.value) === null ? { pageRequired: { messageKey: 'complaint.err.pageRequired' } } : null)]],
      amount: [null, [(c: AbstractControl) => this.amountRule(c)]],
      reason: ['', [(c: AbstractControl) => this.reasonRule(c)]],
    });
  }

  /** Gắn nhãn, theo dõi Folio / trang (tính lại trần số tiền) và nạp ngữ cảnh. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['useReservationRoomId', 'folioReservationRoomId', 'page', 'amount', 'reason']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `complaint.form.${name}`;
    }
    this.form.get('folioReservationRoomId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onFolioChanged(v));
    this.form.get('page')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('amount')!.updateValueAndValidity({ emitEvent: false }));
    this.load();
  }

  /** Tiêu đề «Ghi đền bù cho khiếu nại [Id]». */
  get titleText(): string { return this.translate.instant('complaint.compensate.title', { id: this.data.complaint.id }); }

  /** Lý do không ghi được (BlockMessage của máy chủ) — nút khoá. */
  get blockMessage(): string | null { return this.context?.blockCode ? this.context.blockMessage || this.translate.instant('complaint.compensate.blocked') : null; }

  /** Số khách còn nợ của bill chịu ghi (Folio + trang). */
  get balanceNow(): number {
    return billBalance(this.context?.bills ?? [], this.folioValue, idOrNull(this.form.get('page')?.value));
  }

  /** Còn lại sau đền bù (null khi chưa có số tiền hợp lệ). */
  get balanceLeft(): number | null {
    const c = this.form.get('amount');
    return balanceAfter(readMoney(c?.value, c?.errors), this.balanceNow);
  }

  /**
   * Xác nhận khoá theo điều kiện NGHIỆP VỤ: chưa tải, bị chặn, chưa có ngày hệ thống, đang xử lý. Form còn lỗi (kể cả vượt trần / bill không còn nợ — lỗi của ô Số tiền) KHÔNG khoá nút:
   * bấm ⇒ `save()` hiện mọi lỗi dưới ô + nhảy tới ô lỗi đầu (luật «Validate chuẩn form» (4)).
   */
  get canSave(): boolean {
    return this.loadState === 'ready' && !!this.context && !this.blockMessage && !!this.context.systemDate && !this.busy && !this.confirming;
  }

  /** Định dạng tiền nguyên đồng. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Folio đang chọn (0 = sổ quỹ chung). */
  private get folioValue(): number | null {
    const v = this.form.get('folioReservationRoomId')?.value;
    return v === null || v === undefined || v === '' ? null : Number(v);
  }

  /** Nạp (lại) ngữ cảnh; lần đầu điền mặc định (phòng liên quan / Folio / trang / số tiền = giá dịch vụ). */
  load(): void {
    const first = this.context === null;
    if (first) this.loadState = 'loading';
    const turn = this.turn;
    this.service.compensationContext(this.data.complaint.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        const ctx = outcome.ok ? this.responseAdapter.payload<ComplaintCompensationContextDTO>(res) ?? null : null;
        if (!ctx) {
          if (first) this.loadState = 'failed'; else this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('complaint.compensate.loadError') };
          this.cdr.markForCheck();
          return;
        }
        this.context = ctx;
        this.fill(ctx, first);
        this.loadState = 'ready';
        this.cdr.markForCheck();
      },
      error: () => { if (first) this.loadState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng dải chỉ đọc + ô chọn từ ngữ cảnh; chỉ điền giá trị mặc định ở lần đọc đầu. */
  private fill(ctx: ComplaintCompensationContextDTO, first: boolean): void {
    const t = (key: string, p?: Record<string, unknown>) => this.translate.instant(key, p);
    this.info = [
      { label: t('complaint.compensate.service'), value: ctx.serviceName ?? '—' },
      { label: t('complaint.compensate.systemDate'), value: ctx.systemDate ?? '—', cell: ctx.systemDate ? cellDate() : undefined },
    ];
    this.roomOptions = ctx.rooms.map((r) => ({ id: r.reservationRoomId, name: `${r.roomCode ?? t('complaint.noRoom')} · ${t('complaint.roomStatus.' + roomStatusKey(r.status))}` }));
    this.folioOptions = folioChoices(ctx.rooms).map((f) => ({ id: f.id, name: f.id === COMPLAINT_MAIN_FOLIO ? t('complaint.compensate.mainFolio') : t('complaint.compensate.roomFolio', { room: f.roomCode ?? t('complaint.noRoom') }) }));
    if (first) {
      const folio = ctx.defaultFolioReservationRoomId ?? COMPLAINT_MAIN_FOLIO;
      this.form.patchValue({
        useReservationRoomId: ctx.defaultUseReservationRoomId ?? this.data.complaint.reservationRoomId ?? null,
        folioReservationRoomId: this.folioOptions.some((o) => o.id === folio) ? folio : COMPLAINT_MAIN_FOLIO,
        amount: defaultAmount(ctx.defaultPrice),
      }, { emitEvent: false });
      this.buildPages(ctx.defaultPage);
    } else {
      this.buildPages(idOrNull(this.form.get('page')?.value));
    }
    for (const name of ['page', 'amount']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
  }

  /** Đổi Folio ⇒ dựng lại danh sách trang (ưu tiên trang còn nợ). */
  private onFolioChanged(_: unknown): void {
    this.buildPages(null);
    this.form.get('amount')!.updateValueAndValidity({ emitEvent: false });
  }

  /** Danh sách trang của Folio đang chọn «Trang n · còn nợ X»; giữ trang `keep` nếu còn, không thì trang còn nợ đầu tiên. */
  private buildPages(keep: number | null): void {
    const bills = billsOf(this.context?.bills ?? [], this.folioValue);
    this.pageOptions = bills.map((b) => ({ id: b.page, name: this.translate.instant('complaint.compensate.pageOption', { page: b.page, balance: this.money(b.balance) }) }));
    const page = keep !== null && bills.some((b) => b.page === keep) ? keep : (bills.find((b) => b.balance > 0) ?? bills[0])?.page ?? null;
    this.form.get('page')!.setValue(page, { emitEvent: false });
  }

  /**
   * Số tiền: > 0, nguyên đồng, bill còn nợ, không vượt số khách còn nợ. CHỈ đọc GIÁ TRỊ: `control.errors` lúc này là lỗi của lượt trước, trả lại thì ô đỏ mãi.
   * Chữ bị từ chối ⇒ `ct-money` tự gắn lỗi `moneyInput` và hiện câu đó trước (lessons #18).
   */
  private amountRule(control: AbstractControl): ValidationErrors | null {
    if (!this.context) return null;
    const issue = compensationIssue(readMoney(control.value, null), this.balanceNow);
    if (issue === null) return null;
    if (issue === 'bad') return { pattern: true };
    return { [issue]: { messageKey: `complaint.err.amount.${issue}`, params: { balance: this.money(this.balanceNow) } } };
  }

  /** Lý do đền bù 1–500 ký tự (sau cắt). */
  private reasonRule(control: AbstractControl): ValidationErrors | null {
    const issue = textIssue(control.value, true, COMPLAINT_REASON_MAX);
    return issue ? { [issue]: { messageKey: `complaint.err.compensateReason.${issue}` } } : null;
  }

  /**
   * M5 «Ghi đền bù cho khiếu nại [Id]?» rồi gửi K55 theo ý định; thành công ⇒ báo số dư bill, đóng, chi tiết nạp lại; ERR-STATE / ERR-DAY ⇒ nạp lại ngữ cảnh.
   * Form còn lỗi ⇒ KHÔNG hỏi / gửi: hiện mọi lỗi dưới ô + con trỏ tới ô lỗi đầu (`revealErrors`).
   */
  async save(): Promise<void> {
    if (!this.canSave || !this.context) return;
    if (this.form.invalid) { await this.revealErrors(); return; }
    const ctx = this.context;
    const raw = this.form.getRawValue() as Record<string, unknown>;
    const folio = this.folioOptions.find((o) => o.id === this.folioValue)?.name ?? '—';
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('complaint.compensate.confirmTitle', { id: this.data.complaint.id }),
      message: `${this.translate.instant('complaint.compensate.confirmMessage')}\n${this.translate.instant('complaint.compensate.confirmConsequence', { amount: this.money(raw['amount'] as number), folio, page: raw['page'] })}`,
      icon: 'help_outline', variant: 'warn', okLabel: this.translate.instant('complaint.compensate.ok'), cancelLabel: this.translate.instant('complaint.cancel'),
    });
    if (!ok || this.afterAwaitStopped(turn)) return;
    const draft = buildCompensatePayload(ctx, raw, '');
    const result = await this.submitCommand(this.intent, draft, (requestId) => this.service.compensate({ ...draft, requestId }), (saved: ComplaintSaveResultDTO | null) => saved?.complaintId === ctx.complaintId && !!saved?.transactionId);
    if (result.done) {
      this.finish('complaint.done.compensate', result.saved, { balance: this.money(result.saved?.billBalance ?? null) });
      return;
    }
    if (result.kind === 'state' || result.kind === 'day') this.load();
  }

  /** Bộ của LÕI cho nút tự dựng (doc-v3 form-standard-validation): hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU theo DOM (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }
}
