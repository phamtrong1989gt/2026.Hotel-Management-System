// ticket-price-for-hour.component.ts — M1 «Danh sách tiêu đề giá giờ» (screens.yaml TicketPriceForHourList, type: list) — gen bởi fe-developer, biến thể list-chips (cột bool `isActive` ⇒ chip bản BOOL) + hàng loạt.
// Route FE `ticket-price-for-hour` = RouterLink SSO (script sso-084). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-27). Menu «Hành động (N)»: Ngừng hoạt động (quyền Edit, KHÔNG hỏi xác nhận — R-04-02-46 tắt không điều kiện)
// · Xoá hàng loạt (quyền Delete, hộp xác nhận + kết quả từng dòng của LÕI — R-04-02-47). KHÔNG «Bật» hàng loạt. KHÔNG nút xoá ở dòng (xoá một tiêu đề = nút Xoá ở chân hộp M2).
// Đầu trang thêm «Tham số giá giờ» (M8) và dải tóm tắt chỉ đọc đọc từ GetSetting (UI-04-02-6); đổi vai trò / khách sạn thì đọc lại.
// Tìm ở TIÊU ĐỀ CỘT: Tên, Loại phòng, Nhóm nguồn khách (chọn qua API có phạm vi khách sạn), Hoạt động (UI-04-02-1). Sắp mặc định Id giảm dần do máy chủ (R-04-02-24).

