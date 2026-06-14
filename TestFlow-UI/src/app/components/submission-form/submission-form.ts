import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MonacoEditorModule } from 'ngx-monaco-editor-v2';
import { SubmissionService } from '../../services/submission';
import { AssignmentService } from '../../services/assignment';
import { AuthService } from '../../services/auth.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-submission-form',
  standalone: true,
  imports: [CommonModule, FormsModule, MonacoEditorModule],
  templateUrl: './submission-form.html',
  styleUrl: './submission-form.css'
})
export class SubmissionFormComponent implements OnInit {
  currentUser: any = null;
  studentName: string = '';
  studentCode: string = '';
  submissionId: number | null = null;
  status: string = 'Bekleniyor...';
  resultJson: string | null = null;
  isRunning: boolean = false;
  copied: boolean = false;
  showLogoutConfirm: boolean = false;
  activeView: 'form' | 'list' | 'assignment' | 'assignments' | 'ai-detector' = 'form';
  submissions: any[] = [];

  // Test progress state
  testTotal: number = 0;
  testPassed: number = 0;
  showTestProgress: boolean = false;

  get testPassPercentage(): number {
    if (this.testTotal === 0) return 0;
    return Math.round((this.testPassed / this.testTotal) * 100);
  }

  // AI Detector state
  isAiAnalyzing: { [submissionId: number]: boolean } = {};
  aiResults: { [submissionId: number]: any } = {};

  // Ödev tanımla form state
  assignmentTitle: string = '';
  assignmentDescription: string = '';
  assignmentLanguage: number = 1; // 1: Python
  assignmentTargetGradeLevel: number = 1; // Default to FirstYear
  assignmentDeadline: string = '';
  assignmentTestCode: string = '';
  assignmentCreatedId: number | null = null;
  assignmentMessage: string = '';
  assignmentSaving: boolean = false;

  // Ödevler listesi
  assignments: any[] = [];
  assignmentsLoaded: boolean = false;
  expandedAssignmentId: number | null = null;
  selectedAssignmentId: number | null = null;

  get selectedAssignment(): any {
    if (!this.selectedAssignmentId) return null;
    return this.assignments.find(a => a.id === this.selectedAssignmentId) || null;
  }

  // Test kodu güncelleme state
  editingTestCodeId: number | null = null;
  editedTestCode: string = '';

  // Benzerlik analizi state
  isSimilarityAnalyzing: { [assignmentId: number]: boolean } = {};
  similarityResults: { [assignmentId: number]: any[] } = {};
  expandedSimilarityId: number | null = null;

  // Theme state
  isLightMode: boolean = false;

  normalizeAssignments(items: any[]): any[] {
    return (items || []).map(item => {
      if (item && item.deadline && typeof item.deadline === 'string' && !item.deadline.endsWith('Z')) {
        item.deadline = item.deadline + 'Z';
      }
      return item;
    });
  }

  normalizeSubmissions(items: any[]): any[] {
    return (items || []).map(item => {
      if (item && item.uploadedAt && typeof item.uploadedAt === 'string' && !item.uploadedAt.endsWith('Z')) {
        item.uploadedAt = item.uploadedAt + 'Z';
      }
      return item;
    });
  }

  constructor(
    private submissionService: SubmissionService,
    private assignmentService: AssignmentService,
    public authService: AuthService,
    private router: Router
  ) { }

  toggleTheme() {
    this.isLightMode = !this.isLightMode;
    // Persist theme to localStorage if desired
    localStorage.setItem('theme', this.isLightMode ? 'light' : 'dark');
  }

