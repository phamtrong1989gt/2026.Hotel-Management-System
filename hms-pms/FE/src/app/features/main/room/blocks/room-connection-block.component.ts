// room-connection-block.component.ts — khối «Phòng thông nhau» NẰM TRONG hộp Sửa phòng (F-02-07 M5–M7; decisions #1 / #20): lưới nhỏ KHÔNG phân trang (GetByRoom) + nút «Thêm phòng thông nhau» (M6) + nút Gỡ có xác nhận (M7).
// Gọi controller RoomConnection RIÊNG (RoomConnectionService); nút Thêm / Gỡ hiện theo quyền Edit / Delete CỦA controller con, KHÔNG theo quyền Room (screens.yaml RoomForm). Mỗi thao tác lưu RIÊNG (toast riêng) rồi tải lại lưới —
// KHÔNG nằm trong nút «Lưu» của hộp phòng (master-detail-dialog: footer chỉ lưu phần cha). Khi THÊM phòng (chưa có Id) khối KHOÁ thật (`disabled`) kèm câu «Lưu phòng trước…» và không gọi mạng.
// UI/UX HOÃN: bảng nhỏ `g-simple-table` của lõi + `g-button` — KHÔNG CSS / màu / component riêng. Không phải màn kế thừa base ⇒ `OnPush` + signal cho trạng thái cục bộ.

import { Component, DestroyRef, ChangeDetectionStrategy, booleanAttribute, effect, inject, input, signal, untracked } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { Subscription, firstValueFrom } from 'rxjs';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { SharedModule } from '@ui/shared.module';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import type { ChildRoleKeys } from '../room.util';
import { RoomConnectionDTO } from './room-blocks.model';
import { CONNECTION_COLUMNS } from './room-blocks.columns';
import { RoomConnectionService } from './room-connection.service';
import { RoomConnectionPickComponent } from './room-connection-pick.component';
import { connectionRowsOf } from './room-blocks.util';

@Component({
  selector: 'app-room-connection-block',
  templateUrl: './room-connection-block.component.html',
  imports: [SharedModule],
  providers: [RoomConnectionService],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
})
export class RoomConnectionBlockComponent {
  /** Id phòng đang mở (null khi đang THÊM phòng ⇒ khối khoá). */
  readonly roomId = input<number | null>(null);
  /** Mã phòng đang mở (chỉ để hiện trong hộp con). */
  readonly roomCode = input<string>('');
  /** Khoá thật (đang Thêm phòng chưa có Id): không gọi mạng, nút Thêm khoá, hiện câu «Lưu phòng trước…». */
  readonly disabled = input(false, { transform: booleanAttribute });
  /** Quyền xem của controller RoomConnection (Index): thiếu ⇒ ẩn cả khối. */
  readonly canView = input(false, { transform: booleanAttribute });
  /** Quyền Thêm (Edit của RoomConnection): thiếu ⇒ ẩn nút «Thêm phòng thông nhau». */
  readonly canAdd = input(false, { transform: booleanAttribute });
  /** Quyền Gỡ (Delete của RoomConnection): thiếu ⇒ ẩn nút Gỡ của từng dòng. */
  readonly canRemove = input(false, { transform: booleanAttribute });
  /** Khoá quyền của controller con (cho nút Lưu của hộp chọn phòng). */
  readonly keys = input<ChildRoleKeys | null>(null);

  private readonly service = inject(RoomConnectionService);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly adapter = inject(RESPONSE_ADAPTER);
  private readonly destroyRef = inject(DestroyRef);

  /** Các phòng đang thông nhau với phòng đang mở (mảng MỚI mỗi lần tải — g-simple-table là OnPush). */
  readonly rows = signal<RoomConnectionDTO[]>([]);
  /** Đang tải lưới / đang gỡ một dòng. */
  readonly busy = signal(false);
  /** Lần tải gần nhất lỗi (phong bì lỗi / lỗi mạng) — hiện câu «Không tải được» kèm «Thử lại». */
  readonly failed = signal(false);
  readonly columns = CONNECTION_COLUMNS;

