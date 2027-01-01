import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Register } from './register';

describe('Register', () => {
  let component: Register;
  let fixture: ComponentFixture<Register>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Register],
    }).compileComponents();

    fixture = TestBed.createComponent(Register);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize and reset all registration fields to empty strings', () => {
    const emptyForm = {
      fullName: '',
      email: '',
      phoneNumber: '',
      password: '',
      confirmPassword: '',
    };
    expect(component.form.getRawValue()).toEqual(emptyForm);

    component.form.setValue({
      fullName: 'Test Driver',
      email: 'driver@example.com',
      phoneNumber: '0791234567',
      password: 'Test1234!',
      confirmPassword: 'Test1234!',
    });
    component.form.reset();

    expect(component.form.getRawValue()).toEqual(emptyForm);
  });
});
