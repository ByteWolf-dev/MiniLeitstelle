import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Shift } from './shift';

@Injectable({ providedIn: 'root' })
export class ShiftService {
  private http = inject(HttpClient);

  create(shift: Shift) {
    return this.http.post('/api/shifts', shift);
  }

  getDay(date: string) {
    return this.http.get<Shift[]>('/api/shifts', { params: { date } });
  }

  update(shift: Shift) {
    return this.http.put(`/api/shifts/${shift.id}`, shift);
  }

  delete(id: number) {
    return this.http.delete(`/api/shifts/${id}`);
  }
}
