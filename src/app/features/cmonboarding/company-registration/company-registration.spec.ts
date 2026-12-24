import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { routes } from '../../../app.routes';
import { API_BASE_URL } from '../../../core/config/api.config';
import { CompanyRegistration } from './company-registration';

const REGISTER_URL = `${API_BASE_URL}/auth/register-company`;

const VALID_FORM = {
  companyName: ' Acme Transport ',
  businessType: 'Transport',
  companyEmail: 'office@acme.test',
  contactNumber: '9876543210',
  gstNumber: '19abcde1234f1z5',
  panNumber: '',
  address: '12 Park Street',
  country: 'India',
  state: 'West Bengal',
  city: 'Kolkata',
  pinCode: '700016',
  adminName: 'Asha Verma',
  adminEmail: 'asha@acme.test',
  password: 'Passw0rd1',
  confirmPassword: 'Passw0rd1',
  terms: true
};

describe('CompanyRegistration', () => {
  let http: HttpTestingController;
  let router: Router;

  function create() {
    const fixture = TestBed.createComponent(CompanyRegistration);
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [CompanyRegistration],
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => http.verify());

  it('should not call the API while the form is invalid', () => {
    const fixture = create();
    fixture.componentInstance.onSubmit();
    http.expectNone(REGISTER_URL);

    fixture.componentInstance.companyForm.patchValue({ ...VALID_FORM, password: 'weakpass', confirmPassword: 'weakpass' });
    fixture.componentInstance.onSubmit();
    http.expectNone(REGISTER_URL);

    fixture.componentInstance.companyForm.patchValue({ ...VALID_FORM, gstNumber: 'NOT-A-GSTIN' });
    fixture.componentInstance.onSubmit();
    http.expectNone(REGISTER_URL);

    fixture.componentInstance.companyForm.patchValue({ ...VALID_FORM, confirmPassword: 'Different1' });
    fixture.componentInstance.onSubmit();
    http.expectNone(REGISTER_URL);
  });

  it('should send the form in the shape the API expects and go to sign-in on success', () => {
    const navigate = spyOn(router, 'navigate').and.resolveTo(true);
    const fixture = create();
    fixture.componentInstance.companyForm.patchValue(VALID_FORM);
    fixture.componentInstance.onSubmit();

    const call = http.expectOne(REGISTER_URL);
    expect(call.request.body).toEqual({
      companyName: 'Acme Transport',
      businessType: 'Transport',
      companyEmail: 'office@acme.test',
      mobile: '9876543210',
      gstNumber: '19ABCDE1234F1Z5',
      panNumber: null,
      address: '12 Park Street',
      country: 'India',
      state: 'West Bengal',
      city: 'Kolkata',
      pincode: '700016',
      adminFullName: 'Asha Verma',
      email: 'asha@acme.test',
      password: 'Passw0rd1'
    });

    call.flush({
      success: true,
      message: 'Company registered. You can now log in.',
      statusCode: 201,
      errors: null,
      data: { tenantId: 1, companyName: 'Acme Transport', companyCode: 'ACMETRAN', adminUserId: 'u1', adminEmail: 'asha@acme.test' }
    });

    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { registered: 'asha@acme.test' } });
  });

  it('should show the reasons when the API refuses the registration', () => {
    const navigate = spyOn(router, 'navigate');
    const fixture = create();
    fixture.componentInstance.companyForm.patchValue(VALID_FORM);
    fixture.componentInstance.onSubmit();

    http.expectOne(REGISTER_URL).flush(
      {
        success: false,
        message: 'This admin email is already registered. Sign in instead.',
        data: null,
        errors: null,
        statusCode: 409
      },
      { status: 409, statusText: 'Conflict' }
    );
    fixture.detectChanges();

    expect(navigate).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('already registered');
    const button = (fixture.nativeElement as HTMLElement).querySelector('.submit-btn') as HTMLButtonElement;
    expect(button.disabled).toBeFalse();
  });
});
