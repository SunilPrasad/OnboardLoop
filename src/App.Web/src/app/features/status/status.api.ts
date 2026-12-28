import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { GetStatusResponse } from './status.models';

@Injectable({ providedIn: 'root' })
export class StatusApi {
  private readonly http = inject(HttpClient);

  getStatus(): Observable<GetStatusResponse> {
    return this.http.get<GetStatusResponse>('/api/status');
  }
}
