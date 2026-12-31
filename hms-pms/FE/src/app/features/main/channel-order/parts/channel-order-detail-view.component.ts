// channel-order-detail-view.component.ts — thân hộp «Chi tiết đơn kênh»: xếp dọc, không tab — câu lý do → Đơn → Khách → Phòng và giá từng đêm → Lịch sử xử lý. Chỉ đọc (hành động ở đầu hộp).
// Phần trình bày: nhận một đơn, không gọi API. Màn thật và bản mẫu dùng chung.
import { ChangeDetectionStrategy, Component, Input, OnChanges, inject, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { TranslateService } from '@ngx-translate/core';
import { cellDate, cellDateTime } from '@ui/base/table-builders';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { ReservationCodeComponent } from '../../../shared/reservation-code.component';
import type { ChannelOrderDetailDTO, ChannelOrderEventDTO, ChannelOrderNightDTO, ChannelOrderRoomDTO } from '../channel-order.model';
import type { ChannelMoneyRow } from '../channel-order.util';
import { ORDER_TYPE_PILL, ackViewOf, amountText, channelMoneyRows, extraLines, isPending, stayText } from '../channel-order.util';

type Line<T> = T & { line: number };

@Component({
  selector: 'app-channel-order-detail-view',
  standalone: true,
  imports: [SharedModule, DatePipe, ReservationCodeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './channel-order-detail-view.component.scss',
  templateUrl: './channel-order-detail-view.component.html',
})
export class ChannelOrderDetailViewComponent implements OnChanges {
  @Input({ required: true }) order!: ChannelOrderDetailDTO;
  /** Đơn đặt phòng mở từ mã đã đổi ⇒ nơi dùng nạp lại. */
  readonly changed = output<void>();

  private readonly translate = inject(TranslateService);
  money: ChannelMoneyRow[] = [];
  extras: string[] = [];
  rooms: Line<ChannelOrderRoomDTO>[] = [];
  nights: Line<ChannelOrderNightDTO>[] = [];
  events: Line<ChannelOrderEventDTO>[] = [];
  roomColumns: SimpleTableColumn<Line<ChannelOrderRoomDTO>>[] = [];
  nightColumns: SimpleTableColumn<Line<ChannelOrderNightDTO>>[] = [];
  readonly eventColumns: SimpleTableColumn<Line<ChannelOrderEventDTO>>[] = [
    { key: 'createdDate', label: 'channel-order.logAt', width: '11rem', cell: cellDateTime() },
    { key: 'actionName', label: 'channel-order.logAction', width: '14rem', ellipsis: true },
    { key: 'userName', label: 'channel-order.logUser', width: '14rem', ellipsis: true, format: (value) => (value as string) || '—' },
    { key: 'note', label: 'channel-order.logResult', ellipsis: true },
  ];

  readonly trackLine = (_: number, row: { line: number }): number => row.line;

  /** Dựng dòng và cột của ba bảng theo đơn đang hiện (tiền theo mã tiền của đơn). */
  ngOnChanges(): void {
    const order = this.order;
    const money = (value: unknown) => amountText(value as number | null, order.currencyCode);
    const lines = <T>(rows: T[] | null | undefined): Line<T>[] => (rows ?? []).map((row, line) => ({ ...row, line }));
    this.money = channelMoneyRows(order);
    this.extras = extraLines(order.extras, order.currencyCode);
    this.rooms = lines(order.rooms);
    this.nights = lines(order.nights);
    this.events = lines(order.events);
    this.roomColumns = [
      { key: 'channelRoom', label: 'channel-order.channelRoom', width: '14rem', ellipsis: true },
      { key: 'roomTypeName', label: 'channel-order.roomType', ellipsis: true },
      { key: 'adults', label: 'channel-order.adults', width: '6rem', type: 'number', decimals: 0 },
      { key: 'children', label: 'channel-order.children', width: '6rem', type: 'number', decimals: 0 },
      ...(this.rooms.some((r) => r.babies > 0) ? [{ key: 'babies', label: 'channel-order.babies', width: '6rem', type: 'number' as const, decimals: 0 }] : []),
      { key: 'quantity', label: 'channel-order.quantity', width: '6rem', type: 'number', decimals: 0 },
      { key: 'amount', label: 'channel-order.amount', width: '10rem', align: 'end', format: money },
    ];
    this.nightColumns = [
      { key: 'date', label: 'channel-order.night', width: '10rem', cell: cellDate() },
      { key: 'channelRoom', label: 'channel-order.channelRoom', ellipsis: true },
      { key: 'price', label: 'channel-order.price', width: '10rem', align: 'end', format: money },
    ];
  }

  /** Đơn còn phải xử lý thì hiện câu lý do. */
  get pending(): boolean { return isPending(this.order); }
  /** Khoá chữ của loại đơn. */
  get typeKey(): string { return ORDER_TYPE_PILL[this.order.type as keyof typeof ORDER_TYPE_PILL]?.textKey ?? ''; }
  /** Chữ Nhận – Trả. */
  get stay(): string { return stayText(this.order.arrivalDate, this.order.departureDate); }
  /** Tình trạng báo đã nhận cho kênh. */
  get ack() { return ackViewOf(this.order.ackState).kind; }
}
