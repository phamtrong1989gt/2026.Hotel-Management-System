// detail/room-plan-room-detail.component.ts — M3 «Chi tiết phòng» (screens.yaml RoomPlanRoomDetail: detail-dialog, dialog-xl, chân hộp CHỈ Đóng — F-05-02 M2; R-05-02-24…28, 32, 43).
// Bố cục theo bản mẫu dev duyệt 2026-12-09 (ui-design.md mục 11): đầu hộp = tiêu đề · pill trạng thái + «Đến hôm nay» (`app-rd-head-chips`) · nút «Đổi trạng thái buồng phòng» · nút «Khoá phòng…» / «Mở khoá…» (mở hộp danh sách khoá của RoomBlock — dev 2026-12-24 chốt D6b, R-05-02-28 đổi);
// thân = `app-rd-body` (hai cột thẻ, cao CỐ ĐỊNH mọi trạng thái). Tệp này chỉ giữ việc NỐI DỮ LIỆU: GetRoomDetail/{id} khi mở; đọc lại sau khi hộp con đóng GIỮ nội dung cũ;
// lỗi ⇒ bỏ số liệu cũ (R-05-02-39), `g-error-state` + Thử lại (NOT_FOUND / 403 hiện nguyên văn); máy chủ từ chối ⇒ lưới nạp lại một lần. KHÔNG số giấy tờ (R-05-02-12). Khoá / Mở khoá KHÔNG làm tại hộp này: chỉ MỞ hộp khoá có sẵn của RoomBlock (R-05-02-28).
// Đổi KHÁCH SẠN khi hộp mở ⇒ đóng (phòng của khách sạn cũ, hộp chỉ xem); đồng bộ danh mục / làm mới tài khoản CÙNG khách sạn ⇒ giữ nguyên (A-145, lessons #14).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { HousekeepingService } from '../../housekeeping/housekeeping.service';
import type { HkRowResult } from '../parts/room-plan-hk.util';
import type { RoomPlanHkPorts } from '../room-plan.hk-open';
import type { RoomPlanDetailReservationDTO, RoomPlanRoomDetailDTO } from '../room-plan.model';
import { RoomPlanService } from '../room-plan.service';
import { RoomPlanLinkHost, canOpenHousekeeping, canOpenReservation, canOpenRoomBlock, openHousekeeping, openReservation, openRoomBlockList } from '../room-plan.links';
import { canCreateComplaint, openComplaintCreate } from '../../../shared/pms-links';
import { RESERVATION_STATUS } from '../../reservation/reservation.model';
import { RdBodyComponent } from './rd-body.component';
import { RdHeadChipsComponent } from './rd-head-chips.component';

export interface RoomPlanRoomDetailData {
  id: number;
  code: string;
  modulePrefix: string;
  moduleName: string;
  roleKey: any;
  onChanged?: () => void;
  /** Dòng buồng phòng vừa ghi từ hộp con — lưới đổi ngay và nhớ giá trị mong đợi của ô đã tích. */
  onWritten?: (row: HkRowResult) => void;
}

