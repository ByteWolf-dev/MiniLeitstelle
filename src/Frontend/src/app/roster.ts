import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom, Observable } from 'rxjs';
import { Shift } from './shift';
import { ShiftService } from './shift.service';

@Component({
  selector: 'app-roster',
  imports: [FormsModule],
  templateUrl: './roster.html',
  styleUrl: './roster.css'
})
export class Roster {
  private service = inject(ShiftService);

  readonly types = ['RTW', 'NKW', 'KTW', 'BKT', 'BH', 'LS', 'SW'];

  date = signal(today());
  shifts = signal<Shift[]>([]);
  edited = signal<Shift | null>(null);
  message = signal('');

  constructor() {
    this.load();
  }

  async load() {
    const date = this.date();
    const shifts = await this.ask(this.service.getDay(date));
    if (shifts && date === this.date()) this.shifts.set(shifts);
  }

  showDay(date: string) {
    if (!date) return;
    this.date.set(date);
    this.shifts.set([]);
    this.edited.set(null);
    this.load();
  }

  showToday() {
    this.showDay(today());
  }

  move(days: number) {
    const date = new Date(this.date() + 'T12:00');
    date.setDate(date.getDate() + days);
    this.showDay(toText(date));
  }

  add() {
    this.edited.set({
      id: 0, date: this.date(), start: '07:00', end: '19:00', type: 'RTW', car: '',
      driver: '', medic: '', third: '', fourth: '', isNight: false
    });
  }

  edit(shift: Shift) {
    this.edited.set({ ...shift });
  }

  async save(shift: Shift) {
    const request = shift.id === 0 ? this.service.create(shift) : this.service.update(shift);
    if (await this.change(request)) this.edited.set(null);
  }

  async remove(shift: Shift) {
    if (!confirm(`Delete the shift of ${shift.driver}?`)) return;
    if (await this.change(this.service.delete(shift.id))) this.edited.set(null);
  }

  private async change(request: Observable<unknown>) {
    const answer = await this.ask(request);
    if (answer === undefined) return false;
    await this.load();
    return true;
  }

  private async ask<T>(request: Observable<T>) {
    try {
      const answer = await firstValueFrom(request);
      this.message.set('');
      return answer;
    } catch (error) {
      this.message.set(reason(error));
      return undefined;
    }
  }
}

function today() {
  return toText(new Date());
}

function toText(date: Date) {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

function reason(error: unknown) {
  const problem = error instanceof HttpErrorResponse ? error.error : null;
  if (problem?.errors) return Object.values(problem.errors).flat().join(' ');
  return problem?.detail ?? 'The server does not answer.';
}
