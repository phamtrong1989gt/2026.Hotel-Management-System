// batch/reservation-batch-result.component.ts — bảng KẾT QUẢ từng dòng của một lô (R-06-11-28, R-06-13-15 / 17): tổng Đã xử lý · Bỏ qua · Chờ quyết định (HOLD, tách khỏi Bỏ qua) · Lỗi · Chưa xử lý;
// mỗi dòng: phòng, kết quả, thông điệp của lần chạy (nguyên văn lệnh đơn lẻ; mã chỉ khi không có chữ nào); lô Huỷ / NoShow thêm cột «Phí huỷ đã ghi» (chỉ đọc); lô nhập thêm HỌ TÊN khách đã gán (G7) + nội dung dòng HOLD.
// dev chốt 2026-12-03 (decisions #92, review A9): pill thay chữ, g-simple-table cột cố định, bỏ cột mã nội bộ phòng-đơn, «Sao chép danh sách lỗi» (chỉ phòng + mã + câu — không số giấy tờ).
// Thành phần TRÌNH BÀY (không gọi API) — dùng chung cho hộp lô, gợi ý xếp phòng, nhập khách. Đợt 3 UI (Đ3-B, decisions #124): không in mã kỹ thuật sau câu ở cả ba nơi dùng.
import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import { formatDateTime } from '@core/utils/date.util';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { BATCH_OP, BATCH_RESULT, BATCH_STATUS_KEYS, BatchItemDTO, BatchResultDTO } from '../reservation.batch.model';
import { itemKey } from '../reservation.batch.util';
import { DIALOG_DAY, itemTone } from '../reservation.dialog.util';
import { resultFallbackCode } from '../reservation.band.util';

@Component({
  selector: 'app-reservation-batch-result',
  templateUrl: './reservation-batch-result.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
  // hàng nhãn · ghi chú · bảng cách nhau 8px ở MỌI hộp dùng chung (thẻ host trơn không tạo khoảng — dev 2026-12-11 «ko dính như này»)
  host: { class: 'g-stack g-stack--sm' },
})
export class ReservationBatchResultComponent {
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private current: BatchResultDTO | null = null;
  /** Cột theo loại lô (dựng lại khi kết quả đổi — mảng MỚI cho g-simple-table). */
  columns: SimpleTableColumn<BatchItemDTO>[] = [];
  /** `[trackBy]` bảng kết quả lô — theo số thứ tự dòng của lô (dev 2026-12-24, S4). */
  readonly trackItem = (_: number, row: BatchItemDTO): number => row.itemNo;

  /** Kết quả lô cần hiện. */
  @Input() set result(value: BatchResultDTO | null) {
    this.current = value;
    this.columns = this.buildColumns();
  }
  /** Kết quả lô đang hiện (đọc lại cho mẫu). */
  get result(): BatchResultDTO | null { return this.current; }

  /** Lô Huỷ / NoShow ⇒ cột Phí huỷ đã ghi. */
  get showFee(): boolean { return this.current?.operationType === BATCH_OP.Cancel || this.current?.operationType === BATCH_OP.NoShow; }

  /** Lô nhập ⇒ cột khách đã gán (họ tên) + nội dung dòng HOLD. */
  get showGuest(): boolean { return this.current?.operationType === BATCH_OP.ImportGuests; }

  /** Khoá i18n trạng thái lô. */
  get statusKey(): string { return `reservation.batch.status.${BATCH_STATUS_KEYS[this.current?.status ?? 1] ?? 'running'}`; }

  /** Dòng lỗi (cho nút «Sao chép danh sách lỗi»): «Phòng 201 · MÃ · câu». */
  get errorLines(): string[] {
    return (this.current?.items ?? []).filter((x) => x.result === BATCH_RESULT.Error)
      .map((x) => [`${this.translate.instant('reservation.dlg.roomWord')} ${x.roomCode ?? '—'}`, x.resultCode ?? '', x.message ?? ''].filter((s) => !!s).join(' · '));
  }

  /** Mã còn hiện ở cột «Chi tiết» (Đ3-B — MỌI loại lô): không in mã kỹ thuật sau câu; chỉ hiện khi dòng không có chữ nào (vd mở lại lô từ Lịch sử — câu không được lưu). Chuỗi «Sao chép danh sách lỗi» vẫn kèm mã. */
  codeOf(item: BatchItemDTO): string | null { return resultFallbackCode(item); }

  /** Khoá i18n kết quả một dòng (HOLD ⇒ «Chờ quyết định»; Chưa xử lý mang ERR-DAY ⇒ «Chưa xử lý (ERR-DAY)»). */
  itemText(item: BatchItemDTO): string { return `reservation.batch.item.${itemKey(item)}`; }

  /** Tông pill kết quả một dòng. */
  tone(item: BatchItemDTO): string { return itemTone(itemKey(item)); }

  /** Icon của pill kết quả một dòng (icon + chữ — UL25). */
  toneIcon(item: BatchItemDTO): string {
    const tone = this.tone(item);
    return tone === 'success' ? 'check_circle' : tone === 'error' ? 'error' : tone === 'info' ? 'pause_circle' : tone === 'warn' ? 'event' : 'remove_circle_outline';
  }

  /** Số tiền VND nguyên; trống ⇒ gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Ngày dd/MM/yyyy qua formatter lõi (chốt 7). */
  day(value: string | null | undefined): string { return value ? formatDateTime(value, DIALOG_DAY) || '—' : '—'; }

  /** Chép danh sách dòng lỗi vào bộ nhớ tạm (không số giấy tờ). */
  async copyErrors(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.errorLines.join('\n'));
      this.snack.success({ title: this.translate.instant('reservation.batch.copied', { n: this.errorLines.length }) });
    } catch {
      this.snack.warn({ title: this.translate.instant('reservation.batch.copyFailed') });
    }
  }

  /** Cột cố định: STT 56 · Phòng 88 · Kết quả 150 · Chi tiết (còn lại) · Phí huỷ 140 / Khách đã gán 200. */
  private buildColumns(): SimpleTableColumn<BatchItemDTO>[] {
    const cols: SimpleTableColumn<BatchItemDTO>[] = [
      { key: 'itemNo', label: 'reservation.autoAssign.colNo', width: '56px', align: 'end' },
      { key: 'roomCode', label: 'reservation.room.room', width: '88px' },
      { key: 'result', label: 'reservation.batch.col.result', width: '150px' },
      { key: 'message', label: 'reservation.batch.col.message' },
    ];
    if (this.showFee) cols.push({ key: 'feeAmount', label: 'reservation.batch.col.fee', width: '140px', align: 'end', format: (v) => this.money(v as number | null) });
    if (this.showGuest) cols.push({ key: 'customerName', label: 'reservation.batch.col.customer', width: '200px', ellipsis: true });
    return cols;
  }
}
