import { css, customElement, html, nothing, property } from '@umbraco-cms/backoffice/external/lit';
import type { ManifestWorkspace } from '@umbraco-cms/backoffice/extension-registry';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import '../audit/audit-view.element.js';
import '../route-rules/route-rules-view.element.js';
import { RULE_MODULES } from '../rules/rule-modules.js';
import '../rules/rules-view.element.js';
import '../settings/settings-view.element.js';
import { ENTITY_TYPE_PREFIX } from './manifests.js';

@customElement('uwarden-security-workspace')
export class UWardenSecurityWorkspaceElement extends UmbLitElement {
  @property({ attribute: false }) manifest?: ManifestWorkspace;

  override render() {
    const page = this.manifest?.meta.entityType.slice(ENTITY_TYPE_PREFIX.length);
    if (!page) return nothing;

    if (page === 'routes') {
      return this.#renderPage('uWarden_headline', html`<uwarden-route-rules-view></uwarden-route-rules-view>`);
    }

    if (page === 'general') {
      return this.#renderPage('uWardenSettings_headline', html`<uwarden-settings-view></uwarden-settings-view>`);
    }

    if (page === 'audit') {
      return this.#renderPage('uWardenAudit_headline', html`<uwarden-audit-view></uwarden-audit-view>`);
    }

    const module = RULE_MODULES.find((x) => x.alias === page);
    return module
      ? this.#renderPage(
          `${module.section}_headline`,
          html`<uwarden-rules-view .module=${module}></uwarden-rules-view>`,
        )
      : nothing;
  }

  #renderPage(headline: string, content: unknown) {
    return html`<umb-body-layout headline=${this.localize.term(headline)}>${content}</umb-body-layout>`;
  }

  static override styles = css`
    :host {
      display: block;
      width: 100%;
      height: 100%;
    }
  `;
}

export default UWardenSecurityWorkspaceElement;
