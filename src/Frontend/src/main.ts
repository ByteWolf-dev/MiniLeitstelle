import { provideHttpClient } from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import { Roster } from './app/roster';

bootstrapApplication(Roster, { providers: [provideHttpClient()] });
