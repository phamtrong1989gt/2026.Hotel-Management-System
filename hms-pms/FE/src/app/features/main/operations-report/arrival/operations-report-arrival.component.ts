// arrival/operations-report-arrival.component.ts — M4 «Khách đến và đi» (screens.yaml OperationsArrivalDeparture, analytics-dashboard chỉ đọc; F-15-06). Route `operations-report/arrival-departure`.
// Ô «Sổ» `g-tabs segmented`: Khách đến (mặc định) · Khách đi — đổi thẻ ⇒ ô Trạng thái về mặc định của thẻ (UI-15-06 hàng lọc), KHÔNG tự chạy. Hàng lọc: Ngày (mặc định D, mọi ngày) · Trạng thái
// (chọn nhiều, miền theo thẻ) · Loại phòng (kể cả Ngừng sử dụng) · Tìm kiếm (2–100) · Gom theo đơn. Khối tổng hợp `g-stat-tiles` KHÔNG theo ô Trạng thái (R-15-06-22). Dòng việc còn lại tô cảnh báo
// (chữ + biểu tượng, không dựa riêng màu — UI-15-06-13). Nút «Mở đơn» ⇒ hộp đơn của MOD-06 (quyền Reservation/Detail — ẩn khi thiếu; chỉ điều hướng). Gom theo đơn: dòng đơn ⇒ M5.

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { roleKeyOf } from '@ui/base/object-history';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { ReservationDetailComponent } from '../../reservation/detail/reservation-detail.component';
import { RESERVATION_ROLE_ACTIONS } from '../../reservation/reservation.model';
import {
  OPERATIONS_REPORT_KIND, OperationsReportArrivalGroupRowDTO, OperationsReportArrivalPageDTO, OperationsReportArrivalRowDTO, OperationsReportContextDTO,
  OperationsReportFilter, OperationsReportKind,
} from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { arrivalRoomsQuery, buildQuery, canOpenArrivalRooms, statusDomain, switchArrivalTab, toChoices } from '../operations-report.util';
import { OperationsReportPageBase, OperationsReportResult } from '../parts/operations-report-page.base';
import { arrivalColumns, arrivalGroupColumns } from '../parts/operations-report-columns';
import { OperationsReportBackComponent } from '../parts/operations-report-back.component';
import { OperationsReportToolbarComponent } from '../parts/operations-report-toolbar.component';
import { OperationsReportPrintComponent } from '../parts/operations-report-print.component';
import { OperationsReportArrivalRoomsComponent } from '../arrival-rooms/operations-report-arrival-rooms.component';

/** Một dòng lưới: phòng-đơn (chế độ thường) hoặc đơn (Gom theo đơn). */
type ArrivalRow = OperationsReportArrivalRowDTO | OperationsReportArrivalGroupRowDTO;

