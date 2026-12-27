import { UmbModalToken } from '@umbraco-cms/backoffice/modal';
import type { RouteRule } from './route-rule.api.js';

export interface RouteRuleModalData {
  rule?: RouteRule;
}

export const ROUTE_RULE_MODAL = new UmbModalToken<RouteRuleModalData, undefined>('uWarden.Security.Modal.RouteRule', {
  modal: { type: 'sidebar', size: 'medium' },
});
