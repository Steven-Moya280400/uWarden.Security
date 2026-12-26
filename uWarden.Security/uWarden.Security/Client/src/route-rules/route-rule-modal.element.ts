import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { ApiError } from '../shared/api.js';
import { METHODS } from '../shared/fields.js';
import { RouteRuleApi, type RouteRuleAction, type RouteRuleDraft } from './route-rule.api.js';
import type { RouteRuleModalData } from './route-rule-modal.token.js';

const STATUS_CODES: Record<RouteRuleAction, number[]> = {
  Redirect: [301, 302, 307, 308],
  Block: [403, 404, 410],
};

const FIELDS_WITH_HELP = ['order', 'pattern', 'target', 'methods'];

const ERROR_FIELDS: Record<string, string> = {
  InvalidName: 'name',
  InvalidAction: 'action',
  InvalidPattern: 'pattern',
  ProtectedPath: 'pattern',
  InvalidTarget: 'target',
  RedirectLoop: 'target',
  InvalidStatusCode: 'statusCode',
  InvalidMethods: 'methods',
};

@customElement('uwarden-route-rule-modal')
export class UWardenRouteRuleModalElement extends UmbModalBaseElement<RouteRuleModalData, undefined> {
  @state() private _rule: RouteRuleDraft = {
    name: '',
    enabled: true,
    action: 'Redirect',
    pattern: '',
    target: '',
    statusCode: 301,
    methods: [],
    sortOrder: 0,
    version: 0,
  };
  @state() private _error?: string;
  @state() private _saving = false;

  readonly #api = new RouteRuleApi(this);

  override connectedCallback() {
    super.connectedCallback();

    if (this.data?.rule) {
      const { id: _, ...rule } = this.data.rule;
      this._rule = { ...rule, statusCode: rule.statusCode ?? STATUS_CODES[rule.action][0] };
    }
  }

