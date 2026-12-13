// lines/shift-cash-lines-dialog.component.ts — hộp «Chi tiết tiền mặt trong ca» (decisions #41, #52; dialog-2xl, CHỈ ĐỌC): MỘT hộp 4 thẻ Thu | Hoàn | Nộp két | Chi; thân = `parts/shift-cash-lines-view` (thuần Input / Output).
// Dữ liệu từ `GET Shift/GetCashLines` (quyền Close, ca đang mở của chính người mở hộp). Lọc theo cột · sắp · phân trang do MÁY CHỦ làm; hộp chỉ giữ lời gọi đang xem và lượt gọi mới nhất (lượt cũ bị bỏ).
// Máy chủ từ chối (ca đã đóng / chờ duyệt / hết ca…) ⇒ hiện ĐÚNG câu của máy chủ và báo nơi mở đọc lại; chỉ lỗi kết nối mới hiện lời nhắc «kiểm tra kết nối».
// Phiếu đóng ca của nơi mở cho chữ của thẻ và câu «= số ở phiếu»; trang đọc được lệch phiếu (vừa có giao dịch / khoản mới) ⇒ đọc lại phiếu và báo nơi mở. Tick «đã đối chiếu» nằm trong thân, không lưu.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { roleKeyOf } from '@ui/base/object-history';
import type { ContextChange } from '@core/services/role-context.service';
import type { ApiResponseData } from '@core/models/app.model';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { LoadGate, openWhenReady, takeReady } from '../../../shared/stable-load.util';
import { RESERVATION_ROLE_ACTIONS } from '../../reservation/reservation.model';
import { ReservationDetailComponent } from '../../reservation/detail/reservation-detail.component';
import type { ShiftCashLineDTO, ShiftCashLinesPageDTO, ShiftCashLinesQuery, ShiftCloseSheetDTO, ShiftDTO, ShiftLineKind } from '../shift.model';
import { ShiftService } from '../shift.service';
import { applyUnreadableAmount, defaultLineQuery, linesDifferFromSheet } from '../shift.util';
import { ShiftCashLinesViewComponent } from '../parts/shift-cash-lines-view.component';

export interface ShiftCashLinesData {
  dto: ShiftDTO | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Thẻ mở sẵn (khoản của số vừa bấm). */
  kind: ShiftLineKind;
  /** Phiếu đóng ca đang xem ở nơi mở. */
  sheet?: ShiftCloseSheetDTO | null;
  /** Lượt đọc đầu đã xin trước khi mở hộp (`openShiftCashLines`). */
  ready?: Observable<ApiResponseData<ShiftCashLinesPageDTO>> | null;
  /** Trang đọc được lệch phiếu ⇒ nơi mở đọc lại số của mình. */
  onStale?: () => void;
}

