import { FormEvent, useEffect, useState } from 'react';
import { getApiKey, setApiKey } from './api';
import { Campaigns } from './sections/Campaigns';
import { Contacts } from './sections/Contacts';
import { Dashboard } from './sections/Dashboard';
import { Mailings } from './sections/Mailings';
import { Segments } from './sections/Segments';
import { Settings } from './sections/Settings';
import { Statistics } from './sections/Statistics';
import { Templates } from './sections/Templates';
import { sectionGroups, sections, type SectionId } from './sections';

function sectionFromHash(): SectionId {
  const hash = window.location.hash.replace(/^#/, '') as SectionId;
  return sections.some(item => item.id === hash) ? hash : 'dashboard';
}

export function App() {
  const [section, setSection] = useState<SectionId>(sectionFromHash);
  const [apiKeyInput, setApiKeyInput] = useState(getApiKey());
  const [hasApiKey, setHasApiKey] = useState(Boolean(getApiKey()));
  const [apiKeyVersion, setApiKeyVersion] = useState(0);

  const currentSection = sections.find(item => item.id === section);

  useEffect(() => {
    const syncSection = () => setSection(sectionFromHash());
    window.addEventListener('hashchange', syncSection);
    return () => window.removeEventListener('hashchange', syncSection);
  }, []);

  useEffect(() => {
    document.title = `${currentSection?.label ?? 'Дашборд'} · EmailMarketing`;
  }, [currentSection]);

  function navigate(target: SectionId) {
    setSection(target);
    window.location.hash = target;
  }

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
          <div className="panel-header">
            <div>
              <h2 className="panel-title">Укажите API-ключ</h2>
              <p className="panel-subtitle">
                Введите значение <code>EmailMarketing:ApiKey</code> backend-приложения. Ключ хранится
                только в вашем браузере.
              </p>
            </div>
          </div>
          <div className="hint-box">
            Ключ для тестового сервера указан в локальном файле <code>SERVER_ACCESS.md</code>.
          </div>
        </section>
      );
    }

    const key = `${section}-${apiKeyVersion}`;
    switch (section) {
      case 'dashboard':
        return <Dashboard key={key} onNavigate={target => navigate(target)} />;
      case 'statistics':
        return <Statistics key={key} />;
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
          <span className="brand-mark">EM</span>
          <span>EmailMarketing</span>
        </div>

        <nav className="sidebar-nav" aria-label="Основная навигация">
          {sectionGroups.map(group => (
            <div className="side-group" key={group}>
              <div className="side-group-title">{group}</div>
              {sections
                .filter(item => item.group === group)
                .map(item => (
                  <button
                    key={item.id}
                    className={section === item.id ? 'side-link active' : 'side-link'}
                    onClick={() => navigate(item.id)}
                    type="button"
                  >
                    {item.label}
                  </button>
                ))}
            </div>
          ))}
        </nav>

        <div className="sidebar-footer">
          <a href="/openapi/v1.json" target="_blank" rel="noreferrer">
            OpenAPI API
          </a>
          <a href="/mailpit/" target="_blank" rel="noreferrer">
            Письма в Mailpit
          </a>
          <div className="sidebar-api">API: {window.location.origin}/api/email-marketing</div>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div>
            <div className="topbar-kicker">Email-маркетинг</div>
            <h1>{currentSection?.label ?? 'Дашборд'}</h1>
          </div>

          <div className="topbar-actions">
            <div className="user-chip" title="Доступ к backend API">
              <span className="user-avatar">K</span>
              <div>
                <div className="user-chip-name">API-доступ</div>
                <div className="user-chip-role">
                  {hasApiKey ? 'ключ сохранён' : 'ключ не задан'}
                </div>
              </div>
            </div>

            <form className="api-key-form" onSubmit={saveApiKey}>
              <label className="visually-hidden" htmlFor="api-key">
                X-Api-Key
              </label>
              <input
                id="api-key"
                className="form-control form-control-sm"
                type="password"
                value={apiKeyInput}
                onChange={event => setApiKeyInput(event.target.value)}
                placeholder="X-Api-Key"
              />
              <button type="submit" className="btn btn-sm btn-light">
                Сохранить
              </button>
            </form>

            {hasApiKey && (
              <button
                type="button"
                className="btn btn-primary btn-sm"
                onClick={() => navigate('mailings')}
              >
                + Новая рассылка
              </button>
            )}
          </div>
        </header>

        <main className="content">{renderSection()}</main>
      </div>
    </div>
  );
}
