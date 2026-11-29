// room-note-block.component.ts — khối «Ghi chú nâng cao» NẰM TRONG hộp Sửa phòng (F-02-08 M8–M10; decisions #1 / #20): lưới nhỏ KHÔNG phân trang (GetByRoom) + nút «Gắn ghi chú» (M9) + nút Gỡ có xác nhận (M10).
// Gọi controller RoomAdvancedNote RIÊNG (RoomAdvancedNoteService); nút Gắn / Gỡ hiện theo quyền Edit / Delete CỦA controller con, KHÔNG theo quyền Room. Mỗi thao tác lưu RIÊNG (toast riêng) rồi tải lại lưới. Nhãn đã gắn rồi mới
// Ngừng sử dụng VẪN hiện (R-02-08-3, cột Trạng thái); Loại trống = «Chưa phân loại» (R-02-08-4) — nhãn Loại tra từ categoryData `advancedNoteTypes` do hộp cha truyền xuống. Đang THÊM phòng (chưa có Id) khối KHOÁ thật.
// UI/UX HOÃN: bảng nhỏ `g-simple-table` + `g-button` của lõi — KHÔNG CSS / màu / component riêng. Không phải màn kế thừa base ⇒ `OnPush` + signal cho trạng thái cục bộ.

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
import { RoomAdvancedNoteDTO } from './room-blocks.model';
import { NOTE_COLUMNS } from './room-blocks.columns';
import { RoomAdvancedNoteService } from './room-advanced-note.service';
import { RoomNotePickComponent } from './room-note-pick.component';
import { noteLabelOf, noteRowsOf } from './room-blocks.util';

@Component({
  selector: 'app-room-note-block',
  templateUrl: './room-note-block.component.html',
  imports: [SharedModule],
  providers: [RoomAdvancedNoteService],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
})
export class RoomNoteBlockComponent {
  /** Id phòng đang mở (null khi đang THÊM phòng ⇒ khối khoá). */
  readonly roomId = input<number | null>(null);
  /** Mã phòng đang mở (chỉ để hiện trong hộp con). */
  readonly roomCode = input<string>('');
  /** Khoá thật (đang Thêm phòng chưa có Id): không gọi mạng, nút Gắn khoá, hiện câu «Lưu phòng trước…». */
  readonly disabled = input(false, { transform: booleanAttribute });
  /** Quyền xem của controller RoomAdvancedNote (Index): thiếu ⇒ ẩn cả khối. */
  readonly canView = input(false, { transform: booleanAttribute });
  /** Quyền Gắn (Edit của RoomAdvancedNote): thiếu ⇒ ẩn nút «Gắn ghi chú». */
  readonly canAdd = input(false, { transform: booleanAttribute });
  /** Quyền Gỡ (Delete của RoomAdvancedNote): thiếu ⇒ ẩn nút Gỡ của từng dòng. */
  readonly canRemove = input(false, { transform: booleanAttribute });
  /** Khoá quyền của controller con (cho nút Lưu của hộp chọn ghi chú). */
  readonly keys = input<ChildRoleKeys | null>(null);
  /** Danh mục loại ghi chú (categoryData `advancedNoteTypes`: `{ id, name }`) để dịch cột Loại; chưa có ⇒ cột Loại để trống. */
  readonly noteTypes = input<ReadonlyArray<{ id: number; name: string }> | null>(null);

  private readonly service = inject(RoomAdvancedNoteService);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly adapter = inject(RESPONSE_ADAPTER);
  private readonly destroyRef = inject(DestroyRef);

  /** Các ghi chú đã gắn cho phòng đang mở (mảng MỚI mỗi lần tải — g-simple-table là OnPush). */
  readonly rows = signal<RoomAdvancedNoteDTO[]>([]);
  /** Đang tải lưới / đang gỡ một dòng. */
  readonly busy = signal(false);
  /** Lần tải gần nhất lỗi (phong bì lỗi / lỗi mạng) — hiện câu «Không tải được» kèm «Thử lại». */
  readonly failed = signal(false);
  readonly columns = NOTE_COLUMNS;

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