  ngOnInit() {
    const savedTheme = localStorage.getItem('theme');
    if (savedTheme) {
      this.isLightMode = savedTheme === 'light';
    }

    this.currentUser = this.authService.getCurrentUser();
    if (this.currentUser) {
      this.studentName = this.currentUser.name;
    }

    // Default view based on role
    if (this.authService.hasRole(2) || this.authService.hasRole(3)) {
      this.activeView = 'assignments';
    }

    // Auto-load assignments on startup
    this.assignmentService.getAllAssignments().subscribe({
      next: (items) => {
        this.assignments = this.normalizeAssignments(items);
        this.assignmentsLoaded = true;
        if (!this.selectedAssignmentId && this.assignments.length > 0) {
          this.selectedAssignmentId = this.assignments[0].id;
        }
      },
      error: (err) => {
        console.error('Ödevler yüklenirken hata:', err);
      }
    });
  }

  logout() {
    this.authService.logout();
  }

  confirmLogout() {
    this.logout();
  }

  submit() {
    console.log("Gönderiliyor:", this.studentName);

    if (!this.selectedAssignmentId) {
      alert('Lütfen önce bir ödev seçin.');
      return;
    }

    this.submissionService.submitCode(this.selectedAssignmentId, this.studentName, this.studentCode).subscribe({
      next: (res) => {
        this.submissionId = res.submissionId;
        this.status = "Ödev başarıyla teslim edildi!";
        // Mevcut teslimde DB'ye kayıt yapılıyor ve arka planda test çalıştırılıyor
        // ResultJson null yapılacak çünkü arka planda güncellenecek
        this.resultJson = null;
        this.showSuccessToastAlert("Teslimat Başarılı", "Ödeviniz başarıyla teslim edildi!");
      },
      error: (err) => {
        console.error("Hata oluştu:", err);
        const errorMsg = err.error?.message || "API bağlantısı kurulamadı. .NET projesinin çalıştığından emin ol!";
        this.showToastAlert("Teslimat Başarısız", errorMsg);
      }
    });
  }

  get statusClass(): string {
    if (!this.status) return 'status-default';

    const normalized = this.status.toLowerCase();

    if (
      normalized.includes('başarılı') ||
      normalized.includes('success') ||
      normalized.includes('completed')
    ) {
      return 'status-success';
    }

    if (normalized.includes('hata') || normalized.includes('fail')) {
      return 'status-error';
    }

    if (normalized.includes('çalışıyor') || normalized.includes('running')) {
      return 'status-running';
    }

    return 'status-default';
  }

  runWithoutSaving() {
    if (!this.selectedAssignmentId) {
      alert('Lütfen önce bir ödev seçin.');
      return;
    }

    if (!this.studentCode.trim()) {
      alert('Çalıştırmak için kod yazmalısınız.');
      return;
    }

    this.isRunning = true;
    this.resultJson = null;
    this.status = 'Testler çalıştırılıyor...';

    this.submissionService.runCodeWithoutSaving(this.selectedAssignmentId, this.studentCode).subscribe({
      next: (res) => {
        if (res.success) {
          this.parseTestResults(res.resultJson);
          this.resultJson = this.formatJson(res.resultJson);
          this.status = 'Çalıştırma tamamlandı (Kaydedilmedi).';
        } else {
          this.status = 'Çalıştırma başarısız oldu.';
          alert(res.message);
        }
        this.isRunning = false;
      },
      error: (err) => {
        console.error('Çalıştırma sırasında hata:', err);
        this.status = 'Çalıştırma sırasında bir hata oluştu.';
        this.parseTestResults(err.error);
        this.resultJson = this.formatJson(err.error);
        this.isRunning = false;
      }
    });
  }

  async copyResult() {
    if (!this.resultJson) return;

    try {
      await navigator.clipboard.writeText(this.resultJson);
      this.copied = true;
      setTimeout(() => (this.copied = false), 1200);
    } catch {
      // Clipboard API bazı ortamlarda engellenebilir; kullanıcı deneyimini bozmayalım.
      this.copied = false;
    }
  }

