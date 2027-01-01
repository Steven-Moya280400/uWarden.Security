import type { SettingsGroup, SettingsModule, Values } from '@ucommons/core';
import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { API, send } from '../shared/api.js';
import { METHODS } from '../shared/methods.js';

const when = (name: string) => (values: Values) => !!values[name];

const GROUPS: SettingsGroup[] = [
  {
    name: 'groupHttps',
    fields: [
      { name: 'enforceHttps', type: 'toggle', help: true },
      { name: 'hstsEnabled', type: 'toggle', help: true },
      { name: 'hstsMaxAge', type: 'number', help: true, empty: 0, visible: when('hstsEnabled') },
      { name: 'includeSubDomains', type: 'toggle', visible: when('hstsEnabled') },
    ],
  },
  {
    name: 'groupHeaders',
    fields: [
      { name: 'xContentTypeOptionsEnabled', type: 'toggle', help: true },
      { name: 'xFrameOptionsEnabled', type: 'toggle', help: true },
      {
        name: 'xFrameOptions',
        type: 'select',
        options: ['SAMEORIGIN', 'DENY'],
        visible: when('xFrameOptionsEnabled'),
      },
      { name: 'referrerPolicyEnabled', type: 'toggle', help: true },
      {
        name: 'referrerPolicy',
        type: 'select',
        literal: true,
        options: [
          'no-referrer',
          'no-referrer-when-downgrade',
          'origin',
          'origin-when-cross-origin',
          'same-origin',
          'strict-origin',
          'strict-origin-when-cross-origin',
          'unsafe-url',
        ],
        visible: when('referrerPolicyEnabled'),
      },
      { name: 'permissionsPolicyEnabled', type: 'toggle', help: true },
      { name: 'permissionsPolicy', type: 'textarea', visible: when('permissionsPolicyEnabled') },
      { name: 'removeHeaders', type: 'list', help: true, placeholder: 'X-Powered-By' },
    ],
  },
  {
    name: 'groupCsp',
    fields: [
      { name: 'cspEnabled', type: 'toggle', help: true },
      { name: 'cspReportOnly', type: 'toggle', help: true, visible: when('cspEnabled') },
      {
        name: 'contentSecurityPolicy',
        type: 'textarea',
        placeholder: "default-src 'self'; img-src 'self' data:",
        visible: when('cspEnabled'),
      },
    ],
  },
  {
    name: 'groupAccess',
    fields: [
      { name: 'ipRestrictionsEnabled', type: 'toggle', help: true },
      { name: 'allowedIps', type: 'list', help: true, placeholder: '10.0.0.0/8', visible: when('ipRestrictionsEnabled') },
      { name: 'blockedIps', type: 'list', help: true, visible: when('ipRestrictionsEnabled') },
      { name: 'blockedPaths', type: 'list', help: true, placeholder: '/private' },
    ],
  },
  {
    name: 'groupRequests',
    fields: [
      { name: 'methodRestrictionsEnabled', type: 'toggle', help: true },
      {
        name: 'allowedMethods',
        type: 'checkboxes',
        help: true,
        options: METHODS,
        literal: true,
        visible: when('methodRestrictionsEnabled'),
      },
      { name: 'queryFilteringEnabled', type: 'toggle', help: true },
      {
        name: 'blockedQueryPatterns',
        type: 'list',
        help: true,
        placeholder: '<script',
        visible: when('queryFilteringEnabled'),
      },
      { name: 'maxRequestBodySizeBytes', type: 'number', help: true, scale: 1024 * 1024 },
    ],
  },
];

const MODULE: SettingsModule = { api: API, terms: 'uWardenSettings', section: 'uWardenSettings', groups: GROUPS };

@customElement('uwarden-settings-view')
export class UWardenSettingsViewElement extends UmbLitElement {
  @state() private _warning?: 'safeMode' | 'disabled';

  override connectedCallback() {
    super.connectedCallback();
    this.#loadWarning();
  }

  async #loadWarning() {
    const settings = await send<{ values: Values }>(this, 'GET', 'settings').catch(() => undefined);
    if (!settings) return;

    const { enabled, safeMode } = settings.values;
    this._warning = enabled ? (safeMode ? 'safeMode' : undefined) : 'disabled';
  }

  override render() {
    return html`
      ${this._warning
        ? html`<p role="alert">${this.localize.term(`uWardenSettings_${this._warning}`)}</p>`
        : nothing}
      <ucommons-settings-view .module=${MODULE}></ucommons-settings-view>
    `;
  }

  static override styles = css`
    :host {
      display: block;
    }

    p {
      margin-top: 0;
      color: var(--uui-color-danger-standalone, var(--uui-color-danger));
    }
  `;
}
