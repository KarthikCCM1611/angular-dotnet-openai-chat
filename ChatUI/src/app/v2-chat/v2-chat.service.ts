import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';

export interface V2ConversationSummary {
  id: string;
  title: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface V2ConversationMessage {
  role: 'user' | 'assistant';
  content: string;
  createdAtUtc: string;
  isPartial?: boolean;
}

export interface V2Conversation extends V2ConversationSummary {
  messages: V2ConversationMessage[];
}

interface V2StreamEvent {
  delta?: unknown;
  done?: unknown;
  error?: unknown;
}

@Injectable({ providedIn: 'root' })
export class V2ChatService {
  protected readonly apiUrl = `${environment.apiBaseUrl}/api/v2/conversations`;
  private readonly conversationCache = new Map<string, V2Conversation>();
  private readonly conversationCacheVersions = new Map<string, number>();
  private readonly pendingConversationRequests = new Map<
    string,
    { version: number; promise: Promise<V2Conversation> }
  >();

  async getConversations(): Promise<V2ConversationSummary[]> {
    return this.request<V2ConversationSummary[]>('');
  }

  async createConversation(): Promise<V2Conversation> {
    const conversation = await this.request<V2Conversation>('', { method: 'POST' });
    this.conversationCacheVersions.set(
      conversation.id,
      (this.conversationCacheVersions.get(conversation.id) ?? 0) + 1
    );
    this.conversationCache.set(conversation.id, conversation);
    return conversation;
  }

  async getConversation(id: string): Promise<V2Conversation> {
    const cached = this.conversationCache.get(id);
    if (cached) {
      return cached;
    }

    const version = this.conversationCacheVersions.get(id) ?? 0;
    const pending = this.pendingConversationRequests.get(id);
    if (pending?.version === version) {
      return pending.promise;
    }

    const pendingRequest = {
      version,
      promise: this.request<V2Conversation>(`/${encodeURIComponent(id)}`)
    };
    this.pendingConversationRequests.set(id, pendingRequest);
    try {
      const conversation = await pendingRequest.promise;
      if ((this.conversationCacheVersions.get(id) ?? 0) === version) {
        this.conversationCache.set(id, conversation);
      }
      return conversation;
    } finally {
      if (this.pendingConversationRequests.get(id) === pendingRequest) {
        this.pendingConversationRequests.delete(id);
      }
    }
  }

  async renameConversation(id: string, title: string): Promise<V2ConversationSummary> {
    const updated = await this.request<V2ConversationSummary>(`/${encodeURIComponent(id)}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ title })
    });
    const cached = this.conversationCache.get(id);
    this.invalidateConversationCache(id);
    if (cached) {
      this.conversationCache.set(id, {
        ...cached,
        title: updated.title,
        updatedAtUtc: updated.updatedAtUtc
      });
    }
    return updated;
  }

  async deleteConversation(id: string): Promise<void> {
    const response = await this.sendRequest(`${this.apiUrl}/${encodeURIComponent(id)}`, {
      method: 'DELETE'
    });
    if (!response.ok) {
      throw new Error(`Could not delete the conversation (HTTP ${response.status}).`);
    }
    this.invalidateConversationCache(id);
  }

  async streamMessage(
    conversationId: string,
    message: string,
    onDelta: (delta: string) => void,
    signal: AbortSignal
  ): Promise<void> {
    this.invalidateConversationCache(conversationId);
    return this.readStream(
      `${encodeURIComponent(conversationId)}/messages/stream`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message }),
        signal
      },
      onDelta
    );
  }

  async retryMessage(
    conversationId: string,
    onDelta: (delta: string) => void,
    signal: AbortSignal
  ): Promise<void> {
    this.invalidateConversationCache(conversationId);
    return this.readStream(
      `${encodeURIComponent(conversationId)}/messages/retry/stream`,
      { method: 'POST', signal },
      onDelta
    );
  }

  private invalidateConversationCache(id: string): void {
    this.conversationCache.delete(id);
    this.conversationCacheVersions.set(
      id,
      (this.conversationCacheVersions.get(id) ?? 0) + 1
    );
  }

  clearCache(): void {
    const ids = new Set([
      ...this.conversationCache.keys(),
      ...this.conversationCacheVersions.keys(),
      ...this.pendingConversationRequests.keys()
    ]);
    for (const id of ids) {
      this.invalidateConversationCache(id);
    }
    this.pendingConversationRequests.clear();
  }

  private async readStream(
    path: string,
    init: RequestInit,
    onDelta: (delta: string) => void
  ): Promise<void> {
    const response = await this.sendRequest(`${this.apiUrl}/${path}`, init);
    if (!response.ok) {
      throw new Error(
        `Could not send the message (HTTP ${response.status}). ${await response.text()}`
      );
    }
    if (!response.body) {
      throw new Error('The server did not provide a response stream.');
    }

    const reader = response.body.getReader();
    const decoder = new TextDecoder();
    let buffer = '';
    let completed = false;

    try {
      while (true) {
        const { done, value } = await reader.read();
        if (done) {
          break;
        }

        buffer += decoder.decode(value, { stream: true });
        let boundary = buffer.indexOf('\n\n');
        while (boundary >= 0) {
          completed = this.handleEvent(
            buffer.slice(0, boundary),
            onDelta
          ) || completed;
          buffer = buffer.slice(boundary + 2);
          boundary = buffer.indexOf('\n\n');
        }
      }

      buffer += decoder.decode();
      if (buffer.trim()) {
        completed = this.handleEvent(buffer, onDelta) || completed;
      }
    } finally {
      reader.releaseLock();
    }

    if (!completed) {
      throw new Error('The response stream ended before completion.');
    }
  }

  private async request<T>(path: string, init?: RequestInit): Promise<T> {
    const response = await this.sendRequest(`${this.apiUrl}${path}`, init);
    if (!response.ok) {
      throw new Error(`The V2 chat request failed (HTTP ${response.status}).`);
    }
    return response.json() as Promise<T>;
  }

  protected sendRequest(url: string, init?: RequestInit): Promise<Response> {
    return fetch(url, init);
  }

  private handleEvent(block: string, onDelta: (delta: string) => void): boolean {
    const data = block
      .split(/\r?\n/)
      .filter(line => line.startsWith('data:'))
      .map(line => line.slice('data:'.length).trim())
      .join('\n');
    if (!data) {
      return false;
    }

    const event = JSON.parse(data) as V2StreamEvent;
    if (typeof event.error === 'string') {
      throw new Error(event.error);
    }
    if (typeof event.delta === 'string') {
      onDelta(event.delta);
    }
    return event.done === true;
  }
}
