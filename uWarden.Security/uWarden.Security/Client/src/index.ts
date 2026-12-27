import { manifests as localization } from './localization/manifests.js';
import { manifests as routeRules } from './route-rules/manifests.js';
import { manifests as rules } from './rules/manifests.js';
import { manifests as section } from './section/manifests.js';

export const manifests: UmbExtensionManifest[] = [...localization, ...section, ...routeRules, ...rules];
