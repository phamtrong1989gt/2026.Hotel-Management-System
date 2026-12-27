// copy/customer-copy.component.ts — M12 «Sao chép hồ sơ khách về khách sạn của tôi» (screens.yaml extraScreens CustomerCopyForm, dialog-xl, disableClose; F-03-08 M2, UI-03-08-1…8). Mở từ nút đầu trang M1
// khi đang xem khách sạn KHÁC (chỉ đọc) và đã chọn ≥ 1 khách. MỘT hộp ba khối tuần tự (không wizard — UI-03-08-1): A Xác nhận lựa chọn («Từ [nguồn] về [đích] · N khách», bảng khách đã chọn, ghi chú phạm vi)
// → «Xem trước» → B Xem trước (dải đếm, bảng kết quả + chi tiết, «Bỏ qua» / «Vẫn tạo» cho dòng Cảnh báo trùng — mặc định Bỏ qua) → «Áp dụng» → C Kết quả (Đã sao / Bỏ qua / Lỗi; «Xem ở khách sạn của tôi»).
// KHÔNG ô lý do (R-03-08-25). Đích = khách sạn của vai trò (HotelId chỉ đối chiếu — khác ⇒ 403); nguồn = khách sạn của LƯỢT TẢI gần nhất (lessons #14). RequestId theo ý định (lessons #22).
// Đang xử lý: «Áp dụng» quay vòng, «Đóng» / «Quay lại» khoá. Đổi vai trò khi hộp mở ⇒ đóng (lessons #25).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import {
  CUSTOMER_COPY_OUTCOME, CUSTOMER_COPY_RESULT, CustomerCommand, CustomerCopyPreview, CustomerCopyPreviewRow, CustomerCopyResult, CustomerCopyResultRow, CustomerDTO,
} from '../customer.model';
import { CustomerOpsService } from '../customer-ops.service';
import {
  buildCopyPayload, copyFingerprint, copyPreviewCounts, copyPreviewOf, copyResultDetailCode, copyResultDetailKey, copyResultOf, copyWriteCount, forceCreateIdsOf, opsOutcomeKind, uniqueIds, closesOnHotelChange, trackById, trackBySourceCustomerId,
} from '../customer-ops.util';
import { newCustomerIntent, sendCustomerIntent } from '../customer-ops.intent';
import { RequestIntent } from '../../../shared/request-intent.util';

/** Dữ liệu mở hộp: khách sạn nguồn (lượt tải gần nhất), các dòng đã chọn thuộc nguồn, khách sạn của vai trò. */
export interface CustomerCopyDialogData {
  dto: null;
  roleKey: any;
  currentHotelId: number | null;
  targetHotelName: string;
  sourceHotelId: number;
  sourceHotelName: string;
  rows: CustomerDTO[];
}

/** Cột khối A (UI-03-08 M2): STT · Họ tên · Số giấy tờ (đã che, A-237) · Quốc tịch. */
const SELECTED_COLUMNS: readonly SimpleTableColumn<CustomerDTO>[] = [
  { key: 'stt', type: 'stt', label: 'customer.batch.colStt', width: '4rem' },
  { key: 'fullName', label: 'customer.fullName' },
  { key: 'identificationCard', label: 'customer.identificationCard', width: '12rem' },
  { key: 'nationalityName', label: 'customer.nationalityId', width: '10rem' },
];

/** Cột khối B: STT · Họ tên · Số giấy tờ · Quốc tịch · Kết quả · Chi tiết · Lựa chọn. */
const PREVIEW_COLUMNS: readonly SimpleTableColumn<CustomerCopyPreviewRow>[] = [
  { key: 'stt', type: 'stt', label: 'customer.batch.colStt', width: '4rem' },
  { key: 'fullName', label: 'customer.fullName' },
  { key: 'identificationCard', label: 'customer.identificationCard', width: '10rem' },
  { key: 'nationalityName', label: 'customer.nationalityId', width: '8rem' },
  { key: 'outcome', label: 'customer.copy.colOutcome', width: '11rem' },
  { key: 'detail', label: 'customer.copy.colDetail' },
  { key: 'choice', label: 'customer.copy.colChoice', width: '13rem' },
];

/** Cột khối C: STT · Họ tên · Số giấy tờ · Kết quả · Chi tiết (câu đọc được theo lý do bỏ qua / lỗi; mã gốc chỉ ở tooltip — R10). */
const RESULT_COLUMNS: readonly SimpleTableColumn<CustomerCopyResultRow>[] = [
  { key: 'stt', type: 'stt', label: 'customer.batch.colStt', width: '4rem' },
  { key: 'fullName', label: 'customer.fullName' },
  { key: 'identificationCard', label: 'customer.identificationCard', width: '10rem' },
  { key: 'result', label: 'customer.batch.colResult', width: '9rem' },
  { key: 'detail', label: 'customer.copy.colDetail' },
];

