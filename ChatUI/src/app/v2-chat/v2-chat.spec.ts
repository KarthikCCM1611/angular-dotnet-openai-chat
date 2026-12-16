import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { V2Chat } from './v2-chat';
import {
  V2ChatService,
  V2Conversation,
  V2ConversationSummary
} from './v2-chat.service';

describe('V2Chat', () => {
  let conversation: V2Conversation;
  let deleteRequests: string[];
  let conversationLoads: string[];
  let service: {
    getConversations: () => Promise<V2ConversationSummary[]>;
    createConversation: () => Promise<V2Conversation>;
    getConversation: (id: string) => Promise<V2Conversation>;
    renameConversation: (id: string, title: string) => Promise<V2ConversationSummary>;
    deleteConversation: (id: string) => Promise<void>;
    streamMessage: (
      id: string,
      message: string,
      onDelta: (delta: string) => void,
      signal: AbortSignal
    ) => Promise<void>;
    retryMessage: (
      id: string,
      onDelta: (delta: string) => void,
      signal: AbortSignal
    ) => Promise<void>;
  };

  beforeEach(async () => {
    deleteRequests = [];
    conversationLoads = [];
    conversation = {
      id: 'conversation-id',
      title: 'Hello',
      createdAtUtc: new Date().toISOString(),
      updatedAtUtc: new Date().toISOString(),
      messages: [
        {
          role: 'user',
          content: 'Hello',
          createdAtUtc: new Date().toISOString()
        },
        {
          role: 'assistant',
          content: 'Streamed reply',
          createdAtUtc: new Date().toISOString()
        }
      ]
    };
    service = {
      getConversations: async () => [],
      createConversation: async () => conversation,
      getConversation: async id => {
        conversationLoads.push(id);
        return { ...conversation, id };
      },
      renameConversation: async (id, title) => ({
        id,
        title,
        createdAtUtc: conversation.createdAtUtc,
        updatedAtUtc: conversation.updatedAtUtc
      }),
      deleteConversation: async id => {
        deleteRequests.push(id);
      },
      streamMessage: async (_id, _message, onDelta) => {
        onDelta('Streamed reply');
      },
      retryMessage: async (_id, onDelta) => {
        onDelta('Retried reply');
      }
    };

    await TestBed.configureTestingModule({
      imports: [V2Chat],
      providers: [{ provide: V2ChatService, useValue: service }]
    }).compileComponents();
  });

  it('streams a reply and reloads the saved conversation', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    component.selectedConversationId.set(conversation.id);
    component.draft.set('Hello');

    await component.sendMessage();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Streamed reply');
    expect(component.messages().map(message => message.content)).toEqual([
      'Hello',
      'Streamed reply'
    ]);
  });

  it('creates a conversation automatically when sending the first prompt', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    const calls: string[] = [];
    service.createConversation = async () => {
      calls.push('create');
      return { ...conversation, title: 'New conversation', messages: [] };
    };
    service.streamMessage = async (_id, message, onDelta) => {
      calls.push(`send:${message}`);
      onDelta('Streamed reply');
    };
    service.getConversation = async () => ({
      ...conversation,
      title: 'Explain how this works'
    });
    service.getConversations = async () => [{
      id: conversation.id,
      title: 'Explain how this works',
      createdAtUtc: conversation.createdAtUtc,
      updatedAtUtc: conversation.updatedAtUtc
    }];
    component.draft.set('Explain how this works');

    await component.sendMessage();

    expect(calls).toEqual(['create', 'send:Explain how this works']);
    expect(component.selectedConversationId()).toBe(conversation.id);
    expect(component.messages().map(message => message.content)).toEqual([
      'Hello',
      'Streamed reply'
    ]);
  });

  it('uses cached conversation data when switching back to a loaded chat', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;

    await component.openConversation('chat-1');
    await component.openConversation('chat-2');
    await component.openConversation('chat-1');

    expect(conversationLoads).toEqual(['chat-1', 'chat-2']);
  });

  it('keeps a blank new chat active when saved conversations load', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    service.getConversations = async () => [{
      id: 'chat-1',
      title: 'Saved chat',
      createdAtUtc: conversation.createdAtUtc,
      updatedAtUtc: conversation.updatedAtUtc
    }];

    await component.loadConversations();

    expect(component.conversations()).toHaveLength(1);
    expect(component.selectedConversationId()).toBe('');
    expect(component.messages()).toEqual([]);
    expect(conversationLoads).toEqual([]);
  });

  it('does not request data when the clicked conversation is already active', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    component.selectedConversationId.set('chat-1');
    component.messages.set(conversation.messages);

    await component.selectConversation('chat-1');

    expect(conversationLoads).toEqual([]);
    expect(component.messages()).toEqual(conversation.messages);
  });

  it('does not send a second detail request for cached conversation data', async () => {
    const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(conversation), {
        status: 200,
        headers: { 'Content-Type': 'application/json' }
      })
    );
    const chatService = new V2ChatService();

    try {
      await Promise.all([
        chatService.getConversation(conversation.id),
        chatService.getConversation(conversation.id)
      ]);
      await chatService.getConversation(conversation.id);

      expect(fetch).toHaveBeenCalledTimes(1);
    } finally {
      fetch.mockRestore();
    }
  });

  it('saves an edited conversation name to the list', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    component.conversations.set([
      {
        id: 'chat-1',
        title: 'Chat 1',
        createdAtUtc: conversation.createdAtUtc,
        updatedAtUtc: conversation.updatedAtUtc
      },
      {
        id: conversation.id,
        title: 'Chat 2',
        createdAtUtc: conversation.createdAtUtc,
        updatedAtUtc: conversation.updatedAtUtc
      }
    ]);

    component.startRenaming(component.conversations()[1]);
    component.titleDraft.set('  Project notes  ');
    await component.saveConversationTitle(conversation.id);

    expect(component.conversations().map(item => item.id)).toEqual([
      'chat-1',
      conversation.id
    ]);
    expect(component.conversations()[1].title).toBe('Project notes');
    expect(component.editingConversationId()).toBe('');
  });

  it('moves a conversation to the top when sending a prompt', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    const chat1: V2ConversationSummary = {
      id: 'chat-1',
      title: 'Chat 1',
      createdAtUtc: conversation.createdAtUtc,
      updatedAtUtc: '2025-01-02T00:00:00.000Z'
    };
    const chat2: V2ConversationSummary = {
      id: conversation.id,
      title: 'Chat 2',
      createdAtUtc: conversation.createdAtUtc,
      updatedAtUtc: '2025-01-01T00:00:00.000Z'
    };
    component.conversations.set([chat1, chat2]);
    component.selectedConversationId.set(chat2.id);
    component.draft.set('Continue');
    service.getConversations = async () => [
      { ...chat2, updatedAtUtc: new Date().toISOString() },
      chat1
    ];

    await component.sendMessage();

    expect(component.conversations().map(item => item.id)).toEqual([
      chat2.id,
      chat1.id
    ]);
  });

  it('asks for confirmation before deleting a conversation', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    const summary: V2ConversationSummary = {
      id: conversation.id,
      title: 'Project notes',
      createdAtUtc: conversation.createdAtUtc,
      updatedAtUtc: conversation.updatedAtUtc
    };
    component.conversations.set([summary]);

    component.requestDelete(summary);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Delete this conversation?');
    expect(fixture.nativeElement.textContent).toContain('Project notes');
    expect(deleteRequests).toEqual([]);

    await component.confirmDeleteConversation();

    expect(deleteRequests).toEqual([conversation.id]);
    expect(component.pendingDelete()).toBeNull();
  });

  it('cancels rename mode when switching conversations', async () => {
    const fixture = TestBed.createComponent(V2Chat);
    const component = fixture.componentInstance;
    const chat1: V2ConversationSummary = {
      id: 'chat-1',
      title: 'Chat 1',
      createdAtUtc: conversation.createdAtUtc,
      updatedAtUtc: conversation.updatedAtUtc
    };
    const chat2: V2ConversationSummary = {
      id: 'chat-2',
      title: 'Chat 2',
      createdAtUtc: conversation.createdAtUtc,
      updatedAtUtc: conversation.updatedAtUtc
    };
    component.conversations.set([chat1, chat2]);
    component.selectedConversationId.set(chat1.id);
    component.startRenaming(chat1);

    await component.openConversation(chat2.id);

    expect(component.selectedConversationId()).toBe(chat2.id);
    expect(component.editingConversationId()).toBe('');
    expect(component.titleDraft()).toBe('');
  });
});
