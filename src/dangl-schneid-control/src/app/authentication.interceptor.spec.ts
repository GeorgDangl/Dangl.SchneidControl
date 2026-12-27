import { HttpClient, provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { withInterceptors } from '@angular/common/http';
import { authenticationInterceptor } from './authentication.interceptor';
import { AuthenticationStateService } from './services/authentication-state.service';

describe('authenticationInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  let state: AuthenticationStateService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authenticationInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
    state = TestBed.inject(AuthenticationStateService);
  });

  afterEach(() => httpTesting.verify());

  it('adds antiforgery token to unsafe same-origin requests', () => {
    state.setSession({
      authenticationEnabled: true,
      isAuthenticated: true,
      canRead: true,
      canWrite: true,
      statsEnabled: false,
      antiforgeryToken: 'token',
    });

    http.post('/api/config/example', null).subscribe();

    const request = httpTesting.expectOne('/api/config/example');
    expect(request.request.headers.get('X-CSRF-TOKEN')).toBe('token');
    request.flush(null);
  });

  it('does not add antiforgery token to safe requests', () => {
    state.setSession({
      authenticationEnabled: true,
      isAuthenticated: true,
      canRead: true,
      canWrite: false,
      statsEnabled: false,
      antiforgeryToken: 'token',
    });

    http.get('/api/values/example').subscribe();

    const request = httpTesting.expectOne('/api/values/example');
    expect(request.request.headers.has('X-CSRF-TOKEN')).toBeFalse();
    request.flush(null);
  });

  it('notifies the session state about unauthorized responses', () => {
    const unauthorized = state.unauthorized$.value;
    http.get('/api/values/example').subscribe({ error: () => undefined });

    const request = httpTesting.expectOne('/api/values/example');
    request.flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(state.unauthorized$.value).toBe(unauthorized + 1);
  });

  it('refreshes session state after forbidden responses', () => {
    const invalidations = state.unauthorized$.value;
    http.post('/api/config/example', null).subscribe({ error: () => undefined });

    const request = httpTesting.expectOne('/api/config/example');
    request.flush(null, { status: 403, statusText: 'Forbidden' });

    expect(state.unauthorized$.value).toBe(invalidations + 1);
  });
});
