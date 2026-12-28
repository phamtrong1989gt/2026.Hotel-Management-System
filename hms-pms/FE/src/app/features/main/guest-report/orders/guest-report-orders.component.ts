// orders/guest-report-orders.component.ts — M6 «Báo cáo theo đơn» (screens.yaml Orders, analytics-dashboard chỉ đọc; F-15-19). Route `guest-report/orders`.
// Hàng lọc: Khoảng ngày (chỉ để CHỌN đơn — R-15-19-6) · Tính theo (Ngày trả | Ngày nhận | Ngày ghi giao dịch) · Trạng thái đơn (Tất cả | Đang ở | Đã trả phòng) · Đối tác (chọn nhiều, TÌM QUA MÁY CHỦ —
// `ct-select-for-api-multi` gửi `key`) · Số phòng. Lần Xem đầu (GetOrders) trả DANH SÁCH mã đơn đã sắp + hàng Tổng + trang đầu; LẬT TRANG gửi mã đơn của trang (≤ 100) + ReadMark (GetOrderRows — R-15-19-29).
// Cột Trạng thái đơn (DEV CHỐT 5). Tác vụ: «Chi tiết» ⇒ hộp M7 (quyền Detail, đơn có giao dịch); «Mở Folio» ⇒ màn Folio của MOD-08 CHỈ khi có quyền Folio/Index (FAIL-CLOSED — DEV CHỐT 8).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable, map, of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { roleKeyOf } from '@ui/base/object-history';
import { CtSelectForApiMultiComponent } from '@ui/forms/ct-select-for-api-multi/ct-select-for-api-multi.component';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { FolioMainComponent } from '../../folio/main/folio-main.component';
import { FOLIO_ROLE_ACTIONS } from '../../folio/folio.model';
import { GUEST_REPORT_KIND, GUEST_REPORT_OPTION_PAGE, GuestReportFilter, GuestReportOptionDTO, GuestReportOrderPageDTO, GuestReportOrderRowDTO } from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import { buildQuery, canOpenOrder, mustStop, orderPageIds, toChoices } from '../guest-report.util';
import { GuestReportPageBase, GuestReportResult } from '../parts/guest-report-page.base';
import { orderColumns } from '../parts/guest-report-columns';
import { GuestReportTabsComponent } from '../parts/guest-report-tabs.component';
import { GuestReportToolbarComponent } from '../parts/guest-report-toolbar.component';
import { GuestReportPrintComponent } from '../parts/guest-report-print.component';
import { GuestReportOrderDetailComponent } from '../order-detail/guest-report-order-detail.component';

