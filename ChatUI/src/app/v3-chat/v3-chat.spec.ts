import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { Router } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { V3AuthService } from './v3-auth.service';
import { V3ChatService } from './v3-chat.service';
import { V3Chat } from './v3-chat';

interface FakeSpeechResult extends ArrayLike<{ transcript: string }> {
  isFinal: boolean;
}

interface FakeSpeechEvent extends Event {
  results: ArrayLike<FakeSpeechResult>;
}

interface FakeSpeechErrorEvent extends Event {
  error: string;
}

class FakeSpeechRecognition {
  static instance: FakeSpeechRecognition;

  lang = '';
  continuous = false;
  interimResults = false;
  onresult: ((event: FakeSpeechEvent) => void) | null = null;
  onerror: ((event: FakeSpeechErrorEvent) => void) | null = null;
  onend: (() => void) | null = null;
  started = false;
  stopped = false;

  constructor() {
    FakeSpeechRecognition.instance = this;
  }

  start(): void {
    this.started = true;
  }

  stop(): void {
    this.stopped = true;
    this.onend?.();
  }
}

describe('V3Chat voice input', () => {
  let originalSpeechRecognition: PropertyDescriptor | undefined;

  beforeEach(async () => {
    originalSpeechRecognition = Object.getOwnPropertyDescriptor(window, 'SpeechRecognition');
    Object.defineProperty(window, 'SpeechRecognition', {
      configurable: true,
      value: FakeSpeechRecognition
    });

    await TestBed.configureTestingModule({
      imports: [V3Chat],
      providers: [
        {
          provide: V3ChatService,
          useValue: { getConversations: async () => [] }
        },
        {
          provide: V3AuthService,
          useValue: { currentUser: signal(null) }
        },
        {
          provide: Router,
          useValue: { navigateByUrl: async () => true }
        }
      ]
    }).compileComponents();
  });

  afterEach(() => {
    if (originalSpeechRecognition) {
      Object.defineProperty(window, 'SpeechRecognition', originalSpeechRecognition);
    } else {
      Reflect.deleteProperty(window, 'SpeechRecognition');
    }
    TestBed.resetTestingModule();
  });

  it('adds recognized speech to the draft and lets the user stop listening', () => {
    const fixture = TestBed.createComponent(V3Chat);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.draft.set('Please explain');
    component.toggleVoiceInput();

    const recognition = FakeSpeechRecognition.instance;
    expect(recognition.started).toBe(true);
    expect(recognition.lang).toBe(navigator.language);

    const result = Object.assign([{ transcript: 'this topic' }], { isFinal: true });
    recognition.onresult?.(Object.assign(new Event('result'), { results: [result] }));
    expect(component.draft()).toBe('Please explain this topic');

    component.toggleVoiceInput();
    expect(recognition.stopped).toBe(true);
    expect(component.isRecordingVoice()).toBe(false);
    fixture.destroy();
  });
});
