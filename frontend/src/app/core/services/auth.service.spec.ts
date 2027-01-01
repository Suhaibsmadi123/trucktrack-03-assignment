import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { authInterceptor } from '../interceptors/auth.interceptor';
import { RegisterRequest } from '../models/auth.models';
import { AuthService } from './auth.service';

describe('AuthService registration', () => {
  let auth: AuthService;
  let http: HttpTestingController;
  const url = `${environment.apiUrl}/auth/register`;
  const body: RegisterRequest = {
    fullName: 'Test Driver',
    email: 'driver@example.test',
    phoneNumber: '0790000000',
    password: 'Test1234',
    confirmPassword: 'Test1234',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    auth.logout();
    http.verify();
  });

  it('posts the registration details without sending or replacing a saved token', async () => {
    localStorage.setItem('token', 'existing-session');
    const result = firstValueFrom(auth.register(body));
    const req = http.expectOne({ method: 'POST', url });
    expect(req.request.body).toEqual(body);
    expect(req.request.headers.has('Authorization')).toBe(false);

    const account = { id: 1, fullName: body.fullName, email: body.email, role: 'Driver' };
    req.flush(account, { status: 201, statusText: 'Created' });
    expect(await result).toEqual(account);
    expect(auth.getToken()).toBe('existing-session');
  });

  it('passes the duplicate email error back to the caller', async () => {
    const result = firstValueFrom(auth.register(body));
    const error = { detail: 'A user with this email already exists.' };
    http.expectOne(url).flush(error, { status: 409, statusText: 'Conflict' });
    await expect(result).rejects.toMatchObject({ status: 409, error });
  });
});
