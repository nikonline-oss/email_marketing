import { FormEvent, useState } from 'react';
import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner, formatDate } from '../ui';
import type { EmailTemplate } from '../types';

export function Templates() {
  const { data, loading, error, refresh } = useAsyncData(
    () => api<EmailTemplate[]>('/templates'),
    [],
  );
  const [name, setName] = useState('');
  const [subject, setSubject] = useState('');
  const [htmlBody, setHtmlBody] = useState('');
  const [textBody, setTextBody] = useState('');
  const [description, setDescription] = useState('');
  const [actionError, setActionError] = useState<string>();
  const [busy, setBusy] = useState(false);

  async function createTemplate(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setActionError(undefined);

    try {
      await api<EmailTemplate>('/templates', {
        method: 'POST',
        body: JSON.stringify({
          name,
          subject,
          htmlBody,
          textBody: textBody || null,
          description: description || null,
        }),
      });
      setName('');
      setSubject('');
      setHtmlBody('');
      setTextBody('');
      setDescription('');
      await refresh();
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="stack">
      <ErrorBanner message={error || actionError} />

      <section className="panel">
        <div className="panel-heading">
          <h2>Новый шаблон</h2>
        </div>
        <form className="stack-form" onSubmit={createTemplate}>
          <div className="inline-form">
            <input
              placeholder="Название"
              value={name}
              onChange={event => setName(event.target.value)}
              required
            />
            <input
              placeholder="Тема"
              value={subject}
              onChange={event => setSubject(event.target.value)}
              required
            />
            <input
              placeholder="Описание"
              value={description}
              onChange={event => setDescription(event.target.value)}
            />
          </div>
          <textarea
            placeholder="HTML письма"
            rows={7}
            value={htmlBody}
            onChange={event => setHtmlBody(event.target.value)}
            required
          />
          <textarea
            placeholder="Текстовая версия"
            rows={3}
            value={textBody}
            onChange={event => setTextBody(event.target.value)}
          />
          <div>
            <button type="submit" disabled={busy}>
              Создать
            </button>
          </div>
        </form>
      </section>

      <section className="panel">
        <div className="panel-heading">
          <h2>Шаблоны</h2>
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
                  <th>Тема</th>
                  <th>Описание</th>
                  <th>Создан</th>
                </tr>
              </thead>
              <tbody>
                {(data ?? []).map(template => (
                  <tr key={template.id}>
                    <td>{template.name}</td>
                    <td>{template.subject}</td>
                    <td>{template.description || '—'}</td>
                    <td>{formatDate(template.createdAt)}</td>
                  </tr>
                ))}
                {(data ?? []).length === 0 && (
                  <tr>
                    <td colSpan={4}>Шаблонов пока нет.</td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
