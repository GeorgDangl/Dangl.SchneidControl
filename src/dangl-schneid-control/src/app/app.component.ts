import {
  ConfigurationClient,
  LogEntryType,
} from './generated-client/generated-client';

import { Component, inject, ChangeDetectionStrategy, DestroyRef } from '@angular/core';
import { ConsumptionComponent } from './components/consumption/consumption.component';
import { DashboardService } from './services/dashboard.service';
import { DashboardValues } from './models/dashboard-values';
import { MatDialog } from '@angular/material/dialog';
import { SetNumericalValueComponent } from './components/set-numerical-value/set-numerical-value.component';
import { SettingsComponent } from './components/settings/settings.component';
import { StatsComponent } from './components/stats/stats.component';
import { Subject } from 'rxjs';
import { HeaderComponent } from '@dangl/angular-material-shared';
import { MatFabButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { TransferStationStatusComponent } from './components/transfer-station-status/transfer-station-status.component';
import { HeatingCircuitStatusComponent } from './components/heating-circuit-status/heating-circuit-status.component';
import { BoolValueComponent } from './components/bool-value/bool-value.component';
import { DecimalValueComponent } from './components/decimal-value/decimal-value.component';
import { AsyncPipe } from '@angular/common';
import { AuthenticationService } from './services/authentication.service';
import { AuthenticationStateService } from './services/authentication-state.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatMenu, MatMenuTrigger } from '@angular/material/menu';
import { DatePipe } from '@angular/common';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [
    HeaderComponent,
    MatFabButton,
    MatIcon,
    MatProgressSpinner,
    TransferStationStatusComponent,
    HeatingCircuitStatusComponent,
    BoolValueComponent,
    DecimalValueComponent,
    AsyncPipe,
    MatButton,
    MatMenu,
    MatMenuTrigger,
    DatePipe,
  ],
})
export class AppComponent {
  private dashboardService = inject(DashboardService);
  private matDialog = inject(MatDialog);
  private configurationClient = inject(ConfigurationClient);
  private authenticationService = inject(AuthenticationService);
  private authenticationState = inject(AuthenticationStateService);
  private destroyRef = inject(DestroyRef);


  private lastValues: DashboardValues | null = null;
  public dashboardValues$ = new Subject<DashboardValues>();
  readonly bufferMinimumTemperatureLabel = 'Puffer oben – Mindesttemperatur';
  isLoading = false;
  statsAreAvailable = false;
  logEntryTypes = LogEntryType;
  visibleStats: LogEntryType | null = null;
  authenticationEnabled = true;
  sessionLoaded = false;
  isAuthenticated = false;
  canRead = false;
  canWrite = false;
  userName?: string;
  buildVersion?: string;
  buildDateUtc?: string;
  private dashboardStarted = false;

  ngOnInit(): void {
    this.authenticationState.session$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((session) => {
        if (!session) {
          return;
        }

        this.sessionLoaded = true;
        this.authenticationEnabled = session.authenticationEnabled;
        this.isAuthenticated = session.isAuthenticated;
        this.canRead = session.canRead;
        this.canWrite = session.canWrite;
        this.userName = session.userName;
        this.buildVersion = session.buildVersion;
        this.buildDateUtc = session.buildDateUtc;
        this.statsAreAvailable = session.statsEnabled;

        if (this.canRead && !this.dashboardStarted) {
          this.dashboardStarted = true;
          this.setDashboardLoading();
        }
      });

    this.authenticationState.unauthorized$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((version) => {
        if (version > 0) {
          this.authenticationService.loadSession().subscribe();
        }
      });

    this.authenticationService.loadSession().subscribe();
  }

  login(): void {
    this.authenticationService.login();
  }

  logout(): void {
    this.authenticationService.logout();
  }

  private setDashboardLoading(): void {
    const timerAction = () => {
      if (!this.canRead) {
        this.dashboardStarted = false;
        return;
      }

      this.loadDashboardValues(() => {
        setTimeout(() => {
          timerAction();
        }, 10000);
      });
    };

    timerAction();
  }

  private loadDashboardValues(actionAfterLoad?: () => void): void {
    this.isLoading = true;
    this.dashboardService.getDashboardValues().subscribe({
      next: (v) => {
        this.lastValues = v;
        this.dashboardValues$.next(v);
        this.isLoading = false;

        if (actionAfterLoad) {
          actionAfterLoad();
        }
      },
      error: () => {
        this.isLoading = false;

        if (actionAfterLoad) {
          actionAfterLoad();
        }
      },
    });
  }

  transferStationStatusChanged(): void {
    this.loadDashboardValues();
  }

  bufferTemperatureEditRequested(): void {
    if (!this.lastValues || !this.canWrite) {
      return;
    }

    this.matDialog
      .open(SetNumericalValueComponent, {
        data: {
          currentValue: this.lastValues.targetBufferTemperature.value,
          min: 50,
          max: 70,
          label: this.bufferMinimumTemperatureLabel,
          unit: this.lastValues.targetBufferTemperature.unit,
        },
      })
      .afterClosed()
      .subscribe((newValue) => {
        if (newValue) {
          this.configurationClient
            .setTargetBufferTopTemperature(newValue)
            .subscribe({
              next: () => {
                this.loadDashboardValues();
              },
            });
        }
      });
  }

  boilerTemperatureEditRequested(): void {
    if (!this.lastValues || !this.canWrite) {
      return;
    }

    this.matDialog
      .open(SetNumericalValueComponent, {
        data: {
          currentValue: this.lastValues.targetBoilerTemperature.value,
          min: 50,
          max: 70,
          label: 'Warmwasserspeicher Soll',
          unit: this.lastValues.targetBoilerTemperature.unit,
        },
      })
      .afterClosed()
      .subscribe((newValue) => {
        if (newValue) {
          this.configurationClient
            .setTargetBoilerTemperature(newValue)
            .subscribe({
              next: () => {
                this.loadDashboardValues();
              },
            });
        }
      });
  }

  showStats(type: LogEntryType, label: string): void {
    this.visibleStats = type;
    this.matDialog
      .open(StatsComponent, {
        data: {
          logEntryType: type,
          label: label,
        },
        panelClass: 'stats-dialog',
      })
      .afterClosed()
      .subscribe(() => {
        this.visibleStats = null;
      });
  }

  showConsumption(): void {
    this.matDialog.open(ConsumptionComponent, {
      panelClass: 'stats-dialog',
    });
  }

  openSettings(): void {
    if (!this.canWrite) {
      return;
    }

    // We want to open the settings component
    this.matDialog.open(SettingsComponent, {
      panelClass: 'settings-dialog',
    });
  }
}
