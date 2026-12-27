import { UmbModalToken } from '@umbraco-cms/backoffice/modal';
import type { Rule } from './rule-modules.js';

export interface RuleModalData {
  module: string;
  rule?: Rule;
}

export const RULE_MODAL = new UmbModalToken<RuleModalData, undefined>('uWarden.Security.Modal.Rule', {
  modal: { type: 'sidebar', size: 'medium' },
});
