import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { StatusPageComponent } from './status-page.component';

describe('StatusPageComponent', () => {
  let fixture: ComponentFixture<StatusPageComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(StatusPageComponent);
    http = TestBed.inject(HttpTestingController);
  });

  async function shownMessage(): Promise<string> {
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).querySelector('p')?.textContent ?? '';
  }

  it('says everything is running when the database is reachable', async () => {
    http.expectOne('/api/status').flush({ isDatabaseReachable: true });

    expect(await shownMessage()).toBe('The API and the database are running.');
  });

  it('names the database when only the database is down', async () => {
    http.expectOne('/api/status').flush({ isDatabaseReachable: false });

    expect(await shownMessage()).toContain('cannot reach the database');
  });

  it('says the API cannot be reached when the call fails', async () => {
    http.expectOne('/api/status').error(new ProgressEvent('error'));

    expect(await shownMessage()).toBe('The API cannot be reached.');
  });
});
