import { customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { ApiError, send } from '../shared/api.js';
import { errorText, fieldStyles, renderFields, type FieldError } from '../shared/fields.js';
import type { RuleModalData } from './rule-modal.token.js';
import { getRuleModule, type RuleDraft, type RuleModule } from './rule-modules.js';

@customElement('uwarden-rule-modal')
export class UWardenRuleModalElement extends UmbModalBaseElement<RuleModalData, undefined> {
  @state() private _module?: RuleModule;
  @state() private _rule?: RuleDraft;
  @state() private _error?: FieldError;
  @state() private _saving = false;

  override connectedCallback() {
    super.connectedCallback();

    this._module = getRuleModule(this.data!.module);
    this._rule = { ...this._module.defaults, ...this.data!.rule };
  }

  async #save() {
    if (this._saving) return;
    this._saving = true;
    this._error = undefined;

    try {
      const id = this.data?.rule?.id;
      const { path } = this._module!;
      await (id ? send(this, 'PUT', `${path}/${id}`, this._rule) : send(this, 'POST', path, this._rule));
      this._submitModal();
    } catch (error) {
      this._error = {
        code: (error instanceof ApiError && error.operationStatus) || 'Unknown',
        field: error instanceof ApiError ? error.field : undefined,
      };
    } finally {
      this._saving = false;
    }
  }

  override render() {
    if (!this._module || !this._rule) return nothing;

    return html`
      <umb-body-layout headline=${this.localize.term(this.data?.rule ? 'uWarden_editHeadline' : 'uWarden_create')}>
        <uui-box>
          ${this._error && !this._error.field
            ? html`<p class="error" role="alert">${errorText(this, this._error.code)}</p>`
            : nothing}
          ${renderFields(this, this._module.section, this._module.fields, this._rule, this._error, (change) => {
            this._rule = { ...this._rule!, ...change };
          })}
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

  static override styles = fieldStyles;
}

export default UWardenRuleModalElement;
