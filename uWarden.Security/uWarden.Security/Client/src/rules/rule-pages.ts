import type { Column, Field, Page, RulesModule, Values } from '@ucommons/core';
import { API } from '../shared/api.js';
import { METHODS } from '../shared/methods.js';

const SORT_ORDER: Field = { name: 'sortOrder', type: 'number', help: true, empty: 0 };
const ENABLED: Field = { name: 'enabled', type: 'toggle' };
const NAME: Field = { name: 'name', type: 'text' };
const PATH: Field = { name: 'pathPattern', type: 'text', help: true, placeholder: '/blog/*' };
const CONTENT_TYPE: Field = { name: 'contentTypePattern', type: 'text', help: true, placeholder: 'text/html' };

const pathColumn: Column = {
  name: 'pathPattern',
  cell: (rule) => (rule.pathPattern ? { code: rule.pathPattern as string } : { term: 'uWarden_wholeSite' }),
};
const contentTypeColumn: Column = {
  name: 'contentTypePattern',
  cell: (rule) => (rule.contentTypePattern ? { code: rule.contentTypePattern as string } : { text: '—' }),
};

const isStored = (values: Values) => values.mode === 'Public' || values.mode === 'Private';

const toPage = (alias: string, icon: string, rules: Omit<RulesModule, 'api' | 'terms' | 'toggle'>): Page => ({
  alias,
  icon,
  label: `#${rules.section}_menu`,
  headline: `#${rules.section}_headline`,
  rules: { ...rules, api: API, terms: 'uWarden', toggle: 'enabled' },
});

export const RULE_PAGES: Page[] = [
  toPage('headers', 'icon-tags', {
    path: 'header-rules',
    section: 'uWardenHeaders',
    title: (rule) => rule.headerName as string,
    columns: [
      'sortOrder',
      { name: 'headerName', cell: (rule) => ({ code: rule.headerName as string }) },
      { name: 'mode', cell: (rule) => ({ term: `uWardenHeaders_mode${rule.mode}` }) },
      { name: 'value', cell: (rule) => (rule.value ? { code: rule.value as string } : { text: '—' }) },
      pathColumn,
    ],
    fields: [
      { name: 'headerName', type: 'text', placeholder: 'X-Robots-Tag' },
      { name: 'mode', type: 'select', options: ['Set', 'Append', 'Remove'] },
      { name: 'value', type: 'textarea', placeholder: 'noindex', visible: (values) => values.mode !== 'Remove' },
      PATH,
      CONTENT_TYPE,
      SORT_ORDER,
      ENABLED,
    ],
    defaults: {
      enabled: true,
      sortOrder: 0,
      headerName: '',
      mode: 'Set',
      value: '',
      pathPattern: '',
      contentTypePattern: '',
    },
  }),
  toPage('cache', 'icon-time', {
    path: 'cache-rules',
    section: 'uWardenCache',
    title: (rule) => rule.name as string,
    columns: [
      'sortOrder',
      'name',
      pathColumn,
      contentTypeColumn,
      { name: 'mode', cell: (rule) => ({ term: `uWardenCache_mode${rule.mode}` }) },
      'maxAgeSeconds',
    ],
    fields: [
      NAME,
      { ...PATH, placeholder: '/media/*' },
      { ...CONTENT_TYPE, placeholder: 'image/*' },
      { name: 'mode', type: 'select', help: true, options: ['Public', 'Private', 'NoCache', 'NoStore'] },
      { name: 'maxAgeSeconds', type: 'number', help: true, visible: isStored },
      { name: 'immutable', type: 'toggle', help: true, visible: isStored },
      SORT_ORDER,
      ENABLED,
    ],
    defaults: {
      enabled: true,
      sortOrder: 0,
      name: '',
      pathPattern: '',
      contentTypePattern: '',
      mode: 'Public',
      maxAgeSeconds: 3600,
      immutable: false,
    },
  }),
  toPage('cors', 'icon-globe', {
    path: 'cors-policies',
    section: 'uWardenCors',
    title: (rule) => rule.name as string,
    columns: [
      'name',
      pathColumn,
      { name: 'origins', cell: (rule) => ({ code: (rule.origins as string[]).join(', ') }) },
      {
        name: 'methods',
        cell: (rule) => {
          const methods = rule.methods as string[];
          return methods.length ? { text: methods.join(', ') } : { term: 'uWardenCors_all' };
        },
      },
    ],
    fields: [
      NAME,
      { name: 'origins', type: 'list', help: true, placeholder: 'https://app.example.com' },
      { ...PATH, placeholder: '/umbraco/delivery/*' },
      { name: 'methods', type: 'checkboxes', options: METHODS, literal: true, help: true },
      { name: 'headers', type: 'list', help: true, placeholder: 'Content-Type' },
      { name: 'exposedHeaders', type: 'list', help: true },
      { name: 'allowCredentials', type: 'toggle', help: true },
      { name: 'maxAgeSeconds', type: 'number', help: true },
      ENABLED,
    ],
    defaults: {
      enabled: true,
      name: '',
      pathPattern: '',
      origins: [],
      methods: [],
      headers: [],
      exposedHeaders: [],
      allowCredentials: false,
      maxAgeSeconds: null,
    },
  }),
  toPage('cookies', 'icon-fingerprint', {
    path: 'cookie-rules',
    section: 'uWardenCookies',
    title: (rule) => rule.namePattern as string,
    columns: [
      'sortOrder',
      { name: 'namePattern', cell: (rule) => ({ code: rule.namePattern as string }) },
      {
        name: 'protections',
        cell: (rule) => ({
          text:
            [rule.secure && 'Secure', rule.httpOnly && 'HttpOnly', rule.sameSite && `SameSite=${rule.sameSite}`]
              .filter(Boolean)
              .join(', ') || '—',
        }),
      },
    ],
    fields: [
      { name: 'namePattern', type: 'text', help: true, placeholder: '*' },
      { name: 'secure', type: 'toggle', help: true },
      { name: 'httpOnly', type: 'toggle', help: true },
      { name: 'sameSite', type: 'select', help: true, options: ['', 'Lax', 'Strict', 'None'] },
      SORT_ORDER,
      ENABLED,
    ],
    defaults: {
      enabled: true,
      sortOrder: 0,
      namePattern: '',
      secure: true,
      httpOnly: false,
      sameSite: '',
    },
  }),
];
