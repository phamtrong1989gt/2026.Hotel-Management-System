// anonymize-batch/customer-anonymize-batch.component.ts — M8 «Ẩn danh hoá theo lô» (screens.yaml extraScreens CustomerAnonymizeBatchForm, dialog-2xl danger; F-03-05 M3, UI-03-05-7…10). Mở từ nút đầu trang M1.
// MỘT hộp ba trạng thái (không wizard — UI-03-05-7): «1 Lập danh sách» (Tạo trước ngày* → gọi lặp PreviewAnonymizeBatch tới `isFinished`, «Đã quét a trên b khách, c đủ điều kiện» + thanh tiến độ;
// chọn từng khách / «Chọn tất cả c» chỉ khi quét xong; Đóng giữa chừng = dừng quét, chưa ghi gì) › «2 Xác nhận» (không hoàn tác, X khách, cảnh báo gộp, Lý do*, «Tôi hiểu») ›
// «3 Kết quả» (chip lọc Đã xử lý · Bỏ qua · Lỗi · Chưa xử lý, bảng CHỈ mã khách — đã ẩn danh — trang 100, «Thử lại N dòng lỗi» NHẬP LẠI lý do (decisions #40), «Sao chép danh sách lỗi»).
// Trần 5000 khách mỗi lệnh (decisions #40). Một RequestId gốc cho cả lệnh (giữ khi bấm lại — lessons #22; ≤ 58 ký tự, không «#»). Khách sạn = khách sạn của vai trò (decisions #36).
// Lô chạy ĐỒNG BỘ trong một yêu cầu (decisions #40) ⇒ «đang xử lý» thay thanh X/Y. Đổi vai trò khi hộp mở ⇒ dừng quét + đóng (lessons #25).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { cellDate } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import {
  CUSTOMER_BATCH_MAX, CUSTOMER_BATCH_PAGE, CUSTOMER_BATCH_RESULT, CUSTOMER_BATCH_RESULT_PAGE, CUSTOMER_REASON_MAX,
  CustomerAnonymizeBatchItem, CustomerAnonymizeBatchResult, CustomerAnonymizeCandidate, CustomerAnonymizeCandidatePage, CustomerCommand, CustomerDTO,
} from '../customer.model';
import { CustomerOpsService } from '../customer-ops.service';
import { todayVietnamText } from '../customer.util';
import {
  ScanState, applyScanPage, batchCounts, batchErrorText, batchFingerprint, batchResultOf, batchSelectionError, canContinueBatch, createdBeforeOf, filterBatchItems, isBatchRootId, nextScanPayload,
  opsOutcomeKind, pageCountOf, pageSlice, reasonErrorOf, reasonValidator, selectedCandidateIds, startScan, warnedCount, closesOnHotelChange,
  batchNamesOf, sentenceNumber, trackByCustomerId, trackById,
} from '../customer-ops.util';
import { newCustomerIntent, sendCustomerIntent } from '../customer-ops.intent';
import { RequestIntent } from '../../../shared/request-intent.util';

/** Dữ liệu mở hộp: khách sạn của vai trò (đối chiếu ở máy chủ). */
export interface CustomerAnonymizeBatchDialogData {
  dto: null;
  roleKey: any;
  currentHotelId: number | null;
}

/** Cột bảng khách đủ điều kiện (UI-03-05 M3 trạng thái 1): chọn · STT · Họ tên · Ngày tạo · Số cảnh báo. */
const CANDIDATE_COLUMNS: readonly SimpleTableColumn<CustomerAnonymizeCandidate>[] = [
  { key: 'select', label: 'customer.batch.colSelect', hideLabel: true, width: '3rem' },
  { key: 'stt', type: 'stt', label: 'customer.batch.colStt', width: '4rem' },
  { key: 'fullName', label: 'customer.fullName' },
  { key: 'createdDate', label: 'customer.createdDate', width: '9rem', cell: cellDate() },
  { key: 'warningCount', label: 'customer.batch.colWarnings', width: '7rem' },
];

