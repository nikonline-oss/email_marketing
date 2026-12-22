import { api } from '../api';
import { useAsyncData } from '../hooks';
import { formatDate, statusClass, ErrorBanner } from '../ui';
import type { Campaign, Contact, EmailTemplate, Mailing, Segment } from '../types';

async function loadDashboard() {
  const [campaigns, contacts, segments, templates, mailings] = await Promise.all([
    api<Campaign[]>('/campaigns'),
    api<Contact[]>('/contacts'),
    api<Segment[]>('/segments'),
    api<EmailTemplate[]>('/templates'),
    api<Mailing[]>('/mailings'),
  ]);

  return { campaigns, contacts, segments, templates, mailings };
}

export function Dashboard() {
  const { data, loading, error } = useAsyncData(loadDashboard, []);

  if (loading && !data) {
    return <div className="panel">Загрузка...</div>;
  }

  const recent = [...(data?.mailings ?? [])]
    .sort((left, right) => right.createdAt.localeCompare(left.createdAt))
    .slice(0, 8);

  return (
    <div className="stack">
      <ErrorBanner message={error} />
      <div className="metric-grid">
        <div className="metric">
          <span>Кампании</span>
          <strong>{data?.campaigns.length ?? 0}</strong>
        </div>
        <div className="metric">
          <span>Контакты</span>
          <strong>{data?.contacts.length ?? 0}</strong>
        </div>
        <div className="metric">
          <span>Сегменты</span>
          <strong>{data?.segments.length ?? 0}</strong>
        </div>
        <div className="metric">
          <span>Шаблоны</span>
          <strong>{data?.templates.length ?? 0}</strong>
        </div>
        <div className="metric">
          <span>Рассылки</span>
          <strong>{data?.mailings.length ?? 0}</strong>
        </div>
      </div>

      <section className="panel">
        <div className="panel-heading">
          <h2>Последние рассылки</h2>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Название</th>
                <th>Статус</th>
                <th>Создана</th>
              </tr>
            </thead>
            <tbody>
              {recent.map(mailing => (
                <tr key={mailing.id}>
                  <td>{mailing.name}</td>
                  <td>
                    <span className={statusClass(mailing.status)}>{mailing.status}</span>
                  </td>
                  <td>{formatDate(mailing.createdAt)}</td>
                </tr>
              ))}
              {recent.length === 0 && (
                <tr>
                  <td colSpan={3}>Рассылок пока нет.</td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