@Component({
  selector: 'app-customer-copy',
  templateUrl: './customer-copy.component.html',
  imports: [SharedModule],
  providers: [CustomerOpsService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerCopyComponent extends BaseDialogModuleComponent<CustomerDTO, CustomerCommand, CustomerOpsService> implements OnDestroy {
  override modulePrefix = 'customer.copy';

  readonly selectedColumns = SELECTED_COLUMNS;
  readonly previewColumns = PREVIEW_COLUMNS;
  readonly resultColumns = RESULT_COLUMNS;
  /** Khoá theo dõi dòng của ba bảng — công tắc «Vẫn tạo» không lệch dòng khi danh sách đổi (S4, dev 2026-12-24 chốt review UX). */
  readonly trackId = trackById;
  readonly trackSource = trackBySourceCustomerId;
  readonly outcomes = CUSTOMER_COPY_OUTCOME;
  readonly resultKinds = CUSTOMER_COPY_RESULT;

  /** Hai lựa chọn của dòng Cảnh báo trùng (UI-03-08-5): 0 Bỏ qua (mặc định) · 1 Vẫn tạo. */

  step: 'select' | 'preview' | 'result' = 'select';
  preview: CustomerCopyPreview | null = null;
  result: CustomerCopyResult | null = null;

  /** Dòng Cảnh báo trùng chọn «Vẫn tạo». */
  force = new Set<number>();

  busy = false;
  topError = '';

  /** Khách đã chọn (Id, bỏ trùng). */
  readonly ids: number[];

  private readonly intent: RequestIntent;
  private closed = false;
  /** Đơn vị (⇒ khách sạn) lúc mở hộp — làm mới tài khoản cùng khách sạn không đóng hộp (A-145). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Dựng hộp: tập khách chốt lúc mở (đổi nguồn / tập chọn ⇒ đóng và chọn lại — UI-03-08-6). */
  constructor(
    dialogRef: MatDialogRef<CustomerCopyComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: CustomerCopyDialogData,
    injector: Injector,
  ) {
    super(injector, CustomerOpsService, dialogRef);
    this.ids = uniqueIds((data?.rows ?? []).map((x) => x.id));
    this.intent = newCustomerIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `copy:${data?.sourceHotelId ?? 0}`);
  }
  /** Đóng hộp: bỏ phản hồi về muộn. */
  ngOnDestroy(): void {
    this.closed = true;
  }

  /** Dòng Xem trước (khối B). */
  get previewRows(): CustomerCopyPreviewRow[] { return this.preview?.rows ?? []; }

  /** Dòng kết quả (khối C). */
  get resultRows(): CustomerCopyResultRow[] { return this.result?.rows ?? []; }

  /** Dải đếm khối B. */
  get counts(): { valid: number; duplicate: number; existing: number; blocked: number } { return copyPreviewCounts(this.previewRows); }

  /** Số dòng sẽ ghi khi «Áp dụng». */
  get writeCount(): number { return copyWriteCount(this.previewRows, this.force); }

  /** «Xem trước» dùng được: có khách, biết đích, không đang xử lý. */
  get canPreview(): boolean { return this.ids.length > 0 && this.data?.currentHotelId != null && !this.busy; }

  /** «Áp dụng» dùng được: có ít nhất một dòng sẽ ghi, không đang xử lý. */
  get canApply(): boolean { return this.step === 'preview' && this.writeCount > 0 && !this.busy; }

  /** Lựa chọn hiện tại của một dòng (0 Bỏ qua · 1 Vẫn tạo). */
  choiceOf(row: CustomerCopyPreviewRow): number { return this.force.has(row.sourceCustomerId) ? 1 : 0; }

  /** Đổi lựa chọn của dòng Cảnh báo trùng. */
  setChoice(row: CustomerCopyPreviewRow, value: unknown): void {
    if (row.outcome !== CUSTOMER_COPY_OUTCOME.duplicateWarning) return;
    const next = new Set(this.force);
    if (Number(value) === 1) next.add(row.sourceCustomerId); else next.delete(row.sourceCustomerId);
    this.force = next;
  }

  /** Chi tiết của dòng Xem trước: «Đã có ở khách sạn đích», hoặc danh sách khách trùng (họ tên · số giấy tờ · quốc tịch · điện thoại · tiêu chí) — KHÔNG hiện Id khách (S1c). */
  detailOf(row: CustomerCopyPreviewRow): string {
    if (row.outcome === CUSTOMER_COPY_OUTCOME.alreadyExists && row.existingCustomerId) return this.translate.instant('customer.copy.existing');
    if (row.outcome === CUSTOMER_COPY_OUTCOME.duplicateWarning) {
      return (row.duplicates ?? []).map((d) => [d.fullName, d.identificationCard ?? '', d.nationalityName, d.phone ?? '', d.matchTypeName].filter((s) => s !== '').join(' · ')).join('; ');
    }
    return '';
  }

  /** Icon của nhãn kết quả Xem trước (UL25: mọi trạng thái hiện ICON + CHỮ). */
  outcomeIcon(outcome: number): string {
    switch (outcome) {
      case CUSTOMER_COPY_OUTCOME.valid: return 'check_circle';
      case CUSTOMER_COPY_OUTCOME.duplicateWarning: return 'warning';
      case CUSTOMER_COPY_OUTCOME.alreadyExists: return 'person_check';
      default: return 'block';
    }
  }

  /** Icon của nhãn kết quả ghi. */
  resultIcon(result: number): string {
    return result === CUSTOMER_COPY_RESULT.copied ? 'check_circle' : result === CUSTOMER_COPY_RESULT.error ? 'error' : 'skip_next';
  }

  /** Chi tiết của dòng kết quả: Đã sao ⇒ «Đã tạo khách mới» (không hiện Id — S1c); Bỏ qua / Lỗi ⇒ MỘT câu đọc được theo mã lý do, mã lạ ⇒ «Không sao chép được» (R10; mã gốc ở `resultDetailTitle`). */
  resultDetailOf(row: CustomerCopyResultRow): string {
    const key = copyResultDetailKey(row);
    return key ? this.translate.instant(key) : '';
  }

  /** Tooltip của ô «Chi tiết»: mã lý do gốc của dòng Bỏ qua / Lỗi (dev chốt Q4 — tooltip được giữ mã, chữ chính thì không); dòng khác ⇒ ''. */
  resultDetailTitle(row: CustomerCopyResultRow): string { return copyResultDetailCode(row); }

  /** «Xem trước» (POST /PreviewCopy, không ghi): lỗi cả lệnh (nguồn sai, quá CF-11) ⇒ g-note lỗi + «Thử lại», giữ khối A. */
  async runPreview(): Promise<void> {
    if (!this.canPreview) return;
    this.busy = true;
    this.topError = '';
    try {
      const res = await firstValueFrom(this.service.previewCopy(buildCopyPayload(this.data.currentHotelId ?? null, this.data.sourceHotelId, this.ids, [], null)));
      if (this.closed) return;
      const mutation = this.responseAdapter.mutation(res);
      const preview = mutation.ok ? copyPreviewOf(this.responseAdapter.payload<unknown>(res)) : null;
      if (!preview) { this.topError = mutation.message || this.translate.instant('customer.ops.failed'); return; }
      this.preview = preview;
      this.force = new Set();
      this.step = 'preview';
    } catch {
      if (!this.closed) this.topError = this.translate.instant('customer.ops.failed');
    } finally {
      this.busy = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** «Quay lại» khối A. */
  back(): void {
    if (this.busy) return;
    this.step = 'select';
    this.topError = '';
  }

  /** «Áp dụng» (POST /Copy, K69): RequestId của ý định (giữ khi bấm lại sau khi mất phản hồi — máy chủ trả bảng kết quả lần đầu). Kết quả ⇒ khối C + toast. */
  async apply(): Promise<void> {
    if (!this.canApply) return;
    const forceIds = forceCreateIdsOf(this.previewRows, this.force);
    this.busy = true;
    this.topError = '';
    try {
      const sent = await sendCustomerIntent(this.intent, copyFingerprint(this.data.sourceHotelId, this.ids, forceIds), (requestId) =>
        this.service.copy(buildCopyPayload(this.data.currentHotelId ?? null, this.data.sourceHotelId, this.ids, forceIds, requestId)));
      if (this.closed) return;
      const result = copyResultOf(this.responseAdapter.payload<unknown>(sent.res));
      const kind = opsOutcomeKind(sent.outcome);
      if ((kind === 'ok' || kind === 'duplicate') && result) {
        this.result = result;
        this.step = 'result';
        this.gSnack.success({ title: this.translate.instant('customer.copy.done', { copied: result.copiedCount, skipped: result.skippedCount, error: result.errorCount }) });
        return;
      }
      this.topError = sent.outcome.message || this.translate.instant(kind === 'failed' ? 'customer.ops.lost' : 'customer.ops.failed');
    } catch {
      if (!this.closed) this.topError = this.translate.instant('customer.ops.lost');
    } finally {
      this.busy = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Đóng (khoá khi đang xử lý); đã có kết quả ⇒ M1 nạp lại. */
  closeDialog(): void {
    if (this.busy) return;
    this.closed = true;
    this.close(this.result ? { reload: true } : null);
  }

  /** «Xem ở khách sạn của tôi»: đóng hộp, M1 đổi ô Khách sạn về khách sạn đích (UI-03-08-6). */
  viewMine(): void {
    if (this.busy) return;
    this.closed = true;
    this.close({ viewMine: true });
  }

  /** Đổi tài khoản / vai trò khi hộp mở ⇒ đóng, bỏ phản hồi về muộn (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (!closesOnHotelChange(change.kind, this.closed, this.openedDepartment, this.roleContext.currentDepartment)) return;   // chỉ khi khách sạn THẬT SỰ đổi (A-145)
    this.closed = true;
    this.close(null);
  }
}
