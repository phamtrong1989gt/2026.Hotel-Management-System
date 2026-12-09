// ticket-price-early-late.component.ts — M1 «Danh sách tiêu đề phụ phí đến sớm và về muộn» (screens.yaml TicketPriceEarlyLateList, type: list) — gen bởi fe-developer, biến thể list-chips (cột bool `isActive` ⇒ chip bản BOOL) + hàng loạt.
// Route FE `ticket-price-early-late` = RouterLink SSO (script sso-085). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-27). Menu «Hành động (N)»: Ngừng hoạt động (quyền Edit, KHÔNG hỏi xác nhận — R-04-03-45 tắt không điều kiện)
// · Xoá hàng loạt (quyền Delete, hộp xác nhận + kết quả từng dòng của LÕI — R-04-03-46). KHÔNG «Bật» hàng loạt. KHÔNG nút xoá ở dòng (xoá một tiêu đề = nút Xoá ở chân hộp M2).
// Tìm ở TIÊU ĐỀ CỘT: Tên, Loại phòng, Nhóm nguồn khách (chọn qua API có phạm vi khách sạn), Hoạt động (UI-04-03-1). Sắp mặc định Id giảm dần do máy chủ (R-04-03-25).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, editRow, bulkBtn, deleteBulk,
  cellName, cellText, cellStatus, cellUser, cellCreatedDate, cellUpdatedDate, findText, findBool, findSelectApi,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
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
    col('isActive', { cell: cellStatus('active'), find: findBool() }),   // UL27 / L10: cột cờ KHÔNG khai độ rộng — lõi tự tính (A-142)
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

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; thao tác hàng loạt bắt đầu ở lượt cũ (hộp xác nhận, «thử lại» của lô) không được ghi (A-140 C7 / A-142, lessons #25). */
  private hotelTurn = 0;

  /**
   * Đổi tài khoản / vai trò (A-10, A-83; khuôn floor — A-142). Chỉ xử lý `account`. Cùng đơn vị ⇒ tải lại lưới, GIỮ bộ lọc. Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số
   * + số đếm chip của khách sạn cũ rồi xoá bộ lọc cũ (ô Loại phòng / Nhóm mang Id của khách sạn cũ) và tải lại. Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange) {
    if (change.kind !== 'account') return;
    this.reloadForHotel();
  }

  /** Gắn service vào lớp nền rồi bật hàng chip theo cờ Hoạt động (bản BOOL: tham số `isActive`, chọn đơn). */
  constructor(injector: Injector) {
    super(injector, TicketPriceEarlyLateService);
    this.startStatusChips();
  }

  /** Bật / dựng lại hàng chip theo cờ Hoạt động (bản BOOL: tham số `isActive`, chọn đơn) — gọi lúc dựng màn và khi đổi khách sạn (bỏ số đếm của khách sạn cũ). */
  private startStatusChips(): void {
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

  /** Lưới sau khi đổi ngữ cảnh: cùng đơn vị ⇒ tải lại, giữ bộ lọc; đơn vị khác ⇒ tăng lượt, bỏ dữ liệu + lựa chọn của khách sạn cũ, xoá bộ lọc và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay). */
  private reloadForHotel(): void {
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.search();
      return;
    }
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `ticket-price-early-late.hotelChanged` rồi không gọi gì (nguồn rỗng — khuôn floor, review Room 2026-12-02 mục 3).
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('ticket-price-early-late.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Ngừng hoạt động các dòng đã chọn (POST /BatchDeactivate): kết quả từng dòng qua `runBulk` của lớp nền; không có dòng ⇒ không làm gì. */
  bulkDeactivate() {
    const ids = this.selection.selected.map((x: TicketPriceEALCheckInDTO) => x.id);
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('ticket-price-early-late.bulkDeactivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchDeactivate(rows)));   // «thử lại» sau khi đổi khách sạn ⇒ không gửi
  }
}
