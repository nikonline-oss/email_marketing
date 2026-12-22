import { api } from '../api';
import { useAsyncData } from '../hooks';
import { formatDate, statusClass, statusLabel, ErrorBanner } from '../ui';
import type { SectionId } from '../sections';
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

export function Dashboard({ onNavigate }: { onNavigate: (section: SectionId) => void }) {
  const { data, loading, error } = useAsyncData(loadDashboard, []);

  if (loading && !data) {
    return <div className="panel">Загрузка...</div>;
  }

  const recent = [...(data?.mailings ?? [])]
    .sort((left, right) => right.createdAt.localeCompare(left.createdAt))
    .slice(0, 8);

  const campaignNames = new Map((data?.campaigns ?? []).map(item => [item.id, item.name]));
  const activeMailings = (data?.mailings ?? []).filter(
    item => item.status === 'Sending' || item.status === 'Preparing' || item.status === 'Paused',
  ).length;

  return (
    <div className="stack">
      <ErrorBanner message={error} />

      <section className="hero-panel">
        <div>
          <h2>Почтовые рассылки под контролем</h2>
          <p>
            Создавайте кампании, собирайте аудитории, готовьте письма и следите за доставкой,
            открытиями и отписками в одном месте.
          </p>
        </div>
        <button type="button" className="btn" onClick={() => onNavigate('mailings')}>
          Создать рассылку
        </button>
      </section>

      <div className="grid-cards">
        <div className="stat-card">
          <div className="stat-label">Кампании</div>
          <div className="stat-value">{data?.campaigns.length ?? 0}</div>
          <div className="stat-hint">контейнеры для рассылок</div>
        </div>
        <div className="stat-card">
          <div className="stat-label">Рассылки</div>
          <div className="stat-value">{data?.mailings.length ?? 0}</div>
          <div className="stat-hint">{activeMailings} в работе</div>
        </div>
        <div className="stat-card">
          <div className="stat-label">Контакты</div>
          <div className="stat-value">{data?.contacts.length ?? 0}</div>
          <div className="stat-hint">адресаты в базе</div>
        </div>
        <div className="stat-card">
          <div className="stat-label">Сегменты</div>
          <div className="stat-value">{data?.segments.length ?? 0}</div>
          <div className="stat-hint">статические и динамические</div>
        </div>
        <div className="stat-card">
          <div className="stat-label">Шаблоны</div>
          <div className="stat-value">{data?.templates.length ?? 0}</div>
          <div className="stat-hint">заготовки писем</div>
        </div>
      </div>

      <div className="stats-split">
        <section className="panel">
          <div className="panel-header">
            <div>
              <h2 className="panel-title">Последние рассылки</h2>
              <p className="panel-subtitle">Свежие черновики и отправки.</p>
            </div>
            <button
              type="button"
              className="btn btn-sm btn-light"
              onClick={() => onNavigate('mailings')}
            >
              Все рассылки
            </button>
          </div>

          <div className="table-wrap">
            <table className="table table-hover">
              <thead>
                <tr>
                  <th>Рассылка</th>
                  <th>Кампания</th>
                  <th>Статус</th>
                  <th>Создана</th>
                </tr>
              </thead>
              <tbody>
                {recent.map(mailing => (
                  <tr key={mailing.id}>
                    <td>
                      <div className="fw-semibold">{mailing.name}</div>
                      <div className="small-muted">{mailing.subject}</div>
                    </td>
                    <td>{campaignNames.get(mailing.campaignId) ?? mailing.campaignId}</td>
                    <td>
                      <span className={statusClass(mailing.status)}>
                        {statusLabel(mailing.status)}
                      </span>
                    </td>
                    <td>{formatDate(mailing.createdAt)}</td>
                  </tr>
                ))}
                {recent.length === 0 && (
                  <tr>
                    <td colSpan={4}>Рассылок пока нет.</td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </section>

        <section className="panel">
          <div className="panel-header">
            <div>
              <h2 className="panel-title">С чего начать</h2>
              <p className="panel-subtitle">Быстрые переходы к основным разделам.</p>
            </div>
          </div>

          <div className="quick-actions">
            <button type="button" className="btn btn-primary" onClick={() => onNavigate('mailings')}>
              Новая рассылка
            </button>
            <button
              type="button"
              className="btn btn-outline-primary"
              onClick={() => onNavigate('segments')}
            >
              Новый сегмент
            </button>
            <button
              type="button"
              className="btn btn-outline-primary"
              onClick={() => onNavigate('templates')}
            >
              Новый шаблон
            </button>
            <button
              type="button"
              className="btn btn-outline-primary"
              onClick={() => onNavigate('contacts')}
            >
              Новый контакт
            </button>
            <button
              type="button"
              className="btn btn-outline-primary"
              onClick={() => onNavigate('campaigns')}
            >
              Новая кампания
            </button>
            <button
              type="button"
              className="btn btn-outline-primary"
              onClick={() => onNavigate('statistics')}
            >
              Открыть статистику
            </button>
          </div>

          <div className="hint-box mt-3">
            После запуска рассылки письма можно смотреть в Mailpit. Ссылка на почтовый ящик есть внизу
            бокового меню.
          </div>
        </section>
      </div>
    </div>
  );
}
