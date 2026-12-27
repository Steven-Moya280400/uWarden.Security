import { css, customElement, html, property, repeat, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UMB_MODAL_MANAGER_CONTEXT, umbConfirmModal } from '@umbraco-cms/backoffice/modal';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import { ApiError, send } from '../shared/api.js';
import { RULE_MODAL } from './rule-modal.token.js';
import type { Cell, Rule, RuleModule } from './rule-modules.js';

@customElement('uwarden-rules-view')
export class UWardenRulesViewElement extends UmbLitElement {
  @property({ attribute: false }) module!: RuleModule;

  @state() private _rules: Rule[] = [];
  @state() private _status: 'loading' | 'ready' | 'failed' = 'loading';

  override connectedCallback() {
    super.connectedCallback();
    this.#load();
  }

  async #load() {
    try {
      this._rules = await send<Rule[]>(this, 'GET', this.module.path);
      this._status = 'ready';
    } catch {
      this._status = 'failed';
    }
  }

  async #edit(rule?: Rule) {
    const manager = await this.getContext(UMB_MODAL_MANAGER_CONTEXT);

    try {
      await manager!.open(this, RULE_MODAL, { data: { module: this.module.alias, rule } }).onSubmit();
    } catch {
      return;
    }

    await this.#notify('positive', 'saved');
    await this.#load();
  }

  async #toggle(rule: Rule) {
    try {
      await send(this, 'PUT', `${this.module.path}/${rule.id}`, { ...rule, enabled: !rule.enabled });
    } catch (error) {
      await this.#notifyError(error);
    }

    this._rules = this._rules.map((x) => (x === rule ? { ...x } : x));
    await this.#load();
  }

  async #delete(rule: Rule) {
    try {
      await umbConfirmModal(this, {
        headline: this.localize.term('uWarden_deleteHeadline'),
        content: this.localize.term('uWarden_deleteContent', this.module.title(rule)),
        color: 'danger',
        confirmLabel: this.localize.term('uWarden_delete'),
      });
    } catch {
      return;
    }

    try {
      await send(this, 'DELETE', `${this.module.path}/${rule.id}`);
      await this.#notify('positive', 'deleted');
    } catch (error) {
      await this.#notifyError(error);
    }

    await this.#load();
  }

  #notifyError(error: unknown) {
    const status = error instanceof ApiError ? error.operationStatus : undefined;
    return this.#notify('danger', `error${status ?? 'Unknown'}`);
  }

  async #notify(color: 'positive' | 'danger', key: string) {
    const notifications = await this.getContext(UMB_NOTIFICATION_CONTEXT);
    notifications!.peek(color, { data: { message: this.localize.term(`uWarden_${key}`) } });
  }

  override render() {
    return html`
      <uui-box>
        <div id="toolbar">
          <p>${this.localize.term(`${this.module.section}_intro`)}</p>
          <uui-button
            look="primary"
            color="positive"
            label=${this.localize.term('uWarden_create')}
            @click=${() => this.#edit()}></uui-button>
        </div>
        ${this.#renderContent()}
      </uui-box>
    `;
  }

  #renderContent() {
    if (this._status === 'loading') return html`<uui-loader-bar></uui-loader-bar>`;

    if (this._status === 'failed') {
      return html`
        <p role="alert">${this.localize.term('uWarden_loadFailed')}</p>
        <uui-button
          look="secondary"
          label=${this.localize.term('uWarden_retry')}
          @click=${() => this.#load()}></uui-button>
      `;
    }

    if (this._rules.length === 0) {
      return html`<p id="empty">${this.localize.term(`${this.module.section}_empty`)}</p>`;
    }

    return html`
      <div id="table">
        <uui-table aria-label=${this.localize.term(`${this.module.section}_headline`)}>
          <uui-table-head>
            <uui-table-head-cell>${this.localize.term('uWarden_enabled')}</uui-table-head-cell>
            ${this.module.columns.map(
              (x) => html`<uui-table-head-cell>${this.localize.term(x.term)}</uui-table-head-cell>`,
            )}
            <uui-table-head-cell></uui-table-head-cell>
          </uui-table-head>
          ${repeat(
            this._rules,
            (rule) => rule.id,
            (rule) => this.#renderRule(rule),
          )}
        </uui-table>
      </div>
    `;
  }

  #renderRule(rule: Rule) {
    return html`
      <uui-table-row>
        <uui-table-cell>
          <uui-toggle
            label=${`${this.localize.term('uWarden_enabled')}: ${this.module.title(rule)}`}
            .checked=${rule.enabled}
            @change=${() => this.#toggle(rule)}
            ><span></span
          ></uui-toggle>
        </uui-table-cell>
        ${this.module.columns.map((x) => html`<uui-table-cell>${this.#renderCell(x.cell(rule))}</uui-table-cell>`)}
        <uui-table-cell>
          <div class="actions">
            <uui-button
              look="secondary"
              compact
              label=${this.localize.term('uWarden_edit')}
              @click=${() => this.#edit(rule)}></uui-button>
            <uui-button
              look="secondary"
              color="danger"
              compact
              label=${this.localize.term('uWarden_delete')}
              @click=${() => this.#delete(rule)}></uui-button>
          </div>
        </uui-table-cell>
      </uui-table-row>
    `;
  }

  #renderCell({ text, code, term }: Cell) {
    if (code) return html`<code>${code}</code>`;
    return term ? this.localize.term(term) : text;
  }

  static override styles = css`
    :host {
      display: block;
    }

    p {
      margin-top: 0;
    }

    #toolbar {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: var(--uui-size-space-5);
    }

    #toolbar uui-button {
      flex-shrink: 0;
    }

    #empty {
      padding: var(--uui-size-layout-1);
      text-align: center;
    }

    #table {
      overflow-x: auto;
    }

    uui-table-cell,
    uui-table-head-cell {
      --uui-table-cell-padding: var(--uui-size-space-3);
    }

    code {
      display: inline-block;
      min-width: 12ch;
      overflow-wrap: anywhere;
    }

    .actions {
      display: flex;
      justify-content: flex-end;
      gap: var(--uui-size-space-2);
    }
  `;
}
