import { FormEvent, useEffect, useState } from 'react';
import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner } from '../ui';
import type { EmailMarketingSettings } from '../types';

interface SettingsFormState {
  defaultFromEmail: string;
  defaultFromName: string;
  allowedFromEmails: string;
  publicBaseUrl: string;
  openTrackingEnabled: boolean;
  clickTrackingEnabled: boolean;
  requireConsent: boolean;
  enableBackgroundWorker: boolean;
  pollingIntervalSeconds: number;
  recipientsBatchSize: number;
  maxSendAttempts: number;
  retryDelaySeconds: number;
  unsubscribeFooterHtml: string;
  unsubscribeFooterText: string;
  smtpHost: string;
  smtpPort: number;
  smtpUseStartTls: boolean;
  smtpUseSsl: boolean;
  smtpUserName: string;
  smtpPassword: string;
  smtpTrustedCertificateThumbprint: string;
  smtpTimeoutSeconds: number;
  smtpReplyToEmail: string;
  smtpReplyToName: string;
}

function parseTimeSpanSeconds(value: string): number {
  const match = /^(\d+):(\d{2}):(\d{2})/.exec(value);
  if (!match) {
    return 0;
  }

  return Number(match[1]) * 3600 + Number(match[2]) * 60 + Number(match[3]);
}

function formatTimeSpan(seconds: number): string {
  const total = Math.max(0, Math.floor(seconds));
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const rest = total % 60;
  return [hours, minutes, rest].map(value => String(value).padStart(2, '0')).join(':');
}

function toForm(settings: EmailMarketingSettings): SettingsFormState {
  return {
    defaultFromEmail: settings.defaultFromEmail,
    defaultFromName: settings.defaultFromName ?? '',
    allowedFromEmails: settings.allowedFromEmails.join('\n'),
    publicBaseUrl: settings.publicBaseUrl,
    openTrackingEnabled: settings.openTrackingEnabled,
    clickTrackingEnabled: settings.clickTrackingEnabled,
    requireConsent: settings.requireConsent,
    enableBackgroundWorker: settings.enableBackgroundWorker,
    pollingIntervalSeconds: parseTimeSpanSeconds(settings.pollingInterval),
    recipientsBatchSize: settings.recipientsBatchSize,
    maxSendAttempts: settings.maxSendAttempts,
    retryDelaySeconds: parseTimeSpanSeconds(settings.retryDelay),
    unsubscribeFooterHtml: settings.unsubscribeFooterHtml,
    unsubscribeFooterText: settings.unsubscribeFooterText,
    smtpHost: settings.smtp.host,
    smtpPort: settings.smtp.port,
    smtpUseStartTls: settings.smtp.useStartTls,
    smtpUseSsl: settings.smtp.useSsl,
    smtpUserName: settings.smtp.userName,
    smtpPassword: '',
    smtpTrustedCertificateThumbprint: settings.smtp.trustedCertificateThumbprint ?? '',
    smtpTimeoutSeconds: settings.smtp.timeoutSeconds,
    smtpReplyToEmail: settings.smtp.replyToEmail ?? '',
    smtpReplyToName: settings.smtp.replyToName ?? '',
  };
}

