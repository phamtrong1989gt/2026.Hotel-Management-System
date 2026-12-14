// partner-receipt.component.ts — M1 «Danh sách công nợ đối tác» (list mức khách sạn; F-08-11, R-08-11-5 / 42; UI-08-11-1/2/3). Route `partner-receipt` = RouterLink của adm.RoleController PartnerReceipt (script sso-103).
// Chip «Còn nợ» (mặc định) / «Hết nợ» / «Tất cả» + Xuất Excel theo bộ lọc đang chọn.
// Lưới: Mã · Tên (nhận phần rộng còn lại) · Công nợ còn lại · bốn cột tuổi nợ; Trạng thái / Dư chưa phân bổ ẩn mặc định (đối tác ngừng sử dụng có biểu tượng cạnh tên). Ô tìm ở tiêu đề cột Mã / Tên (L4, hàng lọc của lõi);
// «Bộ lọc nâng cao», Tải lại, Cấu hình cột do lõi vẽ (L9). Sắp mặc định công nợ giảm dần (máy chủ). Tác vụ dòng: Xem (mở M2). Bấm đúp mở M2.
// KHÔNG Thêm, không chọn dòng / hàng loạt.
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, colStatus, rowBtn, exportBtn, cellText, cellName, findText } from '@ui/base/base-main-module.component';
import type { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import { PR_DEBT_STATE, PR_DEBT_STATE_PARAM, PR_PAGE_SIZE, PR_ROLE_ACTIONS, PartnerDebtItemDTO } from './partner-receipt.model';
import { PartnerReceiptService } from './partner-receipt.service';
import { failClosedRoleKeys } from './partner-receipt.util';
import { PartnerReceiptDebtComponent } from './debt/partner-receipt-debt.component';

@Component({
  selector: 'app-partner-receipt',
  templateUrl: './partner-receipt.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [PartnerReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerReceiptComponent extends BaseMainModuleComponent<PartnerDebtItemDTO, PartnerReceiptService> {
  override moduleName = 'PartnerReceipt';               // = id adm.RoleController đăng ký ở SSO (script sso-103)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'partner-receipt';            // kebab = khoá i18n gốc = tên thư mục

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('code', { codeLength: 19, sticky: true,cell: cellText('strong'), find: findText() }),
    col('name', { cell: cellName(), find: findText() }),   // không khai width: cột này nhận phần dư, cột hành động giữ đúng cỡ
    { ...colStatus(), isSortable: false, visible: false },   // ẩn mặc định; nhãn trạng thái + ô lọc Có / Không do lõi vẽ (L10)
    col('debt', { width: '150px', align: 'right', cell: cellText() }),
    col('unallocated', { width: '170px', align: 'right', cell: cellText(), hidden: true }),
    col('age0To30', { width: '110px', sortable: false, align: 'right', cell: cellText() }),
    col('age31To60', { width: '110px', sortable: false, align: 'right', cell: cellText() }),
    col('age61To90', { width: '110px', sortable: false, align: 'right', cell: cellText() }),
    col('ageOver90', { width: '124px', sortable: false, align: 'right', cell: cellText() }),
    colAction(),
  ];

  /** Khách sạn của danh sách đang hiện: chỉ khi nó đổi mới bỏ bộ lọc / chip. */
  private listHotel = this.roleContext.currentDepartment;

  /** Chip mặc định không tính là «đang lọc». */
  protected override filterIgnoreKeys: string[] = [PR_DEBT_STATE_PARAM];

  /** Khởi tạo màn với dịch vụ thu công nợ và hàng chip công nợ. */
  constructor(injector: Injector) {
    super(injector, PartnerReceiptService);
    this.initStatusChips({ param: PR_DEBT_STATE_PARAM }, () => this.debtStateOptions(), (p) => this.service.count(p));
  }

  /** Mở màn không kèm chip trên địa chỉ trang ⇒ «Còn nợ». */
  override initParams(): void {
    const p = this.params as Record<string, unknown>;
    if (p[PR_DEBT_STATE_PARAM] === undefined) p[PR_DEBT_STATE_PARAM] = PR_DEBT_STATE.Owing;
  }

  /** «Xóa bộ lọc» đưa về đúng trạng thái mở màn (chip «Còn nợ»). */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize, [PR_DEBT_STATE_PARAM]: PR_DEBT_STATE.Owing };
    this.search();
  }

  /** Câu của vùng rỗng khi không có bộ lọc nào ngoài chip. */
  get emptyTitle(): string {
    const state = Number((this.params as Record<string, unknown>)[PR_DEBT_STATE_PARAM]);
    return state === PR_DEBT_STATE.Owing ? 'partner-receipt.empty' : state === PR_DEBT_STATE.Settled ? 'partner-receipt.emptySettled' : 'partner-receipt.emptyAll';
  }

  /** Hai chip công nợ («Tất cả» do lõi thêm). */
  private debtStateOptions(): StatusOption[] {
    return [
      { id: PR_DEBT_STATE.Owing, name: this.translate.instant('partner-receipt.debtState.owing') },
      { id: PR_DEBT_STATE.Settled, name: this.translate.instant('partner-receipt.debtState.settled') },
    ];
  }

  /** Cỡ trang mặc định (50, máy chủ kẹp tối đa 100 — DC-14). */
  protected override get defaultPageSize(): number { return PR_PAGE_SIZE; }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, PR_ROLE_ACTIONS);
  }

  /**
   * Ngữ cảnh đổi ⇒ tải lại lưới. Lõi phát `account` mỗi khi nạp lại thông tin tài khoản, kể cả vẫn khách sạn đó ⇒ chỉ ĐỔI KHÁCH SẠN mới bỏ bộ lọc / chip và về trang 1
   * (danh sách khách sạn cũ không còn đúng, lessons #25); cùng khách sạn thì giữ bộ lọc và trang đang xem.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') { this.search(); return; }
    const hotel = this.roleContext.currentDepartment;
    const moved = !sameHotel(this.listHotel, hotel);
    this.listHotel = hotel;
    if (moved) this.setDefaultFind();
    else this.searchPage();
  }

  /** Số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '0' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nút trên đầu trang: Xuất Excel (quyền Export) + nút chuẩn của khung (đã có Tải lại) + trợ giúp; KHÔNG Thêm. */
  get pageActions() {
    return [
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động dòng: Xem (mở M2). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: PartnerDebtItemDTO) => this.openDebt(el), {
        label: this.translate.instant('partner-receipt.view'), tooltip: this.translate.instant('partner-receipt.view'), role: this.roleKey.Index, out: true,
      }),
    ];
  }

  /** Mở M2 «Hộp công nợ của đối tác» (dialog-xl); đóng hộp ⇒ nạp lại danh sách (công nợ có thể đã đổi). */
  openDebt(row: PartnerDebtItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Index)) return;
    const ref = this.dialog.open(PartnerReceiptDebtComponent, {
      data: { dto: row, partnerId: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey },
      autoFocus: false, panelClass: ['dialog-xl'],
    });
    ref.afterClosed().subscribe(() => this.search());
  }
}
