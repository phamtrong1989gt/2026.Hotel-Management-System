// hotel-form.dialog.sample.component.ts — BẢN MẪU hộp «Thêm / Sửa khách sạn» quanh khối thật `app-hotel-form-tabs`. Lưu là giả; ô và khoảng giá trị giống hộp đang chạy để thử dấu «thiếu / sai» và nhảy tới nhóm lỗi.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, inject } from '@angular/core';
import { FormBuilder, FormGroup, ValidatorFn, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom, of } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import type { InvalidFieldInfo } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { sectionIdOfElement } from '@ui/form-sections';
import { SharedModule } from '@ui/shared.module';
import { HOTEL_DEFAULTS, HOTEL_TIME_PATTERN, HotelDTO } from '../../main/hotel/hotel.model';
import { HotelFormTabsComponent, HotelRateFields } from '../../main/hotel/parts/hotel-form-tabs.component';
import { HOTEL_GROUPS, HotelGroupId, groupOfField } from '../../main/hotel/parts/hotel-groups';
import { SAMPLE_BAR, SAMPLE_CHARGES, SAMPLE_DEPARTMENTS, SAMPLE_TAXES } from './hotel.sample-data';

export interface HotelFormSampleData {
  command: { id: number } | null;
  /** Vắng = Thêm. */
  hotel: HotelDTO | null;
  group: HotelGroupId;
  /** Ca bản mẫu: mở ra đã có ô trống bắt buộc và ô sai ở nhóm khác. */
  broken?: boolean;
}

/** Đơn vị hiện ở cuối ô số — như hộp đang chạy. */
const UNITS: Readonly<Record<string, string>> = {
  minutesBlock: 'minute', maxRoomsPerReservation: 'room', guestImportFileRetentionHours: 'hour', cleaningBufferMinutes: 'minute', dataScanMaxDays: 'day',
};

@Component({
  selector: 'app-hotel-form-dialog-sample',
  standalone: true,
  imports: [SharedModule, HotelFormTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './hotel-form.dialog.sample.component.html',
})
export class HotelFormDialogSampleComponent {
  readonly data = inject<HotelFormSampleData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<HotelFormDialogSampleComponent>);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly fb = inject(FormBuilder);
  private readonly common = inject(AppCommonService);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly isCreate = !this.data.hotel;
  readonly title: string = this.data.hotel ? `${this.data.hotel.code} – ${this.data.hotel.name}` : this.translate.instant('hotel.modal-create');
  group: HotelGroupId = this.data.group;

  readonly form: FormGroup = this.buildForm();
  readonly channelForm = this.fb.group({ channelSyncEnabled: [{ value: this.data.hotel?.channelSyncEnabled === true, disabled: this.data.hotel?.channelSyncEnabled !== true }] });
  readonly options = this.common.getAllControlOptions(this.form, 'hotel') as Record<string, ControlOptions>;
  readonly channelOptions = this.common.getAllControlOptions(this.channelForm, 'hotel') as Record<string, ControlOptions>;
  readonly departments = of(SAMPLE_DEPARTMENTS);
  readonly rates: HotelRateFields = { charges: SAMPLE_CHARGES, taxes: SAMPLE_TAXES, chargeNote: 'hotel.note.rateCharge', taxNote: 'hotel.note.rateTax' };

  constructor() {
    for (const [name, unit] of Object.entries(UNITS)) this.options[name] = new ControlOptions({ ...this.options[name], suffixText: this.translate.instant('hotel.unit.' + unit) });
    if (this.data.broken) {
      this.form.patchValue({ taxCode: '', maxRoomsPerReservation: 900 });
      this.form.get('maxRoomsPerReservation')?.markAsTouched();
    }
  }

  private buildForm(): FormGroup {
    const h = this.data.hotel;
    const text = (max: number): ValidatorFn[] => [Validators.maxLength(max)];
    const must = (max: number): ValidatorFn[] => [Validators.required, notBlank, Validators.maxLength(max)];
    const range = (min: number, max: number): ValidatorFn[] => [Validators.min(min), Validators.max(max), patternWithMessage(/^-?\d+$/, 'hotel.integerOnly')];
    const time = [Validators.required, notBlank, patternWithMessage(HOTEL_TIME_PATTERN, 'hotel.timeFormat')];
    const rules: Record<string, ValidatorFn[]> = {
      code: must(50), name: must(200), taxCode: must(50), status: [], phone: text(20), fax: text(100), email: text(100), address: text(1000),
      settingCheckInTime: time, settingCheckOutTime: time, minutesBlock: [Validators.required, ...range(0, 60)],
      companyName: text(200), companyReportTitle1: text(200), companyReportTitle2: text(200), logoImage: [],
      maxRoomsPerReservation: range(1, 500), checkInUndoWithinMinutes: range(1, 1440), guestImportFileRetentionHours: range(1, 72), bookingTerms: text(2000),
      cleaningBufferMinutes: range(0, 240), resetHousekeepingOnDayClose: [], compensationRequiresComplaint: [],
      reopenDayWithinHours: range(0, 8760), dataScanMaxDays: range(1, 366), gateCheckTimeoutSeconds: range(5, 120), gateRunTimeoutSeconds: range(5, 295), batchChunkSize: range(10, 100),
      defaultServiceCharge: [], defaultTaxRate: [],
    };
    const start: Record<string, unknown> = { ...HOTEL_DEFAULTS, status: true, ...(h ?? {}) };
    const form: FormGroup = this.fb.group(Object.fromEntries(Object.entries(rules).map(([name, validators]) => [name, [start[name] ?? null, validators]])));
    if (this.isCreate) form.addControl('initialBusinessDate', this.fb.control(new Date(), [Validators.required]));
    return form;
  }

  get codeChanged(): boolean {
    const code: unknown = this.form.get('code')?.value;
    return !this.isCreate && !!code && code !== this.data.hotel?.code;
  }

  pickDepartment(value: unknown): void {
    const code = typeof value === 'string' && value ? value : null;
    this.form.get('code')?.setValue(code);
    this.form.markAsDirty();
    const hit = SAMPLE_DEPARTMENTS.find((d) => d.code === code);
    if (hit && this.isCreate) this.form.get('name')?.setValue(hit.name);
  }

  /** Lưu khi còn ô sai: mở nhóm chứa ô đó trước khi luồng lưu của lõi cuộn tới. */
  beforeFocusInvalid(info: InvalidFieldInfo): void {
    const id = sectionIdOfElement(info.element, HOTEL_GROUPS.map((g) => g.id)) ?? groupOfField(info.path);
    if (!id) return;
    this.group = id as HotelGroupId;
    this.cdr.detectChanges();
  }

  readonly saveApi = () => {
    this.form.markAsPristine();
    return of({ status: true, message: SAMPLE_BAR.done });
  };

  /** «Lưu và thêm mới» của chân hộp: về giá trị mặc định và nhóm đầu. */
  afterResetForNext(): void {
    this.form.reset({ ...HOTEL_DEFAULTS, status: true, initialBusinessDate: new Date() });
    this.group = 'general';
  }

  readonly canClose = async (): Promise<boolean> => !this.form.dirty || firstValueFrom(confirmDiscard(this.dialog, this.translate));
  readonly closeFn = (): void => this.ref.close();
  readonly footerClose = (result?: unknown): void => {
    if (result) { this.ref.close(result); return; }
    void this.canClose().then((ok) => { if (ok) this.ref.close(); });
  };
}
