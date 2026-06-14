import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { Router, RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  templateUrl: './register.component.html',
  styleUrls: ['./register.component.css']
})
export class RegisterComponent implements OnInit {
  registerForm: FormGroup;
  errorMessage: string = '';

  constructor(private fb: FormBuilder, private authService: AuthService, private router: Router) {
    this.registerForm = this.fb.group({
      name: ['', Validators.required],
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]],
      status: [1, Validators.required], // Default to Student
      department: [''],
      gradeLevel: ['']
    });
  }

  ngOnInit() {
    this.registerForm.get('status')?.valueChanges.subscribe(status => {
      const statusNum = Number(status);
      const deptCtrl = this.registerForm.get('department');
      const gradeCtrl = this.registerForm.get('gradeLevel');

      if (statusNum === 1) { // Student
        deptCtrl?.setValidators(Validators.required);
        gradeCtrl?.setValidators(Validators.required);
      } else if (statusNum === 2) { // Teacher
        deptCtrl?.setValidators(Validators.required);
        gradeCtrl?.clearValidators();
      } else { // Admin
        deptCtrl?.clearValidators();
        gradeCtrl?.clearValidators();
      }
      deptCtrl?.updateValueAndValidity();
      gradeCtrl?.updateValueAndValidity();
    });
    
    // Trigger validation update on init
    this.registerForm.get('status')?.setValue(1);
  }

  onSubmit() {
    if (this.registerForm.valid) {
      const data = { ...this.registerForm.value };
      data.status = Number(data.status);
      if (data.department) data.department = Number(data.department);
      else data.department = null;
      if (data.gradeLevel) data.gradeLevel = Number(data.gradeLevel);
      else data.gradeLevel = null;

      this.authService.register(data).subscribe({
        next: (res) => {
          this.router.navigate(['/']);
        },
        error: (err) => {
          this.errorMessage = err.error?.message || 'Registration failed';
        }
      });
    }
  }
}
