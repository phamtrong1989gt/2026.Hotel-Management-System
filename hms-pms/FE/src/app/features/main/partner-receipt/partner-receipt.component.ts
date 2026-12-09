// partner-receipt.component.ts — M1 «Danh sách công nợ đối tác» (list mức khách sạn; F-08-11, R-08-11-5 / 42; UI-08-11-1/2/3). Route `partner-receipt` = RouterLink của adm.RoleController PartnerReceipt (script sso-103).
// Lưới 6 cột hiện + 4 cột tuổi nợ ẩn mặc định; ô tìm ở tiêu đề cột Mã / Tên (L4); sắp mặc định công nợ giảm dần (máy chủ). Tác vụ dòng: Xem (mở M2). Bấm đúp mở M2.
// KHÔNG chip trạng thái, KHÔNG Xuất Excel, KHÔNG Thêm (UI-08-11-2, R-08-11-52); không chọn dòng / hàng loạt.
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellName, findText } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { PR_PAGE_SIZE, PR_ROLE_ACTIONS, PartnerDebtItemDTO } from './partner-receipt.model';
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
    col('code', { width: '190px', sticky: true, cell: cellText('strong'), find: { ...findText(), param: 'code' } }),   // Mã đối tác ≤ 50, dev chưa chốt N ⇒ 190px (như Zone)
    col('name', { width: '280px', cell: cellName(), find: { ...findText(), param: 'name' } }),
    col('status', { width: '150px', sortable: false, cell: cellText() }),
    col('debt', { width: '170px', cell: cellText() }),
    col('unallocated', { width: '170px', cell: cellText() }),
    col('age0To30', { width: '140px', sortable: false, cell: cellText(), hidden: true }),
    col('age31To60', { width: '140px', sortable: false, cell: cellText(), hidden: true }),
    col('age61To90', { width: '140px', sortable: false, cell: cellText(), hidden: true }),
    col('ageOver90', { width: '140px', sortable: false, cell: cellText(), hidden: true }),
    colAction(),
  ];

  /** Khởi tạo màn với dịch vụ thu công nợ. */
  constructor(injector: Injector) {
    super(injector, PartnerReceiptService);
  }

  /** Cỡ trang mặc định (50, máy chủ kẹp tối đa 100 — DC-14). */
  protected override get defaultPageSize(): number { return PR_PAGE_SIZE; }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, PR_ROLE_ACTIONS);
  }

  /** Đổi tài khoản / khách sạn: danh sách của khách sạn cũ không còn đúng ⇒ về trang 1 và tìm lại (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
  }

  readonly runSearch = (): void => this.search();

  /** Khoá tham số của ô lọc cột (ưu tiên `find.param` — lessons #23). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '0' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nút trên đầu trang: Tải lại + nút chuẩn của khung + trợ giúp (KHÔNG Thêm / Xuất Excel — UI-08-11-2). */
  get pageActions() {
    return [
      pageBtn('refresh', this.translate.instant('partner-receipt.refresh'), () => this.search(), { role: this.roleKey.Index, out: true, readSafe: true }),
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

  /** Mở M2 «Hộp công nợ của đối tác» (fullscreen); đóng hộp ⇒ nạp lại danh sách (công nợ có thể đã đổi). */
  openDebt(row: PartnerDebtItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Index)) return;
    const ref = this.dialog.open(PartnerReceiptDebtComponent, {
      data: { dto: row, partnerId: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey },
      autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
    ref.afterClosed().subscribe(() => this.search());
  }
}
