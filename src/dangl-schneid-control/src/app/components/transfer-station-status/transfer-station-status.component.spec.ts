import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TransferStationStatusComponent } from './transfer-station-status.component';
import { SharedTestingModule } from 'src/app/shared-testing.module';
import {
  TransferStationOperatingState,
  TransferStationStatus,
} from '../../generated-client/generated-client';

describe('TransferStationStatusComponent', () => {
  let component: TransferStationStatusComponent;
  let fixture: ComponentFixture<TransferStationStatusComponent>;

  beforeEach(() => {
    TestBed.configureTestingModule({
    imports: [
        SharedTestingModule,
        TransferStationStatusComponent
    ]
});
    fixture = TestBed.createComponent(TransferStationStatusComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('shows the operating state separately from the selected mode', () => {
    component.value = { value: TransferStationStatus.Automatic };
    component.diagnostics = {
      operatingState: TransferStationOperatingState.PowerLimited,
      secondarySupplyTemperature: 52.4,
      secondarySupplyTarget: 58,
      primaryReturnTemperature: 32,
      primaryReturnLimit: 40.3,
    };
    fixture.detectChanges();

    const content: string = fixture.nativeElement.textContent;
    expect(content).toContain('Automatik');
    expect(content).toContain('Betriebszustand: Leistung begrenzt');
    expect(content).toContain('Vorlauf sekundär (Ist / Soll)');
    expect(content).toContain('Rücklauf primär (Ist / Grenze)');
  });

  it('keeps the selected mode visible when diagnostics are unavailable', () => {
    component.value = { value: TransferStationStatus.Automatic };
    fixture.detectChanges();

    const content: string = fixture.nativeElement.textContent;
    expect(content).toContain('Automatik');
    expect(content).toContain('Aktueller Betriebszustand nicht verfügbar.');
  });
});
