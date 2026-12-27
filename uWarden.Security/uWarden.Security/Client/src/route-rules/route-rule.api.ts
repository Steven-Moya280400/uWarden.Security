import type { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { send } from '../shared/api.js';

export type RouteRuleAction = 'Redirect' | 'Block';

export interface RouteRule {
  id: string;
  name: string;
  enabled: boolean;
  action: RouteRuleAction;
  pattern: string;
  target: string | null;
  statusCode: number | null;
  methods: string[];
  sortOrder: number;
  version: number;
}

export type RouteRuleDraft = Omit<RouteRule, 'id'>;

export class RouteRuleApi {
  constructor(private readonly host: UmbLitElement) {}

  getAll(skip: number, take: number, filter: string): Promise<{ total: number; items: RouteRule[] }> {
    const query = new URLSearchParams({ skip: `${skip}`, take: `${take}`, filter });
    return send(this.host, 'GET', `route-rules?${query}`);
  }

  create(rule: RouteRuleDraft): Promise<RouteRule> {
    return send(this.host, 'POST', 'route-rules', rule);
  }

  update(id: string, rule: RouteRuleDraft): Promise<RouteRule> {
    return send(this.host, 'PUT', `route-rules/${id}`, rule);
  }

  delete(id: string): Promise<void> {
    return send(this.host, 'DELETE', `route-rules/${id}`);
  }
}
