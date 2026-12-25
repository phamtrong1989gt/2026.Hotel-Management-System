// detail/reservation-price-save.component.ts — hộp «Lưu giá theo đêm» (dialog-md, CÓ footer — ui-design-detail.md 2.4.5 bước 7; dev chốt UI-06-01-14): xem trước của MÁY CHỦ
// (PreviewRoomPrices — giá cũ / mới / nguồn, đêm bị loại, đêm thiếu giá, chênh lệch) → lý do bắt buộc ≤ 500 → MỘT lệnh EditRoomPrices theo ý định (RequestId sinh khi mở hộp, giữ khi
// bấm lại / mất phản hồi, mới sau OK / ERR-STATE — lessons #22). Máy chủ báo còn đêm bị khoá (NIGHT_LOCKED) / thiếu giá (THIEU_GIA) ⇒ hộp hiện lại danh sách MỚI, KHÔNG lưu nửa vời,
// các đêm đó bị bỏ khỏi lần gửi sau. Lỗi gắn ô (Reason) ⇒ câu máy chủ DƯỚI đúng ô. Đổi khách sạn khi hộp mở ⇒ khoá «Lưu giá» (A-146).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationPriceGridDTO, ReservationRoomPriceChangeDTO, ReservationRoomPriceExcludedDTO, ReservationRoomPricesResultDTO } from '../reservation.detail.model';
import { PRICE_REASON_MAX, PriceDraft, buildPricesPayload, cellKey, dayKey, dayShort, priceRoomCell, priceSaveBlock, roomOrdinal, unassignedRoomText } from '../reservation.detail.util';
import { mustStop } from '../reservation.util';
import { ReservationService } from '../reservation.service';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';

export interface ReservationPriceSaveData extends ReservationWriteData {
  reservationId: number;
  /** Lưới (trang) đã đọc lúc sửa — nguồn `expectedStatus` / `expectedUpdatedDate` của lệnh. */
  grid: ReservationPriceGridDTO;
  drafts: ReadonlyMap<string, PriceDraft>;
  /** Ngày hệ thống lúc bật Sửa giá (máy chủ từ chối ERR-DAY khi đã qua ngày). */
  expectedDate: string | null;
  /** Đêm người dùng đã chạm mà bị khoá (câu đã dịch) — liệt kê cùng đêm máy chủ loại. */
  skipped: string[];
  /** Id các phòng-đơn của đơn màn chi tiết đã biết — đánh số thứ tự cho phòng chưa xếp (dev 2026-12-24, S1); thiếu ⇒ lấy theo lưới. */
  roomIds?: number[];
}

/** Kết quả đóng hộp: đã lưu (n đêm) · lưới cũ (ERR-STATE / ERR-DAY ⇒ nạp lại) · đóng không lưu (undefined). */
export type ReservationPriceSaveResult = { kind: 'saved'; nights: number } | { kind: 'stale'; message: string };

interface ChangeRow { key: string; room: string; day: string; oldPrice: number; newPrice: number; source: string }

