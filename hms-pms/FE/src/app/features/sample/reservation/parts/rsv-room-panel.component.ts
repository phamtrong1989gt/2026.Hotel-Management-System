// parts/rsv-room-panel.component.ts — BẢNG ĐIỀU KHIỂN phòng đang chọn (cột phải tab «Phòng & giá», rộng 340 px như màn thật). Cùng nội dung màn thật (V2-10, vòng 7, #DT-18: MỘT hàng nút ·
// «Lưu trú» 3 dòng ct-info · lịch sử đổi phòng · khách trong phòng: đại diện theo representativeGuestName, lý do thiếu giấy tờ, giờ khách ra, cảnh báo sức chứa, câu gợi ý);
// ĐỔI hình thức: đầu bảng có icon trạng thái trong vòng tròn nền nhạt; mỗi khách là một thẻ nhẹ; đổi phòng là liên kết ngắn cạnh tiêu đề «Lưu trú»; đang nạp khách ⇒ thẻ khung xương đúng số khách. Thứ tự / chọn nút chính = hàm thuần THẬT.
import { ChangeDetectionStrategy, Component, OnChanges, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GSkeletonComponent } from '@ui/states';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { formatDateTime } from '@core/utils/date.util';
import { RESERVATION_STATUS_PILL, signedMoneyText, statusIconName, statusToneClass } from '../../../main/reservation/reservation.list.util';
import { balanceTone, capacityFacts, fitPanelActions, floorLabel, roomActionPlan } from '../../../main/reservation/reservation.detail.util';
import type { ReservationGuestDTO, ReservationRoomGuestsDTO } from '../../../main/reservation/reservation.model';
import type { RoomActionPlan, RoomOp, RoomOpBlock } from '../../../main/reservation/reservation.detail.util';
import type { SampleRoom } from '../reservation.sample-data';

export interface RsvGuestAct { op: 'pick' | 'new' | 'time' | 'remove'; guestId?: number }

const OP_UI: Record<RoomOp, { icon: string; label: string; danger?: boolean }> = {
  assign: { icon: 'meeting_room', label: 'reservation.room.assign' },
  reassign: { icon: 'meeting_room', label: 'reservation.panel.reassign' },
  checkIn: { icon: 'login', label: 'reservation.panel.checkIn' },
  checkOut: { icon: 'logout', label: 'reservation.panel.checkOut' },
  move: { icon: 'swap_horiz', label: 'reservation.act.move' },
  editRoom: { icon: 'edit_calendar', label: 'reservation.panel.editRoom' },
  roomType: { icon: 'category', label: 'reservation.act.roomType' },
  cancel: { icon: 'cancel', label: 'reservation.panel.cancel', danger: true },
  noShow: { icon: 'person_off', label: 'reservation.panel.noShow', danger: true },
  undo: { icon: 'undo', label: 'reservation.act.undo' },
  folio: { icon: 'receipt_long', label: 'reservation.panel.openFolio' },
  guestNew: { icon: 'person_add', label: 'reservation.panel.guestNew' },
};

@Component({
  selector: 'app-rsv-room-panel',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-room-panel.component.html',
  styleUrl: './rsv-room-panel.component.scss',
  host: { class: 'g-card' },
})
export class RsvRoomPanelComponent implements OnChanges {
  private readonly translate = inject(TranslateService);

  readonly item = input<SampleRoom | null>(null);
  /** null = đang nạp khách của phòng đang chọn. */
  readonly guests = input<ReservationRoomGuestsDTO | null>(null);
  readonly canWrite = input(true);
  readonly history = output<void>();
  /** Bấm một thao tác phòng (nút chính, nút phụ, menu ⋮). */
  readonly act = output<RoomOp>();
  /** Bấm việc về khách (đợt 3). */
  readonly guestAct = output<RsvGuestAct>();

  plan: RoomActionPlan = { primary: null, secondary: [], menu: [], disabled: {} };
  stayInfo: CtInfoOption[] = [];
  /** «n đêm» / «n giờ» — đứng cạnh tiêu đề «Lưu trú». */
  spanText = '';

  ngOnChanges(): void {
    const it = this.item();
    if (!it) { this.plan = { primary: null, secondary: [], menu: [], disabled: {} }; this.stayInfo = []; return; }
    this.plan = fitPanelActions(roomActionPlan(it.room, (op) => this.can(op, it), (op) => (op === 'checkIn' ? this.checkInStop(it) : null)), (op) => this.label(op));
    this.stayInfo = this.buildStay(it);
  }

  /** Giờ nhận / trả ĐỦ ngày tháng NĂM (dev 2026-12-09: khách ở vắt qua năm mới). Giờ thực (đậm) nếu đã có, kèm giờ dự kiến ở dòng phụ. */
  private timeRow(labelKey: string, planned: string, actual: string | null | undefined): CtInfoOption {
    const full = (v: string): string => formatDateTime(v, 'dd/MM/yyyy HH:mm') || '—';
    return {
      label: this.translate.instant(labelKey), isTranslate: false, value: full(actual ?? planned),
      hint: this.translate.instant(actual ? 'reservation.panel.timeActual' : 'reservation.panel.timePlanned', { plan: full(planned) }),
      ...(actual ? { valueClass: 'g-text--strong' } : {}),
    };
  }

