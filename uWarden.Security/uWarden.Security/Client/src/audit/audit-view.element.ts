import { css, customElement, html, nothing, repeat, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { send } from '../shared/api.js';

const PAGE_SIZE = 25;

const SECTIONS: Record<string, { section: string; title: string }> = {
  Routes: { section: 'uWarden', title: 'uWarden_headline' },
  Headers: { section: 'uWardenHeaders', title: 'uWardenHeaders_menu' },
  Cache: { section: 'uWardenCache', title: 'uWardenCache_menu' },
  Cors: { section: 'uWardenCors', title: 'uWardenCors_menu' },
  Cookies: { section: 'uWardenCookies', title: 'uWardenCookies_menu' },
  General: { section: 'uWardenSettings', title: 'uWardenSettings_menu' },
};

const COLORS: Record<string, 'positive' | 'default' | 'danger'> = { Create: 'positive', Update: 'default', Delete: 'danger' };

interface AuditEntry {
  id: string;
  module: string;
  name: string | null;
  action: string;
  changedUtc: string;
  userName: string | null;
  changes: { field: string; oldValue: unknown; newValue: unknown }[];
}

@customElement('uwarden-audit-view')
export class UWardenAuditViewElement extends UmbLitElement {
  @state() private _entries: AuditEntry[] = [];
  @state() private _total = 0;
  @state() private _page = 1;
  @state() private _status: 'loading' | 'ready' | 'failed' = 'loading';

  #lastLoad = 0;

  override connectedCallback() {
    super.connectedCallback();
    this.#load();
  }

  async #load() {
    const load = ++this.#lastLoad;

    try {
      const skip = (this._page - 1) * PAGE_SIZE;
      const result = await send<{ total: number; items: AuditEntry[] }>(this, 'GET', `audit?skip=${skip}&take=${PAGE_SIZE}`);
      if (load !== this.#lastLoad) return;

      this._entries = result.items;
      this._total = result.total;
      this._status = 'ready';
    } catch {
      if (load === this.#lastLoad) this._status = 'failed';
    }
  }

  #onPage(event: Event) {
    this._page = (event.target as unknown as { current: number }).current;
    this.#load();
  }

  #fieldLabel(module: string, field: string) {
    for (const key of [`${SECTIONS[module]?.section}_${field}`, `uWarden_${field}`]) {
      const text = this.localize.term(key);
      if (text && text !== key) return text;
    }

    return field;
  }

  #renderValue(value: unknown) {
    if (value === null || value === undefined || value === '' || (Array.isArray(value) && !value.length)) return '—';
    if (typeof value === 'boolean') return this.localize.term(value ? 'uWardenAudit_yes' : 'uWardenAudit_no');
    return html`<code>${Array.isArray(value) ? value.join(', ') : typeof value === 'object' ? JSON.stringify(value) : value}</code>`;
  }

  override render() {
    return html`
      <uui-box>
        <p>${this.localize.term('uWardenAudit_intro')}</p>
        ${this.#renderContent()}
      </uui-box>
    `;
  }

  #renderContent() {
    if (this._status === 'loading') return html`<uui-loader-bar></uui-loader-bar>`;

    if (this._status === 'failed') {
      return html`
        <p role="alert">${this.localize.term('uWardenAudit_loadFailed')}</p>
        <uui-button look="secondary" label=${this.localize.term('uWarden_retry')} @click=${() => this.#load()}></uui-button>
      `;
    }

    if (this._entries.length === 0) return html`<p id="empty">${this.localize.term('uWardenAudit_empty')}</p>`;

    const pages = Math.ceil(this._total / PAGE_SIZE);

    return html`
      <div id="table">
        <uui-table aria-label=${this.localize.term('uWardenAudit_headline')}>
          <uui-table-head>
            ${['date', 'user', 'action', 'element', 'changes'].map(
              (key) => html`<uui-table-head-cell>${this.localize.term(`uWardenAudit_${key}`)}</uui-table-head-cell>`,
            )}
          </uui-table-head>
          ${repeat(
            this._entries,
            (entry) => entry.id,
            (entry) => this.#renderEntry(entry),
          )}
        </uui-table>
      </div>
      ${pages > 1
        ? html`<uui-pagination .current=${this._page} .total=${pages} @change=${this.#onPage}></uui-pagination>`
        : nothing}
    `;
  }

  #renderEntry(entry: AuditEntry) {
    return html`
      <uui-table-row>
        <uui-table-cell>${this.localize.date(entry.changedUtc, { dateStyle: 'medium', timeStyle: 'medium' })}</uui-table-cell>
        <uui-table-cell>${entry.userName ?? this.localize.term('uWardenAudit_unknownUser')}</uui-table-cell>
        <uui-table-cell>
          <uui-tag look="secondary" color=${COLORS[entry.action] ?? 'default'}>
            ${this.localize.term(`uWardenAudit_action${entry.action}`)}
          </uui-tag>
        </uui-table-cell>
        <uui-table-cell>
          ${this.localize.term(SECTIONS[entry.module]?.title ?? entry.module)}
          ${entry.name ? html`<br /><strong>${entry.name}</strong>` : nothing}
        </uui-table-cell>
        <uui-table-cell>
          <details ?open=${entry.action === 'Update'}>
            <summary>${this.localize.term('uWardenAudit_fields', entry.changes.length)}</summary>
            <ul>
              ${entry.changes.map(
                (x) => html`<li>
                  ${this.#fieldLabel(entry.module, x.field)}:
                  ${entry.action === 'Update'
                    ? html`${this.#renderValue(x.oldValue)} → ${this.#renderValue(x.newValue)}`
                    : this.#renderValue(entry.action === 'Delete' ? x.oldValue : x.newValue)}
                </li>`,
              )}
            </ul>
          </details>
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

    summary {
      cursor: pointer;
    }

    ul {
      margin: var(--uui-size-space-2) 0 0;
      padding-left: var(--uui-size-space-5);
    }

    code {
      overflow-wrap: anywhere;
    }

    uui-pagination {
      margin-top: var(--uui-size-space-5);
    }
  `;
}
