// payments/guest-report-payments.component.ts — M5 «Báo cáo thanh toán của khách» (screens.yaml GuestPayments, analytics-dashboard chỉ đọc; F-15-18). Route `guest-report/payments`.
// Hàng lọc: Khoảng ngày · Hình thức (dịch vụ Nature Payment, chọn nhiều) · Loại (4 giá trị, mặc định cả bốn; bỏ hết ⇒ «Hãy chọn ít nhất một loại» — R-15-18-9) · Ca (nhập MÃ ca — D89 phương án A) ·
// «Chỉ giao dịch không gắn ca» (bật ⇒ khoá + xoá ô Ca — R-15-18-11) · Mã đơn hoặc số phòng · hộp huỷ. KHÔNG ô Người ghi (DEV CHỐT 5).
// Lần Xem đầu: bảng theo hình thức + bảng tiền mặt theo ca (toàn kết quả — R-15-18-23…28); LẬT TRANG gửi lại ReadMark và GIỮ hai bảng tổng của lần đầu.

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { ReportDrill } from '../../../shared/report-drill.util';
import {
  GUEST_REPORT_KIND, PAYMENT_KINDS, GuestReportContextDTO, GuestReportFilter, GuestReportPaymentMethodRowDTO, GuestReportPaymentPageDTO, GuestReportPaymentRowDTO, GuestReportShiftRowDTO,
} from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import { buildQuery, dayRangeFilter, toChoices, toIntOrNull } from '../guest-report.util';
import { GuestReportPageBase, GuestReportResult } from '../parts/guest-report-page.base';
import { methodColumns, paymentColumns, shiftColumns } from '../parts/guest-report-columns';
import { GuestReportTabsComponent } from '../parts/guest-report-tabs.component';
import { GuestReportToolbarComponent } from '../parts/guest-report-toolbar.component';
import { GuestReportPrintComponent } from '../parts/guest-report-print.component';

@Component({
  selector: 'app-guest-report-payments',
  templateUrl: './guest-report-payments.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, GuestReportTabsComponent, GuestReportToolbarComponent, GuestReportPrintComponent],
  providers: [GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestReportPaymentsComponent extends GuestReportPageBase<GuestReportPaymentRowDTO> implements OnInit {
  readonly kind = GUEST_REPORT_KIND.GuestPayments;
  readonly columns = paymentColumns();
  readonly shiftCols: SimpleTableColumn<GuestReportShiftRowDTO>[] = shiftColumns();
  methodCols: SimpleTableColumn<GuestReportPaymentMethodRowDTO>[] = [];

  /** Ô Hình thức thanh toán (dịch vụ Nature Payment). */
  methodOptions: { id: number; name: string }[] = [];
  /** Ô Loại (4 giá trị PaymentKind). */
  kindOptions: { id: number; name: string }[] = [];
  /** Chữ ô Ca đang gõ. */
  shiftText = '';
  /** Mốc đọc của lần Xem (lật trang gửi lại — R-15-18-32). */
  private readMark: number | null = null;

  /** Ngày Dashboard truyền sang (`?date=`, ô «Thực thu trong ngày»); dùng MỘT lần rồi bỏ để đổi khách sạn / nạp lại ô lọc không tự Xem nữa (ngoại lệ đồng bộ lại tài khoản: `shared/report-drill.util.ts`). */
  private readonly drill: ReportDrill<string>;

  /** Đọc `?date=` của Dashboard khi mở màn. */
  constructor(injector: Injector) {
    super(injector);
    this.drill = new ReportDrill(injector.get(ActivatedRoute, null)?.snapshot.queryParamMap.get('date') ?? null);
  }

  /** Dựng nhãn ô Loại + cột bảng hình thức rồi khởi tạo lớp nền. */
  override ngOnInit() {
    this.kindOptions = PAYMENT_KINDS.map((id) => ({ id, name: this.translate.instant(`guest-report.payments.kinds.${id}`) }));
    this.methodCols = methodColumns({ yes: this.translate.instant('guest-report.yes'), no: this.translate.instant('guest-report.no') });
    super.ngOnInit();
  }

  /** GET GetGuestPayments — lần đầu KHÔNG mốc (tính hai bảng tổng), lật trang gửi mốc của lần đầu. */
  protected readPage(applied: GuestReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.guestPayments(buildQuery(this.kind, applied, pageIndex, pageSize, this.readMark));
  }

  /** Lần đầu: ghi mốc + hai bảng tổng; lật trang: GIỮ hai bảng tổng của lần đầu, chỉ thay dòng. */
  protected override mergeResult(page: GuestReportResult | null): GuestReportResult | null {
    if (!page) return null;
    const next = page as unknown as GuestReportPaymentPageDTO;
    const prev = this.result as unknown as GuestReportPaymentPageDTO | null;
    if (this.readMark === null) {
      this.readMark = next.header?.readMark ?? null;
      return page;
    }
    return {
      ...next, methods: prev?.methods ?? [], methodTotal: prev?.methodTotal ?? null, shifts: prev?.shifts ?? [], shiftTotal: prev?.shiftTotal ?? null,
      crossCheckSkipped: prev?.crossCheckSkipped ?? false, header: prev?.header ?? next.header,
    } as unknown as GuestReportResult;
  }

  /** «Xem» ⇒ mốc mới. */
  protected override onView(): void {
    this.readMark = null;
    super.onView();
  }

  /** Lõi đồng bộ lại tài khoản mà vẫn khách sạn đó ⇒ giữ ngày của Dashboard để «Xem» lại sau khi lớp nền dọn kết quả. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.drill.accountSynced(this.turn, this.applied);
    super.onContextChanged(change);
  }

  /** Đổi khách sạn ⇒ bỏ mốc + chữ ô Ca. */
  protected override resetOnContext(): void { this.readMark = null; this.shiftText = ''; }

  /** Nạp ô Hình thức theo khách sạn; mở từ Dashboard thì đặt Từ = Đến = ngày đó rồi «Xem» một lần (không có `?date=` ⇒ vẫn KHÔNG tự chạy). */
  protected override afterContext(ctx: GuestReportContextDTO): void {
    this.methodOptions = toChoices(ctx.paymentServices, this.translate.instant('guest-report.stopped'));
    const day = this.drill.take();
    const next = dayRangeFilter(this.filter, day);
    if (!day || !next) return;
    this.filter = next;
    this.view();
    this.drill.viewed(day, this.turn, this.applied);
  }

  /** Ô Ca: chữ ⇒ số (không phải số nguyên dương ⇒ lỗi bộ lọc «Mã ca phải là số nguyên dương»). */
  setShift(value: unknown): void {
    this.shiftText = value == null ? '' : String(value);
    this.setField('shiftId', toIntOrNull(this.shiftText));
  }

  /** Hộp «Chỉ giao dịch không gắn ca»: bật ⇒ xoá ô Ca (R-15-18-11). */
  setUnassigned(on: boolean): void {
    this.setField('unassignedShiftOnly', on);
    if (on) { this.shiftText = ''; this.setField('shiftId', null); }
  }

  /** «Đặt lại bộ lọc» ⇒ xoá cả chữ ô Ca. */
  override resetFilter(): void {
    super.resetFilter();
    this.shiftText = '';
  }

  /** Kết quả (dòng của trang + hai bảng tổng của lần Xem). */
  get report(): GuestReportPaymentPageDTO | null { return this.result as unknown as GuestReportPaymentPageDTO | null; }
}