export function Settings() {
  const { data, loading, error, refresh } = useAsyncData(
    () => api<EmailMarketingSettings>('/settings'),
    [],
  );
  const [form, setForm] = useState<SettingsFormState>();
  const [actionError, setActionError] = useState<string>();
  const [saved, setSaved] = useState(false);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (data) {
      setForm(toForm(data));
    }
  }, [data]);

  function update<K extends keyof SettingsFormState>(field: K, value: SettingsFormState[K]) {
    setForm(current => (current ? { ...current, [field]: value } : current));
    setSaved(false);
  }

  async function saveSettings(event: FormEvent) {
    event.preventDefault();
    if (!form) {
      return;
    }

    setBusy(true);
    setActionError(undefined);
    setSaved(false);

    try {
      await api<EmailMarketingSettings>('/settings', {
        method: 'PUT',
        body: JSON.stringify({
          defaultFromEmail: form.defaultFromEmail,
          defaultFromName: form.defaultFromName || null,
          allowedFromEmails: form.allowedFromEmails
            .split(/\r?\n/)
            .map(value => value.trim())
            .filter(Boolean),
          publicBaseUrl: form.publicBaseUrl,
          openTrackingEnabled: form.openTrackingEnabled,
          clickTrackingEnabled: form.clickTrackingEnabled,
          requireConsent: form.requireConsent,
          enableBackgroundWorker: form.enableBackgroundWorker,
          pollingInterval: formatTimeSpan(form.pollingIntervalSeconds),
          recipientsBatchSize: form.recipientsBatchSize,
          maxSendAttempts: form.maxSendAttempts,
          retryDelay: formatTimeSpan(form.retryDelaySeconds),
          unsubscribeFooterHtml: form.unsubscribeFooterHtml,
          unsubscribeFooterText: form.unsubscribeFooterText,
          smtp: {
            host: form.smtpHost,
            port: form.smtpPort,
            useStartTls: form.smtpUseStartTls,
            useSsl: form.smtpUseSsl,
            userName: form.smtpUserName || null,
            password: form.smtpPassword || null,
            trustedCertificateThumbprint: form.smtpTrustedCertificateThumbprint || null,
            timeoutSeconds: form.smtpTimeoutSeconds,
            replyToEmail: form.smtpReplyToEmail || null,
            replyToName: form.smtpReplyToName || null,
          },
        }),
      });
      await refresh();
      setSaved(true);
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  function resetForm() {
    if (data) {
      setForm(toForm(data));
      setSaved(false);
      setActionError(undefined);
    }
  }

  return (
    <div className="stack">
      <ErrorBanner message={error || actionError} />
      {saved && <div className="alert alert-success py-2 mb-0">Настройки сохранены.</div>}

      {loading && !form ? (
        <div className="panel">Загрузка...</div>
      ) : form ? (
        <form onSubmit={saveSettings}>
          <section className="panel">
            <div className="panel-header">
              <div>
                <h2 className="panel-title">Отправка и публичные ссылки</h2>
                <p className="panel-subtitle">
                  Параметры, которые применяются к новым письмам и рассылкам.
                </p>
              </div>
            </div>

            <div className="row g-3">
              <div className="col-md-6">
                <label className="form-label" htmlFor="defaultFromEmail">
                  Email отправителя по умолчанию
                </label>
                <input
                  id="defaultFromEmail"
                  className="form-control"
                  type="email"
                  value={form.defaultFromEmail}
                  onChange={event => update('defaultFromEmail', event.target.value)}
                  required
                />
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="defaultFromName">
                  Имя отправителя по умолчанию
                </label>
                <input
                  id="defaultFromName"
                  className="form-control"
                  value={form.defaultFromName}
                  onChange={event => update('defaultFromName', event.target.value)}
                />
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="publicBaseUrl">
                  PublicBaseUrl
                </label>
                <input
                  id="publicBaseUrl"
                  className="form-control"
                  value={form.publicBaseUrl}
                  onChange={event => update('publicBaseUrl', event.target.value)}
                  required
                />
                <div className="form-text">
                  Используется в ссылках отписки и пикселе открытия.
                </div>
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="allowedFromEmails">
                  Разрешённые адреса отправителей
                </label>
                <textarea
                  id="allowedFromEmails"
                  className="form-control"
                  rows={3}
                  value={form.allowedFromEmails}
                  onChange={event => update('allowedFromEmails', event.target.value)}
                />
                <div className="form-text">
                  По одному адресу в строке. Пустой список снимает ограничение.
                </div>
              </div>
            </div>

            <div className="row g-3 mt-2">
              <div className="col-md-4">
                <div className="form-check form-switch">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    id="openTrackingEnabled"
                    checked={form.openTrackingEnabled}
                    onChange={event => update('openTrackingEnabled', event.target.checked)}
                  />
                  <label className="form-check-label" htmlFor="openTrackingEnabled">
                    Включить трекинг открытий
                  </label>
                </div>
              </div>
              <div className="col-md-4">
                <div className="form-check form-switch">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    id="clickTrackingEnabled"
                    checked={form.clickTrackingEnabled}
                    onChange={event => update('clickTrackingEnabled', event.target.checked)}
                  />
                  <label className="form-check-label" htmlFor="clickTrackingEnabled">
                    Включить трекинг кликов
                  </label>
                </div>
              </div>
              <div className="col-md-4">
                <div className="form-check form-switch">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    id="requireConsent"
                    checked={form.requireConsent}
                    onChange={event => update('requireConsent', event.target.checked)}
                  />
                  <label className="form-check-label" htmlFor="requireConsent">
                    Требовать подтверждённое согласие
                  </label>
                </div>
              </div>
            </div>
          </section>

          <section className="panel">
            <div className="panel-header">
              <div>
                <h2 className="panel-title">SMTP</h2>
                <p className="panel-subtitle">
                  Сервер, через который уходят письма. Новые настройки применяются к следующим
                  соединениям.
                </p>
              </div>
            </div>

            <div className="row g-3">
              <div className="col-md-6">
                <label className="form-label" htmlFor="smtpHost">
                  Хост
                </label>
                <input
                  id="smtpHost"
                  className="form-control"
                  value={form.smtpHost}
                  onChange={event => update('smtpHost', event.target.value)}
                  required
                />
              </div>
              <div className="col-md-3">
                <label className="form-label" htmlFor="smtpPort">
                  Порт
                </label>
                <input
                  id="smtpPort"
                  className="form-control"
                  type="number"
                  min={1}
                  max={65535}
                  value={form.smtpPort}
                  onChange={event => update('smtpPort', Number(event.target.value))}
                  required
                />
              </div>
              <div className="col-md-3">
                <label className="form-label" htmlFor="smtpTimeoutSeconds">
                  Таймаут, сек
                </label>
                <input
                  id="smtpTimeoutSeconds"
                  className="form-control"
                  type="number"
                  min={1}
                  value={form.smtpTimeoutSeconds}
                  onChange={event => update('smtpTimeoutSeconds', Number(event.target.value))}
                />
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="smtpUserName">
                  Логин
                </label>
                <input
                  id="smtpUserName"
                  className="form-control"
                  value={form.smtpUserName}
                  onChange={event => update('smtpUserName', event.target.value)}
                />
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="smtpPassword">
                  Пароль
                </label>
                <input
                  id="smtpPassword"
                  className="form-control"
                  type="password"
                  value={form.smtpPassword}
                  onChange={event => update('smtpPassword', event.target.value)}
                  placeholder={
                    data?.smtp.passwordConfigured
                      ? 'Оставьте пустым, чтобы не менять'
                      : 'Оставьте пустым, если пароль не нужен'
                  }
                />
                <div className="form-text">
                  Пароль не возвращается API обратно в интерфейс.
                </div>
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="smtpReplyToEmail">
                  Reply-To email
                </label>
                <input
                  id="smtpReplyToEmail"
                  className="form-control"
                  type="email"
                  value={form.smtpReplyToEmail}
                  onChange={event => update('smtpReplyToEmail', event.target.value)}
                />
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="smtpReplyToName">
                  Reply-To имя
                </label>
                <input
                  id="smtpReplyToName"
                  className="form-control"
                  value={form.smtpReplyToName}
                  onChange={event => update('smtpReplyToName', event.target.value)}
                />
              </div>
              <div className="col-md-6">
                <label className="form-label" htmlFor="smtpThumbprint">
                  SHA-1 отпечаток сертификата
                </label>
                <input
                  id="smtpThumbprint"
                  className="form-control"
                  value={form.smtpTrustedCertificateThumbprint}
                  onChange={event => update('smtpTrustedCertificateThumbprint', event.target.value)}
                  placeholder="Необязательно"
                />
              </div>
            </div>

            <div className="row g-3 mt-2">
              <div className="col-md-4">
                <div className="form-check form-switch">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    id="smtpUseStartTls"
                    checked={form.smtpUseStartTls}
                    onChange={event => update('smtpUseStartTls', event.target.checked)}
                  />
                  <label className="form-check-label" htmlFor="smtpUseStartTls">
                    STARTTLS
                  </label>
                </div>
              </div>
              <div className="col-md-4">
                <div className="form-check form-switch">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    id="smtpUseSsl"
                    checked={form.smtpUseSsl}
                    onChange={event => update('smtpUseSsl', event.target.checked)}
                  />
                  <label className="form-check-label" htmlFor="smtpUseSsl">
                    SSL/TLS при подключении
                  </label>
                </div>
              </div>
            </div>
          </section>

          <section className="panel">
            <div className="panel-header">
              <div>
                <h2 className="panel-title">Очередь и фоновый воркер</h2>
                <p className="panel-subtitle">
                  Лимиты отправки, повторы и параметры фоновой обработки.
                </p>
              </div>
            </div>

            <div className="row g-3">
              <div className="col-md-3">
                <label className="form-label" htmlFor="recipientsBatchSize">
                  Получателей в пачке
                </label>
                <input
                  id="recipientsBatchSize"
                  className="form-control"
                  type="number"
                  min={1}
                  value={form.recipientsBatchSize}
                  onChange={event => update('recipientsBatchSize', Number(event.target.value))}
                />
              </div>
              <div className="col-md-3">
                <label className="form-label" htmlFor="maxSendAttempts">
                  Максимум попыток
                </label>
                <input
                  id="maxSendAttempts"
                  className="form-control"
                  type="number"
                  min={1}
                  value={form.maxSendAttempts}
                  onChange={event => update('maxSendAttempts', Number(event.target.value))}
                />
              </div>
              <div className="col-md-3">
                <label className="form-label" htmlFor="pollingIntervalSeconds">
                  Интервал опроса, сек
                </label>
                <input
                  id="pollingIntervalSeconds"
                  className="form-control"
                  type="number"
                  min={1}
                  value={form.pollingIntervalSeconds}
                  onChange={event => update('pollingIntervalSeconds', Number(event.target.value))}
                />
              </div>
              <div className="col-md-3">
                <label className="form-label" htmlFor="retryDelaySeconds">
                  Задержка повтора, сек
                </label>
                <input
                  id="retryDelaySeconds"
                  className="form-control"
                  type="number"
                  min={0}
                  value={form.retryDelaySeconds}
                  onChange={event => update('retryDelaySeconds', Number(event.target.value))}
                />
              </div>
            </div>

            <div className="form-check form-switch mt-3">
              <input
                className="form-check-input"
                type="checkbox"
                role="switch"
                id="enableBackgroundWorker"
                checked={form.enableBackgroundWorker}
                onChange={event => update('enableBackgroundWorker', event.target.checked)}
              />
              <label className="form-check-label" htmlFor="enableBackgroundWorker">
                Фоновый воркер запущен
              </label>
            </div>
            <div className="form-text">
              Новые значения очереди применяются к следующим итерациям. Изменение интервала опроса
              вступает в силу после текущего ожидания.
            </div>
          </section>

          <section className="panel">
            <div className="panel-header">
              <div>
                <h2 className="panel-title">Футер отписки</h2>
                <p className="panel-subtitle">
                  HTML и текст, которые добавляются к письму. Пустые значения отключают
                  автоматический футер.
                </p>
              </div>
            </div>

            <div className="row g-3">
              <div className="col-12">
                <label className="form-label" htmlFor="unsubscribeFooterHtml">
                  HTML футера
                </label>
                <textarea
                  id="unsubscribeFooterHtml"
                  className="form-control"
                  rows={4}
                  value={form.unsubscribeFooterHtml}
                  onChange={event => update('unsubscribeFooterHtml', event.target.value)}
                />
              </div>
              <div className="col-12">
                <label className="form-label" htmlFor="unsubscribeFooterText">
                  Текстовая версия футера
                </label>
                <textarea
                  id="unsubscribeFooterText"
                  className="form-control"
                  rows={3}
                  value={form.unsubscribeFooterText}
                  onChange={event => update('unsubscribeFooterText', event.target.value)}
                />
              </div>
            </div>
          </section>

          <div className="d-flex flex-wrap align-items-center gap-2">
            <button type="submit" className="btn btn-primary" disabled={busy}>
              Сохранить настройки
            </button>
            <button
              type="button"
              className="btn btn-light"
              onClick={resetForm}
              disabled={busy || !data}
            >
              Сбросить изменения
            </button>
            <span className="small-muted">
              Пути отписки и трекинга остаются в appsettings.json API.
            </span>
          </div>
        </form>
      ) : null}
    </div>
  );
}
