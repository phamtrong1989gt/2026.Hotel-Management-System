// assign/reservation-assign-form.component.ts — M7 «Hộp xếp phòng» (F-06-03, dialog-md): chọn MỘT phòng trống đúng loại + khoảng ngày rồi gán (K04). Gửi ĐỦ ExpectedStatus / ExpectedRoomId; RequestId theo ý định
// (giữ khi bấm lại, mới chỉ sau OK / ERR-STATE — lessons #22). ERR-ROOM ⇒ nạp lại danh sách phòng trống, KHÔNG lưu mã. Giữ lựa chọn khi lỗi; dừng sau mỗi await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDTO, ReservationEmptyRoomsDTO, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { buildAssignPayload, dupAccepted, fingerprintOf, mustStop, outcomeKind } from '../reservation.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';

export interface ReservationAssignData {
  room: ReservationRoomDTO;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

@Component({
  selector: 'app-reservation-assign-form',
  templateUrl: './reservation-assign-form.component.html',
  imports: [SharedModule, GEmptyStateComponent, GSkeletonComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationAssignFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  loading = true;
  busy = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  options: { id: number; name: string }[] = [];
  roomId: number | null = null;
  emptyMessage: string | null = null;
  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng form / bộ giữ mã lệnh theo người dùng + khách sạn + việc và gắn dịch vụ đơn đặt phòng cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationAssignFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationAssignData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.form = this.fb.group({});
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `assign:${data.room.id}`);
  }

  /** Khởi tạo màn: nạp dữ liệu đầu tiên của hộp / danh sách. */
  ngOnInit(): void {
    this.loadRooms();
  }

  /** Đánh dấu màn đã huỷ và huỷ các lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Đổi khách sạn / tài khoản giữa chừng: dữ liệu cũ không còn đúng nên đóng hộp. */
  protected override onContextChanged(): void {
    this.close();
  }

  /** Tiêu đề hộp dựng từ khoá dịch kèm mã bản ghi đang mở. */
  get titleText(): string { return this.translate.instant('reservation.assign.title', { id: this.data.room.id }); }

  /** Nạp lại phòng trống (phòng trống đổi liên tục — nút Làm mới). */
  loadRooms(): void {
    this.loading = true;
    const turn = this.roleContext.currentDepartment;
    this.service.emptyRooms(this.data.room.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ReservationEmptyRoomsDTO>(res) : null;
        this.options = (dto?.rooms ?? []).map((r) => ({
          id: r.roomId,
          name: [r.isConnected ? this.translate.instant('reservation.assign.connected') : '', r.code, r.floorName, r.zoneName].filter(Boolean).join(' · '),
        }));
        if (this.roomId !== null && !this.options.some((o) => o.id === this.roomId)) this.roomId = null;
        this.emptyMessage = dto ? (dto.message ?? null) : (outcome.message ?? null);
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.cdr.markForCheck(); },
    });
  }

  /** Gán phòng: một ý định = một RequestId (giữ khi bấm lại); lỗi ⇒ giữ hộp và lựa chọn. */
  async save(): Promise<void> {
    if (this.roomId === null || this.busy || !this.hasRole(this.data.roleKey.AssignRoom)) return;
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildAssignPayload(this.data.room, this.roomId, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.assignRoom({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<ReservationRoomSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, saved?.roomId === this.roomId))) {
        this.data.onChanged?.();
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm (mã do chính hộp này gửi, cùng nội dung, bản ghi trả khớp) — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data.onChanged?.();
        return;
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'room' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('reservation.assign.failed') };
      if (kind === 'state') this.data.onChanged?.();
      if (kind === 'room') this.loadRooms();
    } catch {
      // mất phản hồi: giữ lựa chọn + mã chờ (bấm lại dùng đúng mã)
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
