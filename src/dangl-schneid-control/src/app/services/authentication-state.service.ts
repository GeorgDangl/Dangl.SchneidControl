import { Injectable } from '@angular/core';
import { BehaviorSubject, distinctUntilChanged, map } from 'rxjs';
import { IdentitySession } from '../models/identity-session';

@Injectable({ providedIn: 'root' })
export class AuthenticationStateService {
  private readonly sessionSubject = new BehaviorSubject<IdentitySession | null>(null);

  readonly session$ = this.sessionSubject.asObservable();
  readonly unauthorized$ = new BehaviorSubject<number>(0);

  get session(): IdentitySession | null {
    return this.sessionSubject.value;
  }

  get antiforgeryToken(): string | undefined {
    return this.sessionSubject.value?.antiforgeryToken;
  }

  get canRead$() {
    return this.session$.pipe(
      map((session) => session?.canRead === true),
      distinctUntilChanged()
    );
  }

  setSession(session: IdentitySession): void {
    this.sessionSubject.next(session);
  }

  markUnauthorized(): void {
    this.unauthorized$.next(this.unauthorized$.value + 1);
  }
}
