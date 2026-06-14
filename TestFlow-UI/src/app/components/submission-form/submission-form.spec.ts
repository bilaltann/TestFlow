import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SubmissionFormComponent } from './submission-form'; // Dosya adını kontrol et
import { HttpClientModule } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

describe('SubmissionFormComponent', () => {
  let component: SubmissionFormComponent;
  let fixture: ComponentFixture<SubmissionFormComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      // SubmissionService kullandığın için HttpClientModule eklemeliyiz
      imports: [SubmissionFormComponent, HttpClientModule, FormsModule] 
    })
    .compileComponents();

    fixture = TestBed.createComponent(SubmissionFormComponent);
    component = fixture.componentInstance;
    fixture.detectChanges(); // Değişiklikleri algıla
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});