  setView(view: 'form' | 'list' | 'assignment' | 'assignments' | 'ai-detector') {
    this.activeView = view;

    if ((view === 'list' || view === 'ai-detector') && this.submissions.length === 0) {
      this.submissionService.getAllSubmissions().subscribe({
        next: (items) => {
          this.submissions = this.normalizeSubmissions(items);
        },
        error: (err) => {
          console.error('Gönderilen kodlar yüklenirken hata:', err);
        }
      });
    }

    if ((view === 'assignments' || view === 'form') && !this.assignmentsLoaded) {
      this.assignmentService.getAllAssignments().subscribe({
        next: (items) => {
          this.assignments = this.normalizeAssignments(items);
          this.assignmentsLoaded = true;

          if (!this.selectedAssignmentId && this.assignments.length > 0) {
            this.selectedAssignmentId = this.assignments[0].id;
          }
        },
        error: (err) => {
          console.error('Ödevler yüklenirken hata:', err);
        }
      });
    }
  }

  refreshSubmissions() {
    if (this.activeView !== 'list' && this.activeView !== 'ai-detector') return;

    this.submissionService.getAllSubmissions().subscribe({
      next: (items) => {
        this.submissions = this.normalizeSubmissions(items);
      },
      error: (err) => {
        console.error('Gönderilen kodlar yenilenirken hata:', err);
      }
    });
  }

  getStatusChipClass(status: string): string {
    const normalized = (status ?? '').toLowerCase();
    if (normalized.includes('completed')) return 'chip chip--success';
    if (normalized.includes('failed')) return 'chip chip--error';
    if (normalized.includes('pending')) return 'chip chip--pending';
    return 'chip';
  }

  getTestSuccessString(resultJson: string | null | undefined): string {
    if (!resultJson) return '-';
    try {
      const parsed = JSON.parse(resultJson);
      if (parsed && typeof parsed.Total === 'number' && typeof parsed.Passed === 'number') {
        if (parsed.Total === 0) return 'Test Yok';
        return `${parsed.Passed}/${parsed.Total}`;
      }
    } catch {
      return 'Hata';
    }
    return '-';
  }

  createAssignment() {
    if (!this.assignmentTitle.trim()) {
      alert('Ödev başlığı zorunludur.');
      return;
    }

    if (!this.assignmentTestCode.trim()) {
      alert('Test kodu boş olamaz.');
      return;
    }

    const deadlineIso = this.assignmentDeadline
      ? new Date(this.assignmentDeadline).toISOString()
      : new Date().toISOString();

    this.assignmentSaving = true;
    this.assignmentMessage = '';
    this.assignmentCreatedId = null;

    this.assignmentService
      .createAssignment({
        title: this.assignmentTitle,
        description: this.assignmentDescription,
        language: this.assignmentLanguage,
        deadline: deadlineIso,
        testCode: this.assignmentTestCode,
        targetGradeLevel: this.assignmentTargetGradeLevel
      })
      .subscribe({
        next: (res) => {
          this.assignmentCreatedId = res.assignmentId ?? res.id ?? null;
          this.assignmentMessage = 'Ödev ve test kodu başarıyla kaydedildi.';
          this.assignmentSaving = false;
        },
        error: (err) => {
          console.error('Ödev kaydedilirken hata:', err);
          this.assignmentMessage = 'Ödev kaydedilirken bir hata oluştu.';
          this.assignmentSaving = false;
        }
      });
  }

  refreshAssignments() {
    if (this.activeView !== 'assignments') return;

    this.assignmentService.getAllAssignments().subscribe({
      next: (items) => {
        this.assignments = this.normalizeAssignments(items);
        this.assignmentsLoaded = true;
      },
      error: (err) => {
        console.error('Ödevler yenilenirken hata:', err);
      }
    });
  }

  toggleAssignmentDetails(id: number) {
    this.expandedAssignmentId = this.expandedAssignmentId === id ? null : id;
    // Kapatılırsa edit modundan da çıkılsın
    if (this.expandedAssignmentId === null && this.editingTestCodeId === id) {
      this.cancelEditTestCode();
    }
  }

