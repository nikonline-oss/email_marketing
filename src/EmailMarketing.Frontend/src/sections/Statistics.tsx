import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner, formatDate, statusClass, statusLabel } from '../ui';
import type { Campaign, Mailing, MailingStatistics } from '../types';

interface MailingStatsRow {
  mailing: Mailing;
  stats: MailingStatistics;
}

async function loadStatistics() {
  const [campaigns, mailings] = await Promise.all([
    api<Campaign[]>('/campaigns'),
    api<Mailing[]>('/mailings'),
  ]);
  const statistics = await Promise.all(
    mailings.map(mailing => api<MailingStatistics>(`/mailings/${mailing.id}/statistics`)),
  );

  return {
    campaigns,
    mailings,
    rows: mailings.map((mailing, index) => ({ mailing, stats: statistics[index] })),
  };
}

function sum(rows: MailingStatsRow[], pick: (stats: MailingStatistics) => number): number {
  return rows.reduce((total, row) => total + pick(row.stats), 0);
}

export function Statistics() {
  const { data, loading, error } = useAsyncData(loadStatistics, []);

  if (loading && !data) {
    return <div className="panel">Загрузка...</div>;
  }

  const campaigns = data?.campaigns ?? [];
  const rows = [...(data?.rows ?? [])].sort((left, right) =>
    right.mailing.createdAt.localeCompare(left.mailing.createdAt),
  );
  const campaignNames = new Map(campaigns.map(item => [item.id, item.name]));

  const totals = {
    pending: sum(rows, stats => stats.pending),
    sent: sum(rows, stats => stats.sent),
    failed: sum(rows, stats => stats.failed),
    skipped: sum(rows, stats => stats.skipped),
    opened: sum(rows, stats => stats.opened),
    unsubscribed: sum(rows, stats => stats.unsubscribed),
    clicked: sum(rows, stats => stats.clicked),
  };

  const campaignRows = campaigns.map(campaign => {
    const campaignMailings = rows.filter(row => row.mailing.campaignId === campaign.id);
    return {
      campaign,
      mailings: campaignMailings.length,
      pending: sum(campaignMailings, stats => stats.pending),
      sent: sum(campaignMailings, stats => stats.sent),
      opened: sum(campaignMailings, stats => stats.opened),
      unsubscribed: sum(campaignMailings, stats => stats.unsubscribed),
    };
  });

  return (
    <div className="stack">
      <ErrorBanner message={error} />

      <section className="panel">
        <div className="panel-header">
          <div>
            <h2 className="panel-title">Сводка по рассылкам</h2>
            <p className="panel-subtitle">Данные собираются из всех рассылок.</p>
          </div>
        </div>

        <div className="grid-cards">
          <div className="stat-card">
            <div className="stat-label">В очереди</div>
            <div className="stat-value">{totals.pending}</div>
            <div className="stat-hint">ожидают отправки</div>
          </div>
          <div className="stat-card">
            <div className="stat-label">Отправлено</div>
            <div className="stat-value">{totals.sent}</div>
            <div className="stat-hint">письма приняты транспортом</div>
          </div>
          <div className="stat-card">
            <div className="stat-label">Ошибки</div>
            <div className="stat-value">{totals.failed}</div>
            <div className="stat-hint">исчерпаны попытки</div>
          </div>
          <div className="stat-card">
            <div className="stat-label">Пропущено</div>
            <div className="stat-value">{totals.skipped}</div>
            <div className="stat-hint">отписка, отмена, блокировка</div>
          </div>
          <div className="stat-card">
            <div className="stat-label">Открыто</div>
            <div className="stat-value">{totals.opened}</div>
            <div className="stat-hint">по пикселю открытия</div>
          </div>
          <div className="stat-card">
            <div className="stat-label">Отписки</div>
            <div className="stat-value">{totals.unsubscribed}</div>
            <div className="stat-hint">переходы по ссылке</div>
          </div>
          <div className="stat-card">
            <div className="stat-label">Клики</div>
            <div className="stat-value">{totals.clicked}</div>
            <div className="stat-hint">по ссылкам в письмах</div>
          </div>
        </div>
      </section>

      <section className="panel">
        <div className="panel-header">
          <div>
            <h2 className="panel-title">По кампаниям</h2>
            <p className="panel-subtitle">Агрегированные показатели внутри каждой кампании.</p>
          </div>
        </div>

        <div className="table-wrap">
          <table className="table table-hover">
            <thead>
              <tr>
                <th>Кампания</th>
                <th>Рассылок</th>
                <th>В очереди</th>
                <th>Отправлено</th>
                <th>Открыто</th>
                <th>Отписки</th>
              </tr>
            </thead>
            <tbody>
              {campaignRows.map(row => (
                <tr key={row.campaign.id}>
                  <td>{row.campaign.name}</td>
                  <td>{row.mailings}</td>
                  <td>{row.pending}</td>
                  <td>{row.sent}</td>
                  <td>{row.opened}</td>
                  <td>{row.unsubscribed}</td>
                </tr>
              ))}
              {campaignRows.length === 0 && (
                <tr>
                  <td colSpan={6}>Кампаний пока нет.</td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>

      <section className="panel">
        <div className="panel-header">
          <div>
            <h2 className="panel-title">По рассылкам</h2>
            <p className="panel-subtitle">Доставка, открытия и отписки по каждой рассылке.</p>
          </div>
        </div>

        <div className="table-wrap">
          <table className="table table-hover">
            <thead>
              <tr>
                <th>Рассылка</th>
                <th>Кампания</th>
                <th>Статус</th>
                <th>В очереди</th>
                <th>Отправлено</th>
                <th>Ошибки</th>
                <th>Открыто</th>
                <th>Отписки</th>
                <th>Создана</th>
              </tr>
            </thead>
            <tbody>
              {rows.map(row => (
                <tr key={row.mailing.id}>
                  <td>
                    <div className="fw-semibold">{row.mailing.name}</div>
                    <div className="small-muted">{row.mailing.subject}</div>
                  </td>
                  <td>{campaignNames.get(row.mailing.campaignId) ?? row.mailing.campaignId}</td>
                  <td>
                    <span className={statusClass(row.mailing.status)}>
                      {statusLabel(row.mailing.status)}
                    </span>
                  </td>
                  <td>{row.stats.pending}</td>
                  <td>{row.stats.sent}</td>
                  <td>{row.stats.failed}</td>
                  <td>{row.stats.opened}</td>
                  <td>{row.stats.unsubscribed}</td>
                  <td>{formatDate(row.mailing.createdAt)}</td>
                </tr>
              ))}
              {rows.length === 0 && (
                <tr>
                  <td colSpan={9}>Рассылок пока нет.</td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