  /** Tải lại lưới bằng GetByRoom (quyền Index của RoomAdvancedNote): phản hồi lỗi ⇒ lưới rỗng + cờ lỗi (interceptor đã toast); lần tải cũ còn bay bị huỷ. Tác dụng phụ: GET /GetByRoom. */
  reload(): void {
    const id = this.roomId();
    if (id === null) return;
    this.loadSub?.unsubscribe();
    this.busy.set(true);
    this.failed.set(false);
    this.loadSub = this.service.getByRoom(id).subscribe({
      next: (res) => {
        const ok = this.adapter.mutation(res).ok;
        this.rows.set(ok ? noteRowsOf(this.adapter.payload<unknown>(res)) : []);
        this.failed.set(!ok);
        this.busy.set(false);
      },
      error: () => { this.rows.set([]); this.failed.set(true); this.busy.set(false); },
    });
  }

  /** Chữ cột Loại của một nhãn: Loại trống ⇒ «Chưa phân loại»; có Loại ⇒ tên trong danh mục `advancedNoteTypes` (chưa có danh mục / không khớp ⇒ ''). Tham số: `row` dòng ghi chú. Trả về: chữ. */
  typeText(row: RoomAdvancedNoteDTO): string {
    if (row.type === null || row.type === undefined) return this.translate.instant('room.note.typeUnclassified');
    return this.noteTypes()?.find((t) => t.id === row.type)?.name ?? '';
  }

  /** Mở hộp chọn ghi chú (M9, `dialog-sm`): đóng có kết quả (đã Gắn) ⇒ tải lại lưới. Không có Id phòng / không có khoá quyền ⇒ không làm gì. */
  openPick(): void {
    const id = this.roomId();
    const keys = this.keys();
    if (id === null || !keys) return;
    this.dialog.open(RoomNotePickComponent, {
      data: { roomId: id, roomCode: this.roomCode(), roleKey: keys, modulePrefix: 'room', moduleName: 'RoomAdvancedNote' },
      panelClass: 'dialog-sm', autoFocus: false, disableClose: true,
    }).afterClosed().subscribe((res) => { if (res) this.reload(); });
  }

  /**
   * Gỡ MỘT nhãn có xác nhận (M10, R-02-08-6): hộp «Gỡ ghi chú [Mã – Tên] khỏi phòng?» nêu «ghi chú trong danh mục Ghi chú nâng cao không bị đổi»; Từ chối ⇒ không ghi. Xác nhận ⇒ DELETE /Delete/{roomId}/{advancedNoteId}, toast câu của máy chủ rồi tải lại lưới.
   * Tham số: `row` dòng cần gỡ. Tác dụng phụ: mở hộp xác nhận; gọi API xoá; toast.
   */
  async remove(row: RoomAdvancedNoteDTO): Promise<void> {
    if (this.busy()) return;
    const ok = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      panelClass: ['dialog-sm', 'dialog-confirmation'],
      data: {
        title: this.translate.instant('room.note.removeTitle', { label: noteLabelOf(row) }),
        message: this.translate.instant('room.note.removeMessage'),
        variant: 'warn',
        okLabel: this.translate.instant('room.note.removeOk'),
        cancelLabel: this.translate.instant('room.note.removeCancel'),
      },
    }).afterClosed(), { defaultValue: false });
    if (ok !== true) return;
    this.busy.set(true);
    try {
      const res = await firstValueFrom(this.service.removeNote(row.roomId, row.advancedNoteId));
      const m = this.adapter.mutation(res);
      if (m.ok) this.snack.success({ title: m.message || this.translate.instant('room.note.removed') });
      else this.snack.warn({ title: m.message || this.translate.instant('base.msg-not-data') });
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo — chỉ nhả cờ bận và tải lại để lưới khớp máy chủ
    } finally {
      this.busy.set(false);
      this.reload();
    }
  }
}
