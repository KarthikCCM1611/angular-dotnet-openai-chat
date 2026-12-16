import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { Chat } from './chat';
import { ChatResponse, ChatService } from './chat.service';

describe('Chat', () => {
  let responseSubject: Subject<ChatResponse>;

  beforeEach(async () => {
    responseSubject = new Subject<ChatResponse>();
    await TestBed.configureTestingModule({
      imports: [Chat],
      providers: [
        {
          provide: ChatService,
          useValue: { send: () => responseSubject.asObservable() }
        }
      ]
    }).compileComponents();
  });

  it('renders an assistant reply delivered asynchronously', async () => {
    const fixture = TestBed.createComponent(Chat);
    fixture.detectChanges();

    fixture.componentInstance.draft.set('Hello');
    fixture.componentInstance.sendMessage();
    responseSubject.next({ reply: 'Hello back' });

    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).toContain('Hello back');
  });
});
