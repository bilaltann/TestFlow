import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface SimilarityPair {
  leftStudent: string;
  rightStudent: string;
  leftFile: string;
  rightFile: string;
  similarity: number;
  similarityPercent: number;
  longestFragment: number;
  totalOverlap: number;
  severityLevel: string;
}

export interface DolosAnalysisResponse {
  success: boolean;
  error: string | null;
  pairs: SimilarityPair[];
  analysisDurationMs: number;
}

@Injectable({
  providedIn: 'root'
})
export class DolosService {
  private apiUrl = 'https://localhost:7049/api/Dolos';

  constructor(private http: HttpClient) {}

  analyze(formData: FormData): Observable<DolosAnalysisResponse> {
    return this.http.post<DolosAnalysisResponse>(`${this.apiUrl}/analyze`, formData);
  }

  checkHealth(): Observable<any> {
    return this.http.get<any>(`${this.apiUrl}/health`);
  }
}
