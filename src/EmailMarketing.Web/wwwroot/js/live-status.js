(function () {
    'use strict';

    var numberFormat = new Intl.NumberFormat('ru-RU');

    function setText(element, value) {
        if (!element) {
            return;
        }

        var next = value === null || value === undefined ? '' : String(value);
        if (element.textContent !== next) {
            element.textContent = next;
        }
    }

    function setStatusBadge(element, item) {
        if (!element || !item) {
            return;
        }

        var nextClass = 'status-badge ' + (item.statusClass || 'status-draft');
        if (element.className !== nextClass) {
            element.className = nextClass;
        }

        setText(element, item.statusLabel || item.status || '');
    }

    function percent(value, total) {
        if (!total || total <= 0) {
            return 0;
        }

        return Math.round((100 * value) / total);
    }

    function setIndicatorState(hasError) {
        document.querySelectorAll('[data-live-indicator]').forEach(function (indicator) {
            indicator.hidden = false;
            indicator.classList.toggle('is-error', hasError);
            var label = indicator.querySelector('[data-live-text]');
            setText(label, hasError ? 'Нет связи' : 'Автообновление');
        });
    }

    async function fetchJson(url) {
        var response = await fetch(url, {
            method: 'GET',
            credentials: 'same-origin',
            cache: 'no-store',
            headers: { 'Accept': 'application/json' }
        });

        if (!response.ok) {
            throw new Error('HTTP ' + response.status);
        }

        var contentType = response.headers.get('content-type') || '';
        if (contentType.indexOf('application/json') < 0) {
            throw new Error('Unexpected response');
        }

        return await response.json();
    }

    function createDiv(className, value) {
        var element = document.createElement('div');
        if (className) {
            element.className = className;
        }

        setText(element, value);
        return element;
    }

    function createCell(className, value) {
        var element = document.createElement('td');
        if (className) {
            element.className = className;
        }

        setText(element, value);
        return element;
    }

    function createRecipientRow(recipient) {
        var row = document.createElement('tr');

        var emailCell = document.createElement('td');
        emailCell.appendChild(createDiv('fw-semibold', recipient.email));
        if (recipient.name) {
            emailCell.appendChild(createDiv('small-muted', recipient.name));
        }
        row.appendChild(emailCell);

        var statusCell = document.createElement('td');
        var badge = document.createElement('span');
        badge.className = 'status-badge ' + (recipient.statusClass || 'status-draft');
        setText(badge, recipient.statusLabel || recipient.status || '');
        statusCell.appendChild(badge);
        row.appendChild(statusCell);

        row.appendChild(createCell('', recipient.attempts));
        row.appendChild(createCell('nowrap', recipient.sentAt || '\u2014'));
        row.appendChild(createCell('nowrap', recipient.openedAt || '\u2014'));

        var clickCell = document.createElement('td');
        clickCell.className = 'nowrap';
        setText(clickCell, recipient.clickCount > 0 ? recipient.clickCount : '\u2014');
        if (recipient.clickedAt) {
            clickCell.appendChild(createDiv('small-muted', recipient.clickedAt));
        }
        row.appendChild(clickCell);

        row.appendChild(createCell('nowrap', recipient.unsubscribedAt || '\u2014'));
        row.appendChild(createCell('small-muted', recipient.lastError || '\u2014'));

        return row;
    }

    function updateDetails(root, data) {
        setStatusBadge(root.querySelector('[data-mailing-status]'), data);

        var fields = {
            scheduledAt: data.scheduledAt,
            startedAt: data.startedAt,
            completedAt: data.completedAt
        };

        Object.keys(fields).forEach(function (name) {
            root.querySelectorAll('[data-mailing-field="' + name + '"]').forEach(function (element) {
                setText(element, fields[name]);
            });
        });

        var hasError = Boolean(data.lastError && data.lastError.trim().length > 0);
        var error = root.querySelector('[data-mailing-error]');
        if (error) {
            error.hidden = !hasError;
        }
        root.querySelectorAll('[data-mailing-error-text]').forEach(function (element) {
            setText(element, data.lastError || '');
        });

        var status = data.status || '';
        var visibleActions = false;

        function toggleAction(name, isVisible) {
            root.querySelectorAll('[data-action="' + name + '"]').forEach(function (element) {
                element.hidden = !isVisible;
                if (isVisible) {
                    visibleActions = true;
                }
            });
        }

        var draftOrScheduled = status === 'Draft' || status === 'Scheduled';
        toggleAction('edit', status === 'Draft');
        toggleAction('schedule', draftOrScheduled);
        toggleAction('send-now', draftOrScheduled);
        toggleAction('pause', status === 'Sending');
        toggleAction('resume', status === 'Paused');
        toggleAction('cancel', ['Draft', 'Scheduled', 'Sending', 'Paused'].indexOf(status) >= 0);
        toggleAction('preparing', status === 'Preparing');

        var actionRow = root.querySelector('[data-mailing-actions]');
        if (actionRow) {
            actionRow.hidden = !visibleActions;
        }

        root.querySelectorAll('[data-schedule-submit]').forEach(function (button) {
            setText(button, status === 'Scheduled' ? 'Перенести' : 'Запланировать');
        });

        var scheduleInput = root.querySelector('[data-mailing-schedule-input]');
        if (scheduleInput &&
            data.scheduledAtInput &&
            document.activeElement !== scheduleInput) {
            scheduleInput.value = data.scheduledAtInput;
        }

        var statistics = data.statistics || {};
        ['total', 'pending', 'sent', 'failed', 'skipped', 'opened', 'unsubscribed', 'clicked', 'clickCount']
            .forEach(function (name) {
                root.querySelectorAll('[data-stat="' + name + '"]').forEach(function (element) {
                    setText(element, numberFormat.format(Number(statistics[name] || 0)));
                });
            });

        var rates = [
            ['delivery', statistics.sent, statistics.total],
            ['open', statistics.opened, statistics.sent],
            ['click', statistics.clicked, statistics.sent],
            ['unsubscribe', statistics.unsubscribed, statistics.sent]
        ];

        rates.forEach(function (rate) {
            var value = percent(rate[1] || 0, rate[2] || 0);
            root.querySelectorAll('[data-rate-bar="' + rate[0] + '"]').forEach(function (element) {
                element.style.width = value + '%';
            });
            root.querySelectorAll('[data-rate-value="' + rate[0] + '"]').forEach(function (element) {
                setText(element, value + '%');
            });
        });

        var recipients = Array.isArray(data.recipients) ? data.recipients : [];
        var recipientRows = root.querySelector('[data-recipient-rows]');
        if (recipientRows) {
            var fragment = document.createDocumentFragment();
            recipients.forEach(function (recipient) {
                fragment.appendChild(createRecipientRow(recipient));
            });
            recipientRows.replaceChildren(fragment);
        }

        root.querySelectorAll('[data-recipient-count]').forEach(function (element) {
            setText(element, recipients.length);
        });

        var empty = root.querySelector('[data-recipients-empty]');
        if (empty) {
            empty.hidden = recipients.length > 0;
        }

        var table = root.querySelector('[data-recipients-table]');
        if (table) {
            table.hidden = recipients.length === 0;
        }
    }

    function updateList(data) {
        var map = new Map();
        (data.items || []).forEach(function (item) {
            map.set(String(item.id).toLowerCase(), item);
        });

        document.querySelectorAll('[data-mailing-status]').forEach(function (badge) {
            var item = map.get(String(badge.dataset.mailingStatus || '').toLowerCase());
            if (item) {
                setStatusBadge(badge, item);
            }
        });

        document.querySelectorAll('[data-mailing-row]').forEach(function (row) {
            var item = map.get(String(row.dataset.mailingRow || '').toLowerCase());
            if (!item) {
                return;
            }

            row.querySelectorAll('[data-mailing-field="scheduledAt"]').forEach(function (element) {
                setText(element, item.scheduledAt);
            });

            row.querySelectorAll('[data-mailing-edit]').forEach(function (element) {
                element.hidden = item.status !== 'Draft';
            });
        });

        document.querySelectorAll('[data-dashboard-mailings-count]').forEach(function (element) {
            setText(element, data.totalCount);
        });

        document.querySelectorAll('[data-dashboard-active-count]').forEach(function (element) {
            setText(element, data.activeCount);
        });
    }

    function clampInterval(value, fallback) {
        var parsed = parseInt(value, 10);
        return Number.isFinite(parsed) && parsed >= 1000 ? parsed : fallback;
    }

    function startPolling(url, interval, update) {
        var loading = false;
        var stopped = false;
        var timer = null;

        async function poll() {
            if (stopped) {
                return;
            }

            if (loading) {
                schedule();
                return;
            }

            if (document.hidden) {
                schedule();
                return;
            }

            loading = true;
            try {
                var data = await fetchJson(url);
                update(data);
                setIndicatorState(false);
            } catch (error) {
                setIndicatorState(true);
            } finally {
                loading = false;
                schedule();
            }
        }

        function schedule() {
            if (!stopped) {
                timer = window.setTimeout(poll, interval);
            }
        }

        document.addEventListener('visibilitychange', function () {
            if (!document.hidden) {
                window.clearTimeout(timer);
                poll();
            }
        });

        poll();
    }

    function init() {
        var detailsRoot = document.querySelector('[data-mailing-live]');
        if (detailsRoot) {
            var id = detailsRoot.dataset.mailingId;
            var interval = clampInterval(detailsRoot.dataset.liveInterval, 3000);
            startPolling('/Mailings/Live/' + encodeURIComponent(id), interval, function (data) {
                updateDetails(detailsRoot, data);
            });
            return;
        }

        var listRoot = document.querySelector('[data-mailings-live]');
        if (!listRoot) {
            return;
        }

        var campaignId = listRoot.dataset.campaignId || '';
        var listInterval = clampInterval(listRoot.dataset.liveInterval, 5000);
        var statusUrl = '/Mailings/Statuses' +
            (campaignId ? '?campaignId=' + encodeURIComponent(campaignId) : '');

        startPolling(statusUrl, listInterval, updateList);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
