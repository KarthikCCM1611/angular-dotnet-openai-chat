import { Component, ElementRef, signal, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChatMessage, ChatService } from './chat.service';

@Component({
  selector: 'app-chat',
  imports: [FormsModule],
  templateUrl: './chat.html',
  styleUrl: './chat.css'
})
export class Chat {
  readonly messages = signal<ChatMessage[]>([]);
  readonly draft = signal('');
  readonly isLoading = signal(false);
  readonly errorMessage = signal('');

  @ViewChild('messagesContainer')
  private messagesContainer?: ElementRef<HTMLDivElement>;

  constructor(private readonly chatService: ChatService) {}

  sendMessage(): void {
    const message = this.draft().trim();
    if (!message || this.isLoading()) {
      return;
    }

    const history = this.messages().map(item => ({ ...item }));
    this.messages.update(items => [...items, { role: 'user', content: message }]);
    this.draft.set('');
    this.errorMessage.set('');
    this.isLoading.set(true);
    this.scrollToLatest();

    this.chatService.send({ message, history }).subscribe({
      next: response => {
        this.messages.update(items => [
          ...items,
          { role: 'assistant', content: response.reply }
        ]);
        this.isLoading.set(false);
        this.scrollToLatest();
      },
      error: () => {
        this.errorMessage.set(
          'Sorry, I could not reach the assistant. Please try again.'
        );
        this.isLoading.set(false);
      }
    });
  }

  private scrollToLatest(): void {
    setTimeout(() => {
      const element = this.messagesContainer?.nativeElement;
      if (element) {
        element.scrollTop = element.scrollHeight;
      }
    });
  }
}
