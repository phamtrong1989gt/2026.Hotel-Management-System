// setting/ticket-price-for-hour-setting.component.ts — M8 «Hộp tham số giá giờ» (screens.yaml TicketPriceHourSettingForm, form-dialog dialog-md, mode edit) + M9 «Cảnh báo sau lưu» (hộp thông báo một nút). Gen bởi fe-developer.
// Một dòng mỗi khách sạn (R-04-02-30): mở hộp thì lớp nền gọi GetSetting; chỉ có sửa, không thêm / xoá. Thân lưu LUÔN đủ hai trường.
// «Lưu tham số» khoá khi chưa đổi giá trị, giá trị chưa hợp lệ hoặc đang xử lý (R-04-02-31): chân hộp của lõi khoá theo `form.valid` nên «chưa đổi» là một lỗi mức form.
// ĐỔI KHÁCH SẠN khi hộp đang mở (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03; khuôn floor-edit, lessons #25): `hotelChanged` chặn Lưu + báo; thân lưu mang `hotelId` lúc mở để máy chủ từ chối thêm một lần
// và `expectedUpdatedDate` (mốc dòng tham số) — lệch ⇒ ERR-STATE ⇒ báo + nạp lại (thay «người ghi sau thắng»).
// ⚠️ ngOnInit KHÔNG `override`.

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, FormGroup, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import {
  HOUR_TO_DAY_MAX, HOUR_TO_DAY_MIN, TicketPriceHourSettingCommand, TicketPriceHourSettingDTO,
} from '../ticket-price-for-hour.model';
import { TicketPriceForHourService } from '../ticket-price-for-hour.service';
import {
  HourSettingValue, HourSettingWarningLine, HourTierModeOption, buildSettingPayload, buildSettingSaveBody, settingUnchangedError, settingWarningLines, tierModeOptions,
} from '../ticket-price-for-hour.util';
import { isStaleReply, sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-ticket-price-for-hour-setting',
  templateUrl: './ticket-price-for-hour-setting.component.html',
  imports: [SharedModule],
  providers: [TicketPriceForHourService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceHourSettingComponent
  extends BaseDialogModuleComponent<TicketPriceHourSettingDTO, TicketPriceHourSettingCommand, TicketPriceForHourService>
  implements OnInit {

  override modulePrefix = 'ticket-price-for-hour';

  /** Hai lựa chọn của ô «Cách chọn mốc» (dựng một lần khi mở hộp — tham chiếu ổn định). */
  tierModes: HourTierModeOption[] = [];

  /** Giá trị đang dùng đọc từ máy chủ; null = chưa đọc được (nút Lưu khoá). */
  private baseline: HourSettingValue | null = null;

  /** Dựng hộp: form hai ô (R-04-02-30/31) + lỗi mức form «chưa đổi». */
  constructor(
    dialogRef: MatDialogRef<TicketPriceHourSettingComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: TicketPriceHourSettingCommand | null; dto: TicketPriceHourSettingDTO | null; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string },
    injector: Injector,
  ) {
    super(injector, TicketPriceForHourService, dialogRef);
    this.form = this.fb.group({
      hourTierMode: [null, [Validators.required]],
      hourToDayAfterHours: [null, [rangeWithMessage(HOUR_TO_DAY_MIN, HOUR_TO_DAY_MAX, 'ticket-price-for-hour.toDayHoursInvalid'), patternWithMessage(/^-?\d+$/, 'ticket-price-for-hour.toDayHoursInvalid')]],
    }, { validators: [(group: AbstractControl) => settingUnchangedError(this.baseline, (group as FormGroup).getRawValue())] });   // FORM-REQ-NA: «chưa đổi» chỉ khoá nút Lưu (R-04-02-31), không phải luật bắt buộc nhập
  }

  /** Dựng lựa chọn rồi nhờ base nạp form bằng GetSetting; nạp xong chụp giá trị đang dùng. */
  ngOnInit() {
    this.tierModes = tierModeOptions(this.categoryData?.hourTierModes, {
      smallest: this.translate.instant('ticket-price-for-hour.setting.mode-0'),
      largest: this.translate.instant('ticket-price-for-hour.setting.mode-1'),
      defaultSuffix: this.translate.instant('ticket-price-for-hour.setting.defaultSuffix'),
    });
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => this.captureBaseline(rs),
      TicketPriceHourSettingCommand,
    );
  }

  /** Đọc tham số đang dùng của khách sạn (không theo Id — một dòng mỗi khách sạn). */
  override detailApi() {
    return this.service.getSetting();
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-142, lessons #25 — khuôn floor-edit) ─────────────────────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh lưu (tham số đang hiện thuộc khách sạn cũ — trước đây SaveSetting ghi vào khách sạn MỚI); người dùng đóng hộp rồi mở lại. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('ticket-price-for-hour.hotelChanged'));
  }

  /** Lưu: khách sạn đã đổi ⇒ chặn + báo; form hợp lệ (đã đổi) ⇒ `saveSetting`. */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveSetting();
  };

  /** Chụp giá trị đang dùng sau khi nạp THÀNH CÔNG rồi kiểm lại form; nạp hỏng ⇒ giữ khoá nút. */
  private captureBaseline(rs: unknown): void {
    this.baseline = this.responseAdapter.mutation(rs).ok ? buildSettingPayload(this.form.getRawValue()) : null;
    this.form.updateValueAndValidity();
    this.cdr.markForCheck();
  }

  /** PUT hai tham số; thành công và có cảnh báo mềm ⇒ hiện M9 rồi mới trả phong bì cho footer đóng hộp; lỗi ⇒ trả phong bì để giữ hộp và đặt lỗi dưới ô. */
  private async saveSetting(): Promise<any> {
    const res = await firstValueFrom(this.service.saveSetting(buildSettingSaveBody(this.form.getRawValue(), this.data?.dto)));
    if (isStaleReply(this.responseAdapter.mutation(res))) return this.reloadAfterStale(res);
    if (!this.responseAdapter.mutation(res).ok) return res;
    const saved = this.responseAdapter.payload<TicketPriceHourSettingDTO>(res);
    const lines = settingWarningLines(saved?.warnings);
    if (lines.length) await this.showWarnings(lines);
    return res;
  }

  /**
   * ERR-STATE (A-142): người khác vừa lưu tham số sau lúc mở hộp ⇒ toast câu của máy chủ, NẠP LẠI tham số mới nhất (GetSetting — mốc mới vào `data.dto`, chụp lại giá trị đang dùng)
   * và trả null (footer không toast «đã lưu», không đóng). Tham số: `res` phong bì của SaveSetting. Tác dụng phụ: GET GetSetting.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback ⇒ captureBaseline)
    this.cdr.markForCheck();
    return null;
  }

  /** M9 «Đã lưu tham số. Lưu ý:» — hộp thông báo chỉ có nút «Đóng» (không chặn, R-04-02-33). */
  private async showWarnings(lines: HourSettingWarningLine[]): Promise<void> {
    const text = lines.map((line) => ('text' in line ? line.text : this.translate.instant(line.key, line.params)));
    const data: ConfirmationDialogData = {
      title: this.translate.instant('ticket-price-for-hour.warning.title'),
      message: text.join('\n'),
      okLabel: this.translate.instant('ticket-price-for-hour.warning.close'),
      hideCancel: true,
      variant: 'warn',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    await firstValueFrom(ref.afterClosed());
  }
}
