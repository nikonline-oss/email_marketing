import { FormEvent, useState } from 'react';
import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner, formatDate } from '../ui';
import type { Campaign } from '../types';

export function Campaigns() {
  const { data, loading, error, refresh } = useAsyncData(() => api<Campaign[]>('/campaigns'), []);
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [actionError, setActionError] = useState<string>();
  const [busy, setBusy] = useState(false);

  async function createCampaign(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setActionError(undefined);

    try {
      await api<Campaign>('/campaigns', {
        method: 'POST',
        body: JSON.stringify({ name, description: description || null }),
      });
      setName('');
      setDescription('');
      await refresh();
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  async function toggleCampaign(campaign: Campaign) {
    setBusy(true);
    setActionError(undefined);

    try {
      await api<Campaign>(`/campaigns/${campaign.id}`, {
        method: 'PUT',
        body: JSON.stringify({
          name: campaign.name,
          description: campaign.description,
          isActive: !campaign.isActive,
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
          <h2>Новая кампания</h2>
        </div>
        <form className="inline-form" onSubmit={createCampaign}>
          <input
            placeholder="Название"
            value={name}
            onChange={event => setName(event.target.value)}
            required
          />
          <input
            placeholder="Описание"
            value={description}
            onChange={event => setDescription(event.target.value)}
          />
          <button type="submit" disabled={busy}>
            Создать
          </button>
        </form>
      </section>

      <section className="panel">
        <div className="panel-heading">
          <h2>Кампании</h2>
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
                  <th>Описание</th>
                  <th>Активна</th>
                  <th>Создана</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {(data ?? []).map(campaign => (
                  <tr key={campaign.id}>
                    <td>{campaign.name}</td>
                    <td>{campaign.description || '—'}</td>
                    <td>
                      <span className={campaign.isActive ? 'badge good' : 'badge'}>
                        {campaign.isActive ? 'Да' : 'Нет'}
                      </span>
                    </td>
                    <td>{formatDate(campaign.createdAt)}</td>
                    <td className="actions">
                      <button
                        type="button"
                        className="ghost"
                        onClick={() => void toggleCampaign(campaign)}
                        disabled={busy}
                      >
                        {campaign.isActive ? 'Деактивировать' : 'Активировать'}
                      </button>
                    </td>
                  </tr>
                ))}
                {(data ?? []).length === 0 && (
                  <tr>
                    <td colSpan={5}>Кампаний пока нет.</td>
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