  #set(change: Partial<RouteRuleDraft>) {
    this._rule = { ...this._rule, ...change };
  }

  #onAction(event: Event) {
    const action = (event.target as HTMLSelectElement).value as RouteRuleAction;
    this.#set({ action, statusCode: STATUS_CODES[action][0] });
  }

  #onMethod(method: string, event: Event) {
    const checked = (event.target as HTMLInputElement).checked;
    this.#set({ methods: METHODS.filter((x) => (x === method ? checked : this._rule.methods.includes(x))) });
  }

  async #save() {
    if (this._saving) return;
    this._saving = true;
    this._error = undefined;

    try {
      const id = this.data?.rule?.id;
      await (id ? this.#api.update(id, this._rule) : this.#api.create(this._rule));
      this._submitModal();
    } catch (error) {
      this._error = (error instanceof ApiError && error.operationStatus) || 'Unknown';
    } finally {
      this._saving = false;
    }
  }

  override render() {
    const isRedirect = this._rule.action === 'Redirect';
    const statusCodes = STATUS_CODES[this._rule.action];
    const current = this._rule.statusCode;
    const codes = current && !statusCodes.includes(current) ? [...statusCodes, current] : statusCodes;

    return html`
      <umb-body-layout headline=${this.localize.term(this.data?.rule ? 'uWarden_editHeadline' : 'uWarden_create')}>
        <uui-box>
          ${this._error && !ERROR_FIELDS[this._error]
            ? html`<p class="error" role="alert">${this.localize.term(`uWarden_error${this._error}`)}</p>`
            : nothing}
          ${this.#renderField(
            'name',
            html`<uui-input
              id="name"
              label=${this.localize.term('uWarden_name')}
              maxlength="200"
              .value=${this._rule.name}
              @input=${(e: Event) => this.#set({ name: (e.target as HTMLInputElement).value })}></uui-input>`,
          )}
          ${this.#renderField(
            'action',
            html`<uui-select
              id="action"
              label=${this.localize.term('uWarden_action')}
              .options=${(['Redirect', 'Block'] as const).map((x) => ({
                name: this.localize.term(`uWarden_action${x}`),
                value: x,
                selected: x === this._rule.action,
              }))}
              @change=${this.#onAction}></uui-select>`,
          )}
          ${this.#renderField(
            'pattern',
            html`<uui-input
              id="pattern"
              label=${this.localize.term('uWarden_pattern')}
              placeholder="/blog/*"
              maxlength="500"
              .value=${this._rule.pattern}
              @input=${(e: Event) => this.#set({ pattern: (e.target as HTMLInputElement).value })}></uui-input>`,
          )}
          ${isRedirect
            ? this.#renderField(
                'target',
                html`<uui-input
                  id="target"
                  label=${this.localize.term('uWarden_target')}
                  placeholder="/news/*"
                  maxlength="2000"
                  .value=${this._rule.target ?? ''}
                  @input=${(e: Event) => this.#set({ target: (e.target as HTMLInputElement).value })}></uui-input>`,
              )
            : nothing}
          ${this.#renderField(
            'statusCode',
            html`<uui-select
              id="statusCode"
              label=${this.localize.term('uWarden_statusCode')}
              .options=${codes.map((x) => ({
                name: statusCodes.includes(x) ? this.localize.term(`uWarden_status${x}`) : `${x}`,
                value: `${x}`,
                selected: x === current,
              }))}
              @change=${(e: Event) =>
                this.#set({ statusCode: Number((e.target as HTMLSelectElement).value) })}></uui-select>`,
          )}
          ${this.#renderField(
            'methods',
            html`<div id="methods">
              ${METHODS.map(
                (x) => html`<uui-checkbox
                  label=${x}
                  .checked=${this._rule.methods.includes(x)}
                  @change=${(e: Event) => this.#onMethod(x, e)}></uui-checkbox>`,
              )}
            </div>`,
          )}
          ${this.#renderField(
            'order',
            html`<uui-input
              id="order"
              type="number"
              min="0"
              label=${this.localize.term('uWarden_order')}
              .value=${this._rule.sortOrder ? `${this._rule.sortOrder}` : ''}
              @input=${(e: Event) =>
                this.#set({
                  sortOrder: Math.trunc(Number((e.target as HTMLInputElement).value)) || 0,
                })}></uui-input>`,
          )}
          ${this.#renderField(
            'enabled',
            html`<uui-toggle
              label=${this.localize.term('uWarden_enabled')}
              .checked=${this._rule.enabled}
              @change=${(e: Event) =>
                this.#set({ enabled: (e.target as HTMLInputElement).checked })}
              ><span></span
            ></uui-toggle>`,
          )}
        </uui-box>
        <div slot="actions">
          <uui-button
            look="secondary"
            label=${this.localize.term('uWarden_cancel')}
            @click=${() => this._rejectModal()}></uui-button>
          <uui-button
            look="primary"
            color="positive"
            label=${this.localize.term('uWarden_save')}
            .state=${this._saving ? 'waiting' : undefined}
            @click=${this.#save}></uui-button>
        </div>
      </umb-body-layout>
    `;
  }

  #renderField(name: string, input: unknown) {
    return html`
      <div class="field">
        <uui-label for=${name}>${this.localize.term(`uWarden_${name}`)}</uui-label>
        ${FIELDS_WITH_HELP.includes(name) ? html`<small>${this.localize.term(`uWarden_${name}Help`)}</small>` : nothing} ${input}
        ${this._error && ERROR_FIELDS[this._error] === name
          ? html`<span class="error" role="alert">${this.localize.term(`uWarden_error${this._error}`)}</span>`
          : nothing}
      </div>
    `;
  }

  static override styles = css`
    .field {
      display: flex;
      flex-direction: column;
      gap: var(--uui-size-space-2);
      margin-bottom: var(--uui-size-space-6);
    }

    .field uui-toggle {
      align-self: flex-start;
    }

    #methods {
      display: flex;
      flex-wrap: wrap;
      gap: var(--uui-size-space-4);
    }

    .error {
      color: var(--uui-color-danger-standalone, var(--uui-color-danger));
    }
  `;
}

export default UWardenRouteRuleModalElement;
