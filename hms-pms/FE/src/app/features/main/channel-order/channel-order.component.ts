// channel-order.component.ts — «Đơn từ Hotel Link» (screens.yaml ChannelOrderList; F-16-06, F-16-07; MOD-16). Bố cục và câu chữ theo bản mẫu đã chốt `features/sample/channel-order`.
// Chip trạng thái (GET Count cùng bộ lọc) · «Nhận gần nhất» + nguồn cho ô lọc (GET GetStatus) · lưới 12 cột, lọc ở tiêu đề cột, đơn vướng lên đầu (máy chủ sắp).
// «Kéo ngay» có thể lâu hơn 10 giây: nút quay, màn vẫn dùng được, bấm lại không gửi lần hai. Kết quả về sau khi rời màn / đổi khách sạn thì bỏ.
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { SurfacedHttpErrors } from '@core/http/error-notifier';
import type { ContextChange } from '@core/services/role-context.service';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import type { StatusOption } from '@ui/status-chips/status-chips.state';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import { mustStop } from '../../shared/write-command.util';
import { ChannelOrderActions, OrderRunning } from './channel-order.actions';
import { CHANNEL_ORDER_PAGE_SIZE, CHANNEL_ORDER_PAGE_SIZES, CHANNEL_ORDER_ROLE_ACTIONS } from './channel-order.model';
import type { ChannelOrderDTO, ChannelOrderPerms, ChannelOrderStatusDTO } from './channel-order.model';
import { ChannelOrderService } from './channel-order.service';
import { STATUS_FILTER_ORDER, STATUS_ORDER, TYPE_ORDER, canPullNow } from './channel-order.util';
import { ChannelOrderDetailComponent } from './detail/channel-order-detail.component';
import { ChannelOrderCellComponent } from './parts/channel-order-cell.component';
import { channelOrderColumns, channelOrderRowActions } from './parts/channel-order.columns';
import { ChannelOrderLastPullComponent, ChannelOrderNoticeComponent } from './parts/channel-order-notice.component';

@Component({
  selector: 'app-channel-order',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, ChannelOrderCellComponent, ChannelOrderNoticeComponent, ChannelOrderLastPullComponent],
  providers: [ChannelOrderService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-order.component.html',
})
export class ChannelOrderComponent extends BaseMainModuleComponent<ChannelOrderDTO, ChannelOrderService> implements OnInit {
  override moduleName = 'ChannelOrder';   // = id RoleController (Index / Detail / Pull / Handle / Overbook)
  override modulePrefix = 'channel-order';
  override tableColumnSettingKey = 'ChannelOrder';
  override pageSizeOptions = CHANNEL_ORDER_PAGE_SIZES;

  statusOptions: StatusOption[] = [];
  statusFilterOptions: StatusOption[] = [];
  typeOptions: { id: number; name: string }[] = [];
  sourceOptions: { id: string; name: string }[] = [];
  /** Tình trạng nhận đơn của khách sạn đang mở; null = chưa đọc được. */
  status: ChannelOrderStatusDTO | null = null;
  pulling = false;

  override columnConfigs: TableColumnConfig[] = channelOrderColumns({ status: () => this.statusFilterOptions, type: () => this.typeOptions, source: () => this.sourceOptions });

  private destroyed = false;
  /** Lượt đọc tình trạng: chỉ lượt mới nhất được ghi. */
  private statusTurn = 0;
  /** Lượt «Kéo ngay»: đổi khách sạn thì lượt cũ mất quyền ghi. */
  private pullTurn = 0;
  private shownHotel = this.roleContext.currentDepartment;
  private readonly destroyRef = inject(DestroyRef);
  private readonly surfaced = inject(SurfacedHttpErrors);
  private actions!: ChannelOrderActions;
  /** Đơn đang chạy một việc — chung với hộp chi tiết. */
  private readonly running = new OrderRunning();

  /** Gắn dịch vụ, bật hàng chip Trạng thái (GET Count cùng bộ lọc). */
  constructor(injector: Injector) {
    super(injector, ChannelOrderService);
    this.destroyRef.onDestroy(() => { this.destroyed = true; });
    this.initStatusChips({ param: 'status', multi: true, highlightMulti: true, order: [...STATUS_ORDER] }, () => this.statusOptions, (p) => this.service.count(p));
  }

