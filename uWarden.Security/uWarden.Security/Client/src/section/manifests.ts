import { createSection, type Page } from '@ucommons/core';
import { RULE_PAGES } from '../rules/rule-pages.js';
import { API } from '../shared/api.js';

const PAGES: Page[] = [
  {
    alias: 'routes',
    label: '#uWarden_headline',
    icon: 'icon-directions-alt',
    tagName: 'uwarden-route-rules-view',
    element: () => import('../route-rules/route-rules-view.element.js'),
  },
  ...RULE_PAGES,
  {
    alias: 'general',
    label: '#uWardenSettings_menu',
    headline: '#uWardenSettings_headline',
    icon: 'icon-shield',
    tagName: 'uwarden-settings-view',
    element: () => import('../settings/settings-view.element.js'),
  },
  {
    alias: 'audit',
    label: '#uWardenAudit_menu',
    headline: '#uWardenAudit_headline',
    icon: 'icon-notepad',
    audit: {
      api: API,
      terms: 'uWarden',
      modules: {
        Routes: { section: 'uWarden', title: '#uWarden_headline' },
        Headers: { section: 'uWardenHeaders', title: '#uWardenHeaders_menu' },
        Cache: { section: 'uWardenCache', title: '#uWardenCache_menu' },
        Cors: { section: 'uWardenCors', title: '#uWardenCors_menu' },
        Cookies: { section: 'uWardenCookies', title: '#uWardenCookies_menu' },
        General: { section: 'uWardenSettings', title: '#uWardenSettings_menu' },
      },
    },
  },
];

export const manifests = createSection({
  alias: 'uWarden.Section.Security',
  name: 'Security',
  label: '#uWardenSection_label',
  pathname: 'uwarden-security',
  pages: PAGES,
});
