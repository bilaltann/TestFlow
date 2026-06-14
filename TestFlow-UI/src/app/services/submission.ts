import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class SubmissionService {
  // .NET API adresin (Visual Studio'da gördüğün port)
  // launchSettings.json'a göre:
  // - https: https://localhost:7049
  // - http : http://localhost:5177
  // Not: Backend'de HTTPS redirection açık olduğu için HTTP (5177) çağrısı preflight'ta redirect'e düşüp CORS hatası verebilir.
  private apiUrl = 'https://localhost:7049/api/Submissions';

  constructor(private http: HttpClient) { }

  // Öğrenci kodunu API'ye gönderen metod
  submitCode(assignmentId: number, studentName: string, code: string): Observable<any> {
    const body = { assignmentId, studentName, code };
    return this.http.post<any>(this.apiUrl, body);
  }

  runCodeWithoutSaving(assignmentId: number, code: string): Observable<any> {
    const body = { assignmentId, studentName: 'run_only', code };
    return this.http.post<any>(`${this.apiUrl}/run`, body);
  }

  // Docker durumunu sorgulayan metod
  getStatus(submissionId: number): Observable<any> {
    return this.http.get<any>(`${this.apiUrl}/${submissionId}/status`);
  }

  // Manuel test (çalıştır) butonu için metod
  runManualTest(submissionId: number): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/${submissionId}/retest`, {});
  }

  getAllSubmissions(): Observable<any[]> {
    return this.http.get<any[]>(this.apiUrl);
  }

  detectAi(submissionId: number): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/${submissionId}/detect-ai`, {});
  }
}