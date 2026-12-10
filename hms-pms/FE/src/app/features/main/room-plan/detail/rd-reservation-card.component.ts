// detail/rd-reservation-card.component.ts — THẺ MỘT PHÒNG-ĐƠN của hộp «Chi tiết phòng» (R-05-02-25c, 26, 27): đầu thẻ = mã đặt phòng + trạng thái + hình thức thuê + «Cần xếp lại» + «Mở đơn»;
// thân = Nhận / Trả phòng, Người đặt, Đối tác (ct-info inline 2 cột, không viền) và họ tên khách đang ở (KHÔNG số giấy tờ — R-05-02-12). Chỉ Input / Output.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { ROOM_PLAN_RR_STATUS, ROOM_PLAN_RR_STATUS_KEYS } from '../room-plan.model';
import type { RoomPlanDetailReservationDTO } from '../room-plan.model';
import { displayDateTime } from '../room-plan.util';

/** Tông + icon của trạng thái phòng-đơn (đang ở cùng sắc với ô «Đang ở», đã đặt cùng sắc ô «Đã đặt»). */
const STATUS_LOOK: Record<number, { tone: string; icon: string }> = {
  [ROOM_PLAN_RR_STATUS.Checkin]: { tone: 'success', icon: 'hotel' },
  [ROOM_PLAN_RR_STATUS.Booked]: { tone: 'info', icon: 'event_available' },
};

@Component({
  selector: 'app-rd-reservation-card',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './rd-reservation-card.component.html',
  styleUrl: './rd-reservation-card.component.scss',
})
export class RdReservationCardComponent {
  readonly item = input.required<RoomPlanDetailReservationDTO>();
  /** Có quyền mở hộp đơn (không ⇒ không vẽ nút). */
  readonly canOpen = input(false);
  readonly openOrder = output<void>();
  /** Bấm nút chép: phát mã đặt phòng; lớp hộp chép bằng `copyWithToast` của lõi (báo được / bị chặn, trình đọc màn hình nghe được). */
  readonly copyReference = output<string>();

  /** Hàm làm gì: tông, icon và khoá chữ của trạng thái phòng-đơn (giá trị lạ ⇒ xám). */
  readonly status = computed(() => {
    const status = this.item().status;
    return { ...(STATUS_LOOK[status] ?? { tone: 'muted', icon: 'help' }), key: `room-plan.rrStatus.${ROOM_PLAN_RR_STATUS_KEYS[status] ?? 'booked'}` };
  });

  /** Hàm làm gì: bốn ô thông tin của đơn theo thứ tự đọc Nhận → Trả → Người đặt → Đối tác (giá trị rỗng ⇒ «—» của ct-info). */
  readonly info = computed<CtInfoOption[]>(() => {
    const r = this.item();
    return [
      { label: 'room-plan.bar.checkInTime', value: displayDateTime(r.checkInTime) },
      { label: 'room-plan.bar.checkOutTime', value: displayDateTime(r.checkOutTime) },
      { label: 'room-plan.bar.ordererFullName', value: r.ordererFullName ?? '' },
      { label: 'room-plan.bar.partnerName', value: r.partnerName ?? '' },
    ];
  });

  /** Hàm làm gì: họ tên khách kèm hai chữ viết tắt cho vòng tròn đầu tên (chữ đầu của họ và của tên). */
  readonly guests = computed(() => this.item().guestNames.map((name) => {
    const words = name.trim().split(/\s+/).filter(Boolean);
    const initials = ((words[0]?.[0] ?? '') + (words.length > 1 ? words[words.length - 1][0] : '')).toUpperCase();
    return { name, initials };
  }));
}
