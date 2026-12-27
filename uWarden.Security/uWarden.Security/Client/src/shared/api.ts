import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';
import type { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

export class ApiError extends Error {
  readonly operationStatus?: string;
  readonly field?: string;

  constructor(httpStatus: number, problem?: { operationStatus?: string; field?: string; detail?: string }) {
    super(problem?.detail ?? `HTTP ${httpStatus}`);
    this.operationStatus = problem?.operationStatus;
    this.field = problem?.field ?? undefined;
  }
}

export async function send<T>(host: UmbLitElement, method: string, path: string, body?: unknown): Promise<T> {
  const auth = await host.getContext(UMB_AUTH_CONTEXT);
  const config = auth!.getOpenApiConfiguration();
  const token = await config.token();

  const response = await fetch(`${config.base}/umbraco/uwarden-security/api/v1/${path}`, {
    method,
    credentials: 'include',
    headers: {
      Authorization: `Bearer ${token}`,
      ...(body ? { 'Content-Type': 'application/json' } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
  });

  if (!response.ok) {
    throw new ApiError(response.status, await response.json().catch(() => undefined));
  }

  return response.status === 204 ? (undefined as T) : response.json();
}
