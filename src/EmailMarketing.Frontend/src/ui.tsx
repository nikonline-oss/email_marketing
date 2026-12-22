const statusLabels: Record<string, string> = {
  Draft: 'Черновик',
  Scheduled: 'Запланирована',
  Preparing: 'Подготовка',
  Sending: 'Отправка',
  Paused: 'На паузе',
  Sent: 'Отправлена',
  Cancelled: 'Отменена',
  Failed: 'Ошибка',
  Pending: 'Ожидает',
  Skipped: 'Пропущено',
};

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
  return `status-badge status-${status.toLowerCase()}`;
}

export function statusLabel(status: string): string {
  return statusLabels[status] ?? status;
}

export function segmentKindLabel(kind: string): string {
  if (kind === 'Static') {
    return 'Статический';
  }

  if (kind === 'Dynamic') {
    return 'Динамический';
  }

  return kind;
}
