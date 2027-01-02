export interface IdentitySession {
  authenticationEnabled: boolean;
  isAuthenticated: boolean;
  canRead: boolean;
  canWrite: boolean;
  statsEnabled: boolean;
  userName?: string;
  buildVersion?: string;
  buildDateUtc?: string;
  antiforgeryToken: string;
}