@Component({
  selector: 'app-operations-report-arrival',
  templateUrl: './operations-report-arrival.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, GTabsComponent, OperationsReportBackComponent, OperationsReportToolbarComponent, OperationsReportPrintComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportArrivalComponent extends OperationsReportPageBase<ArrivalRow> implements OnInit {
  /** Ô Loại phòng (kể cả Ngừng sử dụng — R-15-06-18). */
  roomTypeOptions: { id: number; name: string }[] = [];

  private columnsCache: { sig: string; cols: SimpleTableColumn<any>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Báo cáo của trang (EOperationsReportKind.ArrivalDeparture). */
  get reportKey(): OperationsReportKind { return OPERATIONS_REPORT_KIND.ArrivalDeparture; }

  /** GET GetArrivalDeparture theo bộ lọc đã áp. */
  protected readPage(applied: OperationsReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.arrivalDeparture(buildQuery(this.reportKey, applied, pageIndex, pageSize));
  }

  /** Gom theo đơn ⇒ lưới là `groups` (phân trang theo đơn — R-15-06-23). */
  protected override pickRows(result: OperationsReportResult): ArrivalRow[] {
    const page = result as unknown as OperationsReportArrivalPageDTO;
    return this.applied?.groupByReservation ? page.groups ?? [] : page.rows ?? [];
  }

  /** Nạp ô Loại phòng từ ngữ cảnh. */
  protected override afterContext(ctx: OperationsReportContextDTO): void {
    this.roomTypeOptions = toChoices(ctx.roomTypes, this.translate.instant('operations-report.stopped'));
  }

  /** Trang Khách đến và đi của lần đọc. */
  get arrivalPage(): OperationsReportArrivalPageDTO | null { return this.result as unknown as OperationsReportArrivalPageDTO | null; }

  /** Thẻ Khách đến / Khách đi (ô «Sổ»). */
  get sideTabs(): GTabDef[] {
    return [0, 1].map((id) => ({ id: String(id), label: this.translate.instant(`operations-report.arrival.tabs.${id}`), icon: id === 0 ? 'login' : 'logout' }));
  }

  /**
   * Đổi thẻ: ô Trạng thái về mặc định của thẻ; chưa Xem ⇒ KHÔNG chạy (UI-15-06-3), đã Xem ⇒ đọc lại ngay như Sổ công nợ (review UX 2026-12-24 S10a). Đổi thẻ NHANH khi lượt Xem trước còn bay ⇒ `restartView`:
   * lượt của thẻ cũ bị bỏ, lượt của thẻ mới thắng — phản hồi về sau của thẻ cũ không được hiện dưới thẻ mới (R12-G b).
   */
  selectSide(index: number): void {
    const plan = switchArrivalTab(this.filter, index, this.viewed);
    this.filter = plan.filter;
    if (plan.rerun) this.restartView();
  }

  /** Ô Trạng thái: miền của thẻ đang chỉnh. */
  get statusOptions(): { id: number; name: string }[] {
    const tab = this.filter.tab;
    return statusDomain(tab).map((id) => ({ id, name: this.translate.instant(`operations-report.arrival.statuses.${tab}.${id}`) }));
  }

  /** Cột theo thẻ + Gom theo đơn + Buồng phòng của LẦN XEM (giữ cùng mảng giữa các lượt vẽ). */
  get columns(): SimpleTableColumn<any>[] {
    const tab = this.applied?.tab ?? 0;
    const group = !!this.applied?.groupByReservation;
    const hk = !!this.arrivalPage?.showHousekeeping;
    const sig = `${tab}|${group}|${hk}`;
    if (this.columnsCache?.sig !== sig) this.columnsCache = { sig, cols: group ? arrivalGroupColumns(tab) : arrivalColumns(tab, hk) };
    return this.columnsCache.cols;
  }

  /** Ô số của khối tổng hợp theo thẻ của lần Xem (Khách đến: Dự kiến · Đã nhận · Chưa đến · Không đến; Khách đi: Dự kiến · Đã trả · Chờ trả). */
  get summaryTiles(): { key: string; value: number | null; tone: '' | 'warn' }[] {
    const s = this.arrivalPage?.summary;
    const tab = this.applied?.tab ?? this.filter.tab;
    const v = (n: number | undefined) => (s ? n ?? 0 : null);
    const tiles: { key: string; value: number | null; tone: '' | 'warn' }[] = [
      { key: `operations-report.arrival.summary.${tab}.expected`, value: v(s?.expected), tone: '' },
      { key: `operations-report.arrival.summary.${tab}.done`, value: v(s?.done), tone: '' },
      { key: `operations-report.arrival.summary.${tab}.pending`, value: v(s?.pending), tone: s && s.pending > 0 ? 'warn' : '' },
    ];
    if (tab === 0) tiles.push({ key: 'operations-report.arrival.summary.0.noShow', value: v(s?.noShow), tone: '' });
    return tiles;
  }

  /** «Chọn tất cả» trạng thái của thẻ. */
  selectAllStatuses(): void { this.setField('statuses', statusDomain(this.filter.tab)); }

  /** Dòng tô cảnh báo (Chưa đến / Chờ trả phòng / Số dư Folio ≠ 0 — máy chủ đặt cờ `highlight`). */
  isHighlight(row: ArrivalRow): boolean { return 'highlight' in row && !!row.highlight; }

  /** Nút «Mở đơn» hiện không: quyền Reservation/Detail (module KHÁC — khoá từ danh mục quyền; chưa seed ⇒ ẩn). */
  get reservationAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'Reservation', 'Detail');
    return !!key && this.hasRole(key);
  }

  /** «Mở đơn»: hộp đơn của MOD-06 (nạp lại đơn theo Id ở hộp); chỉ điều hướng, không ghi. */
  openReservation(row: { reservationId: number }): void {
    if (!this.reservationAllowed || !row?.reservationId) return;
    const roleKey: Record<string, string> = {};
    for (const action of RESERVATION_ROLE_ACTIONS) roleKey[action] = roleKeyOf(this.roleContext, 'Reservation', action) ?? `__no-role-${action}__`;
    this.dialog.open(ReservationDetailComponent, {
      data: { id: row.reservationId, modulePrefix: 'reservation', moduleName: 'Reservation', roleKey, onChanged: () => undefined }, autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** Dòng đơn (Gom theo đơn) mở được M5. */
  canOpenRooms(row: ArrivalRow): boolean { return !!this.applied?.groupByReservation && canOpenArrivalRooms(row as OperationsReportArrivalGroupRowDTO); }

  /** M5 «Phòng-đơn của [Mã đặt phòng]» (dialog-xl) — cùng bộ lọc đã áp. */
  openRooms(row: OperationsReportArrivalGroupRowDTO): void {
    if (!this.applied || !this.canOpenRooms(row)) return;
    const query = arrivalRoomsQuery(this.applied, row, 1, this.defaultPageSize);
    if (!query) return;
    this.openEditDialogAny(OperationsReportArrivalRoomsComponent, {
      query, bookingReference: row.bookingReference, ordererFullName: row.ordererFullName, tab: this.applied.tab, reservationAllowed: this.reservationAllowed,
      openReservation: (r: { reservationId: number }) => this.openReservation(r),
    }, 'dialog-xl', () => undefined, undefined, { disableClose: false });   // hộp chỉ xem: Esc / bấm ra ngoài đóng được (review UX 2026-12-24 S9b)
  }
}
