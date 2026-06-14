import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class AssignmentService {
  // Backend Assignments endpoint
  private apiUrl = 'https://localhost:7049/api/Assignments';

  constructor(private http: HttpClient) {}

  createAssignment(payload: {
    title: string;
    description: string;
    language: number;
    deadline: string;
    testCode?: string | null;
    targetGradeLevel?: number;
  }): Observable<any> {
    return this.http.post<any>(this.apiUrl, payload);
  }

  getAllAssignments(): Observable<any[]> {
    return this.http.get<any[]>(this.apiUrl);
  }

  updateTestCode(assignmentId: number, testCode: string): Observable<any> {
    return this.http.put<any>(`${this.apiUrl}/${assignmentId}/test`, { testCode });
  }

  checkSimilarity(assignmentId: number): Observable<any[]> {
    return this.http.post<any[]>(`${this.apiUrl}/${assignmentId}/check-similarity`, {});
  }
}