  editTestCode(assignment: any) {
    this.editingTestCodeId = assignment.id;
    this.editedTestCode = assignment.testCode || '';
  }

  cancelEditTestCode() {
    this.editingTestCodeId = null;
    this.editedTestCode = '';
  }

  saveTestCode(assignment: any) {
    if (!this.editedTestCode.trim()) {
      alert('Test kodu boş olamaz.');
      return;
    }

    this.assignmentService.updateTestCode(assignment.id, this.editedTestCode).subscribe({
      next: () => {
        assignment.testCode = this.editedTestCode;
        this.editingTestCodeId = null;
      },
      error: (err) => {
        console.error('Test kodu güncellenirken hata:', err);
        alert('Test kodu güncellenirken bir hata oluştu.');
      }
    });
  }

  getGroupedSubmissions() {
    return this.assignments.map(a => ({
      ...a,
      submissions: this.submissions.filter(s => s.assignmentId === a.id) || []
    }));
  }

  runSimilarityCheck(assignmentId: number) {
    this.isSimilarityAnalyzing[assignmentId] = true;
    this.similarityResults[assignmentId] = [];

    this.assignmentService.checkSimilarity(assignmentId).subscribe({
      next: (res: any) => {
        if (res.success) {
          this.similarityResults[assignmentId] = res.pairs;
          this.expandedSimilarityId = assignmentId;
        } else {
          alert('Benzerlik analizi başarısız: ' + (res.error || 'Bilinmeyen hata'));
        }
        this.isSimilarityAnalyzing[assignmentId] = false;
      },
      error: (err) => {
        console.error('Benzerlik analizi hatası:', err);
        const errorMsg = err.error?.message || 'API bağlantısı kurulamadı.';
        alert(errorMsg);
        this.isSimilarityAnalyzing[assignmentId] = false;
      }
    });
  }

  getStudentNameBySubmissionId(submissionId: any): string {
    if (!submissionId) return 'Bilinmiyor';
    const slug = typeof submissionId === 'string' ? submissionId.replace('.py', '') : submissionId.toString();
    const id = parseInt(slug);
    const sub = this.submissions.find(s => s.id === id);
    return sub ? sub.studentName : `ID: ${id}`;
  }

  getSimilarityColor(score: number): string {
    if (score >= 80) return '#ff4d4f'; // Kırmızı
    if (score >= 50) return '#faad14'; // Turuncu
    return '#52c41a'; // Yeşil
  }

  runAiDetection(submissionId: number) {
    this.isAiAnalyzing[submissionId] = true;
    this.aiResults[submissionId] = null; // Reset previous result

    this.submissionService.detectAi(submissionId).subscribe({
      next: (res: any) => {
        this.aiResults[submissionId] = res;
        this.isAiAnalyzing[submissionId] = false;
      },
      error: (err) => {
        console.error('AI analizi hatası:', err);
        const errorMsg = err.error?.message || 'AI analizi yapılamadı.';
        alert(errorMsg);
        this.isAiAnalyzing[submissionId] = false;
      }
    });
  }

  getAiScoreColor(score: number): string {
    if (score >= 65) return '#ff4d4f'; // Kırmızı (Yüksek İhtimalle AI)
    if (score >= 35) return '#faad14'; // Turuncu/Sarı (Orta/Şüpheli)
    return '#52c41a'; // Yeşil (Düşük İhtimalle AI / İnsan)
  }

  toggleSimilarityResults(id: number) {
    this.expandedSimilarityId = this.expandedSimilarityId === id ? null : id;
  }

  parseTestResults(rawJson: any) {
    try {
      this.showTestProgress = false;
      if (!rawJson) return;
      const parsed = typeof rawJson === 'string' ? JSON.parse(rawJson) : rawJson;
      if (parsed && typeof parsed.Total === 'number' && typeof parsed.Passed === 'number') {
        this.testTotal = parsed.Total;
        this.testPassed = parsed.Passed;
        this.showTestProgress = true;
      }
    } catch (e) {
      this.showTestProgress = false;
    }
  }

