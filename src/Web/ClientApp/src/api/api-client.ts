import {
    NotesClient,
    TagsClient,
    SyncClient,
    UsersClient,
} from '../web-api-client';

let csrfToken: string | null = null;

const tokenUrl = '/api/Users/antiforgery-token';

async function refreshCsrfToken(): Promise<void> {
    const response = await fetch(tokenUrl, {
        method: 'GET',
        credentials: 'same-origin',
    });

    if (!response.ok) {
        throw new Error('Не удалось получить CSRF-токен.');
    }

    // Поддерживаем передачу токена через заголовок или JSON.
    const headerToken =
        response.headers.get('X-CSRF-TOKEN') ??
        response.headers.get('RequestVerificationToken');

    if (headerToken) {
        csrfToken = headerToken;
        return;
    }

    const data = await response.json();
    csrfToken = data.token ?? data.requestToken ?? data.csrfToken ?? null;

    if (!csrfToken) {
        throw new Error('Сервер не вернул CSRF-токен.');
    }
}

async function apiFetch(
    input: RequestInfo | URL,
    init?: RequestInit,
): Promise<Response> {
    const url = new URL(input.toString(), window.location.origin);
    const method = (init?.method ?? 'GET').toUpperCase();

    const isUnsafe = !['GET', 'HEAD', 'OPTIONS', 'TRACE'].includes(method);
    const isTokenRequest = url.pathname === tokenUrl;

    const headers = new Headers(init?.headers);

    if (isUnsafe && !isTokenRequest) {
        if (!csrfToken) {
            await refreshCsrfToken();
        }

        headers.set('X-CSRF-TOKEN', csrfToken!);
    }

    return fetch(input, {
        ...init,
        headers,
        credentials: 'same-origin',
    });
}

export const api = {
    notes: new NotesClient('', { fetch: apiFetch }),
    tags: new TagsClient('', { fetch: apiFetch }),
    sync: new SyncClient('', { fetch: apiFetch }),
    users: new UsersClient('', { fetch: apiFetch }),
    refreshCsrfToken,
};

export function getCsrfToken(): string {
    if (!csrfToken) {
        throw new Error('CSRF-токен ещё не получен.');
    }

    return csrfToken;
}