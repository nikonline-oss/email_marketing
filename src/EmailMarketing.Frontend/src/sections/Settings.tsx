import { useState } from 'react';
import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner } from '../ui';
import type { EmailMarketingSettings } from '../types';

export function Settings() {
  const { data, loading, error, refresh } = useAsyncData(
    () => api<EmailMarketingSettings>('/settings'),
    [],
  );
  const [actionError, setActionError] = useState<string>();
  const [busy, setBusy] = useState(false);

  async function toggleWorker() {
    if (!data) {
      return;
    }

    setBusy(true);
    setActionError(undefined);

    try {
      await api<EmailMarketingSettings>('/settings', {
        method: 'PUT',
        body: JSON.stringify({
          defaultFromEmail: data.defaultFromEmail,
          defaultFromName: data.defaultFromName,
          allowedFromEmails: data.allowedFromEmails,
          publicBaseUrl: data.publicBaseUrl,
          openTrackingEnabled: data.openTrackingEnabled,
          clickTrackingEnabled: data.clickTrackingEnabled,
          requireConsent: data.requireConsent,
          enableBackgroundWorker: !data.enableBackgroundWorker,
          pollingInterval: data.pollingInterval,
          recipientsBatchSize: data.recipientsBatchSize,
          maxSendAttempts: data.maxSendAttempts,
          retryDelay: data.retryDelay,
          unsubscribeFooterHtml: data.unsubscribeFooterHtml,
          unsubscribeFooterText: data.unsubscribeFooterText,
          smtp: {
            host: data.smtp.host,
            port: data.smtp.port,
            useStartTls: data.smtp.useStartTls,
            useSsl: data.smtp.useSsl,
            userName: data.smtp.userName,
            password: null,
            trustedCertificateThumbprint: data.smtp.trustedCertificateThumbprint,
            timeoutSeconds: data.smtp.timeoutSeconds,
            replyToEmail: data.smtp.replyToEmail,
            replyToName: data.smtp.replyToName,
          },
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
          <h2>Глобальные настройки</h2>
          <button type="button" className="ghost" onClick={() => void refresh()} disabled={busy}>
            Обновить
          </button>
        </div>

        {loading && !data ? (
          <p>Загрузка...</p>
        ) : data ? (
          <div className="settings-grid">
            <div>
              <span>Отправитель по умолчанию</span>
              <strong>{data.defaultFromEmail}</strong>
            </div>
            <div>
              <span>PublicBaseUrl</span>
              <strong>{data.publicBaseUrl}</strong>
            </div>
            <div>
              <span>SMTP</span>
              <strong>
                {data.smtp.host}:{data.smtp.port}
              </strong>
            </div>
            <div>
              <span>Фоновый воркер</span>
              <strong>{data.enableBackgroundWorker ? 'включён' : 'выключен'}</strong>
            </div>
            <div>
              <span>Open tracking</span>
              <strong>{data.openTrackingEnabled ? 'включён' : 'выключен'}</strong>
            </div>
            <div>
              <span>Click tracking</span>
              <strong>{data.clickTrackingEnabled ? 'включён' : 'выключен'}</strong>
            </div>
            <div>
              <span>SMTP-пароль</span>
              <strong>{data.smtp.passwordConfigured ? 'задан' : 'не задан'}</strong>
            </div>
            <div>
              <span>Интервал опроса</span>
              <strong>{data.pollingInterval}</strong>
            </div>
          </div>
        ) : null}

        <div className="button-row">
          <button type="button" onClick={() => void toggleWorker()} disabled={busy || !data}>
            {data?.enableBackgroundWorker ? 'Выключить воркер' : 'Включить воркер'}
          </button>
        </div>

        <p className="hint">
          Переключатель воркера удобен для детерминированной проверки pause/resume/cancel. После
          ручных тестов не забудьте вернуть исходное значение.
        </p>
      </section>
    </div>
  );
}
