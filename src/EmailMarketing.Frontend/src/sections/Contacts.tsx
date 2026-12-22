import { FormEvent, useState } from 'react';
import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner } from '../ui';
import type { ConsentStatus, Contact } from '../types';

const consentOptions: ConsentStatus[] = ['Unknown', 'Confirmed', 'Declined'];
const consentLabels: Record<ConsentStatus, string> = {
  Unknown: 'Неизвестно',
  Confirmed: 'Подтверждено',
  Declined: 'Отказ',
};

export function Contacts() {
  const { data, loading, error, refresh } = useAsyncData(() => api<Contact[]>('/contacts'), []);
  const [email, setEmail] = useState('');
  const [name, setName] = useState('');
  const [city, setCity] = useState('');
  const [consent, setConsent] = useState<ConsentStatus>('Confirmed');
  const [actionError, setActionError] = useState<string>();
  const [busy, setBusy] = useState(false);

  async function createContact(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setActionError(undefined);

    try {
      await api<Contact>('/contacts', {
        method: 'POST',
        body: JSON.stringify({
          email,
          name: name || null,
          attributes: city.trim() ? { city: city.trim() } : {},
          consentStatus: consent,
        }),
      });
      setEmail('');
      setName('');
      setCity('');
      await refresh();
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  async function updateContact(contact: Contact, changes: Partial<Contact>) {
    const next = { ...contact, ...changes };
    setBusy(true);
    setActionError(undefined);

    try {
      await api<Contact>(`/contacts/${contact.id}`, {
        method: 'PUT',
        body: JSON.stringify({
          email: next.email,
          name: next.name,
          attributes: next.attributes,
          isUnsubscribed: next.isUnsubscribed,
          isBlacklisted: next.isBlacklisted,
          consentStatus: next.consentStatus,
        }),
      });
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
          <h2>Новый контакт</h2>
        </div>
        <form className="inline-form" onSubmit={createContact}>
          <input
            type="email"
            placeholder="Email"
            value={email}
            onChange={event => setEmail(event.target.value)}
            required
          />
          <input
            placeholder="Имя"
            value={name}
            onChange={event => setName(event.target.value)}
          />
          <input
            placeholder="Город"
            value={city}
            onChange={event => setCity(event.target.value)}
          />
          <select value={consent} onChange={event => setConsent(event.target.value as ConsentStatus)}>
            {consentOptions.map(value => (
              <option key={value} value={value}>
                {consentLabels[value]}
              </option>
            ))}
          </select>
          <button type="submit" disabled={busy}>
            Создать
          </button>
        </form>
      </section>

      <section className="panel">
        <div className="panel-heading">
          <h2>Контакты</h2>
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
                  <th>Email</th>
                  <th>Имя</th>
                  <th>Город</th>
                  <th>Согласие</th>
                  <th>Отписка</th>
                  <th>Чёрный список</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {(data ?? []).map(contact => (
                  <tr key={contact.id}>
                    <td>{contact.email}</td>
                    <td>{contact.name || '—'}</td>
                    <td>{contact.attributes.city || '—'}</td>
                    <td>
                      <select
                        value={contact.consentStatus}
                        disabled={busy}
                        onChange={event =>
                          void updateContact(contact, {
                            consentStatus: event.target.value as ConsentStatus,
                          })
                        }
                      >
                        {consentOptions.map(value => (
                          <option key={value} value={value}>
                            {consentLabels[value]}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td>
                      <button
                        type="button"
                        className={contact.isUnsubscribed ? 'ghost danger' : 'ghost'}
                        disabled={busy}
                        onClick={() =>
                          void updateContact(contact, {
                            isUnsubscribed: !contact.isUnsubscribed,
                          })
                        }
                      >
                        {contact.isUnsubscribed ? 'Отписан' : 'Подписан'}
                      </button>
                    </td>
                    <td>
                      <button
                        type="button"
                        className={contact.isBlacklisted ? 'ghost danger' : 'ghost'}
                        disabled={busy}
                        onClick={() =>
                          void updateContact(contact, {
                            isBlacklisted: !contact.isBlacklisted,
                          })
                        }
                      >
                        {contact.isBlacklisted ? 'В списке' : 'Нет'}
                      </button>
                    </td>
                    <td />
                  </tr>
                ))}
                {(data ?? []).length === 0 && (
                  <tr>
                    <td colSpan={7}>Контактов пока нет.</td>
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
