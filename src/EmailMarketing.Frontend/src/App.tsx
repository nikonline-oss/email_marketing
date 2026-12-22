import { FormEvent, useState } from 'react';
import { getApiKey, setApiKey } from './api';
import { Campaigns } from './sections/Campaigns';
import { Contacts } from './sections/Contacts';
import { Dashboard } from './sections/Dashboard';
import { Mailings } from './sections/Mailings';
import { Segments } from './sections/Segments';
import { Settings } from './sections/Settings';
import { Templates } from './sections/Templates';

const sections = [
  { id: 'dashboard', label: 'Дашборд' },
  { id: 'campaigns', label: 'Кампании' },
  { id: 'contacts', label: 'Контакты' },
  { id: 'segments', label: 'Сегменты' },
  { id: 'templates', label: 'Шаблоны' },
  { id: 'mailings', label: 'Рассылки' },
  { id: 'settings', label: 'Настройки' },
] as const;

type SectionId = (typeof sections)[number]['id'];

export function App() {
  const [section, setSection] = useState<SectionId>('dashboard');
  const [apiKeyInput, setApiKeyInput] = useState(getApiKey());
  const [hasApiKey, setHasApiKey] = useState(Boolean(getApiKey()));
  const [apiKeyVersion, setApiKeyVersion] = useState(0);

  function saveApiKey(event: FormEvent) {
    event.preventDefault();
    setApiKey(apiKeyInput);
    setHasApiKey(Boolean(apiKeyInput.trim()));
    setApiKeyVersion(value => value + 1);
  }

  function renderSection() {
    if (!hasApiKey) {
      return (
        <section className="panel">
          <h2>Укажите API-ключ</h2>
          <p>
            Введите значение <code>EmailMarketing:ApiKey</code> backend-приложения. Ключ хранится
            только в вашем браузере.
          </p>
        </section>
      );
    }

    const key = `${section}-${apiKeyVersion}`;
    switch (section) {
      case 'dashboard':
        return <Dashboard key={key} />;
      case 'campaigns':
        return <Campaigns key={key} />;
      case 'contacts':
        return <Contacts key={key} />;
      case 'segments':
        return <Segments key={key} />;
      case 'templates':
        return <Templates key={key} />;
      case 'mailings':
        return <Mailings key={key} />;
      case 'settings':
        return <Settings key={key} />;
    }
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <strong>EmailMarketing</strong>
          <span>Test client</span>
        </div>
        <nav>
          {sections.map(item => (
            <button
              key={item.id}
              className={section === item.id ? 'nav-item active' : 'nav-item'}
              onClick={() => setSection(item.id)}
              type="button"
            >
              {item.label}
            </button>
          ))}
        </nav>
        <div className="sidebar-note">React + Vite → ASP.NET Core API</div>
      </aside>

      <div className="main-column">
        <header className="topbar">
          <div>
            <h1>EmailMarketing Test Client</h1>
            <p>Клиентская часть для ручной проверки backend API.</p>
          </div>
          <form className="api-key-form" onSubmit={saveApiKey}>
            <label htmlFor="api-key">X-Api-Key</label>
            <input
              id="api-key"
              type="password"
              value={apiKeyInput}
              onChange={event => setApiKeyInput(event.target.value)}
              placeholder="API key"
            />
            <button type="submit">Сохранить</button>
          </form>
        </header>

        <main className="content">{renderSection()}</main>
      </div>
    </div>
  );
}
