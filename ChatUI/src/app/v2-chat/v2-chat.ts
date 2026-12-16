import { Component, ElementRef, OnInit, signal, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  V2ChatService,
  V2Conversation,
  V2ConversationMessage,
  V2ConversationSummary
} from './v2-chat.service';

@Component({
  selector: 'app-v2-chat',
  imports: [FormsModule, RouterLink],
  templateUrl: './v2-chat.html',
  styleUrl: './v2-chat.css'
})
export class V2Chat implements OnInit {
  readonly conversations = signal<V2ConversationSummary[]>([]);
  readonly selectedConversationId = signal('');
  readonly messages = signal<V2ConversationMessage[]>([]);
  readonly draft = signal('');
  readonly isLoading = signal(false);
  readonly isLoadingConversations = signal(false);
  readonly isCreatingConversation = signal(false);
  readonly pendingDelete = signal<V2ConversationSummary | null>(null);
  readonly isDeletingConversation = signal(false);
  readonly editingConversationId = signal('');
  readonly titleDraft = signal('');
  readonly isSavingTitle = signal(false);
  readonly errorMessage = signal('');
  readonly canRetry = signal(false);

  @ViewChild('messagesContainer')
  private messagesContainer?: ElementRef<HTMLDivElement>;

  private readonly conversationCache = new Map<string, V2Conversation>();
  private conversationLoadVersion = 0;
  private activeRequest?: AbortController;

  constructor(private readonly chatService: V2ChatService) {}

  ngOnInit(): void {
    void this.loadConversations();
  }

  async loadConversations(): Promise<void> {
    this.isLoadingConversations.set(true);
    this.errorMessage.set('');
    try {
      const conversations = await this.chatService.getConversations();
      this.conversations.set(conversations);
    } catch {
      this.errorMessage.set('Could not load saved conversations. Please try again.');
    } finally {
      this.isLoadingConversations.set(false);
    }
  }

  async createConversation(): Promise<string | null> {
    if (this.isLoading() || this.isCreatingConversation()) {
      return null;
    }

    this.errorMessage.set('');
    this.isCreatingConversation.set(true);
    try {
      const conversation = await this.chatService.createConversation();
      this.conversationLoadVersion++;
      this.conversationCache.set(conversation.id, conversation);
      this.conversations.update(items => [
        {
          id: conversation.id,
          title: conversation.title,
          createdAtUtc: conversation.createdAtUtc,
          updatedAtUtc: conversation.updatedAtUtc
        },
        ...items
      ]);
      this.selectedConversationId.set(conversation.id);
      this.messages.set([]);
      this.canRetry.set(false);
      return conversation.id;
    } catch {
      this.errorMessage.set('Could not create a conversation. Please try again.');
      return null;
    } finally {
      this.isCreatingConversation.set(false);
    }
  }

  async openConversation(id: string): Promise<void> {
    if (this.isLoading()) {
      return;
    }

    const activeConversationId = this.selectedConversationId();
    if (activeConversationId === id) {
      return;
    }

    this.cancelRenaming();
    const loadVersion = ++this.conversationLoadVersion;
    this.selectedConversationId.set(id);
    this.messages.set([]);
    this.canRetry.set(false);
    this.errorMessage.set('');
    const cachedConversation = this.conversationCache.get(id);
    if (cachedConversation) {
      this.showConversation(cachedConversation);
      return;
    }

    try {
      const conversation = await this.chatService.getConversation(id);
      if (loadVersion !== this.conversationLoadVersion
        || this.selectedConversationId() !== id) {
        return;
      }
      this.conversationCache.set(id, conversation);
      this.showConversation(conversation);
    } catch {
      if (loadVersion === this.conversationLoadVersion
        && this.selectedConversationId() === id) {
        this.errorMessage.set('Could not open this conversation. Please try again.');
      }
    }
  }

  async selectConversation(id: string): Promise<void> {
    if (this.selectedConversationId() !== id) {
      await this.openConversation(id);
    }
  }

  requestDelete(conversation: V2ConversationSummary): void {
    if (this.isLoading() || this.isDeletingConversation()) {
      return;
    }

    this.pendingDelete.set(conversation);
    this.errorMessage.set('');
  }

  cancelDelete(): void {
    if (!this.isDeletingConversation()) {
      this.pendingDelete.set(null);
    }
  }

  async confirmDeleteConversation(): Promise<void> {
    const conversation = this.pendingDelete();
    if (!conversation || this.isDeletingConversation()) {
      return;
    }

    if (await this.deleteConversation(conversation.id)) {
      this.pendingDelete.set(null);
    }
  }

  private async deleteConversation(id: string): Promise<boolean> {
    if (this.isLoading() || this.isDeletingConversation()) {
      return false;
    }

    this.errorMessage.set('');
    this.isDeletingConversation.set(true);
    try {
      await this.chatService.deleteConversation(id);
      this.conversationCache.delete(id);
      const remaining = this.conversations().filter(item => item.id !== id);
      this.conversations.set(remaining);
      if (this.selectedConversationId() === id) {
        this.conversationLoadVersion++;
        this.selectedConversationId.set('');
        this.messages.set([]);
        this.canRetry.set(false);
        this.scrollToLatest();
        if (remaining.length > 0) {
          await this.openConversation(remaining[0].id);
        }
      }
      return true;
    } catch {
      this.errorMessage.set('Could not delete the conversation. Please try again.');
      return false;
    } finally {
      this.isDeletingConversation.set(false);
    }
  }

