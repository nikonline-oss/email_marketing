import { useEffect, useState } from 'react';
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

  function renderSection() {
    switch (section) {
      case 'dashboard':
        return <Dashboard onNavigate={target => navigate(target)} />;
      case 'statistics':
        return <Statistics />;
      case 'campaigns':
        return <Campaigns />;
      case 'contacts':
        return <Contacts />;
      case 'segments':
        return <Segments />;
      case 'templates':
        return <Templates />;
      case 'mailings':
        return <Mailings />;
      case 'settings':
        return <Settings />;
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
            <button
              type="button"
              className="btn btn-primary btn-sm"
              onClick={() => navigate('mailings')}
            >
              + Новая рассылка
            </button>
          </div>
        </header>

        <main className="content">{renderSection()}</main>
      </div>
    </div>
  );
}