  private can(op: RoomOp, it: SampleRoom): boolean {
    const { status, roomId } = it.room;
    if (op === 'folio') return true;
    if (!this.canWrite()) return false;
    switch (op) {
      case 'assign': return status === 1 && !roomId;
      case 'reassign': return status === 1 && !!roomId;
      case 'checkIn': return status === 1 && !!roomId;
      case 'checkOut': case 'move': return status === 3;
      case 'editRoom': case 'roomType': case 'guestNew': return status === 1 || status === 3;
      case 'cancel': case 'noShow': return status === 1;
      case 'undo': return status !== 1;
      default: return false;
    }
  }

  private checkInStop(it: SampleRoom): RoomOpBlock | null {
    if (it.room.guestCount === 0) return { reason: this.translate.instant('reservation.panel.noGuestBooked'), fix: 'guestNew' };
    const list = this.guests();
    if (list?.guests.some((g) => g.documentState === 'Missing')) return { reason: list.hint || this.translate.instant('reservation.panel.block.missingDoc'), fix: null };
    return null;
  }

  /** Khung xương đúng số khách của phòng mới (số này có sẵn ở dòng lưới). */
  get placeholders(): number[] { return Array.from({ length: this.item()?.room.guestCount ?? 0 }, (_, i) => i); }
  get guestCount(): number { return this.guests()?.guests.length ?? this.item()?.room.guestCount ?? 0; }

  /** «n khách > sức chứa m (loại)» — như màn thật. */
  get capacityText(): string {
    const room = this.item()?.room;
    const list = this.guests();
    if (!room || !list?.capacityWarning) return '';
    const facts = capacityFacts(list.capacity, list.guests.filter((g) => !g.checkOutTime).length, room.adults, room.childrens);
    return facts ? this.translate.instant('reservation.panel.capacity', { n: facts.guests, cap: facts.capacity, type: room.roomTypeName ? ` (${room.roomTypeName})` : '' }) : list.capacityWarning;
  }

  isRepresentative(g: ReservationGuestDTO): boolean { const name = this.item()?.room.representativeGuestName; return !!name && name === g.fullName; }
  /** Còn đúng một khách chưa rời ở phòng đang ở ⇒ không gỡ được. */
  lastGuest(g: ReservationGuestDTO): boolean { return this.item()?.room.status === 3 && !g.checkOutTime && (this.guests()?.guests.filter((x) => !x.checkOutTime).length ?? 0) === 1; }

  icon(op: RoomOp): string { return OP_UI[op].icon; }
  danger(op: RoomOp): boolean { return !!OP_UI[op].danger; }
  label(op: RoomOp): string {
    if (op === 'undo') {
      const s = this.item()?.room.status;
      return this.translate.instant(`reservation.panel.undo.${s === 3 ? 'UndoCheckIn' : s === 4 ? 'UndoCheckOut' : 'UndoCancel'}`);
    }
    return this.translate.instant(OP_UI[op].label);
  }

  get statusText(): string { const p = RESERVATION_STATUS_PILL[this.item()?.room.status ?? -1]; return p ? this.translate.instant(p.textKey) : '—'; }
  get statusClass(): string { return statusToneClass(this.item()?.room.status); }
  get statusIcon(): string { return statusIconName(this.item()?.room.status) || 'help'; }
  get title(): string { const code = this.item()?.room.roomCode; return code ? this.translate.instant('reservation.label.room', { code }) : this.translate.instant('reservation.grid.unassigned'); }
  get sub(): string {
    const r = this.item()?.room;
    return r ? [r.roomTypeName, floorLabel(r.floorName, this.translate.instant('reservation.panel.floorPrefix'))].filter((x) => !!x).join(' · ') : '';
  }
  get guestWrite(): boolean { const s = this.item()?.room.status; return this.canWrite() && (s === 1 || s === 3); }
  initials(name: string | null | undefined): string {
    const parts = (name ?? '').trim().split(/\s+/).filter(Boolean);
    return parts.length ? `${parts[parts.length - 1][0]}${parts.length > 1 ? parts[0][0] : ''}`.toUpperCase() : '?';
  }

  private buildStay(it: SampleRoom): CtInfoOption[] {
    const r = it.room;
    const t = (k: string, p?: object): string => this.translate.instant(k, p);
    this.spanText = r.rentalType === 1
      ? t('reservation.band.hours', { n: Math.max(0, Math.round((Date.parse(r.checkOutTime) - Date.parse(r.checkInTime)) / 3_600_000)) })
      : t('reservation.band.nights', { n: r.nights });
    const people = [t('reservation.panel.adultsLong', { n: r.adults }), r.childrens ? t('reservation.panel.childrensLong', { n: r.childrens }) : '', t(r.isBreakfast ? 'reservation.panel.breakfast' : 'reservation.panel.noBreakfast')]
      .filter((x) => x).join(' · ');
    const tone = ({ success: 'g-text--success', error: 'g-text--error', warn: 'g-text--warn' } as Record<string, string>)[balanceTone(r.folioBalance) ?? ''] ?? '';
    return [
      this.timeRow('reservation.panel.in', r.checkInTime, r.actualCheckInTime),
      this.timeRow('reservation.panel.out', r.checkOutTime, r.actualCheckOutTime),
      { label: t('reservation.panel.people'), isTranslate: false, value: people },
      { label: t('reservation.panel.folioRow'), isTranslate: false, value: t('reservation.panel.folioOpen', { v: signedMoneyText(r.folioBalance) }), valueClass: tone, click: () => undefined },
    ];
  }
}
