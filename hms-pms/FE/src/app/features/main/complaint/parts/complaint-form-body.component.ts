// parts/complaint-form-body.component.ts — THÂN hộp «Ghi / Sửa khiếu nại» (chỉ Input; F-13-01 M1). Thứ tự gõ: Phòng / đơn → tóm tắt đơn → Loại | Mức độ → Mô tả → Phòng liên quan (ít dùng, cuối).
// Bản mẫu dev chốt 2026-12-11 (chuyển từ features/sample/complaint). Ghép từ doc-v3: golden/golden-form-dialog · ct-select/ct-field-select-api ·
// dialog-parts/dialog-parts-summary-band (khuôn ô tóm tắt `g-band-items`). «Phòng / đơn» tìm ở máy chủ (`ReservationOptions`; chưa gõ thì liệt kê đơn đang ở). Lỗi nằm TRÊN ô (lõi), không tự vẽ.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';

/** Một ô của dải tóm tắt đơn đã chọn (chưa chọn đơn thì giá trị «—», chiều cao không đổi). */
export interface ComplaintStaySummary { label: string; value: string }

@Component({
  selector: 'app-complaint-form-body',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="g-fg" [formGroup]="form()">
      <div class="g-form-row g-form-row--1">
        <ct-field type="select-api" [options]="options()['reservationId']" [apiUrl]="apiUrl()" nameField="name" [selectedLabel]="selectedLabel()" [loadInitial]="true" placeholder="base.choose"
          [labelTooltip]="'complaint.form.roomOrReservationTip' | translate" [note]="locked() ? ('complaint.form.reservationLocked' | translate) : ''" />
      </div>
      <div class="g-card g-card--compact" role="group" [attr.aria-label]="'complaint.form.stayInfo' | translate">
        <div class="g-band-items">
          @for (item of summary(); track item.label) {
            <div class="g-band-item">
              <span class="g-band-item__label">{{ item.label | translate }}</span>
              <span class="g-band-item__value" [attr.title]="item.value">{{ item.value }}</span>
            </div>
          }
        </div>
      </div>
      <div class="g-form-row g-form-row--2">
        <ct-field type="select" [options]="options()['complaintCategoryId']" [dataSource]="categories()" valueField="id" nameField="name" [isNumber]="true" />
        <ct-field type="select" [options]="options()['severity']" [dataSource]="severities()" valueField="id" nameField="name" [isNumber]="true" />
      </div>
      <div class="g-form-row g-form-row--1">
        <ct-field type="textarea" [options]="options()['description']" [rows]="3" [note]="('complaint.form.noIdHint' | translate) + ' · ' + descriptionLength() + '/2000'" />
      </div>
      <div class="g-form-row g-form-row--2">
        <ct-field type="select" [options]="options()['reservationRoomId']" [dataSource]="rooms()" valueField="id" nameField="name" [isNumber]="true" />
      </div>
    </div>
  `,
})
export class ComplaintFormBodyComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  /** Đường dẫn đầy đủ của ô «Phòng / đơn». */
  readonly apiUrl = input.required<string>();
  /** Chữ của đơn đang chọn khi danh sách gợi ý chưa có nó (hộp Sửa). */
  readonly selectedLabel = input<string | null>(null);
  readonly summary = input.required<ComplaintStaySummary[]>();
  readonly categories = input.required<{ id: number; name: string }[]>();
  readonly severities = input.required<{ id: number; name: string }[]>();
  readonly rooms = input.required<{ id: number; name: string }[]>();
  readonly locked = input(false);
  readonly descriptionLength = input(0);
}
