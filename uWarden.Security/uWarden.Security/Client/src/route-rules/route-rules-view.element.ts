import { css, customElement, html, nothing, repeat, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UMB_MODAL_MANAGER_CONTEXT, umbConfirmModal } from '@umbraco-cms/backoffice/modal';
import { UMB_NOTIFICATION_CONTEXT } from '@umbraco-cms/backoffice/notification';
import { ApiError } from '../shared/api.js';
import { RouteRuleApi, type RouteRule } from './route-rule.api.js';
import { ROUTE_RULE_MODAL } from './route-rule-modal.token.js';

const PAGE_SIZE = 50;

@customElement('uwarden-route-rules-view')
export class UWardenRouteRulesViewElement extends UmbLitElement {
  @state() private _rules: RouteRule[] = [];
  @state() private _total = 0;
  @state() private _page = 1;
  @state() private _filter = '';
  @state() private _status: 'loading' | 'ready' | 'failed' = 'loading';

  readonly #api = new RouteRuleApi(this);
  #filterTimer?: number;
  #lastLoad = 0;

  override connectedCallback() {
    super.connectedCallback();
    this.#load();
  }

  override disconnectedCallback() {
    super.disconnectedCallback();
    clearTimeout(this.#filterTimer);
  }

  async #load() {
    const load = ++this.#lastLoad;

    try {
      const result = await this.#api.getAll((this._page - 1) * PAGE_SIZE, PAGE_SIZE, this._filter);
      if (load !== this.#lastLoad) return;

      const lastPage = Math.max(1, Math.ceil(result.total / PAGE_SIZE));
      if (this._page > lastPage) {
        this._page = lastPage;
        await this.#load();
        return;
      }

      this._rules = result.items;
      this._total = result.total;
      this._status = 'ready';
    } catch {
      if (load === this.#lastLoad) this._status = 'failed';
    }
  }

  #onFilter(event: Event) {
    this._filter = (event.target as HTMLInputElement).value;
    this._page = 1;
    clearTimeout(this.#filterTimer);
    this.#filterTimer = window.setTimeout(() => this.#load(), 300);
  }

  #onPage(event: Event) {
    this._page = (event.target as unknown as { current: number }).current;
    this.#load();
  }

  async #edit(rule?: RouteRule) {
    const manager = await this.getContext(UMB_MODAL_MANAGER_CONTEXT);

    try {
      await manager!.open(this, ROUTE_RULE_MODAL, { data: { rule } }).onSubmit();
    } catch {
      return;
    }

    await this.#notify('positive', 'saved');
    await this.#load();
  }

  async #toggle(rule: RouteRule) {
    const { id, ...draft } = rule;

    try {
      await this.#api.update(id, { ...draft, enabled: !rule.enabled });
    } catch (error) {
      await this.#notifyError(error);
    }

    this._rules = this._rules.map((x) => (x === rule ? { ...x } : x));
    await this.#load();
  }

  async #delete(rule: RouteRule) {
    try {
      await umbConfirmModal(this, {
        headline: this.localize.term('uWarden_deleteHeadline'),
        content: this.localize.term('uWarden_deleteContent', rule.name),
        color: 'danger',
        confirmLabel: this.localize.term('uWarden_delete'),
      });
    } catch {
      return;
    }

    try {
      await this.#api.delete(rule.id);
      await this.#notify('positive', 'deleted');
    } catch (error) {
      await this.#notifyError(error);
    }

    await this.#load();
  }

  #notifyError(error: unknown) {
    const status = error instanceof ApiError ? error.operationStatus : undefined;
    return this.#notify('danger', status ? `error${status}` : 'errorUnknown');
  }

  async #notify(color: 'positive' | 'danger', key: string) {
    const notifications = await this.getContext(UMB_NOTIFICATION_CONTEXT);
    notifications!.peek(color, { data: { message: this.localize.term(`uWarden_${key}`) } });
  }

  override render() {
    return html`
      <uui-box>
        <p>${this.localize.term('uWarden_intro')}</p>
        <div id="toolbar">
          <uui-input
            type="search"
            label=${this.localize.term('uWarden_search')}
            placeholder=${this.localize.term('uWarden_search')}
            .value=${this._filter}
            @input=${this.#onFilter}></uui-input>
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
      return html`<p id="empty">${this.localize.term(this._filter ? 'uWarden_noResults' : 'uWarden_empty')}</p>`;
    }

    const pages = Math.ceil(this._total / PAGE_SIZE);

    return html`
      <div id="table"><uui-table aria-label=${this.localize.term('uWarden_headline')}>
        <uui-table-head>
          ${['enabled', 'order', 'name', 'action', 'pattern', 'target'].map(
            (key) => html`<uui-table-head-cell>${this.localize.term(`uWarden_${key}`)}</uui-table-head-cell>`,
          )}
          <uui-table-head-cell></uui-table-head-cell>
        </uui-table-head>
        ${repeat(
          this._rules,
          (rule) => rule.id,
          (rule) => this.#renderRule(rule),
        )}
      </uui-table></div>
      ${pages > 1
        ? html`<uui-pagination .current=${this._page} .total=${pages} @change=${this.#onPage}></uui-pagination>`
        : nothing}
    `;
  }

  #renderRule(rule: RouteRule) {
    const isRedirect = rule.action === 'Redirect';
    const status = rule.statusCode ?? (isRedirect ? 301 : 403);

    return html`
      <uui-table-row>
        <uui-table-cell>
          <uui-toggle
            label=${`${this.localize.term('uWarden_enabled')}: ${rule.name}`}
            .checked=${rule.enabled}
            @change=${() => this.#toggle(rule)}
            ><span></span
          ></uui-toggle>
        </uui-table-cell>
        <uui-table-cell>${rule.sortOrder}</uui-table-cell>
        <uui-table-cell>${rule.name}</uui-table-cell>
        <uui-table-cell>
          <uui-tag look="secondary" color=${isRedirect ? 'default' : 'danger'}>
            ${this.localize.term(`uWarden_action${rule.action}`)} ${status}
          </uui-tag>
          ${rule.methods.length ? html`<small>${rule.methods.join(', ')}</small>` : nothing}
        </uui-table-cell>
        <uui-table-cell><code>${rule.pattern}</code></uui-table-cell>
        <uui-table-cell>${rule.target ? html`<code>${rule.target}</code>` : '—'}</uui-table-cell>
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

  static override styles = css`
    :host {
      display: block;
    }

    p:first-child {
      margin-top: 0;
    }

    #toolbar {
      display: flex;
      gap: var(--uui-size-space-4);
      margin-bottom: var(--uui-size-space-5);
    }

    #toolbar uui-input {
      flex: 1;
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

    uui-tag {
      white-space: nowrap;
    }

    .actions {
      display: flex;
      justify-content: flex-end;
      gap: var(--uui-size-space-2);
    }

    uui-pagination {
      margin-top: var(--uui-size-space-5);
    }
  `;
}
