// early-fee-dialog.component.ts — hộp NHỎ hỏi thu phụ phí đến sớm, mở NGAY sau khi Check-in (R-06-05-31, dev 2026-12-13): phụ phí đến sớm chỉ ghi được cho phòng ĐÃ Check-in (F-08-06).
// «Để sau» không ghi gì (ghi sau trong ngày ở Folio); «Ghi vào bill» ghi một dòng trang 1 Folio phòng theo số máy chủ đã tính. Ghi lỗi ⇒ giữ hộp, phòng vẫn đã Check-in.
import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import type { RequestIntent } from '../../../shared/request-intent.util';
import type { FolioBatchResultDTO, FolioRoomChargePreviewDTO } from '../../folio/folio.model';
import { FolioService } from '../../folio/folio.service';
import { ReservationService } from '../reservation.service';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import { SurchargeBlockComponent, SurchargeView } from './surcharge-block.component';
import { SurchargeLine, readSurcharge, surchargeParams, surchargePayload, surchargePostState } from './surcharge.util';

export interface ReservationEarlyFeeData extends ReservationWriteData {
  reservationId: number;
  reservationRoomId: number;
  roomCode: string;
  /** Khoản Folio vừa tính (xem trước EAL_IN). */
  line: SurchargeLine;
  /** Câu «Sớm … (chuẩn …)» của hộp Check-in. */
  vsText: string;
  /** Phút ân hạn của khách sạn. */
  grace: number;
}

@Component({
  selector: 'app-reservation-early-fee-dialog',
  templateUrl: './early-fee-dialog.component.html',
  imports: [SharedModule, SurchargeBlockComponent],
  providers: [ReservationService, FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationEarlyFeeDialogComponent extends ReservationWriteBase {
  view: SurchargeView;
  private line: SurchargeLine;
  private readonly intent: RequestIntent;
  private readonly folio: FolioService;

  /** Dựng hộp từ khoản Folio đã tính: gắn dịch vụ ghi và mã chống lặp theo phòng-đơn. */
  constructor(
    dialogRef: MatDialogRef<ReservationEarlyFeeDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationEarlyFeeData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.folio = injector.get(FolioService);
    this.intent = this.newIntent(`eal-in:${data.reservationRoomId}`);
    this.form = this.fb.group({});   // hộp không có ô nhập — khung ghi vẫn cần form để đặt lỗi máy chủ
    this.line = data.line;
    this.view = this.viewOf(data.line, false);
  }

  /** Tiêu đề «Đã Check-in phòng ‹mã›» — xác nhận việc vừa xong trước khi hỏi thu. */
  get titleText(): string { return this.translate.instant('reservation.surcharge.askTitle', { room: this.data.roomCode }); }

  /** Khối phụ phí của khoản đang hỏi; `busy` = đang ghi (mờ số tiền). */
  private viewOf(line: SurchargeLine, busy: boolean): SurchargeView {
    return { kind: 'amount', amount: line.total, hours: line.hours, grace: this.data.grace, overMax: line.overMax, busy };
  }

  /** Chỉ ghi được khi đang có số của Folio và không đang đọc lại. */
  get canPost(): boolean { return this.view.kind === 'amount' && !this.view.busy && !this.busy && !this.hotelChanged; }

  /** Ghi phụ phí đến sớm; giá vừa đổi / đã có người ghi ⇒ đọc lại số của Folio rồi để người dùng bấm lại. */
  async post(): Promise<void> {
    if (!this.canPost) return;
    const d = this.data;
    const draft = surchargePayload('EAL_IN', d.reservationId, d.reservationRoomId, this.line, null, '');
    this.view = this.viewOf(this.line, true);
    const result = await this.write<FolioBatchResultDTO>(this.intent, draft, (requestId) => this.folio.postRoomCharge({ ...draft, requestId }),
      (saved) => surchargePostState(saved) === 'done', 'reservation.surcharge.postFailed');
    this.view = this.viewOf(this.line, false);
    if (!result.done) return;
    const state = surchargePostState(result.saved);
    if (state === 'done') { this.finish(); return; }
    this.topNote = { tone: state === 'stale' ? 'warn' : 'error', text: result.saved?.rows[0]?.message || this.translate.instant('reservation.surcharge.postFailed') };
    if (state === 'stale') await this.reload();
    this.cdr.markForCheck();
  }

  /** Đọc lại số Folio tính (sau khi bị báo đã đổi, hoặc bấm «Thử lại»): đã ghi / không còn gì để thu ⇒ đóng; đọc hỏng ⇒ khối lỗi, không để số cũ. */
  async reload(): Promise<void> {
    const d = this.data;
    this.view = this.viewOf(this.line, true);
    let dto: FolioRoomChargePreviewDTO | null;
    try {
      const res = await firstValueFrom(this.folio.roomChargePreview(surchargeParams('EAL_IN', d.reservationId, d.reservationRoomId)));
      dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null;
    } catch {
      dto = null;
    }
    if (this.destroyed) return;
    const quote = dto ? readSurcharge(dto, d.reservationRoomId) : null;
    if (quote?.kind === 'posted' || quote?.kind === 'none') {
      if (quote.kind === 'posted') this.data.onChanged?.();
      this.close(true);
      return;
    }
    if (!quote) this.view = { kind: 'error' };
    else if (quote.kind === 'noPrice') this.view = { kind: 'noPrice', message: quote.message };
    else { this.line = quote.line; this.view = this.viewOf(quote.line, false); }
    this.cdr.markForCheck();
  }

  /** Ghi xong: báo số đã ghi, gọi `onChanged` để màn mẹ nạp lại, đóng hộp. */
  private finish(): void {
    this.gSnack.success({ title: this.translate.instant('reservation.surcharge.done', { amount: formatMoneyVi(this.line.total, { maxDecimals: 0 }) }) });
    this.data.onChanged?.();
    this.close(true);
  }
}