  startRenaming(conversation: V2ConversationSummary): void {
    this.editingConversationId.set(conversation.id);
    this.titleDraft.set(conversation.title);
    this.errorMessage.set('');
  }

  cancelRenaming(): void {
    this.editingConversationId.set('');
    this.titleDraft.set('');
  }

  async saveConversationTitle(id: string): Promise<void> {
    const title = this.titleDraft().trim();
    if (!title || !id || this.isSavingTitle()) {
      return;
    }

    this.errorMessage.set('');
    this.isSavingTitle.set(true);
    try {
      const updated = await this.chatService.renameConversation(id, title);
      this.conversations.update(items =>
        items.map(item => item.id === id ? updated : item)
      );
      const cachedConversation = this.conversationCache.get(id);
      if (cachedConversation) {
        this.conversationCache.set(id, {
          ...cachedConversation,
          title: updated.title,
          updatedAtUtc: updated.updatedAtUtc
        });
      }
      this.cancelRenaming();
    } catch {
      this.errorMessage.set('Could not rename the conversation. Please try again.');
    } finally {
      this.isSavingTitle.set(false);
    }
  }

  async sendMessage(): Promise<void> {
    const message = this.draft().trim();
    if (!message || this.isLoading() || this.isCreatingConversation()) {
      return;
    }

    let conversationId = this.selectedConversationId();
    if (!conversationId) {
      const createdConversationId = await this.createConversation();
      if (!createdConversationId) {
        return;
      }
      conversationId = createdConversationId;
    }

    this.draft.set('');
    this.messages.update(items => [
      ...items,
      this.createMessage('user', message),
      this.createMessage('assistant', '')
    ]);
    this.conversationCache.delete(conversationId);
    this.promoteConversation(conversationId);
    this.scrollToLatest();
    await this.runStream(conversationId, message, false);
  }

  async retryMessage(): Promise<void> {
    const conversationId = this.selectedConversationId();
    const lastMessage = this.messages().at(-1);
    if (
      !conversationId
      || !this.canRetry()
      || this.isLoading()
      || (lastMessage?.role !== 'user'
        && !(lastMessage?.role === 'assistant' && lastMessage.isPartial))
    ) {
      return;
    }

    this.messages.update(items => {
      const withoutPartial = items.at(-1)?.role === 'assistant'
        ? items.slice(0, -1)
        : items;
      return [...withoutPartial, this.createMessage('assistant', '')];
    });
    this.conversationCache.delete(conversationId);
    await this.runStream(conversationId, '', true);
  }

  private async runStream(
    conversationId: string,
    message: string,
    retry: boolean
  ): Promise<void> {
    this.errorMessage.set('');
    this.canRetry.set(false);
    this.isLoading.set(true);
    const controller = new AbortController();
    this.activeRequest = controller;
    try {
      const onDelta = (delta: string) => {
        this.messages.update(items => {
          const last = items.at(-1);
          if (last?.role !== 'assistant') {
            return items;
          }
          return [
            ...items.slice(0, -1),
            { ...last, content: last.content + delta }
          ];
        });
        this.scrollToLatest();
      };
      if (retry) {
        await this.chatService.retryMessage(conversationId, onDelta, controller.signal);
      } else {
        await this.chatService.streamMessage(
          conversationId,
          message,
          onDelta,
          controller.signal
        );
      }

      this.canRetry.set(false);
      try {
        await this.refreshSelectedConversation(conversationId);
        await this.refreshConversationList();
      } catch {
        this.errorMessage.set('The reply was saved, but the conversation list could not refresh.');
      }
    } catch (error) {
      this.canRetry.set(true);
      if (controller.signal.aborted) {
        try {
          await this.refreshSelectedConversation(conversationId);
        } catch {
          this.errorMessage.set('Generation stopped, but the saved conversation could not reload.');
        }
      } else {
        this.errorMessage.set(
          error instanceof Error
            ? error.message
            : 'Could not get a response. Please try again.'
        );
      }
      try {
        await this.refreshConversationList();
      } catch {
        this.errorMessage.update(message => message
            ? `${message} The conversation order could not refresh.`
            : 'The conversation order could not refresh.'
        );
      }
    } finally {
      this.activeRequest = undefined;
      this.isLoading.set(false);
    }
  }

  stopGeneration(): void {
    this.activeRequest?.abort();
  }

  private async refreshSelectedConversation(id: string): Promise<void> {
    const conversation = await this.chatService.getConversation(id);
    this.conversationCache.set(id, conversation);
    this.messages.set(conversation.messages);
    this.scrollToLatest();
  }

  private showConversation(conversation: V2Conversation): void {
    this.messages.set(conversation.messages);
    this.scrollToLatest();
    const lastMessage = conversation.messages.at(-1);
    this.canRetry.set(
      lastMessage?.role === 'user'
        || (lastMessage?.role === 'assistant' && lastMessage.isPartial === true)
    );
  }

  private async refreshConversationList(): Promise<void> {
    this.conversations.set(await this.chatService.getConversations());
  }

  private promoteConversation(id: string): void {
    const updatedAtUtc = new Date().toISOString();
    this.conversations.update(items => {
      const active = items.find(item => item.id === id);
      if (!active) {
        return items;
      }

      return [
        { ...active, updatedAtUtc },
        ...items.filter(item => item.id !== id)
      ];
    });
  }

  private createMessage(
    role: V2ConversationMessage['role'],
    content: string
  ): V2ConversationMessage {
    return { role, content, createdAtUtc: new Date().toISOString() };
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
