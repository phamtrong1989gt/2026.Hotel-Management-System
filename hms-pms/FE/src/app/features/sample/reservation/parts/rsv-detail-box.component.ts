// parts/rsv-detail-box.component.ts — HỘP «Đơn <mã>» (M2, dialog-fullscreen KHÔNG footer) — KHUNG THẬT giữ nguyên: g-dialog-header (huy hiệu · nút · dải đầu) → 4 tab folder → tab «Phòng & giá» = lưới | bảng phòng.
// Đây là vỏ ghép (đọc MAT_DIALOG_DATA); các khối con là hiển thị thuần (rsv-band · rsv-rooms-grid · rsv-room-panel · rsv-detail-tabs).
// Đổi phòng (dev 2026-12-08 «chưa mượt»): đầu bảng phải đổi NGAY theo dòng vừa bấm; phần khách hiện khung xương đúng số khách của phòng mới (không giữ khách phòng cũ), ~600 ms giả lập mới điền.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnDestroy, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GTabsComponent } from '@ui/tabs/g-tabs.component';
import type { GTabDef } from '@ui/tabs/g-tabs.component';
import { GTabDirective } from '@ui/tabs/g-tab.directive';
import { systemDayText } from '../../../main/reservation/reservation.detail.util';
import { HISTORY, PAYMENTS, SYSTEM_DATE, guestsDtoOf } from '../reservation.sample-data';
import type { ReservationRoomGuestsDTO } from '../../../main/reservation/reservation.model';
import type { SampleDetail, SampleRoom } from '../reservation.sample-data';
import type { OpView, SampleNav } from '../reservation-sample.nav';
import type { RsvOpData } from './rsv-op.base';
import { BATCH_OP } from '../../../main/reservation/reservation.batch.model';
import type { BatchOp } from '../../../main/reservation/reservation.batch.model';
import type { RoomOp } from '../../../main/reservation/reservation.detail.util';
import { RsvBandComponent } from './rsv-band.component';
import { RsvDetailTabsComponent } from './rsv-detail-tabs.component';
import { RsvRoomPanelComponent } from './rsv-room-panel.component';
import type { RsvGuestAct } from './rsv-room-panel.component';
import { RsvRoomsGridComponent } from './rsv-rooms-grid.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

export interface RsvDetailBoxData { nav: SampleNav; detail: SampleDetail; openOp?: (view: OpView, state: string, extra?: Partial<RsvOpData>) => void; historyKind?: string }

@Component({
  selector: 'app-rsv-detail-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, GTabsComponent, GTabDirective, RsvBandComponent, RsvDetailTabsComponent, RsvRoomPanelComponent, RsvRoomsGridComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-detail-box.component.html',
  styleUrl: './rsv-detail-box.component.scss',
})
export class RsvDetailBoxComponent implements OnDestroy {
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly ref = inject<MatDialogRef<RsvDetailBoxComponent>>(MatDialogRef);
  readonly data = inject<RsvDetailBoxData>(MAT_DIALOG_DATA);

  detail: SampleDetail = this.data.detail;
  tabIndex = this.data.detail.tab;
  moneyFailed = this.data.detail.moneyFailed ?? false;
  selected: SampleRoom | null = this.data.detail.rooms.find((r) => r.room.id === this.data.detail.selectId) ?? this.data.detail.rooms[0] ?? null;
  /** null = đang nạp khách của phòng vừa chọn. */
  guests: ReservationRoomGuestsDTO | null = this.selected && !this.data.detail.holdLoading ? guestsDtoOf(this.selected, this.data.detail.canWrite) : null;
  private timer: ReturnType<typeof setTimeout> | null = null;
  readonly payments = PAYMENTS;
  readonly history = HISTORY;
  readonly systemDate = SYSTEM_DATE;
  readonly closeFn = (): void => this.ref.close();

  readonly tabs: GTabDef[] = [
    { id: 'rooms', label: this.translate.instant('reservation.tab.roomsCount', { n: this.data.detail.counts.total }), icon: 'bed' },
    { id: 'payments', label: this.translate.instant('reservation.tab.payments'), icon: 'payments' },
    { id: 'info', label: this.translate.instant('reservation.tab.info'), icon: 'description' },
    { id: 'history', label: this.translate.instant('reservation.tab.history'), icon: 'history' },
  ];

  get title(): string { return this.translate.instant('reservation.detail.title', { ref: this.detail.head.bookingReference }); }
  get systemDay(): string | null { return systemDayText(SYSTEM_DATE, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }
  get vipTip(): string { return this.detail.vip.join(' · '); }

  pick(id: number): void {
    const room = this.detail.rooms.find((r) => r.room.id === id);
    if (!room || room === this.selected) return;
    this.stopTimer();
    this.selected = room;
    // Phòng không có khách: không có gì để chờ ⇒ hiện ngay câu gợi ý (giữ chỗ).
    if (room.room.guestCount === 0) { this.guests = guestsDtoOf(room, this.detail.canWrite); }
    else {
      this.guests = null;
      this.timer = setTimeout(() => { this.guests = guestsDtoOf(room, this.detail.canWrite); this.cdr.markForCheck(); }, 600);
    }
    this.cdr.detectChanges();
  }

  openHistory(): void { this.tabIndex = 3; this.cdr.markForCheck(); }
  open(view: OpView, state = 'default', extra: Partial<RsvOpData> = {}): void { this.data.openOp?.(view, state, extra); }

  /** Nút / menu của bảng phòng ⇒ hộp đợt 2 / 3 tương ứng («Mở Folio phòng» là module khác nên không mở gì). */
  roomOp(op: RoomOp): void {
    const room = this.selected;
    const status = room?.room.status;
    const map: Partial<Record<RoomOp, [OpView, string]>> = {
      assign: ['assign', 'default'], reassign: ['assign', 'doi'], checkIn: ['check-in', 'default'], checkOut: ['check-out', 'roi-som'], move: ['move', 'default'], cancel: ['cancel', 'default'], noShow: ['cancel', 'khong-den'],
      undo: ['undo', status === 3 ? 'default' : status === 4 ? 'check-out' : status === 0 ? 'khong-den' : 'huy'],
      editRoom: ['edit-room', 'default'], roomType: ['change-room-type', 'default'], guestNew: ['guest-new', 'default'],
    };
    const hit = map[op];
    if (hit) this.open(hit[0], hit[1], { room });
  }

  /** Khách của phòng đang chọn: «Khách cũ» · «Khách mới» · menu ⋮ Sửa giờ / Xóa khỏi phòng. */
  guestOp(e: RsvGuestAct): void { this.open(`guest-${e.op}`, 'default', { room: this.selected, guestId: e.guestId }); }

  /** Chân lưới «Thao tác lô»: mở hộp lô với đúng các phòng hợp lệ trong số đã tick. */
  bulk(e: { op: BatchOp; ids: number[] }): void { this.open('batch', 'default', { op: e.op, picked: this.detail.rooms.filter((r) => e.ids.includes(r.room.id)) }); }

  /** Tab Lịch sử «Xem kết quả lô». */
  batchResult(e: { op: number; errors: number }): void {
    if (e.op === BATCH_OP.AutoAssign) this.open('auto-assign', 'ket-qua');
    else this.open('batch', e.errors > 0 ? 'ket-qua-loi' : 'ket-qua', { op: e.op as BatchOp });
  }
  private stopTimer(): void { if (this.timer !== null) { clearTimeout(this.timer); this.timer = null; } }
  ngOnDestroy(): void { this.stopTimer(); }

  retry(): void {
    this.detail = { ...this.detail, phase: 'ready' };
    this.cdr.markForCheck();
  }
}
