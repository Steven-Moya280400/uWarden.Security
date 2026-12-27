import type { Field, Values } from '../shared/fields.js';

export interface Rule extends Values {
  id: string;
  enabled: boolean;
  version: number;
}

export type RuleDraft = Omit<Rule, 'id'>;

export interface Cell {
  text?: string;
  code?: string;
  term?: string;
}

export interface RuleModule {
  alias: string;
  path: string;
  section: string;
  title: (rule: Rule) => string;
  columns: { term: string; cell: (rule: Rule) => Cell }[];
  fields: Field[];
  defaults: RuleDraft;
}

const SORT_ORDER: Field = { name: 'sortOrder', type: 'number', help: true, section: 'uWarden', empty: 0 };
const ENABLED: Field = { name: 'enabled', type: 'toggle', section: 'uWarden' };
const NAME: Field = { name: 'name', type: 'text', section: 'uWarden' };
const PATH: Field = { name: 'pathPattern', type: 'text', help: true, section: 'uWarden', placeholder: '/blog/*' };
const CONTENT_TYPE: Field = {
  name: 'contentTypePattern',
  type: 'text',
  help: true,
  section: 'uWarden',
  placeholder: 'text/html',
};

const orderColumn = { term: 'uWarden_order', cell: (rule: Rule) => ({ text: `${rule.sortOrder}` }) };
const nameColumn = { term: 'uWarden_name', cell: (rule: Rule) => ({ text: rule.name as string }) };
const pathColumn = {
  term: 'uWarden_pathPattern',
  cell: (rule: Rule) => (rule.pathPattern ? { code: rule.pathPattern as string } : { term: 'uWarden_wholeSite' }),
};
const contentTypeColumn = {
  term: 'uWarden_contentTypePattern',
  cell: (rule: Rule) => (rule.contentTypePattern ? { code: rule.contentTypePattern as string } : { text: '—' }),
};

const isStored = (values: Values) => values.mode === 'Public' || values.mode === 'Private';

export const RULE_MODULES: RuleModule[] = [
  {
    alias: 'headers',
    path: 'header-rules',
    section: 'uWardenHeaders',
    title: (rule) => rule.headerName as string,
    columns: [
      orderColumn,
      { term: 'uWardenHeaders_headerName', cell: (rule) => ({ code: rule.headerName as string }) },
      { term: 'uWardenHeaders_mode', cell: (rule) => ({ term: `uWardenHeaders_mode${rule.mode}` }) },
      { term: 'uWardenHeaders_value', cell: (rule) => (rule.value ? { code: rule.value as string } : { text: '—' }) },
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
      version: 0,
      sortOrder: 0,
      headerName: '',
      mode: 'Set',
      value: '',
      pathPattern: '',
      contentTypePattern: '',
    },
  },
  {
    alias: 'cache',
    path: 'cache-rules',
    section: 'uWardenCache',
    title: (rule) => rule.name as string,
    columns: [
      orderColumn,
      nameColumn,
      pathColumn,
      contentTypeColumn,
      { term: 'uWardenCache_mode', cell: (rule) => ({ term: `uWardenCache_mode${rule.mode}` }) },
      {
        term: 'uWardenCache_maxAgeSeconds',
        cell: (rule) => ({ text: rule.maxAgeSeconds == null ? '—' : `${rule.maxAgeSeconds}` }),
      },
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
      version: 0,
      sortOrder: 0,
      name: '',
      pathPattern: '',
      contentTypePattern: '',
      mode: 'Public',
      maxAgeSeconds: 3600,
      immutable: false,
    },
  },
  {
    alias: 'cors',
    path: 'cors-policies',
    section: 'uWardenCors',
    title: (rule) => rule.name as string,
    columns: [
      nameColumn,
      pathColumn,
      { term: 'uWardenCors_origins', cell: (rule) => ({ code: (rule.origins as string[]).join(', ') }) },
      {
        term: 'uWardenCors_methods',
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
      { name: 'methods', type: 'methods', help: true },
      { name: 'headers', type: 'list', help: true, placeholder: 'Content-Type' },
      { name: 'exposedHeaders', type: 'list', help: true },
      { name: 'allowCredentials', type: 'toggle', help: true },
      { name: 'maxAgeSeconds', type: 'number', help: true },
      ENABLED,
    ],
    defaults: {
      enabled: true,
      version: 0,
      name: '',
      pathPattern: '',
      origins: [],
      methods: [],
      headers: [],
      exposedHeaders: [],
      allowCredentials: false,
      maxAgeSeconds: null,
    },
  },
  {
    alias: 'cookies',
    path: 'cookie-rules',
    section: 'uWardenCookies',
    title: (rule) => rule.namePattern as string,
    columns: [
      orderColumn,
      { term: 'uWardenCookies_namePattern', cell: (rule) => ({ code: rule.namePattern as string }) },
      {
        term: 'uWardenCookies_protections',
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
      version: 0,
      sortOrder: 0,
      namePattern: '',
      secure: true,
      httpOnly: false,
      sameSite: '',
    },
  },
];

export const getRuleModule = (alias: string) => RULE_MODULES.find((x) => x.alias === alias)!;