  private formatJson(value: unknown): string {
    if (value == null) {
      return '';
    }

    // Zaten obje ise doğrudan pretty-print
    if (typeof value === 'object') {
      try {
        return JSON.stringify(value, null, 2);
      } catch {
        return String(value);
      }
    }

    const str = String(value);

    // String ise önce JSON parse etmeye çalış, olmazsa olduğu gibi göster
    try {
      const parsed = JSON.parse(str);
      return JSON.stringify(parsed, null, 2);
    } catch {
      return str;
    }
  }

  getDepartmentName(dept: number | null | undefined): string {
    if (!dept) return 'Tümü';
    switch (dept) {
      case 1: return 'Computer Engineering';
      case 2: return 'Electrical Engineering';
      case 3: return 'Mechanical Engineering';
      case 4: return 'Civil Engineering';
      case 5: return 'Industrial Engineering';
      default: return 'Bilinmeyen';
    }
  }

  getGradeLevelName(grade: number | null | undefined): string {
    if (!grade) return 'Tümü';
    switch (grade) {
      case 1: return 'First Year';
      case 2: return 'Second Year';
      case 3: return 'Third Year';
      case 4: return 'Fourth Year';
      case 5: return 'Graduate';
      default: return 'Bilinmeyen';
    }
  }

  getInitials(name: string | null | undefined): string {
    if (!name) return 'U';
    const parts = name.trim().split(' ');
    if (parts.length === 1) return parts[0].charAt(0).toUpperCase();
    return (parts[0].charAt(0) + parts[parts.length - 1].charAt(0)).toUpperCase();
  }

  getRoleName(status: number | null | undefined): string {
    switch (status) {
      case 1: return 'Öğrenci';
      case 2: return 'Öğretmen';
      case 3: return 'Yönetici';
      default: return 'Kullanıcı';
    }
  }

  // --- Toast Alert Methods ---
  showErrorAlert: boolean = false;
  errorAlertMessage: string = '';
  errorAlertTitle: string = 'Uyarı';
  toastClosing: boolean = false;
  toastTimeout: any;

  showToastAlert(title: string, message: string) {
    this.errorAlertTitle = title;
    this.errorAlertMessage = message;
    this.showErrorAlert = true;
    this.toastClosing = false;

    if (this.toastTimeout) {
      clearTimeout(this.toastTimeout);
    }

    // Auto close after 5 seconds
    this.toastTimeout = setTimeout(() => {
      this.closeToastAlert();
    }, 5000);
  }

  closeToastAlert() {
    if (!this.showErrorAlert) return;
    this.toastClosing = true;
    setTimeout(() => {
      this.showErrorAlert = false;
      this.toastClosing = false;
    }, 300); // Wait for animation
  }

  // --- Success Toast Alert Methods ---
  showSuccessAlert: boolean = false;
  successAlertMessage: string = '';
  successAlertTitle: string = 'Başarılı';
  successToastClosing: boolean = false;
  successToastTimeout: any;

  showSuccessToastAlert(title: string, message: string) {
    this.successAlertTitle = title;
    this.successAlertMessage = message;
    this.showSuccessAlert = true;
    this.successToastClosing = false;

    if (this.successToastTimeout) {
      clearTimeout(this.successToastTimeout);
    }

    // Auto close after 5 seconds
    this.successToastTimeout = setTimeout(() => {
      this.closeSuccessToastAlert();
    }, 5000);
  }

  closeSuccessToastAlert() {
    if (!this.showSuccessAlert) return;
    this.successToastClosing = true;
    setTimeout(() => {
      this.showSuccessAlert = false;
      this.successToastClosing = false;
    }, 300); // Wait for animation
  }
}