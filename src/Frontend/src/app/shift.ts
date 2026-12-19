export interface Shift {
  id: number;
  date: string;
  start: string;
  end: string;
  type: string;
  car: string | null;
  driver: string;
  medic: string | null;
  third: string | null;
  fourth: string | null;
  isNight: boolean;
}