@Component({
  selector: 'app-guest-report-orders',
  templateUrl: './guest-report-orders.component.html',
  imports: [
    SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, CtSelectForApiMultiComponent, GuestReportTabsComponent, GuestReportToolbarComponent, GuestReportPrintComponent,
  ],
  providers: [GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestReportOrdersComponent extends GuestReportPageBase<GuestReportOrderRowDTO> implements OnInit {
  readonly kind = GUEST_REPORT_KIND.Orders;
  readonly columns = orderColumns();

  /** Ô Tính theo (0 Ngày trả · 1 Ngày nhận · 2 Ngày ghi giao dịch). */
  basisOptions: { id: number; name: string }[] = [];
  /** Ô Trạng thái đơn (0 Tất cả · 1 Đang ở · 2 Đã trả phòng). */
  statusOptions: { id: number; name: string }[] = [];
  /** Danh sách ban đầu của ô Đối tác (trang đầu ≤ 100; gõ ⇒ tìm ở MÁY CHỦ). */
  partnerInitial$: Observable<{ id: number; name: string }[]> = of([]);
  /** Mục đối tác đã chọn (để ô hiện đúng tên). */
  partnerItems: { id: number; name: string }[] = [];
  partnersFailed = false;
  /** Danh sách mã đơn đã sắp của lần Xem (null = chưa có — lần gọi đầu). */
  private orderIds: number[] | null = null;
  /** Mốc đọc của lần Xem. */
  private readMark: number | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn hai ô chọn rồi khởi tạo lớp nền. */
  override ngOnInit() {
    this.basisOptions = [0, 1, 2].map((id) => ({ id, name: this.translate.instant(`guest-report.orders.basisModes.${id}`) }));
    this.statusOptions = [0, 1, 2].map((id) => ({ id, name: this.translate.instant(`guest-report.orders.statuses.${id}`) }));
    super.ngOnInit();
  }

  /** Lần đầu: GET GetOrders; lật trang: GET GetOrderRows với mã đơn của trang + mốc, đổi về dạng trang (giữ hàng Tổng + danh sách của lần đầu). */
  protected readPage(applied: GuestReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    if (this.orderIds === null || this.readMark === null) return this.service.orders(buildQuery(this.kind, applied, pageIndex, pageSize));
    const ids = orderPageIds(this.orderIds, pageIndex, pageSize);
    const prev = this.result as unknown as GuestReportOrderPageDTO | null;
    if (ids.length === 0) return of({ status: true, data: { ...prev, rows: [], pageIndex } } as unknown as ApiResponseData<unknown>);
    return this.service.orderRows({ reservationIds: ids.join(','), readMark: this.readMark }).pipe(
      map((res) => {
        const ok = this.responseAdapter.mutation(res).ok;
        const rows = ok ? this.responseAdapter.payload<GuestReportOrderRowDTO[]>(res) ?? [] : null;
        return (rows ? { ...res, data: { ...prev, rows, pageIndex, totalRows: this.orderIds?.length ?? 0 } } : res) as unknown as ApiResponseData<unknown>;
      }),
    );
  }

  /** Lần đầu: ghi danh sách mã đơn + mốc. */
  protected override mergeResult(page: GuestReportResult | null): GuestReportResult | null {
    const first = page as unknown as GuestReportOrderPageDTO | null;
    if (first && this.orderIds === null) {
      this.orderIds = [...(first.orderIds ?? [])];
      this.readMark = first.header?.readMark ?? null;
    }
    return page;
  }

  /** «Xem» ⇒ thu lại danh sách mã đơn + mốc mới. */
  protected override onView(): void {
    this.orderIds = null;
    this.readMark = null;
    super.onView();
  }

  /** Đổi khách sạn ⇒ bỏ danh sách mã đơn, ô Đối tác về trống (R-15-19-8). */
  protected override resetOnContext(): void {
    this.orderIds = null;
    this.readMark = null;
    this.partnerItems = [];
    this.partnerInitial$ = of([]);
  }

  /** Nạp trang đầu ô Đối tác sau ngữ cảnh. */
  protected override afterContext(): void {
    const gen = this.generation;
    const turn = this.turn;
    this.service.partners({ pageIndex: 1, pageSize: GUEST_REPORT_OPTION_PAGE }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        const list = outcome.ok ? this.responseAdapter.payload<GuestReportOptionDTO[]>(res) ?? [] : [];
        this.partnerInitial$ = of(toChoices(list, this.translate.instant('guest-report.stopped')));
        this.partnersFailed = !outcome.ok;
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.partnersFailed = true;
        this.cdr.markForCheck();
      },
    });
  }

  /** Đường dẫn tìm đối tác ở máy chủ cho `ct-select-for-api-multi` (gửi `key`). */
  get partnerSearchUrl(): string { return this.service.partnersUrl; }

  /** Chọn đối tác (mảng mã). */
  selectPartners(value: unknown): void { this.setIds('partnerIds', value); }

  /** «Đặt lại bộ lọc» ⇒ ô Đối tác về trống. */
  override resetFilter(): void {
    super.resetFilter();
    this.partnerItems = [];
  }

  /** Kết quả (trang + hàng Tổng của lần Xem). */
  get report(): GuestReportOrderPageDTO | null { return this.result as unknown as GuestReportOrderPageDTO | null; }

  /** Nút «Chi tiết» bấm được (quyền Detail + đơn có giao dịch — R-15-19-30). */
  canOpen(row: GuestReportOrderRowDTO): boolean { return canOpenOrder(row, this.hasRole(this.roleKey['Detail'])); }

  /** M7 hộp chi tiết một đơn (dialog-fullscreen, chỉ đọc) — cùng mốc đọc của lần Xem. */
  openDetail(row: GuestReportOrderRowDTO): void {
    if (!this.canOpen(row)) return;
    this.openEditDialogAny(GuestReportOrderDetailComponent, { reservationId: row.reservationId, bookingReference: row.bookingReference, readMark: this.readMark }, 'dialog-fullscreen', () => undefined, undefined, { disableClose: false });
  }

  /** Nút «Mở Folio» hiện không: có quyền Folio/Index (module KHÁC — khoá đọc từ danh mục quyền; chưa seed ⇒ ẩn — FAIL-CLOSED, DEV CHỐT 8). */
  get folioAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'Folio', 'Index');
    return !!key && this.hasRole(key);
  }

  /** «Mở Folio» của đơn: màn Folio (hộp toàn màn hình); chỉ điều hướng, không ghi. */
  openFolio(row: GuestReportOrderRowDTO): void {
    if (!this.folioAllowed || !row?.reservationId) return;
    const roleKey: Record<string, string> = {};
    for (const action of FOLIO_ROLE_ACTIONS) roleKey[action] = roleKeyOf(this.roleContext, 'Folio', action) ?? `__no-role-${action}__`;
    this.dialog.open(FolioMainComponent, {
      data: { reservationId: row.reservationId, folioKey: null, modulePrefix: 'folio', moduleName: 'Folio', roleKey }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }
}
