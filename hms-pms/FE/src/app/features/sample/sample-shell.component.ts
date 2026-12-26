// sample-shell.component.ts — khung xem BẢN MẪU KHÔNG cần đăng nhập (`/sample/<màn>`, chỉ dev — khai ở PUBLIC_SAMPLE_ROUTES của sample.routes.ts, không nạp thẳng từ app.routes.ts).
// Khung thật (PagesComponent) gọi API cần phiên nên không dùng được; khung này giữ CÙNG lớp, bề rộng thanh bên và thanh trên để bố cục bản mẫu y như trong app.
import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { SettingsService } from '@core/services/settings.service';
import { SAMPLE_ROUTES } from './sample.routes';

@Component({
  selector: 'app-sample-shell',
  standalone: true,
  imports: [MatListModule, MatSidenavModule, MatToolbarModule, RouterLink, RouterLinkActive, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: '../pages.component.scss',
  template: `
    <mat-sidenav-container>
      <mat-sidenav opened mode="side" class="sidenav">
        <mat-nav-list>
          @for (screen of screens; track screen) {
            <a mat-list-item [routerLink]="['/sample', screen]" routerLinkActive #link="routerLinkActive" [activated]="link.isActive">{{ screen }}</a>
          }
        </mat-nav-list>
      </mat-sidenav>
      <mat-sidenav-content id="main">
        <mat-toolbar color="primary" class="px-2 app-toolbar">
          <span class="toolbar-title">PMS · Bản mẫu</span>
        </mat-toolbar>
        <div id="main-content" class="sidenav-content-inner">
          <router-outlet />
        </div>
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
})
export class SampleShellComponent implements OnInit {
  private readonly settings = inject(SettingsService).settings;

  readonly screens = SAMPLE_ROUTES.map((route) => route.path ?? '');

  ngOnInit(): void {
    // Không đi qua PagesComponent ⇒ tự hạ vòng quay toàn màn (lùi một microtask, tránh NG0100).
    queueMicrotask(() => { this.settings.loadingSpinner = false; });
  }
}
