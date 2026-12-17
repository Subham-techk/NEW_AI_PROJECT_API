import { Component } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { TestBed } from '@angular/core/testing';
import { SearchableSelectComponent, SelectOption } from './searchable-select.component';

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, SearchableSelectComponent],
  template: `<app-select [formControl]="ctrl" [options]="options" searchPlaceholder="Filter items..." />`
})
class TestHostComponent {
  ctrl = new FormControl('v2', { nonNullable: true });
  options: SelectOption[] = [
    { value: 'v1', label: 'TRK-101 Freightliner', sublabel: 'Chicago Hub' },
    { value: 'v2', label: 'TRK-102 Volvo Reefer', sublabel: 'Atlanta Hub' },
    { value: 'v3', label: 'BOX-205 Ford Box', sublabel: 'Columbus Hub' }
  ];
}

describe('SearchableSelectComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestHostComponent]
    }).compileComponents();
  });

  it('should filter options directly when typing into the select input box', () => {
    const fixture = TestBed.createComponent(TestHostComponent);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    const input = el.querySelector('.ss-input') as HTMLInputElement;
    expect(input.value).toBe('TRK-102 Volvo Reefer');

    input.dispatchEvent(new Event('focus'));
    fixture.detectChanges();

    input.value = 'columbus';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    const optionEls = Array.from(el.querySelectorAll('.ss-option'));
    expect(optionEls.length).toBe(1);
    expect(optionEls[0].textContent).toContain('BOX-205 Ford Box');

    (optionEls[0] as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.ctrl.value).toBe('v3');
    expect(input.value).toBe('BOX-205 Ford Box');
  });
});