@Component({
  selector: 'app-reservation-price-save',
  templateUrl: './reservation-price-save.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationPriceSaveComponent extends ReservationWriteBase implements OnInit {
  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (`loadGate` của ReservationWriteBase). */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  failed = false;
  preview: ReservationRoomPricesResultDTO | null = null;
  /** Khoá ô máy chủ đã báo bị loại / thiếu giá ⇒ KHÔNG gửi lại. */
  private excludedKeys = new Set<string>();
  /** Danh sách hiển thị «Đêm bị loại (không đổi)» — câu của máy chủ + đêm khoá người dùng đã chạm. */
  excludedLines: string[] = [];
  changeRows: ChangeRow[] = [];
  changeFooter: Record<string, number | null> | null = null;
  readonly reasonMax = PRICE_REASON_MAX;
  /** `[trackBy]` bảng thay đổi — theo khoá «phòng-đơn|đêm» (dev 2026-12-24, S4). */
  readonly trackChange = (_: number, row: ChangeRow): string => row.key;
  readonly changeColumns: SimpleTableColumn<ChangeRow>[] = [
    { key: 'room', label: 'reservation.price.col.room' },
    { key: 'day', label: 'reservation.price.col.night', width: '84px' },
    { key: 'oldPrice', label: 'reservation.price.col.old', type: 'number', decimals: 0, muted: true, width: '128px' },
    { key: 'newPrice', label: 'reservation.price.col.new', type: 'number', decimals: 0, width: '128px' },
    { key: 'source', label: 'reservation.price.col.source', width: '112px' },
  ];
  private readonly intent: RequestIntent;

  /** Dựng form (một ô Lý do bắt buộc ≤ 500) + bộ giữ mã của ý định «lưu giá đơn này». */
  constructor(
    dialogRef: MatDialogRef<ReservationPriceSaveComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationPriceSaveData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`room-prices:${data.reservationId}`);
    this.form = this.fb.group({ reason: ['', [Validators.required, Validators.maxLength(PRICE_REASON_MAX)]] });
  }

  /** Khởi tạo: nhãn ô lý do rồi xem trước ở máy chủ. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['reason'];
    if (options) options.label = 'reservation.price.reason';
    this.excludedLines = [...this.data.skipped];
    this.loadPreview();
  }

  /** Số đêm sẽ gửi (nháp còn lại sau khi bỏ đêm máy chủ đã loại). */
  get nights(): number { return this.payload('').items.reduce((s, x) => s + x.nights.length, 0); }

  /** Lý do khoá nút «Lưu giá» (khoá i18n `reservation.price.block.*`) hoặc null. */
  get block(): string | null { return priceSaveBlock({ hotelChanged: this.hotelChanged, busy: this.busy || this.loading, nights: this.nights, reason: this.form.get('reason')?.value }); }

  /** Ngày hệ thống hiển thị trong câu hướng dẫn. */
  get systemDay(): string { const d = dayKey(this.data.expectedDate); return d ? `${d.slice(8, 10)}/${d.slice(5, 7)}/${d.slice(0, 4)}` : '—'; }

  /** Thân lệnh hiện tại (lý do đang nhập, bỏ đêm đã bị loại). */
  private payload(requestId: string | null) {
    return buildPricesPayload(this.data.reservationId, this.data.grid, this.data.drafts, this.form.get('reason')?.value, this.data.expectedDate, requestId, this.excludedKeys);
  }

  /** Xem trước ở máy chủ (không ghi): nạp bảng thay đổi + đêm bị loại / thiếu giá. */
  loadPreview(): void {
    if (this.hotelChanged) return;
    this.loading = true;
    this.failed = false;
    const turn = this.turn;
    this.service.previewRoomPrices(this.payload(null)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<ReservationRoomPricesResultDTO>(res);
        this.loading = false;
        if (!outcome.ok) {
          this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.price.previewFailed') };
          this.absorbExcluded(dto);
        } else {
          this.preview = dto;
          this.absorbExcluded(dto);
        }
        this.buildRows();
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.failed = true; this.cdr.markForCheck(); },
    });
  }

  /** Đêm máy chủ loại (POSTED / PAST / FINAL / HOURLY / NOT_IN_STAY) hoặc thiếu giá ⇒ không gửi lại + liệt kê câu của máy chủ. */
  private absorbExcluded(dto: ReservationRoomPricesResultDTO | null): void {
    for (const e of [...(dto?.excluded ?? []), ...(dto?.missingRate ?? [])]) {
      const day = dayKey(e.date);
      if (day) this.excludedKeys.add(cellKey(e.reservationRoomId, day));
      const line = this.excludedLine(e);
      if (!this.excludedLines.includes(line)) this.excludedLines = [...this.excludedLines, line];
    }
  }

  /** «P.301 07/12 — câu của máy chủ». */
  private excludedLine(e: ReservationRoomPriceExcludedDTO): string {
    const day = dayKey(e.date);
    return `${this.roomLabel(e.reservationRoomId, e.roomCode)}${day ? ' ' + dayShort(day) : ''} — ${e.message || e.reason}`;
  }

  /** Nhãn phòng: mã phòng ⇒ `reservation.label.room` «P.301»; chưa xếp ⇒ «Chưa xếp · Deluxe · 2» (tên loại + số thứ tự trong đơn; thiếu ⇒ «—») — dev 2026-12-24 (S1): hết «#1024». */
  private roomLabel(reservationRoomId: number, roomCode: string | null | undefined): string {
    if (roomCode) return this.translate.instant('reservation.label.room', { code: roomCode });
    const rows = this.data.grid.rows;
    const typeName = rows.find((r) => r.reservationRoomId === reservationRoomId)?.roomTypeName;
    return unassignedRoomText((k, p) => this.translate.instant(k, p), typeName, roomOrdinal(this.data.roomIds ?? rows.map((r) => r.reservationRoomId), reservationRoomId));
  }

  /** Bảng thay đổi = thay đổi MÁY CHỦ xem trước, bỏ đêm đã bị loại; hàng tổng = chênh lệch. */
  private buildRows(): void {
    const changes: ReservationRoomPriceChangeDTO[] = (this.preview?.changes ?? []).filter((c) => { const d = dayKey(c.date); return !d || !this.excludedKeys.has(cellKey(c.reservationRoomId, d)); });
    const typeOf = (id: number) => this.data.grid.rows.find((r) => r.reservationRoomId === id)?.roomTypeName ?? '';
    this.changeRows = changes.map((c) => {
      const day = dayKey(c.date) ?? '';
      const type = typeOf(c.reservationRoomId);
      return {
        key: cellKey(c.reservationRoomId, day), room: priceRoomCell(this.roomLabel(c.reservationRoomId, c.roomCode), !!c.roomCode, type), day: dayShort(day),
        oldPrice: c.oldPrice, newPrice: c.newPrice, source: this.translate.instant(c.source === 'MANUAL' ? 'reservation.price.source.manual' : 'reservation.price.source.rate'),
      };
    });
    const diff = changes.reduce((s, c) => s + c.newPrice - c.oldPrice, 0);
    this.changeFooter = changes.length ? { oldPrice: null, newPrice: diff } : null;
    const rooms = new Set(changes.map((c) => c.reservationRoomId)).size;
    this.footerLabel = { key: 'reservation.price.footerDiff', params: { n: changes.length, m: rooms } };
  }

  /** Nhãn hàng tổng «n đêm · m phòng · chênh lệch» (đối tượng giữ nguyên giữa các vòng kiểm — dựng ở buildRows). */
  footerLabel: { key: string; params: Record<string, unknown> } = { key: 'reservation.price.footerDiff', params: { n: 0, m: 0 } };

  /** «Lưu giá»: MỘT lệnh theo ý định; NIGHT_LOCKED / THIEU_GIA ⇒ hiện lại danh sách mới, không ghi; ERR-STATE / ERR-DAY ⇒ đóng để hộp đơn nạp lại lưới. */
  async save(): Promise<void> {
    if (this.block !== null) { this.form.markAllAsTouched(); return; }
    const draft = this.payload('');
    const sent = await this.write<ReservationRoomPricesResultDTO>(this.intent, draft, (requestId) => this.service.editRoomPrices({ ...draft, requestId }),
      (saved) => saved?.reservationId === this.data.reservationId, 'reservation.price.saveFailed');
    if (sent.kind === 'stopped' || sent.kind === 'lost') return;
    if (sent.done) {
      const nights = sent.saved?.changedNights || this.nights;
      this.gSnack.success({ title: this.translate.instant('reservation.price.saved', { n: nights }) });
      this.dialogRef?.close({ kind: 'saved', nights } satisfies ReservationPriceSaveResult);
      return;
    }
    const code = this.lastOutcome?.code ?? '';
    if (sent.kind === 'state' || sent.kind === 'day') {
      this.dialogRef?.close({ kind: 'stale', message: this.lastOutcome?.message ?? '' } satisfies ReservationPriceSaveResult);
      return;
    }
    if (code === 'NIGHT_LOCKED' || code === 'THIEU_GIA') {
      this.absorbExcluded(sent.saved);
      this.buildRows();
    }
    const field = this.lastOutcome?.field ?? '';
    if (field && placeServerFieldError(this.form, field, this.lastOutcome?.message)) this.topNote = null;
    this.cdr.markForCheck();
  }
}