import { Component, Injector, ChangeDetectionStrategy, inject, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, pageBtn, editRow, bulkBtn, deleteBulk,
  cellName, cellText, cellStatus, cellUser, cellCreatedDate, cellUpdatedDate, findText, findBool, findSelectApi,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import {
  HOUR_PAGE_SIZE, HOUR_PARTNER_GROUP_FILTER_API, HOUR_ROOM_TYPE_FILTER_API, TicketPriceForHourDTO, TicketPriceHourSettingDTO,
} from './ticket-price-for-hour.model';
import { TicketPriceForHourService } from './ticket-price-for-hour.service';
import { settingSummary } from './ticket-price-for-hour.util';
import { TicketPriceForHourEditComponent } from './edit/ticket-price-for-hour-edit.component';
import { TicketPriceHourSettingComponent } from './setting/ticket-price-for-hour-setting.component';

@Component({
  selector: 'app-ticket-price-for-hour',
  templateUrl: './ticket-price-for-hour.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [TicketPriceForHourService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceForHourComponent extends BaseMainModuleComponent<TicketPriceForHourDTO, TicketPriceForHourService> {
  override moduleName = 'TicketPriceForHour';              // = id adm.RoleController đăng ký ở SSO (script sso-084) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'ticket-price-for-hour';

  private readonly destroy = inject(DestroyRef);

  /** Tham số giá giờ đang dùng; null = chưa đọc được (không hiện dải tóm tắt). */
  setting: TicketPriceHourSettingDTO | null = null;
  private settingSubscription?: Subscription;

  // Cột theo screens.yaml (M1): ô chọn · STT · Hoạt động · Tên · Loại phòng · Nhóm nguồn khách · Ngày tạo · Ngày sửa; Id / người tạo / người sửa ẩn mặc định.
  // KHÔNG ghim cột Tên: cột Hoạt động đứng trước nên cụm ghim bên trái không liền. Tên loại phòng / nhóm là chuỗi phẳng do máy chủ gắn, máy chủ không sắp theo chúng ⇒ tắt nút sắp.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('isActive', { width: '130px', cell: cellStatus('active'), find: findBool() }),
    col('name', { cell: cellName(), find: findText() }),
    col('roomTypeName', { width: '200px', sortable: false, cell: cellText(), find: findSelectApi(HOUR_ROOM_TYPE_FILTER_API, { param: 'roomTypeId' }) }),
    col('partnerGroupName', { width: '220px', sortable: false, cell: cellText(), find: findSelectApi(HOUR_PARTNER_GROUP_FILTER_API, { param: 'partnerGroupId' }) }),
    col('createdDate', { width: '150px', cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', cell: cellUpdatedDate() }),
    col('id', { width: '90px', hidden: true, cell: cellText() }),
    col('createdUserObject', { width: '160px', hidden: true, sortable: false, cell: cellUser('createdUserObject') }),
    col('updatedUserObject', { width: '160px', hidden: true, sortable: false, cell: cellUser('updatedUserObject') }),
    colAction(),
  ];

  /** FAIL-CLOSED quyền (RD-75): quyền spec khai mà DB chưa có RoleAction nhận khoá giả để nút không hiện cho mọi người. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Gắn service vào lớp nền rồi bật hàng chip theo cờ Hoạt động (bản BOOL: tham số `isActive`, chọn đơn). */
  constructor(injector: Injector) {
    super(injector, TicketPriceForHourService);
    this.initStatusChips({ param: 'isActive', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Khởi tạo của lớp nền rồi đọc tham số giá giờ cho dải tóm tắt. */
  override ngOnInit() {
    super.ngOnInit();
    this.loadSetting();
  }

  /** Đổi tài khoản / vai trò (khách sạn có thể khác) ⇒ bỏ tham số của khách sạn cũ và đọc lại (A-10). */
  protected override onContextChanged(change: ContextChange) {
    if (change.kind !== 'account') return;
    this.setting = null;
    this.loadSetting();
  }

  /** Danh mục chip tĩnh của cột bool (nhãn chung của khung — UI-04-02-2). */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('statusChips.flagOn') }, { id: 0, name: this.translate.instant('statusChips.flagOff') }];
  }

  /** Cỡ trang mặc định 50 (R-04-02-24). */
  protected override get defaultPageSize(): number { return HOUR_PAGE_SIZE; }

  /** Nút đầu trang: Thêm mới · Tham số giá giờ · Lịch sử · trợ giúp. */
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      pageBtn('tune', this.translate.instant('ticket-price-for-hour.settingButton'), () => this.openSetting(), { role: this.roleKey.Index }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Nút dòng: Sửa (bấm đúp cũng mở) · Lịch sử. */
  get rowActions() {
    return [
      editRow((el: TicketPriceForHourDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      this.historyRowAction,
    ];
  }

  /** Menu hàng loạt: Ngừng hoạt động · Xoá (mục phá huỷ đặt cuối). */
  get bulkActions() {
    return [
      bulkBtn('toggle_off', this.translate.instant('ticket-price-for-hour.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('ticket-price-for-hour.bulkDelete') },
    ];
  }

  /** Chữ của dải tóm tắt tham số; chuỗi rỗng khi chưa đọc được. */
  get summaryText(): string {
    const summary = settingSummary(this.setting);
    if (!summary) return '';
    return this.translate.instant('ticket-price-for-hour.summary.line', {
      mode: this.translate.instant(summary.modeKey),
      day: this.translate.instant(summary.dayKey, { n: summary.hours }),
    });
  }

  /** Đọc tham số đang dùng (cần quyền xem); lượt mới huỷ lượt cũ; không đọc được ⇒ ẩn dải (interceptor chung đã báo lỗi HTTP). */
  loadSetting(): void {
    this.settingSubscription?.unsubscribe();
    if (!this.hasRole(this.roleKey.Index)) return;
    this.settingSubscription = this.service.getSetting().pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next: (res) => {
        this.setting = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<TicketPriceHourSettingDTO>(res) ?? null : null;
        this.cdr.markForCheck();
      },
      error: () => { this.setting = null; this.cdr.markForCheck(); },
    });
  }

  /** Tên dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả: tên tiêu đề. */
  protected override bulkItemName(item: any): string {
    return item?.name ?? item?.id;
  }

  /** Mở hộp tiêu đề (M2, dialog-xl): null = Thêm mới; đóng hộp thì lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: TicketPriceForHourDTO | null) {
    super.openEditDialog(TicketPriceForHourEditComponent, data, 'dialog-xl');
  }

  /** Mở hộp tham số giá giờ (M8, dialog-md); hộp đóng THẾ NÀO cũng đọc lại dải tóm tắt (người khác có thể vừa đổi). `dto` rỗng để lớp nền của hộp gọi GetSetting. */
  openSetting(): void {
    this.openEditDialogAny(TicketPriceHourSettingComponent, {}, 'dialog-md', () => this.loadSetting());
  }

  /** Ngừng hoạt động các dòng đã chọn (POST /BatchDeactivate): kết quả từng dòng qua `runBulk` của lớp nền; không có dòng ⇒ không làm gì. */
  bulkDeactivate() {
    const ids = this.selection.selected.map((x: TicketPriceForHourDTO) => x.id);
    if (!ids.length) return;
    this.runBulk(this.translate.instant('ticket-price-for-hour.bulkDeactivate'), ids, (rows) => this.service.batchDeactivate(rows));
  }
}
