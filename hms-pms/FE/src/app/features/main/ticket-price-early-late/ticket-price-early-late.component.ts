// ticket-price-early-late.component.ts — M1 «Danh sách tiêu đề phụ phí đến sớm và về muộn» (screens.yaml TicketPriceEarlyLateList, type: list) — gen bởi fe-developer, biến thể list-chips (cột bool `isActive` ⇒ chip bản BOOL) + hàng loạt.
// Route FE `ticket-price-early-late` = RouterLink SSO (script sso-085). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-27). Menu «Hành động (N)»: Ngừng hoạt động (quyền Edit, KHÔNG hỏi xác nhận — R-04-03-45 tắt không điều kiện)
// · Xoá hàng loạt (quyền Delete, hộp xác nhận + kết quả từng dòng của LÕI — R-04-03-46). KHÔNG «Bật» hàng loạt. KHÔNG nút xoá ở dòng (xoá một tiêu đề = nút Xoá ở chân hộp M2).
// Tìm ở TIÊU ĐỀ CỘT: Tên, Loại phòng, Nhóm nguồn khách (chọn qua API có phạm vi khách sạn), Hoạt động (UI-04-03-1). Sắp mặc định Id giảm dần do máy chủ (R-04-03-25).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, editRow, bulkBtn, deleteBulk,
  cellName, cellText, cellStatus, cellUser, cellCreatedDate, cellUpdatedDate, findText, findBool, findSelectApi,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import {
  EAL_PAGE_SIZE, EAL_PARTNER_GROUP_FILTER_API, EAL_ROOM_TYPE_FILTER_API, TicketPriceEALCheckInDTO,
} from './ticket-price-early-late.model';
import { TicketPriceEarlyLateService } from './ticket-price-early-late.service';
import { TicketPriceEarlyLateEditComponent } from './edit/ticket-price-early-late-edit.component';

@Component({
  selector: 'app-ticket-price-early-late',
  templateUrl: './ticket-price-early-late.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [TicketPriceEarlyLateService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceEarlyLateComponent extends BaseMainModuleComponent<TicketPriceEALCheckInDTO, TicketPriceEarlyLateService> {
  override moduleName = 'TicketPriceEarlyLate';            // = id adm.RoleController đăng ký ở SSO (script sso-085) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'ticket-price-early-late';

  // Cột theo screens.yaml (M1): ô chọn · STT · Hoạt động · Tên · Loại phòng · Nhóm nguồn khách · Ngày tạo · Ngày sửa; Id / người tạo / người sửa ẩn mặc định.
  // KHÔNG ghim cột Tên: cột Hoạt động đứng trước nên cụm ghim bên trái không liền. Tên loại phòng / nhóm là chuỗi phẳng do máy chủ gắn, máy chủ không sắp theo chúng ⇒ tắt nút sắp.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('isActive', { width: '130px', cell: cellStatus('active'), find: findBool() }),
    col('name', { cell: cellName(), find: findText() }),
    col('roomTypeName', { width: '200px', sortable: false, cell: cellText(), find: findSelectApi(EAL_ROOM_TYPE_FILTER_API, { param: 'roomTypeId' }) }),
    col('partnerGroupName', { width: '220px', sortable: false, cell: cellText(), find: findSelectApi(EAL_PARTNER_GROUP_FILTER_API, { param: 'partnerGroupId' }) }),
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
    super(injector, TicketPriceEarlyLateService);
    this.initStatusChips({ param: 'isActive', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Danh mục chip tĩnh của cột bool (nhãn chung của khung — UI-04-03-2). */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('statusChips.flagOn') }, { id: 0, name: this.translate.instant('statusChips.flagOff') }];
  }

  /** Cỡ trang mặc định 50 (R-04-03-25). */
  protected override get defaultPageSize(): number { return EAL_PAGE_SIZE; }

  /** Nút đầu trang: Thêm mới · Lịch sử · trợ giúp. */
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Nút dòng: Sửa (bấm đúp cũng mở) · Lịch sử. */
  get rowActions() {
    return [
      editRow((el: TicketPriceEALCheckInDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      this.historyRowAction,
    ];
  }

  /** Menu hàng loạt: Ngừng hoạt động · Xoá (mục phá huỷ đặt cuối). */
  get bulkActions() {
    return [
      bulkBtn('toggle_off', this.translate.instant('ticket-price-early-late.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('ticket-price-early-late.bulkDelete') },
    ];
  }

  /** Tên dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả: tên tiêu đề. */
  protected override bulkItemName(item: any): string {
    return item?.name ?? item?.id;
  }

  /** Mở hộp tiêu đề (M2, dialog-xl): null = Thêm mới; đóng hộp thì lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: TicketPriceEALCheckInDTO | null) {
    super.openEditDialog(TicketPriceEarlyLateEditComponent, data, 'dialog-xl');
  }

  /** Ngừng hoạt động các dòng đã chọn (POST /BatchDeactivate): kết quả từng dòng qua `runBulk` của lớp nền; không có dòng ⇒ không làm gì. */
  bulkDeactivate() {
    const ids = this.selection.selected.map((x: TicketPriceEALCheckInDTO) => x.id);
    if (!ids.length) return;
    this.runBulk(this.translate.instant('ticket-price-early-late.bulkDeactivate'), ids, (rows) => this.service.batchDeactivate(rows));
  }
}
