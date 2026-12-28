import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of } from 'rxjs';
import { StatusApi } from './status.api';

const API_UNREACHABLE = 'The API cannot be reached.';

@Component({
  selector: 'app-status-page',
  templateUrl: './status-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusPageComponent {
  protected readonly message = toSignal(
    inject(StatusApi)
      .getStatus()
      .pipe(
        map((status) =>
          status.isDatabaseReachable
            ? 'The API and the database are running.'
            : 'The API is running, but it cannot reach the database.',
        ),
        catchError(() => of(API_UNREACHABLE)),
      ),
    { initialValue: 'Checking…' },
  );
}
