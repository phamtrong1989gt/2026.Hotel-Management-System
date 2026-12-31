// assign/reservation-assign-form.component.ts — M7 «Hộp xếp phòng» (F-06-03, dialog-md): chọn MỘT phòng trống đúng loại + khoảng ngày rồi gán (K04). dev chốt 2026-12-03 (decisions #92, review A1): ngữ cảnh phòng-đơn (đợt 2 UI 2026-12-09: dải ở đầu hộp),
// «còn n phòng» + Tồn VW-02, đổi phòng đã xếp ⇒ mặc định phòng hiện tại + khoá Gán khi trùng, ô FormControl có dấu * (không ngModel trần), tiêu đề không lộ mã nội bộ phòng-đơn. Gửi ĐỦ ExpectedStatus / ExpectedRoomId; RequestId theo ý định
// (giữ khi bấm lại, mới chỉ sau OK / ERR-STATE — lessons #22). ERR-ROOM ⇒ nạp lại danh sách phòng trống, KHÔNG lưu mã. Giữ lựa chọn khi lỗi; dừng sau mỗi await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { ContextChange } from '@core/services/role-context.service';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDTO, ReservationEmptyRoomsDTO, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';
import { buildAssignPayload, dupAccepted, fingerprintOf, mustStop, outcomeKind } from '../reservation.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';
import { dialogContextReaction } from '../reservation.ui.util';
import { assignDefault, assignPickBlocked, roomOptionName } from '../reservation.dialog.util';
import { BandCell, roomBandCell, stayBandCell } from '../reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';

export interface ReservationAssignData {
  room: ReservationRoomDTO;
  /** Mã đặt phòng + người đặt của đơn (khối ngữ cảnh, tiêu đề — G1). */
  bookingReference?: string | null;
  ordererFullName?: string | null;
  /** Ngày hệ thống của khách sạn (badge «Ngày HT» — DTO phòng trống không trả); thiếu ⇒ không hiện badge. */
  systemDate?: string | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
  /** Kết quả lượt nạp đầu đã gọi trước khi mở hộp (`openWhenReady`) — dùng MỘT lần qua `takeReady`. */
  ready?: Observable<any> | null;
}

