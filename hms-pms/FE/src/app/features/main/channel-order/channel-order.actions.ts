// channel-order.actions.ts — việc người dùng làm trên một đơn (R-16-07-14…18), dùng chung cho danh sách và hộp chi tiết: Thử lại chạy ngay; Áp dù hết phòng / Đã xử lý tay / Bỏ qua mở hộp lý do.
// Bấm lại khi đơn đang chạy thì bỏ. Kết quả về sau khi rời màn / đổi khách sạn thì bỏ. Mọi kết cục (kể cả «Đơn đã được xử lý, tải lại») đều nạp lại qua `done`.
import type { MatDialog } from '@angular/material/dialog';
import type { TranslateService } from '@ngx-translate/core';
import { Observable, firstValueFrom } from 'rxjs';
import type { ResponseAdapter } from '@core/base/response-adapter';
import type { SurfacedHttpErrors } from '@core/http/error-notifier';
import type { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { mustStop } from '../../shared/write-command.util';
import type { ChannelOrderDTO } from './channel-order.model';
import type { ChannelOrderService } from './channel-order.service';
import { needsBookingCode, outcomeOf, trimmedCommand } from './channel-order.util';
import { openOrderReason } from './parts/channel-order-reason.dialog';
import type { OrderOutcome } from './channel-order.util';

export interface OrderActionHost {
  service: ChannelOrderService;
  dialog: MatDialog;
  snack: GSnackbarService;
  translate: TranslateService;
  adapter: ResponseAdapter;
  surfaced: SurfacedHttpErrors;
  /** Màn danh sách đã huỷ (đóng hộp chi tiết KHÔNG tính). */
  destroyed: () => boolean;
  department: () => unknown;
  /** Đơn đã đổi (hoặc có thể đã đổi) ⇒ nơi gọi nạp lại; trả Promise thì đơn còn khoá tới khi xong. */
  done: () => unknown;
  /** Tập đơn đang chạy dùng chung giữa danh sách và hộp chi tiết; vắng ⇒ tập riêng. */
  running?: OrderRunning;
}

/** Đơn đang chạy một việc. Danh sách và hộp chi tiết dùng CHUNG một tập nên không gửi hai lệnh cho một đơn. */
export class OrderRunning {
  private readonly ids = new Set<number>();
  private readonly listeners = new Set<(id: number, by: unknown) => void>();

  /** Đơn đang chạy một việc. */
  has(id: number): boolean { return this.ids.has(id); }

  /** Giữ đơn; false = đang có việc khác giữ. */
  claim(id: number): boolean {
    if (this.ids.has(id)) return false;
    this.ids.add(id);
    return true;
  }

  /** Nhả đơn và báo người đang nghe (`by` = bên vừa giữ). */
  release(id: number, by: unknown): void {
    if (this.ids.delete(id)) for (const listener of this.listeners) listener(id, by);
  }

  /** Nghe lúc một đơn được nhả; trả hàm thôi nghe. */
  onRelease(listener: (id: number, by: unknown) => void): () => void {
    this.listeners.add(listener);
    return () => { this.listeners.delete(listener); };
  }
}

export class ChannelOrderActions {
  private readonly running: OrderRunning;

  /** Dùng tập đơn đang chạy của nơi gọi nếu có. */
  constructor(private readonly host: OrderActionHost) {
    this.running = host.running ?? new OrderRunning();
  }

  /** Đơn đang chạy một việc (nút khoá). */
  busy(id: number): boolean { return this.running.has(id); }

  /** Gửi lệnh Thử lại của đơn rồi báo kết cục và nạp lại; đang chạy thì bỏ. */
  async retry(order: ChannelOrderDTO): Promise<void> {
    if (!this.running.claim(order.id)) return;
    const turn = this.host.department();
    const stale = () => mustStop(this.host.destroyed(), turn, this.host.department());
    try {
      try {
        const res = await firstValueFrom(this.host.service.retry(order.id));
        if (stale()) return;
        this.report(outcomeOf(this.host.adapter.mutation(res), this.host.adapter.payload(res)));
      } catch (err) {
        if (stale()) return;
        if (!this.host.surfaced.consume(err)) this.host.snack.warn({ title: this.t('actionFailed') });
      }
      await this.host.done();
    } finally {
      this.running.release(order.id, this);
    }
  }

  /** Mở hộp lý do rồi gọi ApplyOverbook cho đơn hết phòng. */
  overbook(order: ChannelOrderDTO): void {
    this.ask(order, 'overbook', this.t('overbookMessage', { reason: order.reasonMessage ?? '' }), false,
      (value) => this.host.service.applyOverbook(trimmedCommand(order.id, value, false)));
  }

  /** Mở hộp lý do (đơn Mới / Sửa thêm mã đặt phòng) rồi gọi MarkHandled. */
  markHandled(order: ChannelOrderDTO): void {
    const withBooking = needsBookingCode(order);
    this.ask(order, 'markHandled', this.t('markHandledConfirm', { code: order.code }), withBooking,
      (value) => this.host.service.markHandled(trimmedCommand(order.id, value, withBooking)));
  }

  /** Mở hộp lý do rồi gọi Ignore. */
  ignore(order: ChannelOrderDTO): void {
    this.ask(order, 'ignore', this.t('ignoreMessage', { code: order.code }), false,
      (value) => this.host.service.ignore(trimmedCommand(order.id, value, false)));
  }

  /** Khung chung của ba việc có hộp lý do: khoá đơn từ lúc GỬI (đang gõ lý do thì chưa khoá), chờ hộp đóng, bỏ kết quả trễ. Đã gửi mà hộp đóng không có kết cục (mất phản hồi) thì vẫn nạp lại. */
  private ask(order: ChannelOrderDTO, key: 'overbook' | 'markHandled' | 'ignore', message: string, needsBooking: boolean,
    send: (value: { reason?: string | null; bookingCode?: string | null }) => Observable<unknown>): void {
    if (this.running.has(order.id)) return;
    const turn = this.host.department();
    let sent = false;
    const sendOnce = (value: Parameters<typeof send>[0]) => { sent = true; this.running.claim(order.id); return send(value); };
    openOrderReason(this.host.dialog, { key, title: this.t(key), message, needsBooking, send: sendOnce }).subscribe(async (outcome) => {
      try {
        if (!sent || mustStop(this.host.destroyed(), turn, this.host.department())) return;
        if (outcome) this.report(outcome);
        await this.host.done();
      } finally {
        this.running.release(order.id, this);
      }
    });
  }

  /** Báo kết cục: xanh khi thành công, còn lại là cảnh báo. */
  private report(outcome: OrderOutcome): void {
    const title = outcome.message || this.t('done');
    if (outcome.kind === 'success') this.host.snack.success({ title });
    else this.host.snack.warn({ title });
  }

  /** Dịch một khoá của module. */
  private t(key: string, params?: Record<string, unknown>): string { return this.host.translate.instant(`channel-order.${key}`, params); }
}
