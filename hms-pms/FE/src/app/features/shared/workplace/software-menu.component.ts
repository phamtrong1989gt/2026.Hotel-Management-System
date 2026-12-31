import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { TranslatePipe } from '@ngx-translate/core';
import { GButtonComponent } from '@ui/button/g-button.component';
import { SsoLinkedAppsMenuComponent } from '@modules/sso-client/linked-apps/linked-apps-menu.component';
import { SsoLinkedAppsService } from '@modules/sso-client/linked-apps/linked-apps.service';
import { RememberedLinkedAppsService } from './remembered-linked-apps.service';

/**
 * Nút «Phần mềm» (chỉ biểu tượng + chú thích, như lõi) ở thanh trên — dữ liệu, luật mở và điều kiện hiện đều của lõi (kế thừa), chỉ vẽ lại MỤC trong menu để tên phần mềm dài XUỐNG DÒNG.
 * TẠM ở app: mục của lõi thiếu lớp `g-menu-item--auto` nên bị ép cao 32px và cắt chữ; lõi thêm lớp đó thì xoá tệp này,
 * dùng lại `<app-sso-linked-apps-menu />` (chuyển `providers` dưới đây sang khung trang: nút hiện ngay theo danh sách đọc lần trước, không đẩy thanh trên).
 */
@Component({
  selector: 'app-pms-software-menu',
  imports: [MatIconModule, MatMenuModule, MatTooltipModule, TranslatePipe, GButtonComponent],
  providers: [{ provide: SsoLinkedAppsService, useClass: RememberedLinkedAppsService }],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (hasOther()) {
      <g-button iconOnly type="text" icon="apps" [ariaLabel]="'sso-client.linkedApps.menu' | translate"
                [matTooltip]="'sso-client.linkedApps.menu' | translate" [matMenuTriggerFor]="menu" />
    }
    <mat-menu #menu="matMenu" xPosition="before">
      @for (t of tiles(); track t.app.appId) {
        <button mat-menu-item type="button" class="g-menu-item--auto sla-item" [disabled]="t.kind === 'current' || t.kind === 'unavailable'" (click)="open(t)">
          <mat-icon aria-hidden="true">{{ t.icon }}</mat-icon>
          <span class="sla-item__name">{{ t.app.name }}@if (t.kind === 'current') { · {{ 'sso-client.linkedApps.current' | translate }} } @else if (t.kind === 'unavailable') { · {{ 'sso-client.linkedApps.notConnected' | translate }} }</span>
        </button>
      }
    </mat-menu>
  `,
  styleUrl: './software-menu.component.scss',
})
export class PmsSoftwareMenuComponent extends SsoLinkedAppsMenuComponent {}
