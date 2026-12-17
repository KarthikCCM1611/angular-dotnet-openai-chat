import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { V3AuthService } from './v3-auth.service';
import { V3ChatService } from './v3-chat.service';

describe('V3ChatService', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sends cookie-authenticated mutations with an antiforgery header', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    const authService = TestBed.inject(V3AuthService);
    vi.spyOn(authService, 'getCsrfToken').mockResolvedValue('csrf-token');
    const chatService = new V3ChatService(authService);
    const conversation = {
      id: 'conversation-id',
      title: 'New conversation',
      createdAtUtc: '2026-01-01T00:00:00.000Z',
      updatedAtUtc: '2026-01-01T00:00:00.000Z',
      messages: []
    };
    const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(conversation), {
        status: 201,
        headers: { 'Content-Type': 'application/json' }
      })
    );

    await expect(chatService.createConversation()).resolves.toEqual(conversation);

    const request = fetch.mock.calls[0];
    expect(request[1]?.credentials).toBe('include');
    expect(new Headers(request[1]?.headers).get('X-CSRF-TOKEN')).toBe('csrf-token');
  });
});
