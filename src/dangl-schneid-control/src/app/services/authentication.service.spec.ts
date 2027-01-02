import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthenticationService } from './authentication.service';
import { AuthenticationStateService } from './authentication-state.service';

describe('AuthenticationService', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
  });

  afterEach(() => {
    document.querySelectorAll('form[action="/identity/logout"]').forEach(
      (form) => form.remove()
    );
  });

  it('submits logout as an antiforgery-protected form', () => {
    const state = TestBed.inject(AuthenticationStateService);
    state.setSession({
      authenticationEnabled: true,
      isAuthenticated: true,
      canRead: true,
      canWrite: true,
      statsEnabled: false,
      antiforgeryToken: 'antiforgery-token',
    });
    const submit = spyOn(HTMLFormElement.prototype, 'submit');

    TestBed.inject(AuthenticationService).logout();

    const form = document.querySelector<HTMLFormElement>(
      'form[action="/identity/logout"]'
    );
    expect(form).not.toBeNull();
    expect(form?.method).toBe('post');
    expect(
      form
        ?.querySelector<HTMLInputElement>(
          'input[name="__RequestVerificationToken"]'
        )
        ?.value
    ).toBe('antiforgery-token');
    expect(submit).toHaveBeenCalledOnceWith();
  });
});
