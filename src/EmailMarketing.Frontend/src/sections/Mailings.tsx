import { FormEvent, useState } from 'react';
import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner, formatDate, segmentKindLabel, statusClass, statusLabel } from '../ui';
import type {
  Campaign,
  EmailTemplate,
  Mailing,
  MailingStatistics,
  Recipient,
  Segment,
} from '../types';

async function loadData() {
  const [mailings, campaigns, segments, templates] = await Promise.all([
    api<Mailing[]>('/mailings'),
    api<Campaign[]>('/campaigns'),
    api<Segment[]>('/segments'),
    api<EmailTemplate[]>('/templates'),
  ]);
  return { mailings, campaigns, segments, templates };
}

async function loadDetails(id: string) {
  const [statistics, recipients] = await Promise.all([
    api<MailingStatistics>(`/mailings/${id}/statistics`),
    api<Recipient[]>(`/mailings/${id}/recipients`),
  ]);
  return { statistics, recipients };
}

export function Mailings() {
  const { data, loading, error, refresh } = useAsyncData(loadData, []);
  const [name, setName] = useState('');
  const [campaignId, setCampaignId] = useState('');
  const [segmentId, setSegmentId] = useState('');
  const [templateId, setTemplateId] = useState('');
  const [subject, setSubject] = useState('');
  const [htmlBody, setHtmlBody] = useState('');
  const [textBody, setTextBody] = useState('');
  const [fromEmail, setFromEmail] = useState('');
  const [selected, setSelected] = useState<Mailing>();
  const [statistics, setStatistics] = useState<MailingStatistics>();
  const [recipients, setRecipients] = useState<Recipient[]>([]);
  const [detailsError, setDetailsError] = useState<string>();
  const [actionError, setActionError] = useState<string>();
  const [detailsLoading, setDetailsLoading] = useState(false);
  const [busy, setBusy] = useState(false);

  async function openMailing(mailing: Mailing) {
    setSelected(mailing);
    setDetailsLoading(true);
    setDetailsError(undefined);

    try {
      const details = await loadDetails(mailing.id);
      setStatistics(details.statistics);
      setRecipients(details.recipients);
    } catch (caught) {
      setDetailsError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setDetailsLoading(false);
    }
  }

  async function refreshMailing(mailing: Mailing) {
    await refresh();
    await openMailing(mailing);
  }

  async function createMailing(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setActionError(undefined);

    try {
      const created = await api<Mailing>('/mailings', {
        method: 'POST',
        body: JSON.stringify({
          campaignId: campaignId || null,
          templateId: templateId || null,
          name,
          subject: subject || null,
          htmlBody: htmlBody || null,
          textBody: textBody || null,
          fromEmail: fromEmail || null,
          fromName: null,
          segments: [{ segmentId, include: true }],
        }),
      });
      setName('');
      setSubject('');
      setHtmlBody('');
      setTextBody('');
      await refresh();
      await openMailing(created);
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  async function action(path: string, body?: unknown) {
    if (!selected) {
      return;
    }

    setBusy(true);
    setActionError(undefined);

    try {
      await api<Mailing>(`/mailings/${selected.id}/${path}`, {
        method: 'POST',
        body: body === undefined ? undefined : JSON.stringify(body),
      });
      await refreshMailing(selected);
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  function sendTest() {
    const email = window.prompt('Email для тестовой отправки', '');
    if (email) {
      void action('test', { toEmail: email });
    }
  }

  const campaignNames = new Map((data?.campaigns ?? []).map(item => [item.id, item.name]));
  const selectedName = selected
    ? (data?.mailings.find(item => item.id === selected.id) ?? selected).name
    : undefined;

  return (
    <div className="stack">
      <ErrorBanner message={error || actionError || detailsError} />

      <section className="panel">
        <div className="panel-heading">
          <h2>Новая рассылка</h2>
        </div>
        <form className="stack-form" onSubmit={createMailing}>
          <div className="inline-form">
            <input
              placeholder="Название"
              value={name}
              onChange={event => setName(event.target.value)}
              required
            />
            <select
              value={campaignId}
              onChange={event => setCampaignId(event.target.value)}
              required
            >
              <option value="">Кампания</option>
              {(data?.campaigns ?? []).map(item => (
                <option key={item.id} value={item.id}>
                  {item.name} {item.isActive ? '' : '(неактивна)'}
                </option>
              ))}
            </select>
            <select
              value={segmentId}
              onChange={event => setSegmentId(event.target.value)}
              required
            >
              <option value="">Сегмент</option>
              {(data?.segments ?? []).map(item => (
                <option key={item.id} value={item.id}>
                  {item.name} ({segmentKindLabel(item.kind)})
                </option>
              ))}
            </select>
            <select value={templateId} onChange={event => setTemplateId(event.target.value)}>
              <option value="">Без шаблона</option>
              {(data?.templates ?? []).map(item => (
                <option key={item.id} value={item.id}>
                  {item.name}
                </option>
              ))}
            </select>
          </div>
          <div className="inline-form">
            <input
              placeholder="Тема"
              value={subject}
              onChange={event => setSubject(event.target.value)}
            />
            <input
              type="email"
              placeholder="Отправитель (необязательно)"
              value={fromEmail}
              onChange={event => setFromEmail(event.target.value)}
            />
          </div>
          <textarea
            placeholder="HTML письма"
            rows={6}
            value={htmlBody}
            onChange={event => setHtmlBody(event.target.value)}
          />
          <textarea
            placeholder="Текстовая версия"
            rows={3}
            value={textBody}
            onChange={event => setTextBody(event.target.value)}
          />
          <div>
            <button type="submit" disabled={busy || !campaignId || !segmentId}>
              Создать черновик
            </button>
          </div>
        </form>
      </section>

      <section className="panel">
        <div className="panel-heading">
          <h2>Рассылки</h2>
          <button type="button" className="ghost" onClick={() => void refresh()} disabled={busy}>
            Обновить
          </button>
        </div>
        {loading && !data ? (
          <p>Загрузка...</p>
        ) : (
          <div className="table-wrap">
            <table className="table table-hover">
              <thead>
                <tr>
                  <th>Название</th>
                  <th>Кампания</th>
                  <th>Статус</th>
                  <th>Создана</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {(data?.mailings ?? []).map(mailing => (
                  <tr key={mailing.id}>
                    <td>{mailing.name}</td>
                    <td>{campaignNames.get(mailing.campaignId) ?? mailing.campaignId}</td>
                    <td>
                      <span className={statusClass(mailing.status)}>
                        {statusLabel(mailing.status)}
                      </span>
                    </td>
                    <td>{formatDate(mailing.createdAt)}</td>
                    <td className="actions">
                      <button
                        type="button"
                        className="ghost"
                        onClick={() => void openMailing(mailing)}
                        disabled={busy}
                      >
                        Открыть
                      </button>
                    </td>
                  </tr>
                ))}
                {(data?.mailings ?? []).length === 0 && (
                  <tr>
                    <td colSpan={5}>Рассылок пока нет.</td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {selected && (
        <section className="panel">
          <div className="panel-heading">
            <h2>Рассылка: {selectedName}</h2>
            <span className={statusClass(selected.status)}>{statusLabel(selected.status)}</span>
          </div>

          <div className="button-row">
            <button type="button" onClick={() => void action('send-now')} disabled={busy}>
              Отправить сейчас
            </button>
            <button type="button" className="ghost" onClick={() => void action('pause')} disabled={busy}>
              Пауза
            </button>
            <button type="button" className="ghost" onClick={() => void action('resume')} disabled={busy}>
              Продолжить
            </button>
            <button type="button" className="ghost danger" onClick={() => void action('cancel')} disabled={busy}>
              Отменить
            </button>
            <button type="button" className="ghost" onClick={sendTest} disabled={busy}>
              Тестовая отправка
            </button>
          </div>

          <ErrorBanner message={detailsError} />

          {detailsLoading ? (
            <p>Загрузка статистики...</p>
          ) : (
            <>
              {statistics && (
                <div className="metric-grid small">
                  <div className="metric">
                    <span>Всего</span>
                    <strong>{statistics.total}</strong>
                  </div>
                  <div className="metric">
                    <span>Отправлено</span>
                    <strong>{statistics.sent}</strong>
                  </div>
                  <div className="metric">
                    <span>Ошибок</span>
                    <strong>{statistics.failed}</strong>
                  </div>
                  <div className="metric">
                    <span>Открыто</span>
                    <strong>{statistics.opened}</strong>
                  </div>
                  <div className="metric">
                    <span>Клики</span>
                    <strong>{statistics.clicked}</strong>
                  </div>
                </div>
              )}

              <h3>Получатели</h3>
              <div className="table-wrap">
                <table className="table table-hover">
                  <thead>
                    <tr>
                      <th>Email</th>
                      <th>Статус</th>
                      <th>Попытки</th>
                      <th>Отправлено</th>
                      <th>Открыто</th>
                      <th>Клики</th>
                    </tr>
                  </thead>
                  <tbody>
                    {recipients.map(recipient => (
                      <tr key={recipient.id}>
                        <td>{recipient.email}</td>
                        <td>{statusLabel(recipient.status)}</td>
                        <td>{recipient.attempts}</td>
                        <td>{formatDate(recipient.sentAt)}</td>
                        <td>{formatDate(recipient.openedAt)}</td>
                        <td>{recipient.clickCount}</td>
                      </tr>
                    ))}
                    {recipients.length === 0 && (
                      <tr>
                        <td colSpan={6}>Очередь получателей пока пуста.</td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </section>
      )}
    </div>
  );
}
