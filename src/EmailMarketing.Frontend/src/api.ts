export class ApiError extends Error {
  status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

const apiKeyStorage = 'emailMarketing.apiKey';

export function getApiKey(): string {
  return localStorage.getItem(apiKeyStorage) || import.meta.env.VITE_API_KEY || '';
}

export function setApiKey(value: string): void {
  localStorage.setItem(apiKeyStorage, value.trim());
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  const apiKey = getApiKey();

  if (apiKey) {
    headers.set('X-Api-Key', apiKey);
  }

  if (init.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  const response = await fetch(`/api/email-marketing${path}`, {
    ...init,
    headers,
  });

  if (!response.ok) {
    let message = `HTTP ${response.status}`;

    try {
      const body = await response.json();
      message = body.detail || body.title || message;
    } catch {
      // Оставляем общий текст HTTP-статуса.
    }

    throw new ApiError(response.status, message);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

export function jsonBody(value: unknown): string {
  return JSON.stringify(value);
}
