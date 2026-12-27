import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { tap } from 'rxjs';
import { IdentitySession } from '../models/identity-session';
import { AuthenticationStateService } from './authentication-state.service';

@Injectable({ providedIn: 'root' })
export class AuthenticationService {
  private readonly http = inject(HttpClient);
  private readonly state = inject(AuthenticationStateService);

  readonly session$ = this.state.session$;

  loadSession() {
    return this.http.get<IdentitySession>('/identity/session').pipe(
      tap((session) => this.state.setSession(session))
    );
  }

  login(): void {
    const returnUrl = `${window.location.pathname}${window.location.search}`;
    window.location.assign(
      `/identity/login?returnUrl=${encodeURIComponent(returnUrl)}`
    );
  }

  logout() {
    return this.http.post<void>('/identity/logout', null);
  }
}
