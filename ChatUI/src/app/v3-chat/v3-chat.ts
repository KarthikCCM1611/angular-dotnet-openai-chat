import { Component, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { V2Chat } from '../v2-chat/v2-chat';
import { V2ChatService } from '../v2-chat/v2-chat.service';
import { V3AuthService } from './v3-auth.service';
import { V3ChatService } from './v3-chat.service';

interface SpeechRecognitionAlternativeLike {
  transcript: string;
}

interface SpeechRecognitionResultLike extends ArrayLike<SpeechRecognitionAlternativeLike> {
  isFinal: boolean;
}

interface SpeechRecognitionEventLike extends Event {
  results: ArrayLike<SpeechRecognitionResultLike>;
}

interface SpeechRecognitionErrorEventLike extends Event {
  error: string;
}

interface SpeechRecognitionLike {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((event: SpeechRecognitionEventLike) => void) | null;
  onerror: ((event: SpeechRecognitionErrorEventLike) => void) | null;
  onend: (() => void) | null;
  start(): void;
  stop(): void;
}

interface SpeechRecognitionWindow extends Window {
  SpeechRecognition?: new () => SpeechRecognitionLike;
  webkitSpeechRecognition?: new () => SpeechRecognitionLike;
}

@Component({
  selector: 'app-v3-chat',
  standalone: true,
  imports: [FormsModule],
  providers: [
    { provide: V2ChatService, useExisting: V3ChatService }
  ],
  templateUrl: './v3-chat.html',
  styleUrl: './v3-chat.css'
})
export class V3Chat extends V2Chat implements OnInit, OnDestroy {
  readonly isSigningOut = signal(false);
  readonly isVoiceSupported = signal(false);
  readonly isRecordingVoice = signal(false);

  private speechRecognition?: SpeechRecognitionLike;
  private voiceDraftPrefix = '';

  constructor(
    readonly v3ChatService: V3ChatService,
    readonly authService: V3AuthService,
    private readonly router: Router
  ) {
    super(v3ChatService);
  }

  override ngOnInit(): void {
    super.ngOnInit();
    this.isVoiceSupported.set(this.getSpeechRecognitionConstructor() !== undefined);
  }

  ngOnDestroy(): void {
    if (this.speechRecognition) {
      this.speechRecognition.onresult = null;
      this.speechRecognition.onerror = null;
      this.speechRecognition.onend = null;
      this.speechRecognition.stop();
      this.speechRecognition = undefined;
    }
    this.isRecordingVoice.set(false);
  }

  toggleVoiceInput(): void {
    if (this.isRecordingVoice()) {
      this.stopVoiceInput();
    } else {
      this.startVoiceInput();
    }
  }

  private startVoiceInput(): void {
    const SpeechRecognition = this.getSpeechRecognitionConstructor();
    if (!SpeechRecognition) {
      this.errorMessage.set('Voice input is not supported by this browser.');
      return;
    }

    this.errorMessage.set('');
    this.voiceDraftPrefix = this.draft().trimEnd();
    const recognition = new SpeechRecognition();
    recognition.lang = typeof navigator === 'undefined' ? 'en-US' : navigator.language;
    recognition.continuous = true;
    recognition.interimResults = true;
    recognition.onresult = event => this.updateVoiceTranscript(event);
    recognition.onerror = event => {
      this.errorMessage.set(this.voiceErrorMessage(event.error));
    };
    recognition.onend = () => {
      if (this.speechRecognition === recognition) {
        this.speechRecognition = undefined;
        this.isRecordingVoice.set(false);
      }
    };

    this.speechRecognition = recognition;
    this.isRecordingVoice.set(true);
    try {
      recognition.start();
    } catch {
      this.speechRecognition = undefined;
      this.isRecordingVoice.set(false);
      this.errorMessage.set('Could not start voice input. Check microphone permissions and try again.');
    }
  }

  private stopVoiceInput(): void {
    this.speechRecognition?.stop();
    this.isRecordingVoice.set(false);
  }

  private updateVoiceTranscript(event: SpeechRecognitionEventLike): void {
    let transcript = '';
    for (let index = 0; index < event.results.length; index++) {
      transcript += event.results[index][0]?.transcript ?? '';
    }
    const separator = this.voiceDraftPrefix && transcript ? ' ' : '';
    this.draft.set(`${this.voiceDraftPrefix}${separator}${transcript}`);
  }

  private voiceErrorMessage(error: string): string {
    if (error === 'not-allowed' || error === 'service-not-allowed') {
      return 'Microphone access was denied. Allow microphone access and try again.';
    }
    if (error === 'audio-capture') {
      return 'No microphone is available. Connect a microphone and try again.';
    }
    if (error === 'no-speech') {
      return 'No speech was detected. Try speaking again.';
    }
    return 'Voice input could not be completed. Please try again.';
  }

  private getSpeechRecognitionConstructor():
    | (new () => SpeechRecognitionLike)
    | undefined {
    if (typeof window === 'undefined') {
      return undefined;
    }
    const speechWindow = window as SpeechRecognitionWindow;
    return speechWindow.SpeechRecognition ?? speechWindow.webkitSpeechRecognition;
  }

  async signOut(): Promise<void> {
    if (this.isSigningOut()) {
      return;
    }

    this.isSigningOut.set(true);
    this.errorMessage.set('');
    try {
      await this.authService.logout();
      this.v3ChatService.clearCache();
      await this.router.navigateByUrl('/login');
    } catch {
      this.errorMessage.set('Could not sign out. Please try again.');
    } finally {
      this.isSigningOut.set(false);
    }
  }
}
