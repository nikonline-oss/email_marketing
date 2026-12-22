import { FormEvent, useState } from 'react';
import { api } from '../api';
import { useAsyncData } from '../hooks';
import { ErrorBanner, segmentKindLabel } from '../ui';
import type {
  Contact,
  Segment,
  SegmentKind,
  SegmentRuleOperator,
} from '../types';

const operators: SegmentRuleOperator[] = [
  'Equals',
  'NotEquals',
  'Contains',
  'StartsWith',
  'EndsWith',
  'Exists',
  'NotExists',
];
const operatorLabels: Record<SegmentRuleOperator, string> = {
  Equals: 'Равно',
  NotEquals: 'Не равно',
  Contains: 'Содержит',
  StartsWith: 'Начинается с',
  EndsWith: 'Заканчивается на',
  Exists: 'Заполнено',
  NotExists: 'Не заполнено',
};

async function loadData() {
  const [segments, contacts] = await Promise.all([
    api<Segment[]>('/segments'),
    api<Contact[]>('/contacts'),
  ]);
  return { segments, contacts };
}

export function Segments() {
  const { data, loading, error, refresh } = useAsyncData(loadData, []);
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [kind, setKind] = useState<SegmentKind>('Static');
  const [field, setField] = useState('attr:city');
  const [operator, setOperator] = useState<SegmentRuleOperator>('Equals');
  const [value, setValue] = useState('');
  const [selected, setSelected] = useState<Segment>();
  const [members, setMembers] = useState<Contact[]>([]);
  const [membersLoading, setMembersLoading] = useState(false);
  const [contactToAdd, setContactToAdd] = useState('');
  const [actionError, setActionError] = useState<string>();
  const [busy, setBusy] = useState(false);

  async function createSegment(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setActionError(undefined);

    const rules =
      kind === 'Dynamic'
        ? [
            {
              field,
              operator,
              value: operator === 'Exists' || operator === 'NotExists' ? null : value,
            },
          ]
        : null;

    try {
      await api<Segment>('/segments', {
        method: 'POST',
        body: JSON.stringify({
          name,
          description: description || null,
          kind,
          rules,
        }),
      });
      setName('');
      setDescription('');
      setValue('');
      await refresh();
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  async function loadMembers(segment: Segment) {
    setMembersLoading(true);
    setActionError(undefined);

    try {
      setMembers(await api<Contact[]>(`/segments/${segment.id}/members`));
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setMembersLoading(false);
    }
  }

  async function openSegment(segment: Segment) {
    setSelected(segment);
    setContactToAdd('');
    await loadMembers(segment);
  }

  async function addContact() {
    if (!selected || !contactToAdd) {
      return;
    }

    setBusy(true);
    setActionError(undefined);

    try {
      await api<void>(`/segments/${selected.id}/contacts/${contactToAdd}`, { method: 'POST' });
      setContactToAdd('');
      await loadMembers(selected);
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  async function removeContact(contactId: string) {
    if (!selected) {
      return;
    }

    setBusy(true);
    setActionError(undefined);

    try {
      await api<void>(`/segments/${selected.id}/contacts/${contactId}`, { method: 'DELETE' });
      await loadMembers(selected);
    } catch (caught) {
      setActionError(caught instanceof Error ? caught.message : String(caught));
    } finally {
      setBusy(false);
    }
  }

  const memberIds = new Set(members.map(member => member.id));
  const availableContacts = (data?.contacts ?? []).filter(contact => !memberIds.has(contact.id));

  return (
    <div className="stack">
      <ErrorBanner message={error || actionError} />

      <section className="panel">
        <div className="panel-heading">
          <h2>Новый сегмент</h2>
        </div>
        <form className="inline-form" onSubmit={createSegment}>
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
          <select value={kind} onChange={event => setKind(event.target.value as SegmentKind)}>
            <option value="Static">{segmentKindLabel('Static')}</option>
            <option value="Dynamic">{segmentKindLabel('Dynamic')}</option>
          </select>
          <button type="submit" disabled={busy}>
            Создать
          </button>
        </form>

        {kind === 'Dynamic' && (
          <div className="inline-form secondary-form">
            <input
              placeholder="Поле, например attr:city"
              value={field}
              onChange={event => setField(event.target.value)}
              required
            />
            <select
              value={operator}
              onChange={event => setOperator(event.target.value as SegmentRuleOperator)}
            >
              {operators.map(item => (
                <option key={item} value={item}>
                  {operatorLabels[item]}
                </option>
              ))}
            </select>
            <input
              placeholder="Значение"
              value={value}
              onChange={event => setValue(event.target.value)}
              disabled={operator === 'Exists' || operator === 'NotExists'}
            />
          </div>
        )}
      </section>

      <section className="panel">
        <div className="panel-heading">
          <h2>Сегменты</h2>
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
                  <th>Тип</th>
                  <th>Правила</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {(data?.segments ?? []).map(segment => (
                  <tr key={segment.id}>
                    <td>{segment.name}</td>
                    <td>{segmentKindLabel(segment.kind)}</td>
                    <td>
                      {segment.rules.length === 0
                        ? '—'
                        : segment.rules
                            .map(rule => `${rule.field} ${rule.operator} ${rule.value ?? ''}`.trim())
                            .join('; ')}
                    </td>
                    <td className="actions">
                      <button
                        type="button"
                        className="ghost"
                        onClick={() => void openSegment(segment)}
                        disabled={busy}
                      >
                        Участники
                      </button>
                    </td>
                  </tr>
                ))}
                {(data?.segments ?? []).length === 0 && (
                  <tr>
                    <td colSpan={4}>Сегментов пока нет.</td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {selected && (
        <section className="panel">
          <div className="panel-heading">
            <h2>Участники: {selected.name}</h2>
            <button
              type="button"
              className="ghost"
              onClick={() => void loadMembers(selected)}
              disabled={membersLoading}
            >
              Обновить
            </button>
          </div>

          {selected.kind === 'Static' && (
            <div className="inline-form secondary-form">
              <select
                value={contactToAdd}
                onChange={event => setContactToAdd(event.target.value)}
              >
                <option value="">Выберите контакт</option>
                {availableContacts.map(contact => (
                  <option key={contact.id} value={contact.id}>
                    {contact.email}
                  </option>
                ))}
              </select>
              <button type="button" onClick={() => void addContact()} disabled={busy || !contactToAdd}>
                Добавить в сегмент
              </button>
            </div>
          )}

          {membersLoading ? (
            <p>Загрузка участников...</p>
          ) : members.length === 0 ? (
            <p>В сегменте нет контактов.</p>
          ) : (
            <ul className="member-list">
              {members.map(member => (
                <li key={member.id}>
                  <span>
                    {member.email} {member.name ? `— ${member.name}` : ''}
                  </span>
                  {selected.kind === 'Static' && (
                    <button
                      type="button"
                      className="ghost danger"
                      onClick={() => void removeContact(member.id)}
                      disabled={busy}
                    >
                      Удалить
                    </button>
                  )}
                </li>
              ))}
            </ul>
          )}
        </section>
      )}
    </div>
  );
}
