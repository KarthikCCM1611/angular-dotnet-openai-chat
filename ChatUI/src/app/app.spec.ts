import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter(routes)]
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    expect(app).toBeTruthy();
  });

  it('provides navigation links for both chat versions', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const links = Array.from(
      fixture.nativeElement.querySelectorAll('nav[aria-label="Chat version navigation"] a')
    ) as HTMLAnchorElement[];

    expect(links.map(link => link.textContent?.trim())).toEqual(['V1', 'V2', 'V3']);
    expect(links.map(link => link.getAttribute('href'))).toEqual(['/', '/v2', '/v3']);
  });
});
