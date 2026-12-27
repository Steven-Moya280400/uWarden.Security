export const manifests: UmbExtensionManifest[] = [
  {
    type: 'modal',
    alias: 'uWarden.Security.Modal.RouteRule',
    name: 'uWarden Security Route Rule Modal',
    element: () => import('./route-rule-modal.element.js'),
  },
];
