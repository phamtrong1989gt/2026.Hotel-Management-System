import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  ApplyCopyDayPriceCommand, ApplyDayPriceCommand, CopyDayPricePreviewCommand, DayPriceContextCommand, DayPriceCopyPreviewDTO,
  DayPriceGridDTO, DayPriceGridRowDTO, DayPriceOptionsDTO, DayPriceWriteResultDTO, DeleteDayPriceCommand,
} from './ticket-price-for-day.model';

/** Gọi api/main/TicketPriceForDay. Không CRUD theo Id: mọi lệnh theo ngữ cảnh / tham số. Đọc bằng POST (Grid, CopyPreview) đi pipe ghi để KHÔNG tự gửi lại. */
@Injectable()
export class TicketPriceForDayService extends BaseCrudService<DayPriceGridRowDTO, DayPriceContextCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/TicketPriceForDay');
  }

  /** Đọc loại phòng và nhóm nguồn khách đang Sử dụng. */
  options(): Observable<ApiResponseData<DayPriceOptionsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<DayPriceOptionsDTO>>(this.url + '/Options'));
  }

  /** Đọc lưới giá của một ngữ cảnh. */
  grid(command: DayPriceContextCommand): Observable<ApiResponseData<DayPriceGridDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<DayPriceGridDTO>>(this.url + '/Grid', command));
  }

  /** Ghi các ô giá đã đánh dấu. */
  apply(command: ApplyDayPriceCommand): Observable<ApiResponseData<DayPriceWriteResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<DayPriceWriteResultDTO>>(this.url + '/Apply', command));
  }

  /** Xoá giá theo ngữ cảnh và thứ đã tick. */
  deletePrices(command: DeleteDayPriceCommand): Observable<ApiResponseData<DayPriceWriteResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<DayPriceWriteResultDTO>>(this.url + '/DeletePrices', command));
  }

  /** Xem trước sao chép giá (không ghi). */
  copyPreview(command: CopyDayPricePreviewCommand): Observable<ApiResponseData<DayPriceCopyPreviewDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<DayPriceCopyPreviewDTO>>(this.url + '/CopyPreview', command));
  }

  /** Áp dụng sao chép giá đúng bảng đã xem trước. */
  copyApply(command: ApplyCopyDayPriceCommand): Observable<ApiResponseData<DayPriceWriteResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<DayPriceWriteResultDTO>>(this.url + '/CopyApply', command));
  }
}
