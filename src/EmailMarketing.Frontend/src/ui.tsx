export function ErrorBanner({ message }: { message?: string }) {
  if (!message) {
    return null;
  }

  return <div className="error-banner">{message}</div>;
}

export function formatDate(value: string | null): string {
  if (!value) {
    return '—';
  }

  return new Date(value).toLocaleString('ru-RU');
}

export function statusClass(status: string): string {
  return `status status-${status.toLowerCase()}`;
}