@Component({
  selector: 'app-reservation-assign-form',
  templateUrl: './reservation-assign-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationAssignFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (features/shared/stable-load.util.ts). Gán `loading = …` bật / tắt `loadGate`. */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  busy = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  options: { id: number; name: string }[] = [];
  emptyMessage: string | null = null;
  /** Dải ngữ cảnh ở đầu hộp: Phòng (mã đơn · khách) · Lưu trú. */
  band: BandCell[] = [];
  /** Phòng đang gán lúc mở (đổi phòng đã xếp) — mặc định của ô + khoá Gán khi chọn lại đúng phòng này. */
  currentRoomId: number | null = null;
  /** Tồn VW-02 của loại (G2; có thể âm) — trống khi máy chủ chưa trả. */
  available: number | null = null;
  private typeName: string | null = null;
  /** Đã điền mặc định của ô ở lượt nạp đầu (Làm mới giữ lựa chọn của người dùng). */
  private seeded = false;
  /** Lỗi mạng khi nạp phòng trống ⇒ g-error-state + Thử lại (KHÔNG hiện như «không còn phòng trống»). */
  failed = false;
  /** Khách sạn đã đổi sau khi mở hộp ⇒ giữ hộp, khoá Xếp phòng (chốt 1 A-146). */
  hotelChanged = false;
  private readonly intent: RequestIntent;
  private destroyed = false;
  /** Đơn vị của vai trò LÚC MỞ hộp (A-83). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Dựng form / bộ giữ mã lệnh theo người dùng + khách sạn + việc và gắn dịch vụ đơn đặt phòng cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationAssignFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationAssignData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.form = this.fb.group({ roomId: [null as number | null, Validators.required] });   // lỗi dưới ô (FORM-REQ) — không ngModel trần (A1-7)
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `assign:${data.room.id}`);
  }

  /** Lượt nạp đầu của hộp — hộp đơn gọi TRƯỚC khi mở (`openWhenReady`: API về nhanh ⇒ hộp mở ra đã đủ nội dung, không khung xương / đổi chiều cao); hộp tự gọi khi Thử lại / Làm mới. */
  static source(service: ReservationService, data: ReservationAssignData) {
    return service.emptyRooms(data.room.id);
  }

  /** Khởi tạo màn: nạp dữ liệu đầu tiên của hộp / danh sách. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['roomId'];
    if (options) options.label = 'reservation.assign.form.roomId';
    this.buildBand();
    this.loadRooms();
  }

  /** Dựng dải ngữ cảnh từ phòng-đơn hộp đơn đã truyền (không gọi API). */
  private buildBand(): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const room = { ...this.data.room, roomTypeName: this.data.room.roomTypeName ?? this.typeName };
    this.band = [
      roomBandCell(room, [this.data.bookingReference, this.data.room.representativeGuestName ?? this.data.ordererFullName], t, 1.1),
      stayBandCell(room, BAND_FORMAT, t),
    ];
  }

  /** Chữ badge «Ngày HT» của đầu hộp (cùng kiểu hộp chi tiết đơn). */
  get systemDay(): string | null { return systemDayText(this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /** Số phòng còn ở đầu thẻ tô cảnh báo: hết phòng trống hoặc loại đã bán vượt (Tồn âm). */
  get stockLow(): boolean { return this.options.length === 0 || (this.available ?? 0) < 0; }

  /** Phòng đang chọn ở ô. */
  get roomId(): number | null { return (this.form.get('roomId')?.value as number | null) ?? null; }

  /** Nút Gán khoá: chưa chọn hoặc chọn lại đúng phòng đang gán (F-06-03 M1). */
  get pickBlocked(): boolean { return assignPickBlocked(this.roomId, this.currentRoomId); }

  /** Mã phòng đang chọn (chữ nút chính «Gán phòng ‹mã›»). */
  private get pickedCode(): string | null { return this.roomId ? (this.codes.get(this.roomId) ?? null) : null; }
  private codes = new Map<number, string>();

  /** Chữ nút chính = động từ + đối tượng (C4). */
  get confirmText(): string {
    const code = this.pickedCode;
    return code ? this.translate.instant('reservation.assign.confirmRoom', { room: code }) : this.translate.instant('reservation.assign.confirm');
  }

  /** «còn n phòng» ở đầu nhóm; loại đang đặt vượt ⇒ thêm «Vượt n phòng trống»; rỗng ⇒ câu máy chủ. Không ghi số tồn của loại: đứng cạnh số phòng chọn được thì thành hai số cãi nhau (dev 2026-12-31). */
  get countText(): string {
    if (this.options.length === 0) return this.emptyMessage || this.translate.instant('reservation.assign.noRooms');
    const free = this.translate.instant('reservation.assign.free', { n: this.options.length });
    return this.available !== null && this.available < 0 ? `${free} · ${this.translate.instant('reservation.assign.over', { n: -this.available })}` : free;
  }

  /** Đánh dấu màn đã huỷ và huỷ các lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadGate.dispose();
  }

  /** Ngữ cảnh đổi khi hộp mở (chốt 1 A-146): CHỈ tài khoản đổi + khách sạn khác lúc mở ⇒ GIỮ hộp, khoá Xếp phòng, báo; danh mục / làm mới cùng khách sạn ⇒ bỏ qua. */
  protected override onContextChanged(change: ContextChange): void {
    if (dialogContextReaction(change, this.openedDepartment, this.roleContext.currentDepartment) !== 'lock') return;
    this.hotelChanged = true;
    this.topNote = { tone: 'error', text: this.translate.instant('reservation.hotelChanged') };
    this.cdr.markForCheck();
  }

  /** Tiêu đề hộp theo việc (xếp lần đầu / đổi phòng đã xếp); mã đơn và phòng nằm ở dải ngữ cảnh. */
  get titleText(): string {
    return this.translate.instant(this.data.room.roomId ? 'reservation.assign.titleReassignShort' : 'reservation.assign.titleShort');
  }

  /** Nạp lại phòng trống (phòng trống đổi liên tục — nút Làm mới). */
  loadRooms(): void {
    if (this.hotelChanged) return;
    this.loading = true;
    this.failed = false;
    const turn = this.roleContext.currentDepartment;
    takeReady(this.data, () => ReservationAssignFormComponent.source(this.service, this.data)).subscribe({
      next: (res) => {
        if (this.hotelChanged || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ReservationEmptyRoomsDTO>(res) : null;
        const rooms = dto?.rooms ?? [];
        const hk = (status: number) => this.translate.instant(`reservation.housekeeping.${status}`);
        this.options = rooms.map((r) => ({ id: r.roomId, name: roomOptionName(r, hk, this.translate.instant('reservation.assign.connected')) }));
        this.codes = new Map(rooms.map((r) => [r.roomId, r.code] as [number, string]));
        const first = !this.seeded;
        this.seeded = true;
        this.currentRoomId = dto?.currentRoomId ?? this.data.room.roomId ?? null;
        this.available = dto?.available ?? null;
        if (dto?.roomTypeName && !this.data.room.roomTypeName) { this.typeName = dto.roomTypeName; this.buildBand(); }
        const control = this.form.get('roomId')!;
        if (first) control.setValue(assignDefault(rooms, this.currentRoomId), { emitEvent: false });
        else if (this.roomId !== null && !this.options.some((o) => o.id === this.roomId)) control.setValue(null, { emitEvent: false });
        if (this.options.length === 0) control.disable({ emitEvent: false }); else control.enable({ emitEvent: false });
        this.emptyMessage = dto ? (dto.message ?? null) : (outcome.message ?? null);
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.failed = true; this.cdr.markForCheck(); },
    });
  }

  /** Gán phòng: một ý định = một RequestId (giữ khi bấm lại); lỗi ⇒ giữ hộp và lựa chọn. */
  async save(): Promise<void> {
    if (this.roomId === null) { this.form.markAllAsTouched(); this.cdr.markForCheck(); return; }   // lỗi đỏ trên ô (C4)
    if (this.hotelChanged || this.pickBlocked || this.busy || !this.hasRole(this.data.roleKey.AssignRoom)) return;
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildAssignPayload(this.data.room, this.roomId, '');
      const picked = this.pickedCode;
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.assignRoom({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<ReservationRoomSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, saved?.roomId === this.roomId))) {
        this.data.onChanged?.();
        this.gSnack.success({ title: this.translate.instant('reservation.assign.done', { room: picked ?? '' }) });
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
      // mất phản hồi: giữ lựa chọn + mã chờ (bấm lại dùng đúng mã) — báo rõ, không im lặng
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