@Component({
  selector: 'app-customer-anonymize-batch',
  templateUrl: './customer-anonymize-batch.component.html',
  imports: [SharedModule],
  providers: [CustomerOpsService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerAnonymizeBatchComponent extends BaseDialogModuleComponent<CustomerDTO, CustomerCommand, CustomerOpsService> implements OnInit, OnDestroy {
  override modulePrefix = 'customer.batch';

  readonly candidateColumns = CANDIDATE_COLUMNS;
  /**
   * Cột bảng kết quả (UI-03-05 M3 trạng thái 3, dev 2026-12-24 chốt D9): STT · Họ tên · Kết quả — Mã khách và mã kết quả KHÔNG lên chữ chính (mã kết quả ở title của nhãn). Họ tên lấy từ họ tên đã hiện ở bước «Lập danh sách», GIỮ TRONG BỘ NHỚ HỘP (`names`) — không lưu ở đâu, không ghi nhật ký, đóng hộp là mất.
   * Khách không có trong bộ nhớ (không xảy ra với khách đã chọn) ⇒ ô trống, không hiện Id.
   */
  readonly resultColumns: readonly SimpleTableColumn<CustomerAnonymizeBatchItem>[] = [
    { key: 'stt', type: 'stt', label: 'customer.batch.colStt', width: '4rem' },
    { key: 'fullName', label: 'customer.fullName', value: (row) => this.names.get(row.customerId) ?? '' },
    { key: 'result', label: 'customer.batch.colResult', width: '10rem' },
  ];
  /** Số trong câu / nhãn kiểu Việt Nam («1.000»); khoá theo dõi dòng của hai bảng (S2, S4 — dev 2026-12-24 chốt review UX). */
  readonly num = sentenceNumber;
  readonly trackId = trackById;
  readonly trackByCustomer = trackByCustomerId;
  readonly reasonMax = CUSTOMER_REASON_MAX;
  readonly batchMax = CUSTOMER_BATCH_MAX;
  readonly results = CUSTOMER_BATCH_RESULT;

  /** Trạng thái hộp (UI-03-05-7). */
  step: 'list' | 'confirm' | 'result' = 'list';

  /** Quét «Lập danh sách»; null = chưa quét. */
  scan: ScanState | null = null;
  scanning = false;
  scanFailed = false;

  /** Khách đã chọn (Id trong các khách ĐÃ QUÉT). */
  selected = new Set<number>();

  /** Trang (0-based) của bảng khách đủ điều kiện / bảng kết quả. */
  page = 0;
  resultPage = 0;

  /** Chip lọc của bảng kết quả (null = mọi dòng). */
  resultFilter: number | null = null;

  /** Kết quả lô gần nhất. */
  result: CustomerAnonymizeBatchResult | null = null;

  /** Họ tên khách đã chọn, chép từ bảng «Lập danh sách» lúc có kết quả — CHỈ trong bộ nhớ hộp (dữ liệu cá nhân: không lưu, không ghi nhật ký). */
  private names = new Map<number, string>();

  /** Mã gốc của lô (Thử lại). */
  rootRequestId = '';

  saving = false;

  /** Lượt quét đang chạy — đổi ngày / bấm lại / đóng ⇒ lượt cũ tự dừng. */
  private scanToken = 0;
  private closed = false;
  /** Đơn vị (⇒ khách sạn) lúc mở hộp — làm mới tài khoản cùng khách sạn không đóng hộp (A-145). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Ý định của nút «Xác nhận ẩn danh hoá theo lô» (lessons #22). */
  private readonly intent: RequestIntent;

  /** Dựng hộp: «Tạo trước ngày*», Lý do* (bước 2), «Tôi hiểu», Lý do thử lại* (bước 3 — nhập lại). */
  constructor(
    dialogRef: MatDialogRef<CustomerAnonymizeBatchComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: CustomerAnonymizeBatchDialogData,
    injector: Injector,
  ) {
    super(injector, CustomerOpsService, dialogRef);
    this.form = this.fb.group({
      createdBefore: [null, [Validators.required]],
      reason: ['', [reasonValidator('customer.anonymize.reasonRequired')]],
      acknowledged: [false],
      retryReason: ['', [reasonValidator('customer.anonymize.reasonRequired')]],
    });
    this.intent = newCustomerIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'anonymize-batch');
  }

  /** Mở hộp: nhãn ô; đổi «Tạo trước ngày» ⇒ bỏ danh sách đã quét (phải Lập danh sách lại). */
  ngOnInit(): void {
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    this.form.get('createdBefore')!.valueChanges.pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe(() => this.resetScan());
  }

  /** Đóng hộp: dừng quét và bỏ phản hồi về muộn. */
  ngOnDestroy(): void {
    this.closed = true;
    this.scanToken++;
  }

  /** «Tạo trước ngày» hợp lệ (không sau hôm nay UTC+7) hoặc null. */
  get createdBefore(): string | null {
    return createdBeforeOf(this.form.get('createdBefore')!.value, todayVietnamText());
  }

  /** Ô ngày đã nhập mà sai (CREATED_BEFORE_INVALID). */
  get createdBeforeInvalid(): boolean {
    const v = this.form.get('createdBefore')!.value;
    return v !== null && v !== '' && this.createdBefore === null;
  }

  /** Khách đủ điều kiện đã quét. */
  get rows(): CustomerAnonymizeCandidate[] { return this.scan?.rows ?? []; }

  /** Khách của trang đang xem (50 dòng). */
  get pageRows(): CustomerAnonymizeCandidate[] { return pageSlice(this.rows, this.page, CUSTOMER_BATCH_PAGE); }

  /** Số trang của bảng khách đủ điều kiện. */
  get pageCount(): number { return pageCountOf(this.rows.length, CUSTOMER_BATCH_PAGE); }

  /** Số thứ tự bắt đầu của trang đang xem. */
  get sttOffset(): number { return this.page * CUSTOMER_BATCH_PAGE; }

  /** Phần trăm đã quét cho thanh tiến độ. */
  get progress(): number {
    const s = this.scan;
    return !s || s.total <= 0 ? (s?.finished ? 100 : 0) : Math.min(100, Math.round((s.scanned / s.total) * 100));
  }

  /** Id đã chọn (chỉ trong khách đã quét — lessons #19). */
  get selectedIds(): number[] { return selectedCandidateIds(this.selected, this.rows); }

  /** Lỗi của tập chọn ('' · chưa chọn · quá 5000). */
  get selectionError(): '' | 'empty' | 'tooMany' { return batchSelectionError(this.selectedIds.length); }

  /** Số khách đã chọn có cảnh báo. */
  get warned(): number { return warnedCount(this.selected, this.rows); }

  /** «Tiếp tục» ở bước 1. */
  get canContinue(): boolean {
    return canContinueBatch({ selected: this.selectedIds.length, busy: this.saving, finished: this.scan?.finished === true }) && this.data?.currentHotelId != null;
  }

  /** «Xác nhận ẩn danh hoá theo lô»: lý do hợp lệ, đã tick, tập chọn hợp lệ, không đang xử lý. */
  get canConfirm(): boolean {
    return this.canContinue && reasonErrorOf(this.form.get('reason')!.value) === '' && this.form.get('acknowledged')!.value === true;
  }

  /** Bảng kết quả theo chip lọc + trang 100. */
  get counts(): { processed: number; skipped: number; error: number; notProcessed: number } { return batchCounts(this.result?.items ?? []); }

  /** Dòng kết quả theo chip lọc đang chọn. */
  get filteredItems(): CustomerAnonymizeBatchItem[] { return filterBatchItems(this.result?.items ?? [], this.resultFilter); }

  /** Dòng kết quả của trang đang xem (100 dòng). */
  get resultRows(): CustomerAnonymizeBatchItem[] { return pageSlice(this.filteredItems, this.resultPage, CUSTOMER_BATCH_RESULT_PAGE); }

  /** Số trang của bảng kết quả. */
  get resultPageCount(): number { return pageCountOf(this.filteredItems.length, CUSTOMER_BATCH_RESULT_PAGE); }

  /** Số thứ tự bắt đầu của trang kết quả. */
  get resultSttOffset(): number { return this.resultPage * CUSTOMER_BATCH_RESULT_PAGE; }

  /** «Thử lại N dòng lỗi» dùng được: còn dòng Lỗi, lý do nhập lại hợp lệ, không đang xử lý. */
  get canRetry(): boolean {
    return this.counts.error > 0 && reasonErrorOf(this.form.get('retryReason')!.value) === '' && !this.saving && isBatchRootId(this.rootRequestId);
  }

  /** Bỏ danh sách đã quét (đổi ngày): dừng lượt quét đang chạy, bỏ chọn. */
  private resetScan(): void {
    this.scanToken++;
    this.scan = null;
    this.scanning = false;
    this.scanFailed = false;
    this.selected = new Set();
    this.page = 0;
  }

  /** «Lập danh sách»: quét 50 khách mỗi lần tới khi máy chủ báo xong; đóng hộp / đổi ngày giữa chừng ⇒ dừng. Lỗi ⇒ giữ phần đã quét + «Thử lại». */
  async build(): Promise<void> {
    this.form.get('createdBefore')!.markAsTouched();   // chưa chọn ngày ⇒ lỗi «bắt buộc» hiện dưới ô
    const date = this.createdBefore;
    if (date === null || this.scanning || this.data?.currentHotelId == null) return;
    this.resetScan();
    const token = this.scanToken;
    this.scan = startScan(date);
    this.scanning = true;
    try {
      await this.scanFrom(token);
    } finally {
      if (token === this.scanToken) this.scanning = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Quét tiếp phần còn lại sau một lần lỗi (giữ mốc `snapshotMaxId` và `afterId`). */
  async resumeScan(): Promise<void> {
    if (!this.scan || this.scan.finished || this.scanning) return;
    const token = ++this.scanToken;
    this.scanFailed = false;
    this.scanning = true;
    try {
      await this.scanFrom(token);
    } finally {
      if (token === this.scanToken) this.scanning = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Vòng quét: mỗi lần một trang 50, dừng khi xong / lỗi / lượt đã bị thay. */
  private async scanFrom(token: number): Promise<void> {
    while (!this.closed && token === this.scanToken && this.scan && !this.scan.finished) {
      try {
        const res = await firstValueFrom(this.service.previewAnonymizeBatch(nextScanPayload(this.scan, this.data.currentHotelId ?? null)));
        if (this.closed || token !== this.scanToken) return;
        const mutation = this.responseAdapter.mutation(res);
        if (!mutation.ok) {
          this.scanFailed = true;
          this.gSnack.warn({ title: mutation.message || this.translate.instant('customer.batch.scanFailed') });
          return;
        }
        this.scan = applyScanPage(this.scan, this.responseAdapter.payload<CustomerAnonymizeCandidatePage>(res));
        this.cdr.markForCheck();
      } catch {
        if (!this.closed && token === this.scanToken) this.scanFailed = true;
        return;
      }
    }
  }

  /** Chọn / bỏ một khách. */
  toggle(id: number, on: boolean): void {
    const next = new Set(this.selected);
    if (on) next.add(id); else next.delete(id);
    this.selected = next;
  }

  /** Khách đã được chọn chưa (ô chọn của dòng). */
  isSelected(id: number): boolean { return this.selected.has(id); }

  /** «Chọn tất cả c khách đủ điều kiện» — chỉ khi quét xong (UI-03-05-8). */
  selectAll(): void {
    if (!this.scan?.finished || this.scanning) return;
    this.selected = new Set(this.rows.map((x) => x.id));
  }

  /** «Bỏ chọn». */
  clearSelection(): void { this.selected = new Set(); }

  /** Lật trang bảng khách đủ điều kiện. */
  turnPage(delta: number): void { this.page = Math.min(this.pageCount - 1, Math.max(0, this.page + delta)); }

  /** Lật trang bảng kết quả. */
  turnResultPage(delta: number): void { this.resultPage = Math.min(this.resultPageCount - 1, Math.max(0, this.resultPage + delta)); }

  /** Đổi chip lọc kết quả ⇒ về trang đầu. */
  setFilter(value: number | null): void {
    this.resultFilter = value;
    this.resultPage = 0;
  }

  /** Bước 1 → 2: dừng quét nếu còn chạy (tập chọn chốt theo khách đã quét). */
  next(): void {
    if (this.saving || this.data?.currentHotelId == null) return;
    // Thiếu gì thì báo, không khoá nút câm.
    const missing = this.scan?.finished !== true ? 'customer.batch.needList' : this.selectedIds.length === 0 ? 'customer.batch.needPick' : '';
    if (missing) { this.gSnack.warn({ title: this.translate.instant(missing) }); return; }
    if (!this.canContinue) return;
    if (this.scanning) { this.scanToken++; this.scanning = false; }
    this.form.get('acknowledged')!.setValue(false);
    this.step = 'confirm';
  }

  /** Bước 2 → 1 (giữ chọn và lý do). */
  back(): void {
    if (this.saving) return;
    this.step = 'list';
  }

  /**
   * «Xác nhận ẩn danh hoá theo lô»: POST /AnonymizeBatch với MỘT RequestId gốc (giữ khi bấm lại sau khi mất phản hồi — máy chủ dùng lại lô đã tạo, chỉ chạy dòng chưa có kết quả).
   * Có bảng ⇒ «Kết quả». Lỗi ô Lý do ⇒ dưới ô. Từ chối khác ⇒ toast, giữ bước 2.
   */
  async confirm(): Promise<void> {
    this.form.get('reason')!.markAsTouched();
    if (!this.canConfirm) return;
    const ids = this.selectedIds;
    const reason = this.form.get('reason')!.value;
    this.saving = true;
    try {
      const sent = await sendCustomerIntent(this.intent, batchFingerprint(ids), (requestId) => this.service.anonymizeBatch({
        hotelId: this.data.currentHotelId ?? null, customerIds: ids, reason: typeof reason === 'string' ? reason.trim() : '', requestId,
      }));
      if (this.closed) return;
      this.applyResult(sent.res, sent.outcome, sent.attempt.requestId, 'reason');
    } catch {
      if (!this.closed) this.gSnack.error({ title: this.translate.instant('customer.ops.lost') });
    } finally {
      this.saving = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** «Thử lại N dòng lỗi» (R-03-05-33): POST /RetryAnonymizeBatch theo mã gốc, lý do NHẬP LẠI (decisions #40); lệnh không mang RequestId riêng. */
  async retry(): Promise<void> {
    this.form.get('retryReason')!.markAsTouched();
    if (!this.canRetry) return;
    const reason = this.form.get('retryReason')!.value;
    this.saving = true;
    try {
      const res = await firstValueFrom(this.service.retryAnonymizeBatch({
        hotelId: this.data.currentHotelId ?? null, batchRequestId: this.rootRequestId, reason: typeof reason === 'string' ? reason.trim() : '',
      }));
      if (this.closed) return;
      const mutation = this.responseAdapter.mutation(res);
      this.applyResult(res, { ok: mutation.ok, duplicate: false, code: '', field: mutation.field ?? '', rejected: !mutation.ok, message: mutation.message ?? '' }, this.rootRequestId, 'retryReason');
      if (mutation.ok) this.form.get('retryReason')!.reset('');
    } catch {
      if (!this.closed) this.gSnack.error({ title: this.translate.instant('customer.ops.lost') });
    } finally {
      this.saving = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Áp phản hồi lô: có bảng ⇒ «Kết quả» + toast tóm tắt; lỗi ô Lý do ⇒ dưới ô; còn lại ⇒ toast, giữ bước. */
  private applyResult(res: unknown, outcome: { ok: boolean; duplicate: boolean; code: string; field: string; rejected: boolean; message: string }, root: string, reasonControl: 'reason' | 'retryReason'): void {
    const payload = batchResultOf(this.responseAdapter.payload<unknown>(res));
    const kind = opsOutcomeKind(outcome);
    if ((kind === 'ok' || kind === 'duplicate') && payload) {
      this.result = payload;
      this.names = batchNamesOf(this.rows, this.selected);
      this.rootRequestId = payload.requestId || root;
      this.step = 'result';
      this.resultPage = Math.min(this.resultPage, this.resultPageCount - 1);
      const c = batchCounts(payload.items);
      this.gSnack.success({ title: this.translate.instant('customer.batch.done', { processed: sentenceNumber(c.processed), skipped: sentenceNumber(c.skipped), error: sentenceNumber(c.error) }) });
      return;
    }
    if (kind === 'fieldError' && outcome.field.toLowerCase() === 'reason') {
      const control = this.form.get(reasonControl)!;
      control.setErrors({ ...(control.errors ?? {}), server: outcome.message });
      control.markAsTouched();
      return;
    }
    this.gSnack.warn({ title: outcome.message || this.translate.instant('customer.ops.failed') });
  }

  /** «Sao chép danh sách lỗi»: mã khách + mã lỗi (không họ tên). */
  async copyErrors(): Promise<void> {
    await this.copyWithToast(batchErrorText(this.result?.items ?? []), this.translate.instant('customer.batch.copied'));
  }

  /** Đóng: dừng quét; đã có kết quả ⇒ M1 nạp lại. */
  closeDialog(): void {
    if (this.saving) return;
    this.closed = true;
    this.scanToken++;
    this.close(this.result ? { reload: true } : null);
  }

  /** Đổi tài khoản / vai trò khi hộp mở ⇒ dừng quét, bỏ phản hồi về muộn, đóng hộp (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (!closesOnHotelChange(change.kind, this.closed, this.openedDepartment, this.roleContext.currentDepartment)) return;   // chỉ khi khách sạn THẬT SỰ đổi (A-145)
    this.closed = true;
    this.scanToken++;
    this.close(null);
  }
}
