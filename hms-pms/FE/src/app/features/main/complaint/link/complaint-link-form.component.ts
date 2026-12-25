// link/complaint-link-form.component.ts — M6 «Gắn đền bù đã ghi» (ComplaintLinkCompensationForm, dialog-xl; F-13-02 M4) + M7 xác nhận gắn (ComplaintLinkCompensationConfirm, confirm dialog-md),
// và M13 «Gắn hoàn tiền» (ComplaintLinkRefundForm, dialog-xl; F-13-03 M5 — KHÔNG hộp xác nhận thứ hai). Lưới chọn MỘT giao dịch (cột chọn kiểu radio, STT đầu, sắp ngày hệ thống giảm dần — máy chủ sắp;
// lưới con ít dòng nên không có hàng tìm). Đền bù có ô Lý do gắn tuỳ chọn ≤ 500. Chỉ LIÊN KẾT, không ghi tiền (DEV CHỐT 3); quyền Compensate (decisions #14). Lệnh theo ý định `link-<loại>:<Id>`.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { COMPLAINT_REASON_MAX, ComplaintLinkKind, ComplaintSaveResultDTO, ComplaintTransactionDTO } from '../complaint.model';
import { ComplaintService } from '../complaint.service';
import { ComplaintWriteBase, ComplaintWriteData } from '../complaint.write-base';
import { buildLinkPayload, folioLabel, idOrNull, textIssue } from '../complaint.util';

export interface ComplaintLinkData extends ComplaintWriteData {
  kind: ComplaintLinkKind;
}

