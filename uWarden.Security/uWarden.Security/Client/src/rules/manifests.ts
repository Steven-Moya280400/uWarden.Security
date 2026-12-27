import type { ManifestTypes } from '@umbraco-cms/backoffice/extension-registry';

export const manifests: ManifestTypes[] = [
  {
    type: 'modal',
    alias: 'uWarden.Security.Modal.Rule',
    name: 'uWarden Security Rule Modal',
    element: () => import('./rule-modal.element.js'),
  },
];