@Component({
  selector: 'app-room-plan-room-detail',
  templateUrl: './room-plan-room-detail.component.html',
  imports: [SharedModule, RdBodyComponent, RdHeadChipsComponent],
  providers: [RoomPlanService, HousekeepingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomPlanRoomDetailComponent extends BaseDialogModuleComponent<RoomPlanRoomDetailDTO, never, RoomPlanService> implements OnInit, OnDestroy {
  override moduleName = 'RoomPlan';
  override modulePrefix = 'room-plan';

  state: 'loading' | 'ready' | 'error' = 'loading';
  /** Đang đọc lại khi đã có nội dung: thân hộp giữ nội dung cũ (mờ nhẹ + vạch tiến trình). */
  reloading = false;
  errorMessage = '';
  room: RoomPlanRoomDetailDTO | null = null;
  readonly links: RoomPlanLinkHost;
  /** Khách sạn lúc mở hộp — phòng đang xem thuộc khách sạn này. */
  private readonly openedDepartment: number;
  private destroyed = false;
  /** Đã báo màn cha nạp lại lưới vì máy chủ từ chối đọc phòng này (bấm Thử lại không báo lặp). */
  private refusalReported = false;
  private sub?: Subscription;
  /** Lưu buồng phòng (API có sẵn của module Housekeeping — chỉ gọi). */
  private readonly housekeeping: HousekeepingService;

  /** Dựng hộp: gắn dịch vụ Sơ đồ phòng (form rỗng — hộp chỉ xem). */
  constructor(
    dialogRef: MatDialogRef<RoomPlanRoomDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: RoomPlanRoomDetailData,
    injector: Injector,
  ) {
    super(injector, RoomPlanService, dialogRef);
    this.form = this.fb.group({});
    this.openedDepartment = this.roleContext.currentDepartment;
    this.housekeeping = injector.get(HousekeepingService);
    this.links = { dialog: this.dialog, roleContext: this.roleContext, hasRole: (k) => this.hasRole(k) };
  }

  /** Mở hộp ⇒ nạp chi tiết phòng mới nhất. */
  ngOnInit(): void {
    this.reload();
  }

  /** Đóng hộp ⇒ bỏ lượt đang bay. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.sub?.unsubscribe();
  }

  /** Chỉ phản ứng khi khách sạn THẬT SỰ đổi (A-145): danh mục đổi / làm mới tài khoản cùng khách sạn không đóng hộp. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Phòng [Mã] · [Loại phòng]»; chưa có dữ liệu (đang tải / lỗi) ⇒ «Phòng [Mã]», không để dấu «·» treo. */
  get titleText(): string {
    const code = this.room?.code ?? this.data.code;
    const type = this.room?.roomTypeName;
    return type ? this.translate.instant('room-plan.detail.title', { code, type }) : this.translate.instant('room-plan.hk.dialog.roomTitle', { code });
  }

  /** Phòng ngoài tập cho thuê hoặc đã ngừng sử dụng: không cập nhật được buồng phòng (R-05-02-32, R-05-03-6). */
  get outOfSet(): boolean { return (this.room?.outOfSetReason ?? null) !== null; }

  /**
   * Nút đầu hộp «Đổi trạng thái buồng phòng» (⇒ hộp «Cập nhật buồng phòng» của Sơ đồ phòng): thiếu Housekeeping/Index ⇒ ẩn (fail-closed); đang tải / lỗi ⇒ khoá nhưng GIỮ CHỖ;
   * ngoài tập cho thuê ⇒ khoá kèm lý do. Phòng Hỏng vẫn bấm được — lối duy nhất đổi buồng phòng của phòng Hỏng trên sơ đồ (R-05-02-43).
   */
  get headerActions(): DialogHeaderAction[] {
    const label = this.translate.instant('room-plan.detail.changeHousekeeping');
    const locked = !!this.room?.block;
    const lockKnown: boolean | null = this.room ? locked : null;   // chưa có chi tiết ⇒ chưa biết khoá hay chưa: giữ chỗ nút (khoá), không ẩn / hiện theo quyền Create hay Close
    return [{
      icon: 'cleaning_services', label, out: true, primary: true,
      show: canOpenHousekeeping(this.links), disabled: !this.room || this.outOfSet,
      // Đầu hộp của lõi đặt aria-label = tooltip || label ⇒ tooltip phải mang cả TÊN NÚT, không chỉ lý do.
      tooltip: this.outOfSet ? `${label} — ${this.translate.instant('room-plan.hk.lock.outOfSet')}` : '',
      click: () => this.changeHousekeeping(),
    }, {
      // MỘT nút khoá: phòng chưa khoá ⇒ «Khoá phòng…», đang khoá ⇒ «Mở khoá…»; cùng mở hộp danh sách khoá của RoomBlock (nơi Khoá / Gia hạn / Mở khoá). Thiếu quyền RoomBlock ⇒ ẩn;
      // chi tiết chưa về ⇒ nút HIỆN nhưng KHOÁ (giữ chỗ theo «có quyền Khoá hoặc Mở khoá», nhãn tạm «Khoá phòng…») đến khi có dữ liệu — nạp xong nút không nhảy chỗ (R12-B, dev 2026-12-24).
      icon: locked ? 'lock_open' : 'lock', label: this.translate.instant(locked ? 'room-plan.detail.unlockRoom' : 'room-plan.detail.lockRoom'), out: true,
      show: canOpenRoomBlock(this.links, lockKnown), disabled: !this.room,
      click: () => this.openRoomBlock(),
    }, {
      // A-238 (K4-5): phòng đang có khách ⇒ ghi khiếu nại ngay, mang theo đơn và phòng
      icon: 'add_comment', label: this.translate.instant('pmsLink.complaint'), out: true,
      show: !!this.inHouse && canCreateComplaint(this.links),
      click: () => this.logComplaint(),
    }];
  }

  /** Phòng-đơn đang ở trong phòng này (null = phòng trống). */
  get inHouse(): RoomPlanDetailReservationDTO | null {
    return this.room?.reservations?.find((r) => r.status === RESERVATION_STATUS.Checkin) ?? null;
  }

  /** «Ghi khiếu nại» cho đơn đang ở. Hộp đóng không đổi gì ở chi tiết phòng nên không nạp lại. */
  logComplaint(): void {
    const stay = this.inHouse;
    if (stay) openComplaintCreate(this.links, { reservationId: stay.reservationId, reservationRoomId: stay.reservationRoomId });
  }

  /** Mở được hộp đơn MOD-06. */
  get canOpenOrder(): boolean { return canOpenReservation(this.links); }

  /** Đọc chi tiết phòng (mở hộp / Thử lại / sau khi hộp con đóng): đã có nội dung thì giữ, chưa có thì khung xương. */
  reload(): void {
    if (this.dropStale()) return;
    this.sub?.unsubscribe();
    this.reloading = !!this.room;
    if (!this.room) this.state = 'loading';
    this.sub = this.service.getRoomDetail(this.data.id).subscribe({
      next: (res) => {
        if (this.dropStale()) return;
        const result = this.responseAdapter.mutation(res);
        const dto = result.ok ? this.responseAdapter.payload<RoomPlanRoomDetailDTO>(res) ?? null : null;
        this.settle(dto, dto ? '' : result.message ?? '');
        if (!result.ok) this.reportRefusal();
      },
      error: () => {
        if (!this.dropStale()) this.settle(null, '');
      },
    });
  }

  /** Chép mã đặt phòng — báo thành công / bị chặn bằng toast của lõi. */
  copyReference(reference: string): void {
    void this.copyWithToast(reference);
  }

  /** «Mở đơn» ⇒ hộp đơn của MOD-06 (đóng ⇒ nạp lại chi tiết + báo màn cha). */
  openOrder(r: RoomPlanDetailReservationDTO): void {
    openReservation(this.links, r.reservationId, () => this.changed());
  }

  /** «Đổi trạng thái buồng phòng» ⇒ hộp «Cập nhật buồng phòng» của Sơ đồ phòng; đóng ⇒ đọc lại chi tiết + báo màn cha. */
  changeHousekeeping(): void {
    if (this.room && !this.outOfSet) openHousekeeping(this.links, this.hkPorts, this.room, () => this.changed(), this.data.onWritten);
  }

  /** «Khoá phòng…» / «Mở khoá…» ⇒ hộp danh sách khoá của phòng này (RoomBlock có sẵn); đóng ⇒ đọc lại chi tiết (khoá hiệu lực có thể đổi) + báo màn cha nạp lại lưới. */
  openRoomBlock(): void {
    if (this.room) openRoomBlockList(this.links, this.room, () => this.changed());
  }

  /** Dịch vụ của hộp này cho hộp con buồng phòng. */
  private get hkPorts(): RoomPlanHkPorts {
    return { dialog: this.dialog, service: this.service, housekeeping: this.housekeeping, adapter: this.responseAdapter, translate: this.translate, gSnack: this.gSnack };
  }

  /** Kết thúc một lượt đọc: thay nội dung MỘT lần; không có dữ liệu ⇒ bỏ số liệu cũ, hiện lỗi + Thử lại. */
  private settle(room: RoomPlanRoomDetailDTO | null, message: string): void {
    this.room = room;
    this.errorMessage = message;
    this.state = room ? 'ready' : 'error';
    this.reloading = false;
    this.cdr.markForCheck();
  }

  /** Máy chủ TỪ CHỐI (vd NOT_FOUND — phòng không còn / đã ngừng sử dụng) ⇒ báo màn cha nạp lại lưới MỘT lần (F-05-02, bảng lỗi). Lỗi mạng không phải từ chối. */
  private reportRefusal(): void {
    if (this.refusalReported) return;
    this.refusalReported = true;
    this.data.onChanged?.();
  }

  /** `true` = bỏ lượt này: hộp đã huỷ, hoặc khách sạn đã đổi so với lúc mở (tắt cờ chờ và đóng hộp — không để quay mãi). */
  private dropStale(): boolean {
    if (this.destroyed) return true;
    if (sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return false;
    this.reloading = false;
    this.close();
    return true;
  }

  /** Hộp con đã đóng / đổi ⇒ nạp lại chi tiết + màn cha. */
  private changed(): void {
    if (this.destroyed) return;
    this.reload();
    this.data.onChanged?.();
  }
}