@Component({
  selector: 'app-complaint-link-form',
  templateUrl: './complaint-link-form.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintLinkFormComponent extends ComplaintWriteBase implements OnInit {
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  candidates: ComplaintTransactionDTO[] = [];
  columns: SimpleTableColumn<ComplaintTransactionDTO>[] = [];
  private toneId: number | null = null;
  private toneFn: SimpleTableRowTone<ComplaintTransactionDTO> = () => null;
  private readonly intent: RequestIntent;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (giao dịch chọn + lý do gắn) và bộ giữ mã `link-<loại>:<Id>`. */
  constructor(
    dialogRef: MatDialogRef<ComplaintLinkFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ComplaintLinkData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`link-${data.kind}:${data.complaint.id}`);
    this.form = this.fb.group({
      transactionId: [null],
      reason: ['', [(c: AbstractControl): ValidationErrors | null => (textIssue(c.value, false, COMPLAINT_REASON_MAX) ? { tooLong: { messageKey: 'complaint.err.linkReasonTooLong' } } : null)]],
    });
  }

  /** Gắn nhãn ô lý do và nạp ứng viên. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['reason'];
    if (options) options.label = 'complaint.form.linkReason';
    const compensation = this.kind === 'compensation';
    this.columns = [
      { key: 'choose', label: 'complaint.link.choose', hideLabel: true, width: '3.5rem' },
      { key: 'order', label: 'base.order', type: 'stt', width: '4rem' },
      { key: 'dateSystem', label: 'complaint.tx.dateSystem' },
      { key: 'serviceName', label: 'complaint.tx.service' },
      { key: 'amount', label: 'complaint.tx.amount', type: 'number', format: (v) => this.money(v as number) },
      { key: 'folio', label: 'complaint.tx.folio', value: (x) => this.folioText(x) },
      ...(compensation ? [{ key: 'useRoomCode', label: 'complaint.tx.room' }] : []),
      { key: 'note', label: compensation ? 'complaint.tx.reason' : 'complaint.tx.note' },
      { key: 'createdUser', label: 'complaint.tx.createdUser', value: (x) => x.createdUserName || '—' },
    ];
    this.load();
  }

  /** Loại liên kết của hộp. */
  get kind(): ComplaintLinkKind { return this.data.kind; }

  /** Tiêu đề «Gắn đền bù đã ghi vào khiếu nại [Id]» / «Gắn hoàn tiền vào khiếu nại [Id]». */
  get titleText(): string { return this.translate.instant(`complaint.link.${this.kind}.title`, { id: this.data.complaint.id }); }

  /** Giao dịch đang chọn. */
  get selectedId(): number | null { return idOrNull(this.form.get('transactionId')?.value); }

  /** Tô dòng đang chọn; hàm MỚI mỗi lần đổi dòng để bảng lõi (chỉ vẽ lại khi đầu vào đổi) cập nhật. */
  get selectedTone(): SimpleTableRowTone<ComplaintTransactionDTO> {
    const id = this.selectedId;
    if (id !== this.toneId) {
      this.toneId = id;
      this.toneFn = (x) => (x.id === id ? 'primary' : null);
    }
    return this.toneFn;
  }

  /** Xác nhận khoá khi chưa chọn dòng, lý do quá 500 hoặc đang xử lý. */
  get canSave(): boolean { return this.loadState === 'ready' && this.selectedId !== null && this.form.valid && !this.busy && !this.confirming && !this.reloadable; }

  /** Định dạng tiền (giá trị tuyệt đối). */
  money(value: number): string { return formatMoneyVi(Math.abs(value), { maxDecimals: 0 }); }

  /** «Folio phòng … · trang n» / «Sổ quỹ chung · trang n». */
  folioText(x: ComplaintTransactionDTO): string {
    const text = folioLabel(x, this.data.complaint.rooms);   // mã phòng, không Id phòng-đơn (review UX 2026-12-24 S1b)
    return this.translate.instant(text.key, text.params);
  }

  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4). */
  readonly trackRow = (_index: number, row: ComplaintTransactionDTO): unknown => row.id;

  /** Lý do khoá «Xác nhận» (tooltip, review UX 2026-12-24 S10c): chưa chọn giao dịch ⇒ nói thẳng; khoá vì lý do khác (lý do quá dài, đang xử lý) đã có thông báo riêng ⇒ không tooltip. */
  get saveHintKey(): string | null { return this.loadState === 'ready' && this.selectedId === null ? 'complaint.link.chooseFirst' : null; }

  /** Chọn MỘT dòng. */
  select(x: ComplaintTransactionDTO): void {
    if (this.busy) return;
    this.form.get('transactionId')!.setValue(x.id);
  }

  /** Nạp ứng viên (CompensationCandidates / RefundCandidates); lỗi ⇒ «Thử lại». */
  load(): void {
    this.loadState = 'loading';
    const turn = this.turn;
    const call = this.kind === 'compensation' ? this.service.compensationCandidates(this.data.complaint.id) : this.service.refundCandidates(this.data.complaint.id);
    call.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        if (!outcome.ok) {
          this.loadState = 'failed';
          if (outcome.message) this.topNote = { tone: 'error', text: outcome.message };
        } else {
          this.candidates = this.responseAdapter.payload<ComplaintTransactionDTO[]>(res) ?? [];
          if (!this.candidates.some((c) => c.id === this.selectedId)) this.form.get('transactionId')!.setValue(null);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Đền bù: M7 xác nhận rồi gửi; hoàn tiền: gửi thẳng (LF-M13-03). Thành công ⇒ đóng + chi tiết nạp lại; ERR-STATE ⇒ nạp lại ứng viên. */
  async save(): Promise<void> {
    if (!this.canSave) return;
    const d = this.data.complaint;
    const chosen = this.candidates.find((c) => c.id === this.selectedId) ?? null;
    if (this.kind === 'compensation') {
      const turn = this.turn;
      const ok = await this.askConfirm({
        title: this.translate.instant('complaint.link.compensation.confirmTitle'),
        message: `${this.translate.instant('complaint.link.compensation.confirmMessage')}\n${this.translate.instant('complaint.link.compensation.confirmFacts', { id: d.id, service: chosen?.serviceName || '—', amount: chosen ? this.money(chosen.amount) : '—' })}`,
        icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('complaint.link.compensation.ok'), cancelLabel: this.translate.instant('complaint.cancel'),
      });
      if (!ok || this.afterAwaitStopped(turn)) return;
    }
    const draft = buildLinkPayload(d, this.kind, this.selectedId, this.kind === 'compensation' ? this.form.get('reason')!.value : null, '');
    const call = (requestId: string) => (this.kind === 'compensation' ? this.service.linkCompensation({ ...draft, requestId }) : this.service.linkRefund({ ...draft, requestId }));
    const matches = (saved: ComplaintSaveResultDTO | null) => saved?.complaintId === d.id && (this.kind === 'compensation' ? saved?.transactionId : saved?.refundTransactionId) === draft.transactionId;
    const result = await this.submitCommand(this.intent, draft, call, matches);
    if (result.done) { this.finish(`complaint.done.link.${this.kind}`, result.saved); return; }
    if (result.kind === 'state' || result.kind === 'blocked') this.load();
  }
}
