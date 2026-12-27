import { css, customElement, html } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import '../route-rules/route-rules-view.element.js';

@customElement('uwarden-security-dashboard')
export class UWardenSecurityDashboardElement extends UmbLitElement {
  override render() {
    return html`<uwarden-route-rules-view></uwarden-route-rules-view>`;
  }

  static override styles = css`
    :host {
      display: block;
      padding: var(--uui-size-layout-1);
    }
  `;
}

export default UWardenSecurityDashboardElement;
