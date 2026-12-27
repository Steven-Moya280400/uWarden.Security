export const manifests: UmbExtensionManifest[] = [
  {
    type: 'modal',
    alias: 'uWarden.Security.Modal.Rule',
    name: 'uWarden Security Rule Modal',
    element: () => import('./rule-modal.element.js'),
  },
];
