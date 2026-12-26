import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import { ApiError, send } from '../shared/api.js';
import { errorText, fieldStyles, renderFields, type Field, type FieldError, type Values } from '../shared/fields.js';

interface Settings {
  values: Values;
  version: number;
}

const when = (name: string) => (values: Values) => !!values[name];

const GROUPS: { name: string; fields: Field[] }[] = [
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
      { name: 'allowedMethods', type: 'methods', help: true, visible: when('methodRestrictionsEnabled') },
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

@customElement('uwarden-settings-view')
export class UWardenSettingsViewElement extends UmbLitElement {
  @state() private _settings?: Settings;
  @state() private _failed = false;
  @state() private _saving = false;
  @state() private _error?: FieldError;

  override connectedCallback() {
    super.connectedCallback();
    this.#load();
  }

  async #load() {
    this._failed = false;
    this._error = undefined;

    try {
      this._settings = await send<Settings>(this, 'GET', 'settings');
    } catch {
      this._failed = true;
    }
  }

  async #save() {
    if (this._saving) return;
    this._saving = true;
    this._error = undefined;

    try {
      this._settings = await send<Settings>(this, 'PUT', 'settings', this._settings);
      const notifications = await this.getContext(UMB_NOTIFICATION_CONTEXT);
      notifications!.peek('positive', { data: { message: this.localize.term('uWardenSettings_saved') } });
    } catch (error) {
      this._error = {
        code: (error instanceof ApiError && error.operationStatus) || 'Unknown',
        field: error instanceof ApiError ? error.field : undefined,
      };
      await this.updateComplete;
      this.renderRoot.querySelector('.error')?.scrollIntoView({ block: 'center' });
    } finally {
      this._saving = false;
    }
  }

  override render() {
    if (this._failed) {
      return html`
        <p role="alert">${this.localize.term('uWarden_loadFailed')}</p>
        <uui-button
          look="secondary"
          label=${this.localize.term('uWarden_retry')}
          @click=${() => this.#load()}></uui-button>
      `;
    }

    if (!this._settings) return html`<uui-loader-bar></uui-loader-bar>`;

    const { values } = this._settings;
    const visible = GROUPS.flatMap((x) => x.fields).filter((x) => x.visible?.(values) ?? true);
    const isGeneral = this._error && !visible.some((x) => x.name === this._error!.field);

    return html`
      <p>${this.localize.term('uWardenSettings_intro')}</p>
      ${values.enabled && !values.safeMode
        ? nothing
        : html`<p class="error" role="alert">
            ${this.localize.term(values.enabled ? 'uWardenSettings_safeMode' : 'uWardenSettings_disabled')}
          </p>`}
      ${isGeneral
        ? html`<p class="error" role="alert">
            ${this._error!.code === 'Conflict'
              ? this.localize.term('uWardenSettings_conflict')
              : errorText(this, this._error!.code)}
          </p>`
        : nothing}
      ${GROUPS.map(
        (group) => html`
          <uui-box headline=${this.localize.term(`uWardenSettings_${group.name}`)}>
            ${renderFields(this, 'uWardenSettings', group.fields, values, this._error, (change) => {
              this._settings = { ...this._settings!, values: { ...this._settings!.values, ...change } };
            })}
          </uui-box>
        `,
      )}
      <div id="actions">
        <uui-button
          look="primary"
          color="positive"
          label=${this.localize.term('uWarden_save')}
          .state=${this._saving ? 'waiting' : undefined}
          @click=${this.#save}></uui-button>
      </div>
    `;
  }

  static override styles = [
    fieldStyles,
    css`
      :host {
        display: block;
      }

      p {
        margin-top: 0;
      }

      uui-box {
        margin-bottom: var(--uui-size-space-5);
      }

      #actions {
        display: flex;
        justify-content: flex-end;
        position: sticky;
        bottom: calc(var(--uui-size-layout-1) * -1);
        margin-bottom: calc(var(--uui-size-layout-1) * -1);
        padding: var(--uui-size-space-4) 0;
        background: var(--uui-color-background);
      }
    `,
  ];
}
