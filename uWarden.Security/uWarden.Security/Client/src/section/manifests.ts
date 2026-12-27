import type { ManifestTypes } from '@umbraco-cms/backoffice/extension-registry';

const MENU = 'uWarden.Security.Menu';

const SECTION = 'uWarden.Section.Security';

export const ENTITY_TYPE_PREFIX = 'uwarden-';

const PAGES = [
  { alias: 'routes', name: 'Routes', label: '#uWarden_headline', icon: 'icon-directions-alt' },
  { alias: 'headers', name: 'Headers', label: '#uWardenHeaders_menu', icon: 'icon-tags' },
  { alias: 'cache', name: 'Cache', label: '#uWardenCache_menu', icon: 'icon-time' },
  { alias: 'cors', name: 'Cors', label: '#uWardenCors_menu', icon: 'icon-globe' },
  { alias: 'cookies', name: 'Cookies', label: '#uWardenCookies_menu', icon: 'icon-fingerprint' },
  { alias: 'general', name: 'General', label: '#uWardenSettings_menu', icon: 'icon-shield' },
  { alias: 'audit', name: 'Audit', label: '#uWardenAudit_menu', icon: 'icon-notepad' },
];

export const manifests: ManifestTypes[] = [
  {
    type: 'section',
    alias: SECTION,
    name: 'uWarden Security Section',
    weight: 50,
    meta: { label: '#uWardenSection_label', pathname: 'uwarden-security' },
    conditions: [{ alias: 'Umb.Condition.SectionUserPermission', match: SECTION }],
  },
  {
    type: 'dashboard',
    alias: 'uWarden.Security.Dashboard',
    name: 'uWarden Security Dashboard',
    element: () => import('./security-dashboard.element.js'),
    meta: { label: '#uWarden_headline', pathname: 'routes' },
    conditions: [{ alias: 'Umb.Condition.SectionAlias', match: SECTION }],
  },
  {
    type: 'menu',
    alias: MENU,
    name: 'uWarden Security Menu',
  },
  {
    type: 'sectionSidebarApp',
    kind: 'menu',
    alias: 'uWarden.Security.SidebarMenu',
    name: 'uWarden Security Sidebar Menu',
    meta: {
      label: 'Security',
      menu: MENU,
    },
    conditions: [{ alias: 'Umb.Condition.SectionAlias', match: SECTION }],
  },
  ...PAGES.flatMap(({ alias, name, label, icon }, index): ManifestTypes[] => [
    {
      type: 'menuItem',
      alias: `uWarden.Security.MenuItem.${name}`,
      name: `uWarden Security ${name} Menu Item`,
      weight: (PAGES.length - index) * 100,
      meta: { label, icon, entityType: `${ENTITY_TYPE_PREFIX}${alias}`, menus: [MENU] },
    },
    {
      type: 'workspace',
      alias: `uWarden.Security.Workspace.${name}`,
      name: `uWarden Security ${name} Workspace`,
      element: () => import('./security-workspace.element.js'),
      meta: { entityType: `${ENTITY_TYPE_PREFIX}${alias}` },
    },
  ]),
];
