import type { ManifestTypes } from '@umbraco-cms/backoffice/extension-registry';

export const manifests: ManifestTypes[] = [
  {
    type: 'localization',
    alias: 'uWarden.Security.Localization.En',
    name: 'uWarden Security English',
    meta: { culture: 'en' },
    js: () => import('./en.js'),
  },
  {
    type: 'localization',
    alias: 'uWarden.Security.Localization.EnUs',
    name: 'uWarden Security English (US)',
    meta: { culture: 'en-us' },
    js: () => import('./en.js'),
  },
  {
    type: 'localization',
    alias: 'uWarden.Security.Localization.Es',
    name: 'uWarden Security Spanish',
    meta: { culture: 'es' },
    js: () => import('./es.js'),
  },
];
