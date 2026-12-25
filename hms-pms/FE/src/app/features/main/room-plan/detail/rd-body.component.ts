// detail/rd-body.component.ts — THÂN hộp «Chi tiết phòng» (F-05-02 M2; R-05-02-24, 25, 28, 32): khung CAO CỐ ĐỊNH cho mọi trạng thái (đang tải / lỗi / có dữ liệu / nạp lại) để hộp không nhảy cỡ.
// Hai cột như hộp Tạo đơn: TRÁI = việc của lễ tân (ngoài tập · khoá phòng · phòng-đơn), PHẢI = thông tin phòng (Vị trí · Buồng phòng). Mỗi cột tự cuộn.
// CHỈ XEM khoá phòng — thân hộp không có nút Khoá / Mở khoá; nút «Khoá phòng…» / «Mở khoá…» nằm ở ĐẦU hộp (room-plan-room-detail, R-05-02-28 đổi 2026-12-24). Chỉ Input / Output, không gọi API.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { ROOM_PLAN_BLOCK_KEYS, ROOM_PLAN_HOUSEKEEPING_KEYS, ROOM_PLAN_OUT_OF_SET_KEYS } from '../room-plan.model';
import type { RoomPlanDetailReservationDTO, RoomPlanRoomDetailDTO } from '../room-plan.model';
import { displayDate, displayDateTime, displayTone } from '../room-plan.util';
import { HK_DISPLAY_BASE } from '../parts/room-plan-hk.util';
import { RdReservationCardComponent } from './rd-reservation-card.component';

@Component({
  selector: 'app-rd-body',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, RdReservationCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './rd-body.component.html',
  styleUrl: './rd-body.component.scss',
})
export class RdBodyComponent {
  readonly room = input<RoomPlanRoomDetailDTO | null>(null);
  readonly state = input<'loading' | 'ready' | 'error'>('loading');
  /** Nạp lại khi đã có dữ liệu: giữ nội dung cũ, mờ nhẹ + vạch tiến trình (không khung xương, không đổi cỡ). */
  readonly reloading = input(false);
  /** Câu lỗi nguyên văn của máy chủ ('' = câu gợi ý chung). */
  readonly errorMessage = input('');
  readonly canOpenOrder = input(false);
  readonly retry = output<void>();
  readonly openOrder = output<RoomPlanDetailReservationDTO>();
  /** Mã đặt phòng cần chép (lớp hộp chép và báo). */
  readonly copyReference = output<string>();

  private readonly translate = inject(TranslateService);

  /** Hàm làm gì: khoá câu «ngoài tập cho thuê» ('' = phòng trong tập). */
  readonly outOfSetKey = computed(() => {
    const reason = this.room()?.outOfSetReason;
    return reason === null || reason === undefined ? '' : `room-plan.outOfSet.${ROOM_PLAN_OUT_OF_SET_KEYS[reason] ?? 'inactive'}`;
  });

  /** Hàm làm gì: khoá phòng hiệu lực thành các ô theo thứ tự SRS (loại · lý do · bắt đầu · dự kiến kết thúc chỉ loại hỏng tạm thời) + cờ quá hạn; null = không có khoá. */
  readonly block = computed<{ info: CtInfoOption[]; overdue: boolean } | null>(() => {
    const b = this.room()?.block;
    if (!b) return null;
    const info: CtInfoOption[] = [
      { label: 'room-plan.detail.blockType', value: this.translate.instant(`room-plan.blockType.${ROOM_PLAN_BLOCK_KEYS[b.type] ?? 'outOfOrder'}`) },
      { label: 'room-plan.detail.blockReason', value: b.reason },
      { label: 'room-plan.detail.blockStart', value: displayDate(b.startDate?.slice(0, 10)) },
    ];
    if (b.type === 0) info.push({ label: 'room-plan.detail.blockPlannedEnd', value: displayDate(b.plannedEndDate?.slice(0, 10)) });
    return { info, overdue: b.isOverdue };
  });

  /** Hàm làm gì: ba dòng vị trí của phòng. */
  readonly location = computed<CtInfoOption[]>(() => {
    const r = this.room();
    return [
      { label: 'room-plan.zoneName', value: r?.zoneName ?? '' },
      { label: 'room-plan.floorName', value: r?.floorName ?? '' },
      { label: 'room-plan.roomTypeName', value: r?.roomTypeName ?? '' },
    ];
  });

  /** Hàm làm gì: pill buồng phòng (cùng icon với chín trạng thái hiển thị), mốc cập nhật, ghi chú và nhãn ghi chú nâng cao. */
  readonly housekeeping = computed(() => {
    const r = this.room();
    const status = r?.housekeepingStatus ?? 0;
    return {
      ...displayTone(HK_DISPLAY_BASE + status),
      // Cùng MỘT tên với ô lưới / chú giải (`room-plan.tile.*`: Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền) — không hai tên cho một trạng thái (dev 2026-12-24 chốt review UX S3).
      key: ROOM_PLAN_HOUSEKEEPING_KEYS[status] ? `room-plan.tile.${ROOM_PLAN_HOUSEKEEPING_KEYS[status]}` : 'room-plan.housekeeping.unknown',
      updated: displayDateTime(r?.housekeepingUpdatedAt),
      note: r?.housekeepingNote ?? '',
      tags: r?.advancedNoteNames ?? [],
    };
  });
}