@Component({
  selector: 'app-shift-cash-lines-dialog',
  templateUrl: './shift-cash-lines-dialog.component.html',
  imports: [SharedModule, ShiftCashLinesViewComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashLinesDialogComponent extends BaseDialogModuleComponent<ShiftDTO, never, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  query: ShiftCashLinesQuery;
  page: ShiftCashLinesPageDTO | null = null;
  phase: 'loading' | 'ready' | 'error' = 'loading';
  sheet: ShiftCloseSheetDTO | null;
  /** Câu máy chủ từ chối lượt đọc đang hiện; null = không có (hoặc lỗi kết nối). */
  errorMessage: string | null = null;

  /** Nạp lại KHI đã có dòng: chờ quá ngưỡng mới mờ dòng và hiện dấu chờ (lượt nhanh không nháy). */
  private readonly gate = new LoadGate(() => this.cdr.markForCheck());
  private loadSubscription?: Subscription;
  private sheetSubscription?: Subscription;
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Dựng hộp chỉ đọc (form rỗng để dùng lớp nền hộp) với lời gọi mặc định của thẻ được mở. */
  constructor(
    dialogRef: MatDialogRef<ShiftCashLinesDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftCashLinesData,
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.form = this.fb.group({});
    this.query = defaultLineQuery(data.kind);
    this.sheet = data.sheet ?? null;
  }

  /** Nạp trang đầu khi hộp mở. */
  ngOnInit(): void {
    this.run(this.query, true);
  }

  /** Huỷ các lượt đọc đang chờ khi hộp đóng. */
  ngOnDestroy(): void {
    this.loadSubscription?.unsubscribe();
    this.sheetSubscription?.unsubscribe();
    this.gate.dispose();
  }

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (số của khách sạn cũ không được nằm lại trên màn). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Dòng cũ còn trên màn và lượt đọc mới đã quá ngưỡng chờ ⇒ mờ nhẹ. */
  get dim(): boolean { return this.phase === 'ready' && !!this.page && this.gate.shown; }

  /** Người dùng mở được hộp đơn đặt phòng (Reservation/Detail). */
  get canOpenOrder(): boolean {
    const key = roleKeyOf(this.roleContext, 'Reservation', 'Detail');
    return !!key && this.hasRole(key);
  }

  /** Thân phát lời gọi mới (lọc · sắp · trang · đổi thẻ). Đổi thẻ ⇒ bỏ trang cũ vì hai nhóm thẻ có cột khác nhau. */
  onQuery(next: ShiftCashLinesQuery): void {
    const kindChanged = next.kind !== this.query.kind;
    if (kindChanged) this.page = null;
    this.run(next, kindChanged);
  }

  /** «Thử lại» sau lỗi nạp: đọc lại đúng lời gọi đang xem. */
  retry(): void {
    this.run(this.query, true);
  }

  /** Bấm mã đơn: mở hộp đơn của MOD-06; đóng hộp đơn ⇒ đọc lại trang, phiếu và báo nơi mở (tiền có thể đổi ở cả thẻ không đang xem). */
  openOrder(line: ShiftCashLineDTO): void {
    if (!line.reservationId || !this.canOpenOrder) return;
    const roleKey: Record<string, string> = {};
    for (const action of RESERVATION_ROLE_ACTIONS) roleKey[action] = roleKeyOf(this.roleContext, 'Reservation', action) ?? `__no-role-${action}__`;
    this.dialog.open(ReservationDetailComponent, {
      data: { id: line.reservationId, modulePrefix: 'reservation', moduleName: 'Reservation', roleKey, onChanged: () => undefined }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    }).afterClosed().subscribe(() => {
      this.run(this.query, false);
      this.refreshSheet();
    });
  }

  /** Đọc một trang: lượt mới thay lượt cũ. `first` (mở hộp, đổi thẻ, thử lại) hoặc chưa có trang ⇒ khung chờ; còn lại giữ dòng cũ. */
  private run(query: ShiftCashLinesQuery, first: boolean): void {
    this.loadSubscription?.unsubscribe();
    this.query = query;
    this.errorMessage = null;
    if (first || !this.page) {
      this.phase = 'loading';
      this.gate.stop();
    } else {
      this.gate.start();
    }
    this.loadSubscription = takeReady(this.data, () => this.service.cashLines(query)).subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        const page = result.ok ? this.responseAdapter.payload<ShiftCashLinesPageDTO>(res) : null;
        if (page) this.arrive(query, page);
        else if (result.ok) this.fail(null);
        else this.refused(result.message ?? null);
      },
      error: () => this.fail(null),
    });
  }

  /** Nhận một trang; trang vượt quá số trang còn lại (khoản vừa bị huỷ) ⇒ về trang 1. */
  private arrive(query: ShiftCashLinesQuery, read: ShiftCashLinesPageDTO): void {
    const page = applyUnreadableAmount(query.find, read);
    const items = page.items ?? [];
    if (items.length === 0 && page.total > 0 && query.pageIndex > 1) {
      this.run({ ...query, pageIndex: 1 }, false);
      return;
    }
    this.gate.stop();
    this.page = { ...page, items };
    this.phase = 'ready';
    this.cdr.markForCheck();
    if (linesDifferFromSheet(this.sheet, query.kind, page)) this.refreshSheet();
  }

  /** Máy chủ từ chối: hiện câu của máy chủ; lý do thường là ca đã đổi nên báo nơi mở đọc lại (đọc thừa khi lý do khác cũng vô hại). */
  private refused(message: string | null): void {
    this.fail(message);
    this.data.onStale?.();
  }

  /** Báo nạp lỗi (không giữ số cũ). */
  private fail(message: string | null): void {
    this.gate.stop();
    this.page = null;
    this.errorMessage = message;
    this.phase = 'error';
    this.cdr.markForCheck();
  }

  /** Đọc lại phiếu đóng ca để chữ của thẻ khớp dòng đang xem, và báo nơi mở đọc lại. Đọc lỗi ⇒ giữ phiếu cũ. */
  private refreshSheet(): void {
    this.data.onStale?.();
    this.sheetSubscription?.unsubscribe();
    this.sheetSubscription = this.service.closeSheet().subscribe({
      next: (res) => {
        const sheet = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftCloseSheetDTO>(res) : null;
        if (!sheet) return;
        this.sheet = sheet;
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }
}

/**
 * Mở hộp Chi tiết: xin trang đầu TRƯỚC rồi mới mở (`openWhenReady`) để hộp hiện đủ nội dung, không chớp khung chờ.
 * @param dialog MatDialog của nơi mở; @param service dịch vụ đọc; @param data dữ liệu hộp (chưa có `ready`); @param onBusy true khi đang chờ, false khi đã mở / huỷ.
 * @returns hàm huỷ lượt chờ (nơi mở đóng trước khi hộp kịp mở).
 */
export function openShiftCashLines(dialog: MatDialog, service: ShiftService, data: ShiftCashLinesData, onBusy?: (busy: boolean) => void): () => void {
  return openWhenReady(service.cashLines(defaultLineQuery(data.kind)), (ready) => {
    dialog.open(ShiftCashLinesDialogComponent, { data: { ...data, ready }, autoFocus: false, panelClass: ['dialog-2xl'] });
  }, { onBusy });
}
