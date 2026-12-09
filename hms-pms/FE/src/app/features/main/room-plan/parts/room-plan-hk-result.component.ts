// parts/room-plan-hk-result.component.ts — HỘP «Kết quả đặt buồng phòng hàng loạt» (F-05-03 M3, trạng thái Kết quả; UI-05-03-17…23, ui-design mục 13): đầu hộp · thân `app-hkr-body`
// (kết luận, số đếm, bảng «chưa đổi» lên đầu) · chân hộp «Sao chép danh sách lỗi» · «Đóng» · «Thử lại dòng lỗi (n)» hoặc «Tiếp tục (n)».
// Hộp CHỈ gọi hàm `retry` / `resume` của nơi mở và vẽ kết quả. Đóng được khi đang gửi (kèm câu báo): lệnh ghi do nơi mở giữ, không chết theo hộp.
// Lõi có `g-bulk-result-dialog` nhưng chỉ có «thành công / lỗi» (không «bỏ qua», không «chưa xử lý») ⇒ hộp riêng (UI-05-03-4).

import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, Inject, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import type { Observable } from 'rxjs';
import { RoleContextService } from '@core/services/role-context.service';
import { copyText } from '@core/utils/clipboard.util';
import { SharedModule } from '@ui/shared.module';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { refusalText } from '../room-plan-hk-api.util';
import type { HkBatchRefusal } from '../room-plan-hk-api.util';
import { HkrBodyComponent } from './hkr-body.component';
import { hkrCopyText, hkrCounts, type HkrBusy, type HkrCounts } from './hkr-view.util';
import { HK_NAME_KEYS, errorRoomIds, mergeHousekeepingResults, ownerOf, pendingRoomIds, sameOwner, type HkOwner, type HkRowResult } from './room-plan-hk.util';

/** Dữ liệu mở hộp. */
export interface RoomPlanHkResultData {
  /** Buồng phòng đích của lô. */
  target: number;
  results: HkRowResult[];
  /** Gửi lại các phòng lỗi (mã phòng) ⇒ kết quả mới của đúng các phòng đó. Lệnh đã gửi thì chạy tiếp dù hộp đóng. */
  retry: (ids: number[]) => Observable<HkRowResult[]>;
  /** «Tiếp tục» các phòng CHƯA XỬ LÝ (ERR-DAY): nơi mở hỏi xác nhận, gọi `onStart` khi người dùng ĐỒNG Ý rồi mới gửi; `null` = không đồng ý (giữ bảng). */
  resume?: (ids: number[], onStart: () => void) => Observable<HkRowResult[] | null>;
}

@Component({
  selector: 'app-room-plan-hk-result',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SharedModule, HkrBodyComponent],
  templateUrl: './room-plan-hk-result.component.html',
})
export class RoomPlanHkResultComponent implements OnInit {
  readonly headerData = {};
  readonly targetKey: string;
  rows: HkRowResult[] = [];
  counts!: HkrCounts;
  busy: HkrBusy = '';
  /** Đang hỏi xác nhận «Tiếp tục» (chưa chạy) — khoá nút để không hỏi hai lần. */
  asking = false;

  private readonly dialogRef = inject<MatDialogRef<RoomPlanHkResultComponent>>(MatDialogRef);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);
  private readonly gSnack = inject(GSnackbarService);
  private readonly roleContext = inject(RoleContextService);
  private readonly openedFor: HkOwner;

  /** Nhận kết quả lô. @param data kết quả, trạng thái đích, hàm thử lại / tiếp tục. Tác dụng phụ: không gọi API. */
  constructor(@Inject(MAT_DIALOG_DATA) public readonly data: RoomPlanHkResultData) {
    this.targetKey = `room-plan.tile.${HK_NAME_KEYS[data.target] ?? 'dirty'}`;
    this.openedFor = ownerOf(this.roleContext);
    this.show(data.results);
  }

  /** Khách sạn / tài khoản đổi ⇒ bảng này thuộc nơi khác: đóng, không báo; làm mới cùng khách sạn thì giữ (lessons #25, A-145). */
  ngOnInit(): void {
    this.roleContext.changed$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      if (!sameOwner(this.openedFor, ownerOf(this.roleContext))) this.dialogRef.close();
    });
  }

  /** «Thử lại dòng lỗi»: gửi lại CHỈ các phòng lỗi, mong đợi = giá trị đang hiện ở bảng; kết quả mới thay đúng dòng. Tác dụng phụ: ghi buồng phòng. */
  retry(): void {
    const ids = errorRoomIds(this.rows);
    if (!ids.length || this.busy || this.counts.pending > 0) return;
    this.busy = 'retry';
    this.data.retry(ids).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (rows) => this.settle(rows),
      error: (error: unknown) => this.fail(error, 'room-plan.hk.result.retryFailed'),
    });
  }

  /** «Tiếp tục (n)»: gửi CHỈ các phòng chưa xử lý, sau khi người dùng đồng ý ở hộp xác nhận. Tác dụng phụ: mở hộp xác nhận; ghi buồng phòng. */
  resume(): void {
    const ids = pendingRoomIds(this.rows);
    if (!ids.length || this.busy || this.asking || !this.data.resume) return;
    this.asking = true;
    const started = (): void => { this.asking = false; this.busy = 'resume'; this.cdr.markForCheck(); };
    this.data.resume(ids, started).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (rows) => this.settle(rows),
      error: (error: unknown) => this.fail(error, 'room-plan.hk.result.resumeFailed'),
    });
  }

  /** «Sao chép danh sách lỗi»: mỗi phòng lỗi / chưa xử lý một dòng. Tác dụng phụ: ghi bộ nhớ tạm; thông báo. */
  async copy(): Promise<void> {
    const text = hkrCopyText(this.rows, (r) => this.translate.instant('room-plan.hk.result.copyLine', {
      room: r.code, reason: this.translate.instant(`room-plan.hk.result.err.${r.errorCode}`), code: r.errorCode,
    }));
    if (await copyText(text)) this.gSnack.success({ title: this.translate.instant('room-plan.hk.result.copied', { n: text.split('\n').length }) });
    else this.gSnack.warn({ title: this.translate.instant('room-plan.hk.result.copyFailed') });
  }

  /** Đóng hộp; đang gửi thì báo lô vẫn chạy (R-05-03-19, UI-05-03-21). */
  readonly close = (): void => {
    if (this.busy) this.gSnack.warn({ title: this.translate.instant('room-plan.hk.result.stillRunning') });
    this.dialogRef.close();
  };

  /** Kết thúc một lệnh gửi lại: `null` = không đồng ý (giữ bảng). */
  private settle(rows: HkRowResult[] | null): void {
    this.busy = '';
    this.asking = false;
    if (rows) this.show(mergeHousekeepingResults(this.rows, rows));
    this.cdr.markForCheck();
  }

  /** Lệnh gửi lại không thành: câu của máy chủ trước, không có thì câu chung của đúng việc; bảng đã đọc lại thì thay, không thì giữ. */
  private fail(error: unknown, fallbackKey: string): void {
    this.busy = '';
    this.asking = false;
    const fresh = (error as Partial<HkBatchRefusal> | null)?.rows;
    if (fresh) this.show(fresh);
    this.gSnack.error({ title: refusalText(error) || this.translate.instant(fallbackKey) });
    this.cdr.markForCheck();
  }

  /** Thay bảng đang hiện + số đếm của chân hộp. */
  private show(rows: readonly HkRowResult[]): void {
    this.rows = [...rows];
    this.counts = hkrCounts(this.rows);
  }
}
