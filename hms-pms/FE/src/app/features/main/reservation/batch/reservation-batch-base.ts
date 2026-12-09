// batch/reservation-batch-base.ts — khung CHUNG của ba hộp lô ĐỢT 4 (A-137): hộp thao tác hàng loạt (F-06-11), gợi ý xếp phòng (F-06-12), nhập danh sách khách (F-06-13).
// Bước Kết quả dùng chung: nạp một lô (GetBatch), Thử lại dòng Lỗi (RequestId MỚI theo ý định riêng của lô — R-06-11-32; cảnh báo mới ⇒ ô «Tôi đã đọc» rồi gửi lại), Tiếp tục khi lô Dừng do
// ERR-DAY (hộp xác nhận ngày cũ / mới — R-06-11-29). Gửi qua RequestIntent (giữ mã khi mất phản hồi — lessons #22); dừng sau await khi hộp đóng / khách sạn đổi (lessons #25). KHÔNG @Component.
import { Injector } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import { LoadGate } from '../../../shared/stable-load.util';
import { BATCH_STATUS, BatchResultDTO } from '../reservation.batch.model';
import { dayPart, resumeAllowed, retryAllowed } from '../reservation.batch.util';

/** Dữ liệu chung của hộp lô: đơn + mã đặt phòng; `batchId` ⇒ mở thẳng bước Kết quả của một lô cũ (tab nhật ký). */
export interface ReservationBatchData extends ReservationWriteData {
  reservationId: number;
  bookingReference?: string | null;
  batchId?: number | null;
  /** Ngày hệ thống hộp đơn truyền (badge «Ngày HT» khi hộp không tự đọc được). */
  systemDate?: string | null;
}

export abstract class ReservationBatchBase extends ReservationWriteBase {
  result: BatchResultDTO | null = null;
  /** #110 B2 / B3: nạp bảng kết quả lô qua LoadGate — khung xương chỉ hiện khi chờ > 250 ms; «Tải lại» khi ĐÃ có kết quả ⇒ giữ bảng cũ (mờ) tới khi có bảng mới. */
  readonly resultGate = new LoadGate(() => this.cdr.markForCheck());
  /** Đang chờ máy chủ trả bảng kết quả lô (đọc cổng nạp). */
  get resultLoading(): boolean { return this.resultGate.pending; }
  /** Bắt đầu / kết thúc chờ bảng kết quả — chuyển cho cổng nạp (trễ hiện 250 ms). */
  set resultLoading(value: boolean) { this.resultGate.set(value); }
  /** Thử lại bị máy chủ đòi xác nhận cảnh báo mới (CONFIRM_REQUIRED) ⇒ hiện ô «Tôi đã đọc cảnh báo mới». */
  retryNeedsAck = false;
  retryAcknowledged = false;
  private readonly intents = new Map<string, RequestIntent>();

  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>, public override data: ReservationBatchData) {
    super(injector, dialogRef);
  }

  /** Nút Thử lại hiện khi lô Hoàn tất có lỗi + có quyền Thử lại (fail-closed). */
  get canRetry(): boolean { return retryAllowed(this.result) && this.hasRole(this.data.roleKey?.BatchRetry); }

  /** Nút Tiếp tục hiện khi lô Dừng do ERR-DAY hoặc kẹt Đang chạy (máy chủ chỉ chạy khi «nhận» được lô) + có quyền Chạy lô (Tiếp tục kế thừa — CR-13). */
  get canResume(): boolean { return resumeAllowed(this.result) && this.hasRole(this.data.roleKey?.BatchRun); }

  /** Một ý định giữ theo việc (một lô / một lần Thử lại / một lần Tiếp tục) — mã chỉ mới sau OK / ERR-STATE. */
  protected intentOf(scope: string): RequestIntent {
    let intent = this.intents.get(scope);
    if (!intent) {
      intent = this.newIntent(scope);
      this.intents.set(scope, intent);
    }
    return intent;
  }

  /** Nạp bảng kết quả của MỘT lô (lô nhập: gộp lô con) — chỉ đọc. */
  loadBatch(batchId: number): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.resultLoading = true;
    const turn = this.turn;
    this.service.batch(batchId).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.result = outcome.ok ? this.responseAdapter.payload<BatchResultDTO>(res) : null;
        if (!this.result) this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.batch.loadError') };
        this.resultLoading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.resultLoading = false; this.topNote = { tone: 'error', text: this.translate.instant('reservation.batch.loadError') }; this.cdr.markForCheck(); },
    });
  }

  /** Thử lại các dòng Lỗi của lô đang xem (lệnh mới, RequestId mới; dòng Đã xử lý / Bỏ qua / HOLD không chạy lại; phí đã ghi không ghi lại). */
  async retry(): Promise<void> {
    const batchId = this.result?.batchIds[0];
    if (!batchId || !this.canRetry || this.busy) return;
    const draft = { batchId, acknowledgedWarnings: this.retryAcknowledged };
    const sent = await this.write<BatchResultDTO>(this.intentOf(`batch-retry:${batchId}`), draft, (requestId) => this.service.batchRetry({ ...draft, requestId }),
      (saved) => !!saved && saved.batchIds.includes(batchId), 'reservation.batch.retryFailed');
    if (sent.done && sent.saved) {
      this.result = sent.saved;
      this.retryNeedsAck = false;
      this.retryAcknowledged = false;
      this.data.onChanged?.();
    } else if (sent.saved?.resultCode === 'CONFIRM_REQUIRED') {
      this.retryNeedsAck = true;
    }
    this.cdr.markForCheck();
  }

  /** Tiếp tục lô Dừng do ERR-DAY: hộp xác nhận nêu ngày cũ và mới, rồi gửi ngày mới đã thấy (máy chủ so lại). */
  async resume(): Promise<void> {
    const r = this.result;
    const batchId = r?.batchIds[0];
    const newDay = dayPart(r?.currentSystemDate ?? null);
    if (!r || !batchId || !newDay || !this.canResume || this.busy) return;
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('reservation.batch.resumeTitle'),
      message: r.status === BATCH_STATUS.Running
        ? this.translate.instant('reservation.batch.resumeRunning', { to: newDay })
        : this.translate.instant('reservation.batch.resumeConfirm', { from: dayPart(r.expectedDate ?? null) ?? '—', to: newDay }),
      icon: 'event', variant: 'warn', okLabel: this.translate.instant('reservation.batch.resume'), cancelLabel: this.translate.instant('reservation.close'),
    });
    if (!ok || this.afterAwaitStopped(turn)) return;
    const draft = { batchId, confirmedDate: newDay };
    const sent = await this.write<BatchResultDTO>(this.intentOf(`batch-resume:${batchId}:${newDay}`), draft, (requestId) => this.service.batchResume({ ...draft, requestId }),
      (saved) => !!saved && saved.batchIds.includes(batchId), 'reservation.batch.resumeFailed');
    if (sent.done && sent.saved) {
      this.result = sent.saved;
      this.data.onChanged?.();
    } else if (sent.kind === 'day') {
      this.loadBatch(batchId);
    }
    this.cdr.markForCheck();
  }
}
