import type { ManifestTypes } from '@umbraco-cms/backoffice/extension-registry';

export const manifests: ManifestTypes[] = [
  {
    type: 'modal',
    alias: 'uWarden.Security.Modal.RouteRule',
    name: 'uWarden Security Route Rule Modal',
    element: () => import('./route-rule-modal.element.js'),
  },
];