  /** Lần tải đang bay (huỷ khi có lần mới / rời hộp). */
  private loadSub?: Subscription;

  /** Nối vòng đời: mỗi khi Id phòng / quyền xem / cờ khoá đổi ⇒ tải lại (hoặc xoá lưới khi khối khoá / thiếu quyền); rời hộp thì huỷ lần tải đang bay. */
  constructor() {
    this.destroyRef.onDestroy(() => this.loadSub?.unsubscribe());
    effect(() => {
      const id = this.roomId();
      const active = this.canView() && !this.disabled() && id !== null;
      untracked(() => (active ? this.reload() : this.rows.set([])));
    });
  }

  /** Tải lại lưới bằng GetByRoom (quyền Index của RoomConnection): phản hồi lỗi ⇒ lưới rỗng + cờ lỗi (interceptor đã toast); lần tải cũ còn bay bị huỷ. Tác dụng phụ: GET /GetByRoom. */
  reload(): void {
    const id = this.roomId();
    if (id === null) return;
    this.loadSub?.unsubscribe();
    this.busy.set(true);
    this.failed.set(false);
    this.loadSub = this.service.getByRoom(id).subscribe({
      next: (res) => {
        const ok = this.adapter.mutation(res).ok;
        this.rows.set(ok ? connectionRowsOf(this.adapter.payload<unknown>(res)) : []);
        this.failed.set(!ok);
        this.busy.set(false);
      },
      error: () => { this.rows.set([]); this.failed.set(true); this.busy.set(false); },
    });
  }

  /** Mở hộp chọn phòng (M6, `dialog-sm`): đóng có kết quả (đã Thêm) ⇒ tải lại lưới. Không có Id phòng / không có khoá quyền ⇒ không làm gì. */
  openPick(): void {
    const id = this.roomId();
    const keys = this.keys();
    if (id === null || !keys) return;
    this.dialog.open(RoomConnectionPickComponent, {
      data: { roomId: id, roomCode: this.roomCode(), roleKey: keys, modulePrefix: 'room', moduleName: 'RoomConnection' },
      panelClass: 'dialog-sm', autoFocus: false, disableClose: true,
    }).afterClosed().subscribe((res) => { if (res) this.reload(); });
  }

  /**
   * Gỡ MỘT cặp có xác nhận (M7, R-02-07-7): hộp «Gỡ phòng thông nhau [Mã]?» nêu «đơn đã xếp phòng không đổi»; Từ chối ⇒ không ghi. Xác nhận ⇒ DELETE /Delete/{roomId}/{otherRoomId}, toast câu của máy chủ rồi tải lại lưới.
   * Tham số: `row` dòng cần gỡ. Tác dụng phụ: mở hộp xác nhận; gọi API xoá; toast.
   */
  async remove(row: RoomConnectionDTO): Promise<void> {
    if (this.busy()) return;
    const ok = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      panelClass: ['dialog-sm', 'dialog-confirmation'],
      data: {
        title: this.translate.instant('room.connection.removeTitle', { code: row.code }),
        message: this.translate.instant('room.connection.removeMessage'),
        variant: 'warn',
        okLabel: this.translate.instant('room.connection.removeOk'),
        cancelLabel: this.translate.instant('room.connection.removeCancel'),
      },
    }).afterClosed(), { defaultValue: false });
    if (ok !== true) return;
    this.busy.set(true);
    try {
      const res = await firstValueFrom(this.service.removePair(row.roomId, row.otherRoomId));
      const m = this.adapter.mutation(res);
      if (m.ok) this.snack.success({ title: m.message || this.translate.instant('room.connection.removed') });
      else this.snack.warn({ title: m.message || this.translate.instant('base.msg-not-data') });
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo — chỉ nhả cờ bận và tải lại để lưới khớp máy chủ
    } finally {
      this.busy.set(false);
      this.reload();
    }
  }
}