  /** Cỡ trang mặc định 50 (máy chủ nhận tối đa 100). */
  protected override get defaultPageSize(): number { return CHANNEL_ORDER_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75): màn đã khai ở danh mục mà hành động chưa có RoleAction ⇒ khoá giả để nút tự ẩn. */
  override initGetRoleKey(): void {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of CHANNEL_ORDER_ROLE_ACTIONS) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng luồng việc trên đơn và nhãn ô lọc, chạy vòng đời lớp nền, đọc tình trạng nhận đơn. */
  override ngOnInit(): void {
    this.actions = new ChannelOrderActions({
      service: this.service, dialog: this.dialog, snack: this.gSnack, translate: this.translate, adapter: this.responseAdapter, surfaced: this.surfaced,
      destroyed: () => this.destroyed, department: () => this.roleContext.currentDepartment,
      done: () => this.refresh(), running: this.running,
    });
    this.destroyRef.onDestroy(this.running.onRelease(() => this.cdr.markForCheck()));
    this.buildOptions();
    super.ngOnInit();
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.buildOptions();
      this.searchPage();   // lượt nạp lại dựng lại nhãn chip theo ngôn ngữ mới
    });
    void this.loadStatus();
  }

  /** Đổi khách sạn: bỏ tình trạng, nguồn và bộ lọc của khách sạn cũ; vẫn khách sạn đó thì chỉ nạp lại. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    if (sameHotel(this.shownHotel, this.roleContext.currentDepartment)) { this.refresh(); return; }
    this.shownHotel = this.roleContext.currentDepartment;
    this.pullTurn++;
    this.pulling = false;
    this.status = null;
    this.sourceOptions = [];
    this.listData = [];
    this.setDefaultFind();
    void this.loadStatus();
  }

  /** Nạp lại danh sách (giữ trang, giữ dòng cũ tới khi dòng mới về) và tình trạng nhận đơn. */
  refresh(): void {
    if (this.destroyed) return;
    this.searchPage();
    void this.loadStatus();
  }

  /** Nút đầu trang: Kéo ngay · Tải lại · Xoá lọc · Trợ giúp. */
  get pageActions() {
    const t = (key: string) => this.translate.instant(`channel-order.${key}`);
    return [
      pageBtn('cloud_download', t('pullNow'), () => void this.pullNow(), {
        primary: true, role: this.roleKey['Pull'], loading: this.pulling, disabled: this.pulling || !canPullNow(this.status),
      }),
      { label: t('reload'), icon: 'refresh', readSafe: true, click: () => this.refresh() },
      { label: t('clearFilter'), icon: 'filter_alt_off', readSafe: true, click: () => this.setDefaultFind() },
      this.baseHelpAction,
    ];
  }

  /** Quyền của người đang xem trên từng việc. */
  get perms(): ChannelOrderPerms {
    return { detail: this.hasRole(this.roleKey['Detail']), handle: this.hasRole(this.roleKey['Handle']), overbook: this.hasRole(this.roleKey['Overbook']) };
  }

  /** Hành động dòng (khối dùng chung với bản mẫu). */
  get rowActions() {
    return channelOrderRowActions((key) => this.translate.instant(key), this.perms, {
      view: (row) => this.openDetail(row),
      retry: (row) => void this.actions.retry(row),
      overbook: (row) => this.actions.overbook(row),
      markHandled: (row) => this.actions.markHandled(row),
      ignore: (row) => this.actions.ignore(row),
    }, (id) => this.running.has(id));
  }

  readonly runSearch = (): void => this.search();
  /** Khoá tham số của ô lọc cột. */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }
  /** Ghi giá trị ô lọc cột vào tham số tìm. */
  setFindValue(column: any, value: unknown): void { this.params[this.findKey(column)] = value; }

  /** Mở hộp chi tiết đơn (quyền Detail); hộp báo đổi thì nạp lại. */
  openDetail(row: ChannelOrderDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(ChannelOrderDetailComponent, { id: row.id }, 'dialog-2xl', () => undefined, { onChanged: () => this.refresh(), listGone: () => this.destroyed, running: this.running }, { disableClose: false });
  }

  /** «Kéo ngay»: máy chủ trả khi kéo xong; đang có lượt khác thì trả câu của máy chủ. */
  async pullNow(): Promise<void> {
    if (this.pulling || !this.hasRole(this.roleKey['Pull'])) return;
    const hotel = this.roleContext.currentDepartment;
    const turn = ++this.pullTurn;
    const stale = () => mustStop(this.destroyed, hotel, this.roleContext.currentDepartment) || turn !== this.pullTurn;
    this.pulling = true;
    this.cdr.markForCheck();
    try {
      const res = await firstValueFrom(this.service.pullNow());
      if (stale()) return;
      const verdict = this.responseAdapter.mutation(res);
      const data = res?.data;
      if (!verdict.ok) this.gSnack.warn({ title: verdict.message || this.translate.instant('channel-order.actionFailed') });
      else if (data?.busy) this.gSnack.info({ title: verdict.message ?? '' });
      else this.gSnack.success({ title: this.translate.instant('channel-order.pulled', { n: data?.newOrders ?? 0 }) });
    } catch (err) {
      if (stale()) return;
      if (!this.surfaced.consume(err)) this.gSnack.warn({ title: this.translate.instant('channel-order.actionFailed') });
    }
    this.pulling = false;
    this.refresh();
    this.cdr.markForCheck();
  }

  /** Đọc tình trạng nhận đơn và nguồn cho ô lọc; lỗi thì giữ bản đang hiện. */
  private async loadStatus(): Promise<void> {
    const hotel = this.roleContext.currentDepartment;
    const turn = ++this.statusTurn;
    try {
      const res = await firstValueFrom(this.service.status());
      if (mustStop(this.destroyed, hotel, this.roleContext.currentDepartment) || turn !== this.statusTurn) return;
      if (!res?.status || !res.data) return;
      this.status = res.data;
      this.sourceOptions = res.data.sources.map((name) => ({ id: name, name }));
    } catch {
      return;
    }
    this.cdr.markForCheck();
  }

  /** Dịch danh mục chip / ô lọc Trạng thái và Loại. */
  private buildOptions(): void {
    const t = (key: string) => this.translate.instant(`channel-order.${key}`);
    this.statusOptions = STATUS_ORDER.map((id) => ({ id, name: t(`statuses.${id}`) }));
    this.statusFilterOptions = STATUS_FILTER_ORDER.map((id) => ({ id, name: t(`statuses.${id}`) }));
    this.typeOptions = TYPE_ORDER.map((id) => ({ id, name: t(`types.${id}`) }));
  }
}
