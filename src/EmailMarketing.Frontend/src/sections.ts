export const sectionGroups = ['Обзор', 'Маркетинг', 'Администрирование'] as const;

export const sections = [
  { id: 'dashboard', label: 'Дашборд', group: 'Обзор' },
  { id: 'statistics', label: 'Статистика', group: 'Обзор' },
  { id: 'mailings', label: 'Рассылки', group: 'Маркетинг' },
  { id: 'campaigns', label: 'Кампании', group: 'Маркетинг' },
  { id: 'templates', label: 'Шаблоны', group: 'Маркетинг' },
  { id: 'segments', label: 'Сегменты', group: 'Маркетинг' },
  { id: 'contacts', label: 'Контакты', group: 'Маркетинг' },
  { id: 'settings', label: 'Настройки', group: 'Администрирование' },
] as const;

export type SectionId = (typeof sections)[number]['id'];
